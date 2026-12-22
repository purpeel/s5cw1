using Compositional.Core.Execution;
using Compositional.Core.Nodes;

namespace Compositional.Core;

public sealed class Computation<TResult>
{
    private readonly Node<TResult> _root;

    internal Computation(Node<TResult> root) => _root = root;

    public TResult Eval()
        => Eval(new SequentialExecutor());

    public TResult Eval(IExecutor executor)
        => executor.Execute(_root);

    public Task<TResult> EvalAsync(CancellationToken ct = default)
        => EvalAsync(new SequentialExecutor(), ct);

    public Task<TResult> EvalAsync(IExecutor executor, CancellationToken ct = default)
        => executor.ExecuteAsync(_root, ct);
}

public sealed class Computation<TInput, TResult>
{
    private readonly VariableNode<TInput> _input;
    private readonly Node<TResult> _root;

    internal Computation(VariableNode<TInput> input, Node<TResult> root)
    {
        _input = input;
        _root = root;
    }

    public TResult Eval(TInput value)
        => Eval(value, new SequentialExecutor());

    public TResult Eval(TInput value, IExecutor executor)
        => executor.Execute(_root, new EvaluationContext(_input, value));

    public Task<TResult> EvalAsync(TInput value, CancellationToken ct = default)
        => EvalAsync(value, new SequentialExecutor(), ct);

    public Task<TResult> EvalAsync(TInput value, IExecutor executor, CancellationToken ct = default)
        => executor.ExecuteAsync(_root, new EvaluationContext(_input, value), ct);
}
