using Compositional.Core.Nodes;

namespace Compositional.Core.Graph;

public sealed class ExecutionPlan<T>
{
    public Node<T> Root { get; }
    public IReadOnlyList<Node> TopologicalOrder { get; }
    public IReadOnlyList<int> InitiallyReady { get; }
    public IReadOnlyList<IReadOnlyList<int>> Dependents { get; }
    private readonly int[] _initialCounts;

    public ExecutionPlan(Node<T> root)
    {
        ArgumentNullException.ThrowIfNull(root);

        Root = root;
        List<Node> ordered = [];
        List<int> ready    = [];
        List<int> counts   = [];
        List<List<int>> dependents    = [];
        Dictionary<Node, int> indices = new(ReferenceEqualityComparer.Instance);

        GraphTraversal.TraverseWithInputs(root, (node, inputs) =>
        {
            int index = ordered.Count;

            indices.Add(node, index);
            ordered.Add(node);
            counts.Add(inputs.Count);
            dependents.Add([]);

            if (inputs.Count == 0)
                ready.Add(index);

            foreach (var input in inputs)
                dependents[indices[input]].Add(index);
        });

        TopologicalOrder = ordered.AsReadOnly();
        InitiallyReady   = ready.AsReadOnly();
        Dependents       = dependents.ConvertAll<IReadOnlyList<int>>(list => list.AsReadOnly()).AsReadOnly();
        _initialCounts   = counts.ToArray();
    }

    public int[] CreateDependencyCounts() => (int[])_initialCounts.Clone();
}
