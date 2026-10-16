using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;

// This executable is compiled once against Microsoft's 10.0.13 reference.
// The same unchanged executable calls each selected runtime through public APIs.
var path = Path.GetFullPath(args[0]);
_ = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
Run(path, args[1]);

[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
static void Run(string path, string output)
{
    var rows = new List<object>();
    var mutable = new List<int> { 1 };
    var inputs = new (string Name, object? Value)[]
    {
        ("null", null), ("object", new object()), ("empty-string", ""),
        ("string", "event instance"), ("negative", -1), ("zero", 0),
        ("minimum", int.MinValue), ("maximum", int.MaxValue),
        ("relative-uri", new Uri("../item?x=1", UriKind.Relative)),
        ("absolute-uri", new Uri("https://example.test/item#fragment")),
        ("mutable-list", mutable), ("event-args", EventArgs.Empty),
        ("lineinfo-zero", new LineInfoObject(true, 0, 0)),
        ("lineinfo-negative", new LineInfoObject(true, -1, -1)),
        ("lineinfo-min-max", new LineInfoObject(true, int.MinValue, int.MaxValue)),
        ("lineinfo-max-min", new LineInfoObject(true, int.MaxValue, int.MinValue)),
        ("lineinfo-positive", new LineInfoObject(true, 1, 2)),
        ("lineinfo-unavailable", new LineInfoObject(false, int.MinValue, int.MaxValue)),
    };
    foreach (var input in inputs)
    {
        try
        {
            var value = new XamlObjectEventArgs(input.Value);
            var instance = value.Instance;
            mutable.Add(2);
            rows.Add(new
            {
                input.Name, success = true,
                retained = ReferenceEquals(input.Value, instance),
                repeated = ReferenceEquals(instance, value.Instance),
                line = value.ElementLineNumber, position = value.ElementLinePosition,
                sourceUri = value.SourceBamlUri?.OriginalString,
                mutationVisible = input.Value != mutable || ((List<int>)instance).Count == mutable.Count,
                baseEventArgs = value is EventArgs,
                lineInfoUntouched = input.Value is not LineInfoObject info || info.Reads == 0,
            });
        }
        catch (Exception error)
        {
            rows.Add(new { input.Name, success = false, exception = error.GetType().FullName, message = error.Message, paramName = (error as ArgumentException)?.ParamName });
        }
    }

    File.WriteAllText(output, JsonSerializer.Serialize(new { assembly = typeof(XamlObjectEventArgs).Assembly.FullName, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), rows }, new JsonSerializerOptions { WriteIndented = true }));
}
