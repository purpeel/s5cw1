using Compositional.Core.Graph;

namespace Compositional.Core.Execution;

public class SequentialExecutor : IExecutor
{
    public ICollectionOperations Collections { get; }

    public SequentialExecutor(ICollectionOperations? collections = null)
        => Collections = collections ?? SequentialCollectionOperations.Default;

    public T Execute<T>(ExecutionPlan<T> plan, EvaluationContext context)
    {
        if (SynchronizationContext.Current != null || TaskScheduler.Current != TaskScheduler.Default)
            return Task.Run(() => ExecuteAsync(plan, context, default)).GetAwaiter().GetResult();

        return ExecuteAsync(plan, context, default).GetAwaiter().GetResult();
    }

    public async Task<T> ExecuteAsync<T>(ExecutionPlan<T> plan, EvaluationContext context, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        context.Collections = Collections;
        foreach (var node in plan.TopologicalOrder)
            await node.ExecuteAsync(context, ct).ConfigureAwait(false);

        return context.GetResult(plan.Root);
    }
}
