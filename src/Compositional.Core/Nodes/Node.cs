using Compositional.Core.Execution;

namespace Compositional.Core.Nodes;

public abstract class Node
{
    public abstract IReadOnlyList<Node> Dependencies { get; }
    public abstract void Execute(EvaluationContext context);
}

public abstract class Node<T> : Node
{
    public abstract T Compute(EvaluationContext context);

    public sealed override void Execute(EvaluationContext context)
    {
        context.SetResult(this, Compute(context));
    }
}
