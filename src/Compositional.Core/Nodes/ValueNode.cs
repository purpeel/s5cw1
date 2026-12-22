using Compositional.Core.Execution;

namespace Compositional.Core.Nodes;

public class ValueNode<T>(T value) : Node<T>
{
    public override IReadOnlyList<Node> Dependencies => [];

    public override Task<T> ComputeAsync(EvaluationContext context, CancellationToken ct)
        => Task.FromResult(value);
}
