using System.Collections.Concurrent;
using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public class EvaluationContext
{
    public ICollectionOperations Collections { get; internal set; } = SequentialCollectionOperations.Default;

    private readonly Node? _input;
    private readonly object? _value;

    public EvaluationContext() { }

    internal EvaluationContext(Node input, object? value)
    {
        _input = input;
        _value = value;
    }

    internal T GetInput<T>(VariableNode<T> input)
    {
        if (!ReferenceEquals(_input, input))
            throw new InvalidOperationException("No value was supplied for this variable.");

        return (T)_value!;
    }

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
