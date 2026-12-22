namespace Compositional.Core;

public static class Expression
{
    public static Variable<T> Variable<T>()
        => new();
    public static Variable<(T1, T2)> Variable<T1, T2>()
        => new();
    public static Variable<(T1, T2, T3)> Variable<T1, T2, T3>()
        => new();
    public static Variable<(T1, T2, T3, T4)> Variable<T1, T2, T3, T4>()
        => new();
    public static Expression<T> Value<T>(T value) 
        => Expression<T>.Value(value);

    public static Expression<(T1, T2)> Value<T1, T2>(T1 value1, T2 value2)
        => Value((value1, value2));

    public static Expression<(T1, T2, T3)> Value<T1, T2, T3>(T1 value1, T2 value2, T3 value3)
        => Value((value1, value2, value3));

    public static Expression<(T1, T2, T3, T4)> Value<T1, T2, T3, T4>(T1 value1, T2 value2, T3 value3, T4 value4)
        => Value((value1, value2, value3, value4));
}
