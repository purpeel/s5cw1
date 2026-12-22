using Compositional.Core.Nodes;

namespace Compositional.Core.Graph;

public static class GraphTraversal
{
    public static IReadOnlyCollection<Node> Traverse(Node root, Action<Node>? afterDependencies = null)
        => TraverseWithInputs(root, (node, _) => afterDependencies?.Invoke(node));

    internal static IReadOnlyCollection<Node> TraverseWithInputs(
        Node root, Action<Node, IReadOnlyList<Node>> afterDependencies)
    {
        HashSet<Node> visited = new(ReferenceEqualityComparer.Instance);
        HashSet<Node> active = new(ReferenceEqualityComparer.Instance);

        void Dfs(Node node)
        {
            if (visited.Contains(node))
                return;
            if (!active.Add(node))
                throw new InvalidOperationException("Cycle in computation graph.");

            var inputs = node.Dependencies;
            foreach (Node dependency in inputs)
                Dfs(dependency);

            active.Remove(node);
            visited.Add(node);
            afterDependencies(node, inputs);
        }

        Dfs(root);
        return visited;
    }
}
