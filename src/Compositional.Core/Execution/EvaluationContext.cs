using System.Collections.Concurrent;
using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public class EvaluationContext
{
    private readonly ConcurrentDictionary<Node, object?> _results = new(ReferenceEqualityComparer.Instance);

    public T GetResult<T>(Node<T> node)
    {
        if (!_results.TryGetValue(node, out var result))
            throw new InvalidOperationException(
                "Node has not been evaluated yet");

        return (T)result!;
    }

    public void SetResult<T>(Node<T> node, T result)
    {
        _results[node] = result;
    }
}
