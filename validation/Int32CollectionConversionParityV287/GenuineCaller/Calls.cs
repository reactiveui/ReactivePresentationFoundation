using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Converters;

public static class Int32CollectionConversionReferenceCalls
{
    public static string Availability()
    {
        var rows = new List<object>();
        Add(rows, "surface/converter", () => Surface(typeof(Int32CollectionConverter)));
        Add(rows, "surface/serializer", () => Surface(typeof(Int32CollectionValueSerializer)));
        Add(rows, "construct/converter", () => new Int32CollectionConverter().GetType().FullName);
        Add(rows, "construct/serializer", () => new Int32CollectionValueSerializer().GetType().FullName);
        Add(rows, "construct/collection", () => new Int32Collection(new[] { 0, -1, 2 }));
        Add(rows, "converter/can-from", () => new Int32CollectionConverter().CanConvertFrom(context: null, sourceType: typeof(string)));
        Add(rows, "converter/can-to", () => new Int32CollectionConverter().CanConvertTo(context: null, destinationType: typeof(string)));
        Add(rows, "converter/parse", () => new Int32CollectionConverter().ConvertFrom(context: null, culture: CultureInfo.InvariantCulture, value: "1, -2, 3"));
        Add(rows, "converter/format", () => new Int32CollectionConverter().ConvertTo(context: null, culture: CultureInfo.InvariantCulture, value: new Int32Collection(new[] { 1, -2, 3 }), destinationType: typeof(string)));
        Add(rows, "serializer/can-from", () => new Int32CollectionValueSerializer().CanConvertFromString(value: "1 2", context: null));
        Add(rows, "serializer/can-to", () => new Int32CollectionValueSerializer().CanConvertToString(value: new Int32Collection(), context: null));
        Add(rows, "serializer/parse", () => new Int32CollectionValueSerializer().ConvertFromString(value: "1, -2, 3", context: null));
        Add(rows, "serializer/format", () => new Int32CollectionValueSerializer().ConvertToString(value: new Int32Collection(new[] { 1, -2, 3 }), context: null));
        return JsonSerializer.Serialize(rows);
    }

