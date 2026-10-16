using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

// The same source compiles against genuine WPF references and the actual RPF products.
var bounds = new Rect(1, 2, 3, 4);
var transform = Matrix.Identity;
var duration = new Duration(TimeSpan.FromSeconds(1));
var repeat = new RepeatBehavior(2.0);
var equalRepeat = new RepeatBehavior(2.0);
var differentRepeat = new RepeatBehavior(3.0);
var observations = new Dictionary<string, object>
{
    ["rect-object-named"] = bounds.Equals(o: (object)bounds),
    ["matrix-object-named"] = transform.Equals(o: (object)transform),
    ["duration-typed-named"] = duration.Equals(duration: new Duration(TimeSpan.FromSeconds(1))),
    ["duration-object-named"] = duration.Equals(value: (object)new Duration(TimeSpan.FromSeconds(1))),
    ["repeat-typed-named"] = repeat.Equals(repeatBehavior: equalRepeat),
    ["repeat-object-named"] = repeat.Equals(value: (object)equalRepeat),
    ["repeat-static-named"] = RepeatBehavior.Equals(repeatBehavior1: repeat, repeatBehavior2: equalRepeat),
    ["repeat-equality"] = repeat == equalRepeat,
    ["repeat-inequality"] = repeat != differentRepeat,
    ["rect-object-different-type"] = !bounds.Equals(o: (object)transform),
    ["duration-object-different-value"] = !duration.Equals(value: (object)Duration.Forever),
    ["repeat-object-different-value"] = !repeat.Equals(value: (object)differentRepeat),
};

foreach (var observation in observations)
{
    if (observation.Value is not true) throw new InvalidOperationException("Equality contract failed: " + observation.Key);
}

foreach (var operation in new[] { "op_Equality", "op_Inequality" })
{
    var method = typeof(RepeatBehavior).GetMethod(operation, BindingFlags.Public | BindingFlags.Static)!;
    var names = method.GetParameters().Select(parameter => parameter.Name).ToArray();
    if (!names.SequenceEqual(["repeatBehavior1", "repeatBehavior2"]))
        throw new InvalidOperationException("Operator parameter names differ: " + operation);
    observations[operation + "-parameters"] = names;
}

var readonlyMethods = typeof(Rect).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
    .Where(method => method.GetCustomAttributesData().Any(attribute => attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute"))
    .Select(method => method.ToString()).ToArray();
var readonlyType = typeof(Rect).GetCustomAttributesData().Any(attribute => attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");
if (readonlyMethods.Length != 0 || readonlyType)
    throw new InvalidOperationException("Rect exposes additional readonly metadata.");
observations["rect-public-readonly-methods"] = readonlyMethods;
observations["rect-readonly-type"] = readonlyType;
Console.WriteLine(JsonSerializer.Serialize(observations, new JsonSerializerOptions { WriteIndented = true }));
