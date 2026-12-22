using Compositional.Core.Execution;
using Compositional.Core.Graph;
using Compositional.Core.Nodes;

namespace Compositional.Core;

public sealed class Computation<TResult>
{
    private readonly ExecutionPlan<TResult> _plan;

    public Computation(Node<TResult> root) => _plan = new(root);

    public TResult Eval()
        => Eval(new SequentialExecutor());

    public TResult Eval(IExecutor executor)
        => executor.Execute(_plan, new EvaluationContext());

    public Task<TResult> EvalAsync(CancellationToken ct = default)
        => EvalAsync(new SequentialExecutor(), ct);

    public Task<TResult> EvalAsync(IExecutor executor, CancellationToken ct = default)
        => executor.ExecuteAsync(_plan, new EvaluationContext(), ct);
}

public sealed class Computation<TInput, TResult>
{
    private readonly VariableNode<TInput> _input;
    private readonly ExecutionPlan<TResult> _plan;

    internal Computation(VariableNode<TInput> input, Node<TResult> root)
    {
        _input = input;
        _plan = new(root);
    }

    public TResult Eval(TInput value)
        => Eval(value, new SequentialExecutor());

    public TResult Eval(TInput value, IExecutor executor)
        => executor.Execute(_plan, new EvaluationContext(_input, value));

    public Task<TResult> EvalAsync(TInput value, CancellationToken ct = default)
        => EvalAsync(value, new SequentialExecutor(), ct);

    public Task<TResult> EvalAsync(TInput value, IExecutor executor, CancellationToken ct = default)
        => executor.ExecuteAsync(_plan, new EvaluationContext(_input, value), ct);
}
