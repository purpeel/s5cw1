using Compositional.Core.Execution;
using Compositional.Core.Nodes;

namespace Compositional.Core.Tests.Composition;

public class ComputationTests
{
    private sealed class CountingNode : Node<int>
    {
        public int Reads { get; private set; }
        public int Calls { get; private set; }
        public bool Cyclic { get; init; }

        public override IReadOnlyList<Node> Dependencies
        {
            get
            {
                Reads++;
                return Cyclic ? [this] : [];
            }
        }

        public override Task<int> ComputeAsync(EvaluationContext context, CancellationToken ct)
            => Task.FromResult(++Calls);
    }

    [Fact]
    public async Task Plan_IsSharedAcrossExecutorsButResultsAreFresh()
    {
        var input = new CountingNode();
        var graph = new Computation<(int, int)>(new JoinNode<int, int>(input, input));
        Assert.Equal(1, input.Reads);
        Assert.Equal(0, input.Calls);

        Assert.Equal((1, 1), graph.Eval());
        Assert.Equal((2, 2), await graph.EvalAsync(new ParallelExecutor(2)));
        Assert.Equal((3, 3), graph.Eval(new ParallelExecutor(1)));
        Assert.Equal(1, input.Reads);
    }

    [Fact]
    public void Plan_RejectsCyclesBeforeExecution()
    {
        var node = new CountingNode { Cyclic = true };
        Assert.Throws<InvalidOperationException>(() => new Computation<int>(node));
        Assert.Equal(0, node.Calls);
    }

    [Fact]
    public void Build_ConstructsOnceAndDefersOperations()
    {
        int builds = 0, calls = 0;
        Computation<int, string> computation = Expression.Variable<int>().Build(x =>
        {
            builds++;
            return x.Then(value =>
            {
                calls++;
                return (value * 2).ToString();
            });
        });

        Assert.Equal(0, calls);
        Assert.Equal("10", computation.Eval(5));
        Assert.Equal("20", computation.Eval(10, new ParallelExecutor(2)));
        Assert.Equal(1, builds);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task PairInput_WorksWithFourDifferentBranches()
    {
        var computation = Expression.Variable<int, int>().Build(input => input
            .Every(
                (a, b) => (a + b) / 2.0,
                (a, b) => (a - b) / 2.0,
                (a, b) => Math.Max(a, b),
                (a, b) => Math.Min(a, b))
            .Then((sum, diff, max, min) => (sum + diff) * min / max));

        Assert.Equal(4.0 / 3, computation.Eval(2, 3));
        Assert.Equal(5.0, await computation.EvalAsync(10, 20, new ParallelExecutor(2)));
    }

    [Fact]
    public async Task TupleInputs_PreserveTypesAndNulls()
    {
        var triple = Expression.Variable<string?, int, bool>().Build(x => x);
        Assert.Equal((null, 2, true), await triple.EvalAsync(null, 2, true));

        var four = Expression.Variable<int, int, string, decimal>()
            .Build(x => x.Then((a, b, label, price) => (label, (a + b) * price)));
        Assert.Equal(("total", 10m), four.Eval(2, 3, "total", 2m, new SequentialExecutor()));
        Assert.Null(Expression.Variable<string?>().Build(x => x).Eval(null));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentRuns_HaveIndependentInputs(bool parallel)
    {
        IExecutor executor = parallel ? new ParallelExecutor(2) : new SequentialExecutor();
        var bothStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int count = 0;
        var computation = Expression.Variable<int>().Build(input => input
            .ThenAsync(async value =>
            {
                if (Interlocked.Increment(ref count) == 2)
                    bothStarted.SetResult();
                await bothStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
                return value * 2;
            })
            .Join(input));

        var first = computation.EvalAsync(3, executor);
        var second = computation.EvalAsync(7, executor);
        Assert.Equal((6, 3), await first);
        Assert.Equal((14, 7), await second);
    }

    [Fact]
    public async Task EvalAsync_PropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        var computation = Expression.Variable<int, int>().Build(input => input.Then((a, b) => a + b));
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => computation.EvalAsync(2, 3, cts.Token));
    }
}
