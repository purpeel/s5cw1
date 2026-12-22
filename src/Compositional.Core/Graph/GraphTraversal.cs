using Compositional.Core.Nodes;

namespace Compositional.Core.Graph;

public static class GraphTraversal
{
    public static IReadOnlyCollection<Node> Traverse(Node root, Action<Node>? afterDependencies = null)
    {
        HashSet<Node> visited = new(ReferenceEqualityComparer.Instance);

        void Dfs(Node node)
        {
            if (!visited.Add(node))
                return;

            foreach (Node dependency in node.Dependencies)
                Dfs(dependency);

            afterDependencies?.Invoke(node);
        }

        Dfs(root);
        return visited;
    }
}
