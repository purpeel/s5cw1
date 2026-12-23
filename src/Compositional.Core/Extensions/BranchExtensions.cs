using Compositional.Core.Nodes;

namespace Compositional.Core;

public static class BranchExtensions
{
    // all: E<A> × (A -> B)[] -> E<B[]>
    public static Expression<TResult[]> All<T, TResult>(
        this Expression<T> source, params Func<T, TResult>[] operations)
    {
        ArgumentNullException.ThrowIfNull(operations);
        if (operations.Length == 0)
            return source.Then(_ => Array.Empty<TResult>());

        var branches = new Node<TResult>[operations.Length];
        for (int i = 0; i < operations.Length; i++)
        {
            ArgumentNullException.ThrowIfNull(operations[i]);
            branches[i] = source.Then(operations[i]).Root;
        }
        return new(new AllNode<TResult>(branches));
    }

    public static Expression<(T, T2, T3)> Join<T, T2, T3>(
        this Expression<T> source, Expression<T2> second, Expression<T3> third)
        => source.Join(second).Join(third).Then((pair, last) => (pair.Item1, pair.Item2, last));

    public static Expression<(T, T2, T3, T4)> Join<T, T2, T3, T4>(
        this Expression<T> source, Expression<T2> second, Expression<T3> third, Expression<T4> fourth)
        => source.Join(second).Join(third.Join(fourth))
            .Then((left, right) => (left.Item1, left.Item2, right.Item1, right.Item2));

    public static Expression<(R1, R2, R3)> Every<T, R1, R2, R3>(
        this Expression<T> source,
        Func<T, R1> f1,
        Func<T, R2> f2,
        Func<T, R3> f3)
        => source.Then(f1).Join(source.Then(f2), source.Then(f3));

    public static Expression<(R1, R2, R3, R4)> Every<T, R1, R2, R3, R4>(
        this Expression<T> source,
        Func<T, R1> f1,
        Func<T, R2> f2,
        Func<T, R3> f3,
        Func<T, R4> f4)
        => source.Then(f1).Join(source.Then(f2), source.Then(f3), source.Then(f4));

    public static Expression<(R1, R2, R3)> EveryAsync<T, R1, R2, R3>(
        this Expression<T> source,
        Func<T, Task<R1>> f1,
        Func<T, Task<R2>> f2,
        Func<T, Task<R3>> f3)
        => source.ThenAsync(f1).Join(source.ThenAsync(f2), source.ThenAsync(f3));

    public static Expression<(R1, R2, R3, R4)> EveryAsync<T, R1, R2, R3, R4>(
        this Expression<T> source,
        Func<T, Task<R1>> f1,
        Func<T, Task<R2>> f2,
        Func<T, Task<R3>> f3,
        Func<T, Task<R4>> f4)
        => source.ThenAsync(f1).Join(source.ThenAsync(f2), source.ThenAsync(f3), source.ThenAsync(f4));

    public static Expression<(R1, R2, R3)> EveryAsync<T, R1, R2, R3>(
        this Expression<T> source,
        Func<T, CancellationToken, Task<R1>> f1,
        Func<T, CancellationToken, Task<R2>> f2,
        Func<T, CancellationToken, Task<R3>> f3)
        => source.ThenAsync(f1).Join(source.ThenAsync(f2), source.ThenAsync(f3));

    public static Expression<(R1, R2, R3, R4)> EveryAsync<T, R1, R2, R3, R4>(
        this Expression<T> source,
        Func<T, CancellationToken, Task<R1>> f1,
        Func<T, CancellationToken, Task<R2>> f2,
        Func<T, CancellationToken, Task<R3>> f3,
        Func<T, CancellationToken, Task<R4>> f4)
        => source.ThenAsync(f1).Join(source.ThenAsync(f2), source.ThenAsync(f3), source.ThenAsync(f4));
}
