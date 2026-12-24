using System.Diagnostics;
using Compositional.Core.Execution;
using Compositional.Core.Graph;

namespace Compositional.Scenarios.Diagnostics;

public sealed class TraceExecutor(Func<INodeRunner, IExecutor> createExecutor, string? path = null) : IExecutor
{
    public ExecutionTrace? Trace { get; private set; }

    public T Execute<T>(ExecutionPlan<T> plan, EvaluationContext context)
        => ExecuteAsync(plan, context).GetAwaiter().GetResult();

    public async Task<T> ExecuteAsync<T>(ExecutionPlan<T> plan, EvaluationContext context, CancellationToken ct = default)
    {
        var runner = new TracingNodeRunner(NodeRunner.Default);
        var executor = createExecutor(runner);
        long origin = Stopwatch.GetTimestamp();
        var result = await executor.ExecuteAsync(plan, context, ct).ConfigureAwait(false);
        double total = Stopwatch.GetElapsedTime(origin).TotalMilliseconds;

        Trace = new(total, plan.TopologicalOrder.Select((node, i) =>
        {
            var (start, end) = runner.Timings[node];
            return new Step(i, node.GetDisplayName(), Stopwatch.GetElapsedTime(origin, start).TotalMilliseconds,
                Stopwatch.GetElapsedTime(start, end).TotalMilliseconds, plan.Dependents[i]);
        }).ToArray());
        if (path is not null)
        {
            GraphExporter.Write(path + ".dot", plan, runner.Timings);
            TimelineExporter.Write(path + ".svg", plan, runner.Timings, executor.GetType().Name, origin, total);
        }
        return result;
    }
}

public record Step(int Id, string Name, double Start, double Duration, IReadOnlyList<int> Next);
public record ExecutionTrace(double Total, Step[] Steps);
