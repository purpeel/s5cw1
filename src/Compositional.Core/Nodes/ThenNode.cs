using Compositional.Core.Execution;

namespace Compositional.Core.Nodes;

public class ThenNode<TIn, TOut>(Node<TIn> before, Func<TIn, TOut> op) : Node<TOut>
{
    public override IReadOnlyList<Node> Dependencies => [before];

    public override TOut Compute(EvaluationContext context)
        => op(context.GetResult(before));
}
