using Compositional.Core.Execution;
using Compositional.Core.Nodes;

namespace Compositional.Core;

public class Expression<T>
{
    private readonly Node<T> _root;

    private Expression(Node<T> node) => _root = node;

    public static Expression<T> Value(T value)
        => new(new ValueNode<T>(value));

    public Expression<TOut> Then<TOut>(Func<T, TOut> f)
        => new(new ThenNode<T, TOut>(_root, f));

    public Expression<(T1, T2)> Every<T1, T2>(Func<T, T1> f1, Func<T, T2> f2)
        => new(new JoinNode<T1, T2>(
            new ThenNode<T, T1>(_root, f1),
            new ThenNode<T, T2>(_root, f2)));

    public T Eval() 
        => Eval(new SequentialExecutor());

    public T Eval(IExecutor executor) 
        => executor.Execute(_root);
}
