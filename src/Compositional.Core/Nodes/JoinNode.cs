using Compositional.Core.Nodes;

namespace Compositional.Core;

public class JoinNode<TFirst,TSecond>(Node<TFirst> first, Node<TSecond> second) : Node<(TFirst,TSecond)>
{
    private Node<TFirst> _first = first;
    private Node<TSecond> _second = second;

    public override IReadOnlyList<Node> Dependencies => [_first,_second];
    public override (TFirst, TSecond) Eval()
    {
        return (_first.Eval(),_second.Eval());
    }
}
