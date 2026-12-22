using Compositional.Core.Execution;
using Compositional.Core.Nodes;

namespace Compositional.Core;

public class Expression<T>
{
    private readonly Node<T> _root;

    private Expression(Node<T> node) => _root = node;

    public static Expression<T> Value(T value)
        => new(new ValueNode<T>(value));

    // then:  E<A> × (A -> B) -> E<B>
    public Expression<TOut> Then<TOut>(Func<T, TOut> f)
        => new(new ThenNode<T, TOut>(_root, f));

    public Expression<TOut> ThenAsync<TOut>(Func<T, CancellationToken, Task<TOut>> f)
        => new(new AsyncThenNode<T, TOut>(_root, f));

    public Expression<TOut> ThenAsync<TOut>(Func<T, Task<TOut>> f)
        => ThenAsync((value, _) => f(value));

    // join:  E<A> × E<B> -> E<(A, B)>
    public Expression<(T, TOther)> Join<TOther>(Expression<TOther> other)
        => new(new JoinNode<T, TOther>(_root, other._root));

    // every: E<A> × (A -> B) × (A -> C) -> E<(B, C)>
    public Expression<(T1, T2)> Every<T1, T2>(Func<T, T1> f1, Func<T, T2> f2)
        => Then(f1).Join(Then(f2));

    public Expression<(T1, T2)> EveryAsync<T1, T2>(
        Func<T, CancellationToken, Task<T1>> f1, Func<T, CancellationToken, Task<T2>> f2)
        => ThenAsync(f1).Join(ThenAsync(f2));

    public Expression<(T1, T2)> EveryAsync<T1, T2>(
        Func<T, Task<T1>> f1, Func<T, Task<T2>> f2)
        => ThenAsync(f1).Join(ThenAsync(f2));

    // evals
    public T Eval() 
        => Eval(new SequentialExecutor());

    public T Eval(IExecutor executor) 
        => executor.Execute(_root);

    public Task<T> EvalAsync(CancellationToken ct = default)
        => EvalAsync(new SequentialExecutor(), ct);

    public Task<T> EvalAsync(IExecutor executor, CancellationToken ct = default)
        => executor.ExecuteAsync(_root, ct);
}
