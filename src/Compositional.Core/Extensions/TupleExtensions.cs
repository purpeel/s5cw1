namespace Compositional.Core;

public static class TupleExtensions
{
    public static Expression<TOut> Then<T1, T2, TOut>(
        this Expression<(T1, T2)> source, Func<T1, T2, TOut> op)
        => source.Then(t => op(t.Item1, t.Item2));

    public static Expression<TOut> Then<T1, T2, T3, TOut>(
        this Expression<(T1, T2, T3)> source, Func<T1, T2, T3, TOut> op)
        => source.Then(t => op(t.Item1, t.Item2, t.Item3));

    public static Expression<TOut> Then<T1, T2, T3, T4, TOut>(
        this Expression<(T1, T2, T3, T4)> source, Func<T1, T2, T3, T4, TOut> op)
        => source.Then(t => op(t.Item1, t.Item2, t.Item3, t.Item4));

    public static Expression<(R1, R2)> Every<T1, T2, R1, R2>(
        this Expression<(T1, T2)> source,
        Func<T1, T2, R1> f1,
        Func<T1, T2, R2> f2)
        => source.Every(
            t => f1(t.Item1, t.Item2),
            t => f2(t.Item1, t.Item2));

    public static Expression<(R1, R2)> Every<T1, T2, T3, R1, R2>(
        this Expression<(T1, T2, T3)> source,
        Func<T1, T2, T3, R1> f1,
        Func<T1, T2, T3, R2> f2)
        => source.Every(
            t => f1(t.Item1, t.Item2, t.Item3),
            t => f2(t.Item1, t.Item2, t.Item3));

