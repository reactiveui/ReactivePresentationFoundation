using System.Reflection;
using System.Text.Json;

if (args.Length != 3)
{
    throw new ArgumentException("Supply Microsoft desktop reference directory, core reference directory and RPF assembly directory.");
}

var expected = Read(args[0]);
var actual = Read(args[2]);
Console.WriteLine(JsonSerializer.Serialize(new { scope = "Selected public signatures; metadata only, no target execution or method body inspection.", expected, actual }, new JsonSerializerOptions { WriteIndented = true }));
return expected.SequenceEqual(actual) ? 0 : 1;

string[] Read(string directory)
{
    var paths = Directory.GetFiles(directory, "*.dll").Concat(Directory.GetFiles(args[0], "*.dll"))
        .Concat(Directory.GetFiles(args[1], "*.dll"))
        .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(group => group.First());
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var signatures = new List<string>();
    foreach (var (assemblyName, typeName) in new[]
    {
        ("WindowsBase", "System.Windows.Threading.DispatcherSynchronizationContext"),
        ("PresentationFramework", "System.Windows.FrameworkElement"),
        ("System.Xaml", "System.Xaml.IXamlNameResolver"),
    })
    {
        var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(Path.Combine(directory, assemblyName + ".dll")));
        var type = assembly.GetType(typeName, throwOnError: true)!;
        var publicKind = type.Attributes & (TypeAttributes.VisibilityMask | TypeAttributes.Interface | TypeAttributes.Abstract | TypeAttributes.Sealed);
        signatures.Add($"{type.FullName}: {publicKind}; owner={assembly.GetName().Name}");
        if (assemblyName == "PresentationFramework")
        {
            // Only the changed event contract is selected from this large framework type.
            var eventInfo = type.GetEvent("DataContextChanged")!;
            signatures.Add($"{type.FullName}.{eventInfo.Name}: {eventInfo.EventHandlerType}");
            continue;
        }

        foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            if (member is MethodBase method && (assemblyName == "System.Xaml" || method is ConstructorInfo || method.Name is "Post" or "Send" or "CreateCopy"))
            {
                var returnType = method is MethodInfo info ? info.ReturnType.ToString() : "void";
                signatures.Add($"{type.FullName}.{method.Name}: {method.Attributes}; returns={returnType}; parameters="
                    + string.Join("; ", method.GetParameters().Select(parameter => $"{parameter.ParameterType} {parameter.Name} [{parameter.Attributes}]")));
            }
        }
    }

    return signatures.Order(StringComparer.Ordinal).ToArray();
}
