using Compositional.Core.Execution;

namespace Compositional.Core.Tests.Execution;

public class AsyncExecutionTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AsyncSharedInput_IsLazyAndEvaluatedOncePerRun(bool parallel)
    {
        IExecutor executor = parallel ? new ParallelExecutor(2) : new SequentialExecutor();
        int calls = 0;
        var computation = Expression<int>.Value(5)
            .ThenAsync(async x =>
            {
                await Task.Yield();
                return x * Interlocked.Increment(ref calls);
            })
            .Every(x => x * 2, x => x.ToString())
            .Build();

        Assert.Equal(0, calls);
        Assert.Equal((10, "5"), await computation.EvalAsync(executor));
        Assert.Equal((20, "10"), await computation.EvalAsync(executor));
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Parallel_ContinuesReadyBranchAndWaitsForBothBeforeJoin()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var processed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var input = Expression<int>.Value(5);
        var slow = input.ThenAsync(async x =>
        {
            started.SetResult();
            await release.Task.WaitAsync(Timeout);
            return x.ToString();
        });
        var fast = input.ThenAsync(async x =>
        {
            await started.Task.WaitAsync(Timeout);
            return x * 2;
        }).Then(x =>
        {
            processed.SetResult();
            return x + 1;
        });

        var run = slow.Join(fast).Build().EvalAsync(new ParallelExecutor(2));
        try
        {
            await processed.Task.WaitAsync(Timeout);
            Assert.False(run.IsCompleted);
        }
        finally
        {
            release.TrySetResult();
        }
        Assert.Equal(("5", 11), await run.WaitAsync(Timeout));
    }

    [Fact]
    public async Task Parallel_LimitsActiveNodes()
    {
        int active = 0;
        var bothStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<int> Work(int value)
        {
            int count = Interlocked.Increment(ref active);
            Assert.InRange(count, 1, 2);
            if (count == 2)
                bothStarted.TrySetResult();
            await bothStarted.Task.WaitAsync(Timeout);
            Interlocked.Decrement(ref active);
            return value;
        }

        var input = Expression<int>.Value(7);
        var graph = input.EveryAsync(Work, Work).Join(input.EveryAsync(Work, Work));
        Assert.Equal(((7, 7), (7, 7)), await graph.Build().EvalAsync(new ParallelExecutor(2)));
    }

    [Fact]
    public async Task Parallel_FailureCancelsSiblingAndSkipsDependent()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool stopped = false;
        bool joined = false;
        var error = new InvalidOperationException("boom");
        var graph = Expression<int>.Value(1).EveryAsync<int, int>(
            async (x, ct) =>
            {
                started.SetResult();
                try { await Task.Delay(Timeout, ct); }
                finally { stopped = ct.IsCancellationRequested; }
                return x;
            },
            async (x, ct) =>
            {
                await started.Task.WaitAsync(Timeout, ct);
                throw error;
            }).Then(pair => joined = true);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(
            () => graph.Build().EvalAsync(new ParallelExecutor(2)));
        Assert.Same(error, actual);
        Assert.True(stopped);
        Assert.False(joined);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Cancellation_ReachesOperation(bool parallel)
    {
        IExecutor executor = parallel ? new ParallelExecutor(2) : new SequentialExecutor();
        using var source = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var graph = Expression<int>.Value(1).ThenAsync(async (x, ct) =>
        {
            started.SetResult();
            await Task.Delay(Timeout, ct);
            return x;
        });
        var run = graph.Build().EvalAsync(executor, source.Token);
        await started.Task.WaitAsync(Timeout);
        source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Fact]
    public void Parallel_SameInputOnBothEdges_ComputesOnce()
    {
        int calls = 0;
        var input = Expression<int>.Value(1).Then(x => Interlocked.Increment(ref calls));
        Assert.Equal((1, 1), input.Join(input).Build().Eval(new ParallelExecutor(1)));
        Assert.Equal(1, calls);
    }
}
