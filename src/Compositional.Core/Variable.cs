using Compositional.Core.Nodes;

namespace Compositional.Core;

public sealed class Variable<TInput>
{
    public Computation<TInput, TResult> Build<TResult>(
        Func<Expression<TInput>, Expression<TResult>> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var input = new VariableNode<TInput>();
        var expression = builder(new Expression<TInput>(input));
        
        return new Computation<TInput, TResult>(input, expression.Root);
    }
}
