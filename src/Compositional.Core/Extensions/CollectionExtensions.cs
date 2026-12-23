using Compositional.Core.Execution;
using Compositional.Core.Nodes;

namespace Compositional.Core;

public static class CollectionExtensions
{
    // zip: E<(A[], B[])> -> E<(A, B)[]>
    public static Expression<(T1, T2)[]> Zip<T1, T2>(this Expression<(T1[], T2[])> source)
        => source.Then((first, second) => first.Zip(second).ToArray());

    // unzip: E<(A, B)[]> -> E<(A[], B[])>
    public static Expression<(T1[], T2[])> Unzip<T1, T2>(this Expression<(T1, T2)[]> source)
        => source.Then(pairs =>
        {
            var first = new T1[pairs.Length];
            var second = new T2[pairs.Length];
            for (int i = 0; i < pairs.Length; i++)
                (first[i], second[i]) = pairs[i];

            return (first, second);
        });

    // map: E<A[]> × (A -> B) -> E<B[]>
    public static Expression<TOut[]> Map<T, TOut>(this Expression<T[]> source, Func<T, TOut> op)
        => new(new CollectionNode<T, TOut[]>(source.Root, (ops, xs, ct) => ops.Map(xs, op, ct)));

    // flatmap: E<A[]> × (A -> B[]) -> E<B[]>
    public static Expression<TOut[]> FlatMap<T, TOut>(this Expression<T[]> source, Func<T, TOut[]> op)
        => new(new CollectionNode<T, TOut[]>(source.Root, (ops, xs, ct) => ops.FlatMap(xs, op, ct)));

    // fold: E<A[]> × B × (B × A -> B) -> E<B>
    public static Expression<TAcc> Fold<T, TAcc>(this Expression<T[]> source, TAcc seed, Func<TAcc, T, TAcc> op)
        => new(new CollectionNode<T, TAcc>(source.Root, (_, xs, ct) =>
        {
            var result = seed;
            foreach (var item in xs)
            {
                ct.ThrowIfCancellationRequested();
                result = op(result, item);
            }
            return result;
        }));

    public static Expression<T> Fold<T>(this Expression<T[]> source, Func<T, T, T> op)
        => new(new CollectionNode<T, T>(source.Root, (_, xs, ct) =>
            SequentialCollectionOperations.ReduceRange(xs, 0, xs.Length, op, ct)));
    public static Expression<T> FoldAssociative<T>(this Expression<T[]> source, Func<T, T, T> op)
        => new(new CollectionNode<T, T>(source.Root, (ops, xs, ct) => ops.FoldAssociative(xs, op, ct)));
}
