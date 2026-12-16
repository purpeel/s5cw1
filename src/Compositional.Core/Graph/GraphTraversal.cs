using Compositional.Core.Nodes;

namespace Compositional.Core.Graph;

public static class GraphTraversal
{
    public static IReadOnlyCollection<Node> Traverse(Node root)
    {
        HashSet<Node> visited = [];

        void dfs(Node node) {
            if (!visited.Add(node)) 
                return; 

            foreach (Node dependency in node.Dependencies) 
                dfs(dependency);
        }

        dfs(root);
        return visited;
    }
}
