using Compositional.Core.Execution;

namespace Compositional.Core.Nodes;

public abstract class Node
{
    public abstract IReadOnlyList<Node> Dependencies { get; }
    public abstract Task ExecuteAsync(EvaluationContext context, CancellationToken ct);
}

public abstract class Node<T> : Node
{
    public abstract Task<T> ComputeAsync(EvaluationContext context, CancellationToken ct);

    public sealed override async Task ExecuteAsync(EvaluationContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        T result = await ComputeAsync(context, ct).ConfigureAwait(false);
        
        ct.ThrowIfCancellationRequested();
        context.SetResult(this, result);
    }
}
