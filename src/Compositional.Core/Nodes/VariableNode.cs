using Compositional.Core.Execution;

namespace Compositional.Core.Nodes;

internal sealed class VariableNode<T> : Node<T>
{
    public override IReadOnlyList<Node> Dependencies => [];

    public override Task<T> ComputeAsync(EvaluationContext context, CancellationToken ct)
        => Task.FromResult(context.GetInput(this));
}