    public static string Run()
    {
        var rows = new List<object>();
        Add(rows, "surface/converter", () => Surface(typeof(Int32CollectionConverter)));
        Add(rows, "surface/serializer", () => Surface(typeof(Int32CollectionValueSerializer)));
        Add(rows, "surface/collection", () => Surface(typeof(Int32Collection)));
        Add(rows, "construct/converter", () => new Int32CollectionConverter().GetType().FullName);
        Add(rows, "construct/serializer", () => new Int32CollectionValueSerializer().GetType().FullName);
        Add(rows, "discovery/type-converter", () => TypeDescriptor.GetConverter(typeof(Int32Collection)).GetType().FullName);
        Add(rows, "discovery/value-serializer", () => ValueSerializer.GetSerializerFor(typeof(Int32Collection))?.GetType().FullName);

        Type?[] types =
        [
            null, typeof(string), typeof(object), typeof(int), typeof(int[]), typeof(List<int>),
            typeof(IEnumerable<int>), typeof(Int32Collection), typeof(InstanceDescriptor), typeof(bool),
            typeof(double), typeof(CultureInfo), typeof(Int32CollectionConverter), typeof(Int32CollectionValueSerializer),
        ];
        string[] contextModes = ["null", "passive", "poison", "null-instance", "wrong-instance"];
        foreach (var mode in contextModes)
        {
            foreach (var type in types)
            {
                Add(rows, $"converter/can-from/{mode}/{TypeName(type)}", () => WithContext(mode, context => new Int32CollectionConverter().CanConvertFrom(context, type!)));
                Add(rows, $"converter/can-to/{mode}/{TypeName(type)}", () => WithContext(mode, context => new Int32CollectionConverter().CanConvertTo(context, type)));
            }
        }

        string?[] strings =
        [
            null, "", " ", "\t\r\n", "0", "-0", "+0", "1", "-1", "+1", "01", "001 -002 +03",
            "2147483647", "-2147483648", "2147483648", "-2147483649", "9999999999999999999999999",
            "1 2 3", "1,2,3", "1, 2, 3", " 1 , 2 , 3 ", "1\t2\r\n3", "1 ,\t2\n,3",
            ",", ",1", "1,", "1,,2", "1, ,2", "1  ,  ,2", "1;2", "1; 2", "1.0", "1.5", "1,5",
            "1.000", "1e2", "0x10", "0XFF", "NaN", "Infinity", "-Infinity", "Auto", "*", "null",
            "1_000", "1\u00a02", "1\u202f2", "1\u20032", "1\u00852", "1\v2", "1\f2", "1\0 2",
            "\u22121", "\uff11", "\u0661", "(1)", "1-", "1+", "++1", "--1", "+ 1", "- 1",
            "1,234", "1.234", "1.234,5", "!1 ~2", "1/2", "1:2", "\"1 2\"",
        ];
        var custom = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
        custom.NumberFormat.NegativeSign = "~";
        custom.NumberFormat.PositiveSign = "!";
        custom.NumberFormat.NumberDecimalSeparator = ":";
        custom.NumberFormat.NumberGroupSeparator = "_";
        (string Id, CultureInfo? Culture)[] cultures =
        [
            ("invariant", CultureInfo.InvariantCulture), ("en-US", CultureInfo.GetCultureInfo("en-US")),
            ("fr-FR", CultureInfo.GetCultureInfo("fr-FR")), ("de-DE", CultureInfo.GetCultureInfo("de-DE")),
            ("ar-SA", CultureInfo.GetCultureInfo("ar-SA")), ("custom-signs", custom), ("null", null),
        ];
        foreach (var (cultureId, culture) in cultures)
        {
            for (var i = 0; i < strings.Length; i++)
            {
                var text = strings[i];
                var id = $"{cultureId}/{i:D3}";
                Add(rows, "converter/from-text/" + id, () => new Int32CollectionConverter().ConvertFrom(null, culture, text!));
            }
        }

        foreach (var mode in contextModes)
        {
            for (var i = 0; i < strings.Length; i++)
            {
                var text = strings[i];
                Add(rows, $"serializer/can-from/{mode}/{i:D3}", () => WithContext(mode, context => new Int32CollectionValueSerializer().CanConvertFromString(text!, context)));
                Add(rows, $"serializer/from-text/{mode}/{i:D3}", () => WithContext(mode, context => new Int32CollectionValueSerializer().ConvertFromString(text!, context)));
            }
            Add(rows, $"converter/context-from/{mode}", () => WithContext(mode, context => new Int32CollectionConverter().ConvertFrom(context, custom, "1 -2 3")));
            Add(rows, $"converter/context-to/{mode}", () => WithContext(mode, context => new Int32CollectionConverter().ConvertTo(context, custom, MakeCollection("signed"), typeof(string))));
        }

        string[] collectionKinds = ["empty", "zero", "signed", "limits", "duplicate", "frozen"];
        foreach (var kind in collectionKinds)
        {
            foreach (var (cultureId, culture) in cultures)
            {
                foreach (var type in types)
                    Add(rows, $"converter/to/{kind}/{cultureId}/{TypeName(type)}", () => new Int32CollectionConverter().ConvertTo(null, culture, MakeCollection(kind), type!));
                Add(rows, $"collection/to-string/{kind}/{cultureId}", () => MakeCollection(kind).ToString(culture));
            }
            foreach (var mode in contextModes)
            {
                Add(rows, $"serializer/can-to/{kind}/{mode}", () => WithContext(mode, context => new Int32CollectionValueSerializer().CanConvertToString(MakeCollection(kind), context)));
                Add(rows, $"serializer/to/{kind}/{mode}", () => WithContext(mode, context => new Int32CollectionValueSerializer().ConvertToString(MakeCollection(kind), context)));
                Add(rows, $"roundtrip/converter/{kind}/{mode}", () => WithContext(mode, context =>
                {
                    var converter = new Int32CollectionConverter();
                    var text = (string)converter.ConvertTo(context, CultureInfo.InvariantCulture, MakeCollection(kind), typeof(string))!;
                    return new { text, parsed = Observe(converter.ConvertFrom(context, CultureInfo.InvariantCulture, text)) };
                }));
                Add(rows, $"roundtrip/serializer/{kind}/{mode}", () => WithContext(mode, context =>
                {
                    var serializer = new Int32CollectionValueSerializer();
                    var text = serializer.ConvertToString(MakeCollection(kind), context);
                    return new { text, parsed = Observe(serializer.ConvertFromString(text, context)) };
                }));
            }
        }

        string[] invalidKinds = ["null", "object", "string", "empty-string", "int", "int-array", "list", "bool", "char", "dbnull", "formatting-trap"];
        foreach (var kind in invalidKinds)
        {
            Add(rows, $"converter/from-value/{kind}", () => new Int32CollectionConverter().ConvertFrom(null, CultureInfo.InvariantCulture, MakeInvalidValue(kind)!));
            foreach (var type in types)
                Add(rows, $"converter/invalid-to/{kind}/{TypeName(type)}", () => new Int32CollectionConverter().ConvertTo(null, CultureInfo.InvariantCulture, MakeInvalidValue(kind), type!));
            foreach (var mode in contextModes)
            {
                Add(rows, $"serializer/invalid-can-to/{kind}/{mode}", () => WithContext(mode, context => new Int32CollectionValueSerializer().CanConvertToString(MakeInvalidValue(kind)!, context)));
                Add(rows, $"serializer/invalid-to/{kind}/{mode}", () => WithContext(mode, context => new Int32CollectionValueSerializer().ConvertToString(MakeInvalidValue(kind)!, context)));
            }
        }

        foreach (var descriptorName in new[] { nameof(DescriptorText), nameof(DescriptorInteger), nameof(DescriptorNull), nameof(DescriptorCollection), nameof(DescriptorThrows) })
        {
            foreach (var complete in new[] { false, true })
                Add(rows, $"converter/from-instance-descriptor/{descriptorName}/{complete}", () =>
                {
                    var descriptor = new InstanceDescriptor(typeof(Int32CollectionConversionReferenceCalls).GetMethod(descriptorName), Array.Empty<object>(), complete);
                    return new Int32CollectionConverter().ConvertFrom(null, custom, descriptor);
                });
        }

        var previous = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var (cultureId, culture) in cultures.Where(c => c.Culture is not null))
            {
                CultureInfo.CurrentCulture = culture!;
                CultureInfo.CurrentUICulture = culture!;
                Add(rows, $"current/converter-from/{cultureId}", () => new Int32CollectionConverter().ConvertFrom(null, null, "-1, +2"));
                Add(rows, $"current/converter-from-custom-sign/{cultureId}", () => new Int32CollectionConverter().ConvertFrom(null, null, "~1 !2"));
                Add(rows, $"current/converter-to/{cultureId}", () => new Int32CollectionConverter().ConvertTo(null, null, MakeCollection("signed"), typeof(string)));
                Add(rows, $"current/serializer-from/{cultureId}", () => new Int32CollectionValueSerializer().ConvertFromString("-1, +2", null));
                Add(rows, $"current/serializer-to/{cultureId}", () => new Int32CollectionValueSerializer().ConvertToString(MakeCollection("signed"), null));
                Add(rows, $"current/serializer-null-from/{cultureId}", () => new Int32CollectionValueSerializer().ConvertFromString(null!, null));
                Add(rows, $"current/converter-wrong-to/{cultureId}", () => new Int32CollectionConverter().ConvertTo(null, null, 7, typeof(Int32Collection)));
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
        return JsonSerializer.Serialize(rows);
    }

