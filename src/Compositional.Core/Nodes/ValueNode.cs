namespace Compositional.Core.Nodes;

public class ValueNode<T>(T value) : Node<T>
{
    private T _value = value;
    public override IReadOnlyList<Node> Dependencies => [];

    public override T Eval()
    {
        return _value;
    }
}
