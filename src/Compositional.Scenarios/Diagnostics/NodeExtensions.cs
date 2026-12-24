using Compositional.Core.Nodes;

namespace Compositional.Scenarios.Diagnostics;

public static class NodeExtensions
{
    public static string GetDisplayName(this Node node)
    {
        if (node is IOperationNode operation && !operation.Operation.Name.Contains('<'))
            return operation.Operation.Name;

        return node.GetType().Name.Split('`')[0];
    }
}
