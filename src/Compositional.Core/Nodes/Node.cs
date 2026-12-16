namespace Compositional.Core.Nodes;

public abstract class Node
{
    public abstract IReadOnlyList<Node> Dependencies { get; }
}

public abstract class Node<T> : Node
{
    public abstract T Eval();
}