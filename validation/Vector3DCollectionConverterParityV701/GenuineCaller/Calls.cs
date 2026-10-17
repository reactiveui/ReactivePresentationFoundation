using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Media.Media3D;

public static class Vector3DCollectionConverterReferenceCalls
{
    public static string Availability()
    {
        var rows = new List<object>();
        Add(rows, "construct", () => new Vector3DCollectionConverter().GetType().FullName);
        Add(rows, "parse", () => new Vector3DCollectionConverter().ConvertFrom(context: null, culture: CultureInfo.InvariantCulture, value: "1,2,3"));
        Add(rows, "format", () => new Vector3DCollectionConverter().ConvertTo(context: null, culture: CultureInfo.InvariantCulture, value: new Vector3DCollection(), destinationType: typeof(string)));
        return JsonSerializer.Serialize(rows);
    }

    public static string Run()
    {
        var rows = new List<object>();
        Add(rows, "surface", () => new
        {
            type = typeof(Vector3DCollectionConverter).FullName,
            flags = typeof(Vector3DCollectionConverter).Attributes.ToString(),
            baseType = typeof(Vector3DCollectionConverter).BaseType!.FullName,
            methods = typeof(Vector3DCollectionConverter).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => new { m.Name, flags = m.Attributes.ToString(), returns = m.ReturnType.FullName, parameters = m.GetParameters().Select(p => new { p.Name, type = p.ParameterType.FullName, flags = p.Attributes.ToString() }) }),
            constructors = typeof(Vector3DCollectionConverter).GetConstructors().Select(c => new { flags = c.Attributes.ToString(), count = c.GetParameters().Length }),
            attributes = typeof(Vector3DCollection).GetCustomAttributesData().Where(a => a.AttributeType == typeof(TypeConverterAttribute)).Select(a => a.ToString()),
        });
        Add(rows, "discovery", () => TypeDescriptor.GetConverter(typeof(Vector3DCollection)).GetType().FullName);
        foreach (var context in new ITypeDescriptorContext?[] { null, new PoisonContext() })
        {
            var converter = new Vector3DCollectionConverter();
            foreach (var type in new Type?[] { null, typeof(string), typeof(object), typeof(int), typeof(Vector3DCollection), typeof(InstanceDescriptor) })
            {
                Add(rows, "from/" + type + "/" + (context is null), () => converter.CanConvertFrom(context, type!));
                Add(rows, "to/" + type + "/" + (context is null), () => converter.CanConvertTo(context, type!));
            }
            foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("ar-SA") })
            {
                foreach (var value in new object?[] { null, 42, "", " ", "1,2,3 4,5,6", "1.5,2.5,3.5", "1,2", "bad,2,3", "1e999,2,3", ",1,,2,3,", "NaN,Infinity,-Infinity", new InstanceDescriptor(typeof(Vector3DCollection).GetConstructor(Type.EmptyTypes)!, Array.Empty<object>()) })
                    Add(rows, "parse/" + value + "/" + culture?.Name + "/" + (context is null), () => converter.ConvertFrom(context, culture, value!));
                foreach (var destination in new Type?[] { null, typeof(string), typeof(int), typeof(InstanceDescriptor) })
                foreach (var kind in new[] { "null", "wrong", "empty", "multiple" })
                    Add(rows, "format/" + destination + "/" + kind + "/" + culture?.Name + "/" + (context is null), () => converter.ConvertTo(context, culture, kind switch { "null" => null, "wrong" => 42, "empty" => new Vector3DCollection(), _ => Vector3DCollection.Parse("1.5,2.5,3.5 4,5,6") }, destination!));
            }
        }
        return JsonSerializer.Serialize(rows);
    }

    private static void Add(List<object> rows, string id, Func<object?> action)
    {
        try
        {
            var value = action();
            rows.Add(new { id, value = value is Vector3DCollection collection ? collection.ToString(CultureInfo.InvariantCulture) : value, error = (object?)null });
        }
        catch (Exception error) { rows.Add(new { id, value = (object?)null, error = Diagnostic(error) }); }
    }

    private static object Diagnostic(Exception error) => new { type = error.GetType().FullName, error.Message, error.HResult, parameter = (error as ArgumentException)?.ParamName, error.StackTrace, inner = error.InnerException is null ? null : Diagnostic(error.InnerException) };

    private sealed class PoisonContext : ITypeDescriptorContext
    {
        public IContainer Container => throw new InvalidOperationException("Container callback");
        public object Instance => throw new InvalidOperationException("Instance callback");
        public PropertyDescriptor PropertyDescriptor => throw new InvalidOperationException("Property callback");
        public object GetService(Type serviceType) => throw new InvalidOperationException("Service callback");
        public bool OnComponentChanging() => throw new InvalidOperationException("Changing callback");
        public void OnComponentChanged() => throw new InvalidOperationException("Changed callback");
    }
}
