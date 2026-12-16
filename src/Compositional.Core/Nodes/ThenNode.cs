namespace Compositional.Core.Nodes;

public class ThenNode<TIn,TOut>(Node<TIn> before, Func<TIn, TOut> op) : Node<TOut>
{
    private Func<TIn,TOut> _op = op;
    private Node<TIn> _before = before;
    public override IReadOnlyList<Node> Dependencies => [_before];

    public override TOut Eval()
    {
        return _op(_before.Eval());
    }
}
