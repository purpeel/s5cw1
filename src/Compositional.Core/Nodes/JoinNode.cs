using Compositional.Core.Execution;
using Compositional.Core.Nodes;

namespace Compositional.Core;

public class JoinNode<TFirst, TSecond>(Node<TFirst> first, Node<TSecond> second)
    : Node<(TFirst, TSecond)>
{
    public override IReadOnlyList<Node> Dependencies => [first, second];

    public override (TFirst, TSecond) Compute(EvaluationContext context)
        => (context.GetResult(first), context.GetResult(second));
}
