using Compositional.Core.Execution;
using Compositional.Core;
using Compositional.Core.Nodes;

var computation = Expression<int>
    .Value(5)
    .Then(x => x * 5)
    .Every(
        x => x * 2,
        x => x.ToString()
    );

Console.WriteLine(computation.Eval());

var a = new ValueNode<int>(5);

var b = new ThenNode<int, int>(a, x => x * 2);
var c = new ThenNode<int, string>(a, x => x.ToString());

var d = new JoinNode<int, string>(b, c);

Console.WriteLine(new SequentialExecutor().Execute(d));
