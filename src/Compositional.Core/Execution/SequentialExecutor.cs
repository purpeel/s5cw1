using Compositional.Core.Graph;
using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public class SequentialExecutor : IExecutor
{
    public T Execute<T>(Node<T> root)
    {
        var context = new EvaluationContext();
        GraphTraversal.Traverse(root, node => node.Execute(context));
        return context.GetResult(root);
    }
}
