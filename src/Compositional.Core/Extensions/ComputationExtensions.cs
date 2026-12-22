using Compositional.Core.Execution;

namespace Compositional.Core;

public static class ComputationExtensions
{
    public static TResult Eval<T1, T2, TResult>(
        this Computation<(T1, T2), TResult> computation,
        T1 v1, T2 v2)
        => computation.Eval((v1, v2));

    public static TResult Eval<T1, T2, TResult>(
        this Computation<(T1, T2), TResult> computation,
        T1 v1, T2 v2, IExecutor executor)
        => computation.Eval((v1, v2), executor);

    public static Task<TResult> EvalAsync<T1, T2, TResult>(
        this Computation<(T1, T2), TResult> computation,
        T1 v1, T2 v2, CancellationToken ct = default)
        => computation.EvalAsync((v1, v2), ct);

    public static Task<TResult> EvalAsync<T1, T2, TResult>(
        this Computation<(T1, T2), TResult> computation,
        T1 v1, T2 v2, IExecutor executor, CancellationToken ct = default)
        => computation.EvalAsync((v1, v2), executor, ct);

    public static TResult Eval<T1, T2, T3, TResult>(
        this Computation<(T1, T2, T3), TResult> computation,
        T1 v1, T2 v2, T3 v3)
        => computation.Eval((v1, v2, v3));

    public static TResult Eval<T1, T2, T3, TResult>(
        this Computation<(T1, T2, T3), TResult> computation,
        T1 v1, T2 v2, T3 v3, IExecutor executor)
        => computation.Eval((v1, v2, v3), executor);

    public static Task<TResult> EvalAsync<T1, T2, T3, TResult>(
        this Computation<(T1, T2, T3), TResult> computation,
        T1 v1, T2 v2, T3 v3, CancellationToken ct = default)
        => computation.EvalAsync((v1, v2, v3), ct);

    public static Task<TResult> EvalAsync<T1, T2, T3, TResult>(
        this Computation<(T1, T2, T3), TResult> computation,
        T1 v1, T2 v2, T3 v3, IExecutor executor, CancellationToken ct = default)
        => computation.EvalAsync((v1, v2, v3), executor, ct);

    public static TResult Eval<T1, T2, T3, T4, TResult>(
        this Computation<(T1, T2, T3, T4), TResult> computation,
        T1 v1, T2 v2, T3 v3, T4 v4)
        => computation.Eval((v1, v2, v3, v4));

    public static TResult Eval<T1, T2, T3, T4, TResult>(
        this Computation<(T1, T2, T3, T4), TResult> computation,
        T1 v1, T2 v2, T3 v3, T4 v4, IExecutor executor)
        => computation.Eval((v1, v2, v3, v4), executor);

    public static Task<TResult> EvalAsync<T1, T2, T3, T4, TResult>(
        this Computation<(T1, T2, T3, T4), TResult> computation,
        T1 v1, T2 v2, T3 v3, T4 v4, CancellationToken ct = default)
        => computation.EvalAsync((v1, v2, v3, v4), ct);

    public static Task<TResult> EvalAsync<T1, T2, T3, T4, TResult>(
        this Computation<(T1, T2, T3, T4), TResult> computation,
        T1 v1, T2 v2, T3 v3, T4 v4, IExecutor executor, CancellationToken ct = default)
        => computation.EvalAsync((v1, v2, v3, v4), executor, ct);
}
