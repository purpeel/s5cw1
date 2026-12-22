using Compositional.Core.Graph;
using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public class SequentialExecutor : IExecutor
{
    public T Execute<T>(Node<T> root)
    {
        if (SynchronizationContext.Current != null || TaskScheduler.Current != TaskScheduler.Default)
            return Task.Run(() => ExecuteAsync(root)).GetAwaiter().GetResult();

        return ExecuteAsync(root).GetAwaiter().GetResult();
    }

    public async Task<T> ExecuteAsync<T>(Node<T> root, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        
        var context = new EvaluationContext();
        List<Node> ordered = [];
        GraphTraversal.Traverse(root, ordered.Add);

        foreach (var node in ordered)
            await node.ExecuteAsync(context, ct).ConfigureAwait(false);

        return context.GetResult(root);
    }
}
