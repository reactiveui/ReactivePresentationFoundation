using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

internal static class Program
{
    private static void Main(string[] args)
    {
        var path = Path.GetFullPath(args[0]);
        AssemblyLoadContext.Default.Resolving += (_, name) => name.Name == "System.Xaml" ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        File.WriteAllText(args[1], JsonSerializer.Serialize(new { sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), rows = Observe() }, new JsonSerializerOptions { WriteIndented = true }));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object[] Observe()
    {
        var rows = new List<object>();
        string?[] names = [null, "", " ", "missing.Type, missing.Assembly", "System.String", typeof(string).AssemblyQualifiedName, "bad\0name"];
        foreach (var loader in names)
        foreach (var content in names)
            Row("names", loader, content, () => new XamlDeferLoadAttribute(loader, content));
        Type?[] types = [null, typeof(string), typeof(int), typeof(void), typeof(List<>), typeof(int).MakeByRefType(), typeof(int[]), typeof(Dictionary<string, int>)];
        foreach (var loader in types)
        foreach (var content in types)
            Row("types", loader?.AssemblyQualifiedName, content?.AssemblyQualifiedName, () => new XamlDeferLoadAttribute(loader, content));
        var tracking = new TrackingType();
        var tracked = new XamlDeferLoadAttribute(tracking, tracking);
        var afterConstruction = tracking.Calls;
        var firstLoader = tracked.LoaderTypeName;
        var firstContent = tracked.ContentTypeName;
        var secondLoader = tracked.LoaderTypeName;
        var secondContent = tracked.ContentTypeName;
        rows.Add(new { kind = "tracking", afterConstruction, firstLoader, firstContent, secondLoader, secondContent, finalCalls = tracking.Calls, identity = ReferenceEquals(tracking, tracked.LoaderType) && ReferenceEquals(tracking, tracked.ContentType) });
        return rows.ToArray();

        void Row(string kind, string? loader, string? content, Func<XamlDeferLoadAttribute> create)
        {
            try
            {
                var attribute = create();
                rows.Add(new { kind, loader, content, loaderType = attribute.LoaderType?.AssemblyQualifiedName, contentType = attribute.ContentType?.AssemblyQualifiedName, attribute.LoaderTypeName, attribute.ContentTypeName, repeat = attribute.LoaderTypeName == attribute.LoaderTypeName && attribute.ContentTypeName == attribute.ContentTypeName });
            }
            catch (Exception error)
            {
                rows.Add(new { kind, loader, content, error = error.GetType().FullName, parameter = (error as ArgumentException)?.ParamName, error.Message });
            }
        }
    }
}

internal sealed class TrackingType() : TypeDelegator(typeof(string))
{
    public int Calls { get; private set; }
    public override string? AssemblyQualifiedName => "tracked-" + ++Calls;
}
