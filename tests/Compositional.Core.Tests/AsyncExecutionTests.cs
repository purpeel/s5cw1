using Compositional.Core.Execution;

namespace Compositional.Core.Tests;

public class AsyncExecutionTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task AsyncSharedInput_IsLazyAndEvaluatedOncePerRun()
    {
        IExecutor executor = new SequentialExecutor();
        int calls = 0;
        var expression = Expression<int>.Value(5)
            .ThenAsync(async x =>
            {
                await Task.Yield();
                return x * Interlocked.Increment(ref calls);
            })
            .Every(x => x * 2, x => x.ToString());

        Assert.Equal(0, calls);
        Assert.Equal((10, "5"), await expression.EvalAsync(executor));
        Assert.Equal((20, "10"), await expression.EvalAsync(executor));
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Cancellation_ReachesOperation()
    {
        IExecutor executor = new SequentialExecutor();
        using var source = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var graph = Expression<int>.Value(1).ThenAsync(async (x, ct) =>
        {
            started.SetResult();
            await Task.Delay(Timeout, ct);
            return x;
        });
        var run = graph.EvalAsync(executor, source.Token);
        await started.Task.WaitAsync(Timeout);
        source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }
}