    // Public methods are intentionally usable through ordinary InstanceDescriptor support.
    public static string DescriptorText() => "1, 2";
    public static int DescriptorInteger() => 42;
    public static object? DescriptorNull() => null;
    public static Int32Collection DescriptorCollection() => new(new[] { 4, -5 });
    public static object DescriptorThrows() => throw new InvalidOperationException("descriptor-probe-error");

    static Int32Collection MakeCollection(string kind)
    {
        int[] values = kind switch
        {
            "empty" => [], "zero" => [0], "signed" => [0, -1, 2, -3],
            "limits" => [int.MinValue, int.MaxValue], "duplicate" => [1, 1, -1, -1],
            "frozen" => [1, -2, 3], _ => throw new ArgumentException("Unknown collection kind.", nameof(kind)),
        };
        var result = new Int32Collection(values);
        if (kind == "frozen")
            result.Freeze();
        return result;
    }

    static object? MakeInvalidValue(string kind) => kind switch
    {
        "null" => null, "object" => new object(), "string" => "1 2", "empty-string" => "", "int" => 7,
        "int-array" => new[] { 1, 2 }, "list" => new List<int> { 1, 2 }, "bool" => true, "char" => '1',
        "dbnull" => DBNull.Value, "formatting-trap" => new FormattingTrap(),
        _ => throw new ArgumentException("Unknown invalid-value kind.", nameof(kind)),
    };

