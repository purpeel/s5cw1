using Compositional.Core.Execution;

namespace Compositional.Core.Nodes;

public class AsyncThenNode<TIn, TOut>(Node<TIn> before, Func<TIn, CancellationToken, Task<TOut>> op)
    : Node<TOut>, IOperationNode
{
    public System.Reflection.MethodInfo Operation => op.Method;

    public override IReadOnlyList<Node> Dependencies => [before];

    public override Task<TOut> ComputeAsync(EvaluationContext context, CancellationToken ct)
        => op(context.GetResult(before), ct);
}
