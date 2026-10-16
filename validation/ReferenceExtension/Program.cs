using System.Reflection;
using System.Text.Json;
using System.Windows.Markup;
using System.Xaml;

// Public API calls only. No implementation metadata, IL, native APIs or private members are read.
var observations = new List<object>();
Observe("constructor-null", () => new Reference(null), null);
foreach (var name in new string?[] { null, "", " ", "target" })
{
    var extension = new Reference(name);
    Observe("null-provider:" + (name ?? "<null>"), () => extension.ProvideValue(null), extension);
    var services = new Services(extension);
    Observe("missing-service:" + (name ?? "<null>"), () => extension.ProvideValue(services), extension, services);
}

foreach (var name in new string?[] { null, "", " ", "target" })
{
    var extension = new Reference(name);
    var services = new Services(extension) { Available = true };
    Observe("unresolved:" + (name ?? "<null>"), () => extension.ProvideValue(services), extension, services);
}

foreach (var mode in new[] { "resolved", "service-replace", "service-clear", "resolve-replace", "resolve-clear", "null-token", "resolve-error", "token-error" })
{
    var extension = new Reference("target");
    var services = new Services(extension) { Available = true, Mode = mode };
    Observe(mode, () => extension.ProvideValue(services), extension, services);
}

var type = typeof(Reference);
observations.Add(new
{
    shape = type.FullName,
    owner = type.Assembly.GetName().Name,
    type.IsSealed,
    baseType = type.BaseType?.FullName,
    attributes = DescribeAttributes(type.GetCustomAttributesData()),
    nameAttributes = DescribeAttributes(type.GetProperty(nameof(Reference.Name))!.GetCustomAttributesData()),
    members = type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .Select(member => member is MethodBase method
            ? $"{method};{method.Attributes};{string.Join(',', method.GetParameters().Select(parameter => parameter.Name))}"
            : member.ToString()).Order(StringComparer.Ordinal).ToArray(),
});
Console.WriteLine(JsonSerializer.Serialize(observations, new JsonSerializerOptions { WriteIndented = true }));

static string[] DescribeAttributes(IList<CustomAttributeData> attributes) => attributes.Select(attribute =>
    attribute.AttributeType.FullName + ":" + string.Join(',', attribute.ConstructorArguments.Select(argument => argument.Value))).Order(StringComparer.Ordinal).ToArray();

void Observe(string scenario, Func<object?> call, Reference? extension, Services? services = null)
{
    object? result = null;
    string? error = null;
    string? parameter = null;
    try { result = call(); }
    catch (Exception exception)
    {
        error = exception.GetType().FullName;
        parameter = (exception as ArgumentException)?.ParamName;
    }

    observations.Add(new
    {
        scenario,
        result = result is Reference constructed ? constructed.Name : result,
        error,
        parameter,
        name = extension?.Name,
        trace = services?.Trace.ToArray(),
    });
}

internal sealed class Services(Reference extension) : IServiceProvider, IXamlNameResolver
{
    public List<string> Trace { get; } = [];
    public bool Available { get; init; }
    public string Mode { get; init; } = "unresolved";
    public bool IsFixupTokenAvailable => throw new InvalidOperationException("Availability getter must be observable.");
    public event EventHandler? OnNameScopeInitializationComplete { add { } remove { } }
    public object? GetService(Type serviceType)
    {
        Trace.Add("service:" + serviceType.FullName);
        if (Mode == "service-replace") extension.Name = "replacement";
        if (Mode == "service-clear") extension.Name = null;
        return Available ? this : null;
    }

    public object? Resolve(string? name)
    {
        Trace.Add("resolve:" + (name ?? "<null>"));
        if (Mode == "resolve-replace") extension.Name = "replacement";
        if (Mode == "resolve-clear") extension.Name = null;
        if (Mode == "resolve-error") throw new InvalidDataException("Resolver error.");
        return Mode == "resolved" ? "resolved-value" : null;
    }

    public object? GetFixupToken(IEnumerable<string?> names, bool canAssignDirectly)
    {
        Trace.Add("token:" + string.Join(',', names.Select(name => name ?? "<null>")) + ":" + canAssignDirectly + ":" + names.GetType().FullName);
        if (Mode == "token-error") throw new InvalidDataException("Token error.");
        return Mode == "null-token" ? null : "token-value";
    }

    public object? GetFixupToken(IEnumerable<string?> names) => throw new InvalidOperationException("Unexpected overload.");
    public object? Resolve(string? name, out bool isFullyInitialized) => throw new InvalidOperationException("Unexpected overload.");
    public IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope() => throw new InvalidOperationException("Unexpected enumeration.");
}
