using Compositional.Core.Execution;

namespace Compositional.Core.Nodes;

internal sealed class CollectionNode<T, TResult>(
    Node<T[]> source,
    Func<ICollectionOperations, T[], CancellationToken, TResult> compute) : Node<TResult>
{
    public override IReadOnlyList<Node> Dependencies => [source];

    public override Task<TResult> ComputeAsync(EvaluationContext context, CancellationToken ct)
        => Task.FromResult(compute(context.Collections, context.GetResult(source), ct));
}
