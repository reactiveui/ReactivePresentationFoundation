using System.Reflection;
using V1349.Synthetic;

var context = new NullabilityInfoContext();
foreach (var item in new[] { (typeof(Before), NullabilityState.NotNull), (typeof(Disabled), NullabilityState.Unknown), (typeof(After), NullabilityState.NotNull) })
{
    var invoke = item.Item1.GetMethod("Invoke") ?? throw new InvalidOperationException("Missing delegate Invoke.");
    var parameters = invoke.GetParameters();
    if (parameters.Length != 2) throw new InvalidOperationException("Unexpected delegate signature.");
    foreach (var parameter in parameters)
    {
        var info = context.Create(parameter);
        if (info.ReadState != item.Item2 || info.WriteState != item.Item2)
            throw new InvalidOperationException($"{item.Item1.Name}.{parameter.Name}: expected {item.Item2}, actual {info.ReadState}/{info.WriteState}.");
    }
    Console.WriteLine($"{item.Item1.Name}: sender and event arguments {item.Item2}");
}
