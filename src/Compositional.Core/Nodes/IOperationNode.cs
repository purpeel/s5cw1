using System.Reflection;

namespace Compositional.Core.Nodes;

public interface IOperationNode
{
    MethodInfo Operation { get; }
}
