using System.Collections.Concurrent;
using Compositional.Core.Execution;
using Compositional.Core.Graph;
using Compositional.Core.Nodes;

namespace Compositional.Core.Tests.Execution;

public class TraceTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReportsSharedDependenciesOnceBeforeTheirConsumers(bool parallel)
    {
        var runner = new RecordingRunner();
        IExecutor executor = parallel ? new ParallelExecutor(2, runner: runner) : new SequentialExecutor(runner: runner);
        var input = new ValueNode<int>(5);
        var left = new ThenNode<int, int>(input, x => x + 1);
        var right = new ThenNode<int, int>(input, x => x * 2);
        var plan = new ExecutionPlan<(int, int)>(new JoinNode<int, int>(left, right));
        var context = new EvaluationContext();
        Assert.Equal((6, 10), await executor.ExecuteAsync(plan, context));
        Assert.Equal(plan.TopologicalOrder.Count, runner.Completed.Count);
    }

    private sealed class RecordingRunner : INodeRunner
    {
        public ConcurrentDictionary<Node, bool> Completed { get; } = new();

        public async Task RunAsync(Node node, EvaluationContext context, CancellationToken ct)
        {
            foreach (var dependency in node.Dependencies)
                Assert.True(Completed.ContainsKey(dependency));
            await NodeRunner.Default.RunAsync(node, context, ct);
            Assert.True(Completed.TryAdd(node, true));
        }
    }
}
