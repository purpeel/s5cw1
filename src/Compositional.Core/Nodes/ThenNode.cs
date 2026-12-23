using Compositional.Core.Execution;

namespace Compositional.Core.Nodes;

public class ThenNode<TIn, TOut>(Node<TIn> before, Func<TIn, TOut> op) : Node<TOut>, IOperationNode
{
    public System.Reflection.MethodInfo Operation => op.Method;

    public override IReadOnlyList<Node> Dependencies => [before];

    public override Task<TOut> ComputeAsync(EvaluationContext context, CancellationToken ct)
        => Task.FromResult(op(context.GetResult(before)));
}
