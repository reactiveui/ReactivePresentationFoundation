using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

public static class MouseActionPublicMatrix
{
    public static string Run(string path)
    {
        path = Path.GetFullPath(path);
        var context = new AssemblyLoadContext("MouseActionPublicProbe", true);
        context.Resolving += (_, name) => File.Exists(Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll")) ? context.LoadFromAssemblyPath(Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll")) : null;
        var assembly = context.LoadFromAssemblyPath(path);
        var observations = new List<object>();
        foreach (var name in new[] { "MouseActionConverter", "MouseActionValueSerializer" })
        {
            try
            {
                var type = assembly.GetType("System.Windows.Input." + name, true)!;
                var instance = Activator.CreateInstance(type)!;
                observations.Add(new { name, status = "constructed", type = instance.GetType().FullName });
                if (instance is TypeConverter converter)
                {
                    foreach (var input in new object?[] { null, 1, "", " None ", "leftclick", "rightclick", "middleclick", "wheelclick", "leftdoubleclick", "rightdoubleclick", "middledoubleclick", "8", "bad" })
                    {
                        try { observations.Add(new { operation = "ConvertFrom", input, result = converter.ConvertFrom(null, CultureInfo.InvariantCulture, input!)?.ToString() }); }
                        catch (Exception error) { observations.Add(new { operation = "ConvertFrom", input, failure = Unwrap(error).ToString() }); }
                    }
                    var enumType = assembly.GetType("System.Windows.Input.MouseAction", true)!;
                    for (var value = 0; value <= 8; value++)
                    {
                        try { observations.Add(new { operation = "ConvertTo", value, result = converter.ConvertToInvariantString(Enum.ToObject(enumType, value)) }); }
                        catch (Exception error) { observations.Add(new { operation = "ConvertTo", value, failure = Unwrap(error).ToString() }); }
                    }
                }
            }
            catch (Exception error) { observations.Add(new { name, status = "blocked", failure = Unwrap(error).ToString() }); }
        }
        return JsonSerializer.Serialize(new { path, assembly = assembly.FullName, scope = "Public construction and conversion only; no private reflection or method body reads", observations }, new JsonSerializerOptions { WriteIndented = true });
    }
    private static Exception Unwrap(Exception error) { while (error is TargetInvocationException && error.InnerException is not null) error = error.InnerException; return error; }
}