    public static Expression<(R1, R2)> Every<T1, T2, T3, T4, R1, R2>(
        this Expression<(T1, T2, T3, T4)> source,
        Func<T1, T2, T3, T4, R1> f1,
        Func<T1, T2, T3, T4, R2> f2)
        => source.Every(
            t => f1(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f2(t.Item1, t.Item2, t.Item3, t.Item4));

    public static Expression<(R1, R2, R3)> Every<T1, T2, R1, R2, R3>(
        this Expression<(T1, T2)> source,
        Func<T1, T2, R1> f1,
        Func<T1, T2, R2> f2,
        Func<T1, T2, R3> f3)
        => source.Every(
            t => f1(t.Item1, t.Item2),
            t => f2(t.Item1, t.Item2),
            t => f3(t.Item1, t.Item2));

    public static Expression<(R1, R2, R3)> Every<T1, T2, T3, R1, R2, R3>(
        this Expression<(T1, T2, T3)> source,
        Func<T1, T2, T3, R1> f1,
        Func<T1, T2, T3, R2> f2,
        Func<T1, T2, T3, R3> f3)
        => source.Every(
            t => f1(t.Item1, t.Item2, t.Item3),
            t => f2(t.Item1, t.Item2, t.Item3),
            t => f3(t.Item1, t.Item2, t.Item3));

    public static Expression<(R1, R2, R3)> Every<T1, T2, T3, T4, R1, R2, R3>(
        this Expression<(T1, T2, T3, T4)> source,
        Func<T1, T2, T3, T4, R1> f1,
        Func<T1, T2, T3, T4, R2> f2,
        Func<T1, T2, T3, T4, R3> f3)
        => source.Every(
            t => f1(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f2(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f3(t.Item1, t.Item2, t.Item3, t.Item4));

    public static Expression<(R1, R2, R3, R4)> Every<T1, T2, R1, R2, R3, R4>(
        this Expression<(T1, T2)> source,
        Func<T1, T2, R1> f1,
        Func<T1, T2, R2> f2,
        Func<T1, T2, R3> f3,
        Func<T1, T2, R4> f4)
        => source.Every(
            t => f1(t.Item1, t.Item2),
            t => f2(t.Item1, t.Item2),
            t => f3(t.Item1, t.Item2),
            t => f4(t.Item1, t.Item2));

    public static Expression<(R1, R2, R3, R4)> Every<T1, T2, T3, R1, R2, R3, R4>(
        this Expression<(T1, T2, T3)> source,
        Func<T1, T2, T3, R1> f1,
        Func<T1, T2, T3, R2> f2,
        Func<T1, T2, T3, R3> f3,
        Func<T1, T2, T3, R4> f4)
        => source.Every(
            t => f1(t.Item1, t.Item2, t.Item3),
            t => f2(t.Item1, t.Item2, t.Item3),
            t => f3(t.Item1, t.Item2, t.Item3),
            t => f4(t.Item1, t.Item2, t.Item3));

    public static Expression<(R1, R2, R3, R4)> Every<T1, T2, T3, T4, R1, R2, R3, R4>(
        this Expression<(T1, T2, T3, T4)> source,
        Func<T1, T2, T3, T4, R1> f1,
        Func<T1, T2, T3, T4, R2> f2,
        Func<T1, T2, T3, T4, R3> f3,
        Func<T1, T2, T3, T4, R4> f4)
        => source.Every(
            t => f1(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f2(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f3(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f4(t.Item1, t.Item2, t.Item3, t.Item4));

    public static Expression<TOut> ThenAsync<T1, T2, TOut>(
        this Expression<(T1, T2)> source, Func<T1, T2, Task<TOut>> op)
        => source.ThenAsync(t => op(t.Item1, t.Item2));

    public static Expression<TOut> ThenAsync<T1, T2, T3, TOut>(
        this Expression<(T1, T2, T3)> source, Func<T1, T2, T3, Task<TOut>> op)
        => source.ThenAsync(t => op(t.Item1, t.Item2, t.Item3));

    public static Expression<TOut> ThenAsync<T1, T2, T3, T4, TOut>(
        this Expression<(T1, T2, T3, T4)> source, Func<T1, T2, T3, T4, Task<TOut>> op)
        => source.ThenAsync(t => op(t.Item1, t.Item2, t.Item3, t.Item4));

    public static Expression<(R1, R2)> EveryAsync<T1, T2, R1, R2>(
        this Expression<(T1, T2)> source,
        Func<T1, T2, Task<R1>> f1,
        Func<T1, T2, Task<R2>> f2)
        => source.EveryAsync(
            t => f1(t.Item1, t.Item2),
            t => f2(t.Item1, t.Item2));

    public static Expression<(R1, R2)> EveryAsync<T1, T2, T3, R1, R2>(
        this Expression<(T1, T2, T3)> source,
        Func<T1, T2, T3, Task<R1>> f1,
        Func<T1, T2, T3, Task<R2>> f2)
        => source.EveryAsync(
            t => f1(t.Item1, t.Item2, t.Item3),
            t => f2(t.Item1, t.Item2, t.Item3));

    public static Expression<(R1, R2)> EveryAsync<T1, T2, T3, T4, R1, R2>(
        this Expression<(T1, T2, T3, T4)> source,
        Func<T1, T2, T3, T4, Task<R1>> f1,
        Func<T1, T2, T3, T4, Task<R2>> f2)
        => source.EveryAsync(
            t => f1(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f2(t.Item1, t.Item2, t.Item3, t.Item4));

    public static Expression<(R1, R2, R3)> EveryAsync<T1, T2, R1, R2, R3>(
        this Expression<(T1, T2)> source,
        Func<T1, T2, Task<R1>> f1,
        Func<T1, T2, Task<R2>> f2,
        Func<T1, T2, Task<R3>> f3)
        => source.EveryAsync(
            t => f1(t.Item1, t.Item2),
            t => f2(t.Item1, t.Item2),
            t => f3(t.Item1, t.Item2));

    public static Expression<(R1, R2, R3)> EveryAsync<T1, T2, T3, R1, R2, R3>(
        this Expression<(T1, T2, T3)> source,
        Func<T1, T2, T3, Task<R1>> f1,
        Func<T1, T2, T3, Task<R2>> f2,
        Func<T1, T2, T3, Task<R3>> f3)
        => source.EveryAsync(
            t => f1(t.Item1, t.Item2, t.Item3),
            t => f2(t.Item1, t.Item2, t.Item3),
            t => f3(t.Item1, t.Item2, t.Item3));

    public static Expression<(R1, R2, R3)> EveryAsync<T1, T2, T3, T4, R1, R2, R3>(
        this Expression<(T1, T2, T3, T4)> source,
        Func<T1, T2, T3, T4, Task<R1>> f1,
        Func<T1, T2, T3, T4, Task<R2>> f2,
        Func<T1, T2, T3, T4, Task<R3>> f3)
        => source.EveryAsync(
            t => f1(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f2(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f3(t.Item1, t.Item2, t.Item3, t.Item4));

    public static Expression<(R1, R2, R3, R4)> EveryAsync<T1, T2, R1, R2, R3, R4>(
        this Expression<(T1, T2)> source,
        Func<T1, T2, Task<R1>> f1,
        Func<T1, T2, Task<R2>> f2,
        Func<T1, T2, Task<R3>> f3,
        Func<T1, T2, Task<R4>> f4)
        => source.EveryAsync(
            t => f1(t.Item1, t.Item2),
            t => f2(t.Item1, t.Item2),
            t => f3(t.Item1, t.Item2),
            t => f4(t.Item1, t.Item2));

    public static Expression<(R1, R2, R3, R4)> EveryAsync<T1, T2, T3, R1, R2, R3, R4>(
        this Expression<(T1, T2, T3)> source,
        Func<T1, T2, T3, Task<R1>> f1,
        Func<T1, T2, T3, Task<R2>> f2,
        Func<T1, T2, T3, Task<R3>> f3,
        Func<T1, T2, T3, Task<R4>> f4)
        => source.EveryAsync(
            t => f1(t.Item1, t.Item2, t.Item3),
            t => f2(t.Item1, t.Item2, t.Item3),
            t => f3(t.Item1, t.Item2, t.Item3),
            t => f4(t.Item1, t.Item2, t.Item3));

    public static Expression<(R1, R2, R3, R4)> EveryAsync<T1, T2, T3, T4, R1, R2, R3, R4>(
        this Expression<(T1, T2, T3, T4)> source,
        Func<T1, T2, T3, T4, Task<R1>> f1,
        Func<T1, T2, T3, T4, Task<R2>> f2,
        Func<T1, T2, T3, T4, Task<R3>> f3,
        Func<T1, T2, T3, T4, Task<R4>> f4)
        => source.EveryAsync(
            t => f1(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f2(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f3(t.Item1, t.Item2, t.Item3, t.Item4),
            t => f4(t.Item1, t.Item2, t.Item3, t.Item4));

    public static Expression<TOut> ThenAsync<T1, T2, TOut>(
        this Expression<(T1, T2)> source, Func<T1, T2, CancellationToken, Task<TOut>> op)
        => source.ThenAsync((t, ct) => op(t.Item1, t.Item2, ct));

    public static Expression<TOut> ThenAsync<T1, T2, T3, TOut>(
        this Expression<(T1, T2, T3)> source, Func<T1, T2, T3, CancellationToken, Task<TOut>> op)
        => source.ThenAsync((t, ct) => op(t.Item1, t.Item2, t.Item3, ct));

    public static Expression<TOut> ThenAsync<T1, T2, T3, T4, TOut>(
        this Expression<(T1, T2, T3, T4)> source, Func<T1, T2, T3, T4, CancellationToken, Task<TOut>> op)
        => source.ThenAsync((t, ct) => op(t.Item1, t.Item2, t.Item3, t.Item4, ct));

    public static Expression<(R1, R2)> EveryAsync<T1, T2, R1, R2>(
        this Expression<(T1, T2)> source,
        Func<T1, T2, CancellationToken, Task<R1>> f1,
        Func<T1, T2, CancellationToken, Task<R2>> f2)
        => source.EveryAsync(
            (t, ct) => f1(t.Item1, t.Item2, ct),
            (t, ct) => f2(t.Item1, t.Item2, ct));

    public static Expression<(R1, R2)> EveryAsync<T1, T2, T3, R1, R2>(
        this Expression<(T1, T2, T3)> source,
        Func<T1, T2, T3, CancellationToken, Task<R1>> f1,
        Func<T1, T2, T3, CancellationToken, Task<R2>> f2)
        => source.EveryAsync(
            (t, ct) => f1(t.Item1, t.Item2, t.Item3, ct),
            (t, ct) => f2(t.Item1, t.Item2, t.Item3, ct));

    public static Expression<(R1, R2)> EveryAsync<T1, T2, T3, T4, R1, R2>(
        this Expression<(T1, T2, T3, T4)> source,
        Func<T1, T2, T3, T4, CancellationToken, Task<R1>> f1,
        Func<T1, T2, T3, T4, CancellationToken, Task<R2>> f2)
        => source.EveryAsync(
            (t, ct) => f1(t.Item1, t.Item2, t.Item3, t.Item4, ct),
            (t, ct) => f2(t.Item1, t.Item2, t.Item3, t.Item4, ct));

    public static Expression<(R1, R2, R3)> EveryAsync<T1, T2, R1, R2, R3>(
        this Expression<(T1, T2)> source,
        Func<T1, T2, CancellationToken, Task<R1>> f1,
        Func<T1, T2, CancellationToken, Task<R2>> f2,
        Func<T1, T2, CancellationToken, Task<R3>> f3)
        => source.EveryAsync(
            (t, ct) => f1(t.Item1, t.Item2, ct),
            (t, ct) => f2(t.Item1, t.Item2, ct),
            (t, ct) => f3(t.Item1, t.Item2, ct));

    public static Expression<(R1, R2, R3)> EveryAsync<T1, T2, T3, R1, R2, R3>(
        this Expression<(T1, T2, T3)> source,
        Func<T1, T2, T3, CancellationToken, Task<R1>> f1,
        Func<T1, T2, T3, CancellationToken, Task<R2>> f2,
        Func<T1, T2, T3, CancellationToken, Task<R3>> f3)
        => source.EveryAsync(
            (t, ct) => f1(t.Item1, t.Item2, t.Item3, ct),
            (t, ct) => f2(t.Item1, t.Item2, t.Item3, ct),
            (t, ct) => f3(t.Item1, t.Item2, t.Item3, ct));

    public static Expression<(R1, R2, R3)> EveryAsync<T1, T2, T3, T4, R1, R2, R3>(
        this Expression<(T1, T2, T3, T4)> source,
        Func<T1, T2, T3, T4, CancellationToken, Task<R1>> f1,
        Func<T1, T2, T3, T4, CancellationToken, Task<R2>> f2,
        Func<T1, T2, T3, T4, CancellationToken, Task<R3>> f3)
        => source.EveryAsync(
            (t, ct) => f1(t.Item1, t.Item2, t.Item3, t.Item4, ct),
            (t, ct) => f2(t.Item1, t.Item2, t.Item3, t.Item4, ct),
            (t, ct) => f3(t.Item1, t.Item2, t.Item3, t.Item4, ct));

    public static Expression<(R1, R2, R3, R4)> EveryAsync<T1, T2, R1, R2, R3, R4>(
        this Expression<(T1, T2)> source,
        Func<T1, T2, CancellationToken, Task<R1>> f1,
        Func<T1, T2, CancellationToken, Task<R2>> f2,
        Func<T1, T2, CancellationToken, Task<R3>> f3,
        Func<T1, T2, CancellationToken, Task<R4>> f4)
        => source.EveryAsync(
            (t, ct) => f1(t.Item1, t.Item2, ct),
            (t, ct) => f2(t.Item1, t.Item2, ct),
            (t, ct) => f3(t.Item1, t.Item2, ct),
            (t, ct) => f4(t.Item1, t.Item2, ct));

    public static Expression<(R1, R2, R3, R4)> EveryAsync<T1, T2, T3, R1, R2, R3, R4>(
        this Expression<(T1, T2, T3)> source,
        Func<T1, T2, T3, CancellationToken, Task<R1>> f1,
        Func<T1, T2, T3, CancellationToken, Task<R2>> f2,
        Func<T1, T2, T3, CancellationToken, Task<R3>> f3,
        Func<T1, T2, T3, CancellationToken, Task<R4>> f4)
        => source.EveryAsync(
            (t, ct) => f1(t.Item1, t.Item2, t.Item3, ct),
            (t, ct) => f2(t.Item1, t.Item2, t.Item3, ct),
            (t, ct) => f3(t.Item1, t.Item2, t.Item3, ct),
            (t, ct) => f4(t.Item1, t.Item2, t.Item3, ct));

    public static Expression<(R1, R2, R3, R4)> EveryAsync<T1, T2, T3, T4, R1, R2, R3, R4>(
        this Expression<(T1, T2, T3, T4)> source,
        Func<T1, T2, T3, T4, CancellationToken, Task<R1>> f1,
        Func<T1, T2, T3, T4, CancellationToken, Task<R2>> f2,
        Func<T1, T2, T3, T4, CancellationToken, Task<R3>> f3,
        Func<T1, T2, T3, T4, CancellationToken, Task<R4>> f4)
        => source.EveryAsync(
            (t, ct) => f1(t.Item1, t.Item2, t.Item3, t.Item4, ct),
            (t, ct) => f2(t.Item1, t.Item2, t.Item3, t.Item4, ct),
            (t, ct) => f3(t.Item1, t.Item2, t.Item3, t.Item4, ct),
            (t, ct) => f4(t.Item1, t.Item2, t.Item3, t.Item4, ct));

    public static Expression<(T1, T2)> JoinValues<T1, T2>(
        this Expression<T1> source, T2 v2)
        => source.Then(t => (t, v2));

    public static Expression<(T1, T2, T3)> JoinValues<T1, T2, T3>(
        this Expression<T1> source, T2 v2, T3 v3)
        => source.Then(t => (t, v2, v3));

    public static Expression<(T1, T2, T3, T4)> JoinValues<T1, T2, T3, T4>(
        this Expression<T1> source, T2 v2, T3 v3, T4 v4)
        => source.Then(t => (t, v2, v3, v4));

    public static Expression<(T1, T2, T3)> JoinValues<T1, T2, T3>(
        this Expression<(T1, T2)> source, T3 v3)
        => source.Then(t => (t.Item1, t.Item2, v3));

    public static Expression<(T1, T2, T3, T4)> JoinValues<T1, T2, T3, T4>(
        this Expression<(T1, T2)> source, T3 v3, T4 v4)
        => source.Then(t => (t.Item1, t.Item2, v3, v4));

    public static Expression<(T1, T2, T3, T4)> JoinValues<T1, T2, T3, T4>(
        this Expression<(T1, T2, T3)> source, T4 v4)
        => source.Then(t => (t.Item1, t.Item2, t.Item3, v4));
}
