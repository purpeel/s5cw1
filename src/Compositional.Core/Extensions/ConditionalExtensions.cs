namespace Compositional.Core;

public static class ConditionalExtensions
{
    public static IfBuilder<T> If<T>(this Expression<T> source, Func<T, bool> predicate)
        => new(source, predicate);

    public static SwitchBuilder<T, TKey> Switch<T, TKey>(this Expression<T> source, Func<T, TKey> selector)
        => new(source, selector);
}

public sealed class IfBuilder<T>(Expression<T> source, Func<T, bool> predicate)
{
    public ElseBuilder<T, TResult> Then<TResult>(Func<T, TResult> whenTrue)
        => new(source, predicate, whenTrue);
}

public sealed class ElseBuilder<T, TResult>(
    Expression<T> source, Func<T, bool> predicate, Func<T, TResult> whenTrue)
{
    public Expression<TResult> Else(Func<T, TResult> whenFalse)
        => source.Then(value => predicate(value) ? whenTrue(value) : whenFalse(value));
}

public sealed class SwitchBuilder<T, TKey>(Expression<T> source, Func<T, TKey> selector)
{
    public CaseBuilder<T, TKey, TResult> Case<TResult>(TKey key, Func<T, TResult> branch)
        => new(source, selector, [(key, branch)]);
}

public sealed class CaseBuilder<T, TKey, TResult>
{
    private readonly Expression<T> _source;
    private readonly Func<T, TKey> _selector;
    private readonly (TKey Key, Func<T, TResult> Branch)[] _cases;

    internal CaseBuilder(Expression<T> source, Func<T, TKey> selector,
        (TKey, Func<T, TResult>)[] cases)
    {
        _source = source;
        _selector = selector;
        _cases = cases;
    }

    public CaseBuilder<T, TKey, TResult> Case(TKey key, Func<T, TResult> branch)
        => new(_source, _selector, [.. _cases, (key, branch)]);

    public Expression<TResult> Default(Func<T, TResult> fallback)
        => _source.Then(value =>
        {
            var key = _selector(value);
            foreach (var (candidate, branch) in _cases)
                if (EqualityComparer<TKey>.Default.Equals(candidate, key))
                    return branch(value);

            return fallback(value);
        });
}
