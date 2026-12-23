using System.Diagnostics;
using Compositional.Core.Execution;
using Compositional.Core.Graph;

namespace Compositional.Demo.Diagnostics;

internal sealed class TraceExecutor(Func<INodeRunner, IExecutor> createExecutor, string path) : IExecutor
{
    public T Execute<T>(ExecutionPlan<T> plan, EvaluationContext context)
        => ExecuteAsync(plan, context).GetAwaiter().GetResult();

    public async Task<T> ExecuteAsync<T>(ExecutionPlan<T> plan, EvaluationContext context, CancellationToken ct = default)
    {
        var runner = new TracingNodeRunner(NodeRunner.Default);
        var executor = createExecutor(runner);
        long origin = Stopwatch.GetTimestamp();
        var result = await executor.ExecuteAsync(plan, context, ct).ConfigureAwait(false);
        double total = Stopwatch.GetElapsedTime(origin).TotalMilliseconds;

        GraphExporter.Write(path + ".dot", plan, runner.Timings);
        TimelineExporter.Write(path + ".svg", plan, runner.Timings, executor.GetType().Name, origin, total);
        return result;
    }
}
