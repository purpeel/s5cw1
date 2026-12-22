using Compositional.Core.Graph;
using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public class SequentialExecutor : IExecutor
{
    public T Execute<T>(Node<T> root)
        => Execute(root, new EvaluationContext());

    public T Execute<T>(Node<T> root, EvaluationContext context)
    {
        if (SynchronizationContext.Current != null || TaskScheduler.Current != TaskScheduler.Default)
            return Task.Run(() => ExecuteAsync(root, context, default)).GetAwaiter().GetResult();

        return ExecuteAsync(root, context, default).GetAwaiter().GetResult();
    }

    public Task<T> ExecuteAsync<T>(Node<T> root, CancellationToken ct = default)
        => ExecuteAsync(root, new EvaluationContext(), ct);

    public async Task<T> ExecuteAsync<T>(Node<T> root, EvaluationContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        
        List<Node> ordered = [];
        GraphTraversal.Traverse(root, ordered.Add);

        foreach (var node in ordered)
            await node.ExecuteAsync(context, ct).ConfigureAwait(false);

        return context.GetResult(root);
    }
}