    static object WithContext(string mode, Func<TraceContext?, object?> action)
    {
        TraceContext? context = mode == "null" ? null : new TraceContext(mode);
        try
        {
            return new { result = Observe(action(context)), error = (object?)null, calls = context?.Calls.ToArray() ?? [] };
        }
        catch (Exception exception)
        {
            return new { result = (object?)null, error = Error(exception), calls = context?.Calls.ToArray() ?? [] };
        }
    }

    static object Surface(Type type) => new
    {
        name = type.FullName, assembly = type.Assembly.FullName, baseType = type.BaseType?.FullName,
        isSealed = type.IsSealed, isAbstract = type.IsAbstract, isPublic = type.IsPublic,
        interfaces = type.GetInterfaces().Select(t => t.FullName).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
        attributes = type.CustomAttributes.Select(Attribute).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
        members = type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .OrderBy(m => m.MemberType).ThenBy(m => m.ToString(), StringComparer.Ordinal)
            .Select(member => new
            {
                kind = member.MemberType.ToString(), member.Name, signature = member.ToString(),
                attributes = member.CustomAttributes.Select(Attribute).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                parameters = member is MethodBase method ? method.GetParameters().Select(p => new
                {
                    p.Name, type = p.ParameterType.FullName, flags = p.Attributes.ToString(),
                    p.IsOptional, p.HasDefaultValue, defaultValue = p.HasDefaultValue ? Convert.ToString(p.DefaultValue, CultureInfo.InvariantCulture) : null,
                    attributes = p.CustomAttributes.Select(Attribute).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                }).ToArray() : null,
                flags = member is MethodBase methodBase ? methodBase.Attributes.ToString() : null,
                returnType = (member as MethodInfo)?.ReturnType.FullName,
            }).ToArray(),
    };

    static string Attribute(CustomAttributeData attribute) => attribute.ToString();
    static string TypeName(Type? type) => type?.FullName ?? "<null>";

    static object? Observe(object? value)
    {
        if (value is null)
            return null;
        if (value is Int32Collection collection)
            return new { type = collection.GetType().FullName, values = collection.ToArray(), count = collection.Count, frozen = collection.IsFrozen };
        if (value is string or bool or int)
            return new { type = value.GetType().FullName, value };
        return value;
    }

    static object Error(Exception exception) => new
    {
        type = exception.GetType().AssemblyQualifiedName, message = exception.Message,
        hresult = exception.HResult, parameter = (exception as ArgumentException)?.ParamName,
        stack = exception.StackTrace,
        inner = exception.InnerException is null ? null : Error(exception.InnerException),
        loaderExceptions = exception is ReflectionTypeLoadException load
            ? load.LoaderExceptions.Select(e => e is null ? null : Error(e)).ToArray() : null,
    };

    static void Add(List<object> rows, string id, Func<object?> action)
    {
        try { rows.Add(new { id, result = Observe(action()), error = (object?)null }); }
        catch (Exception exception) { rows.Add(new { id, result = (object?)null, error = Error(exception) }); }
    }

    sealed class FormattingTrap
    {
        public override string ToString() => throw new InvalidOperationException("formatting-probe-error");
    }

    sealed class TraceContext(string mode) : IValueSerializerContext
    {
        public List<string> Calls { get; } = [];
        public IContainer? Container => Access<IContainer?>("Container", null);
        public object? Instance => Access<object?>("Instance", mode == "null-instance" ? null : mode == "wrong-instance" ? 7 : new object());
        public PropertyDescriptor? PropertyDescriptor => Access<PropertyDescriptor?>("PropertyDescriptor", null);
        public object? GetService(Type serviceType) => Access<object?>("GetService/" + serviceType.FullName, null);
        public void OnComponentChanged() => _ = Access<object?>("OnComponentChanged", null);
        public bool OnComponentChanging() => Access("OnComponentChanging", true);
        public ValueSerializer GetValueSerializerFor(Type type) => Access<ValueSerializer>("GetValueSerializerFor/type/" + type.FullName, null!);
        public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) => Access<ValueSerializer>("GetValueSerializerFor/property/" + descriptor.Name, null!);

        T Access<T>(string operation, T value)
        {
            Calls.Add(operation);
            if (mode == "poison")
                throw new InvalidOperationException("context-probe-error/" + operation);
            return value;
        }
    }
}
