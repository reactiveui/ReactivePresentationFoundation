using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Markup;
using MouseActionValidation;

public sealed class Contracts
{
    private static readonly string[] Names = ["None", "LeftClick", "RightClick", "MiddleClick", "WheelClick", "LeftDoubleClick", "RightDoubleClick", "MiddleDoubleClick"];

    [Test]
    public void LoadedActorMatchesIndependentPrelaunchReceipt()
    {
        var actor = typeof(MouseActionConverter).Assembly;
        var expectedPath = Environment.GetEnvironmentVariable("MOUSE_ACTION_EXPECTED_ACTOR_PATH") ?? throw new InvalidOperationException("Run through Evidence to pin the actor before launch.");
        Equal(expectedPath, actor.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("MOUSE_ACTION_EXPECTED_MVID")!), actor.ManifestModule.ModuleVersionId);
        var originalHash = Environment.GetEnvironmentVariable("MOUSE_ACTION_ORIGINAL_SHA256");
        var coverage = Environment.GetEnvironmentVariable("MOUSE_ACTION_COVERAGE") == "1";
        using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("MOUSE_ACTION_EXECUTION_RECEIPT")!));
        Equal(originalHash, receipt.RootElement.GetProperty("files").GetProperty(actor.Location).GetString());
        Equal(coverage, receipt.RootElement.GetProperty("coverage").GetBoolean());
        if (!coverage) Equal(originalHash, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor.Location))));
        var modules = new List<object>();
        foreach (var module in receipt.RootElement.GetProperty("modules").EnumerateArray())
        {
            var name = module.GetProperty("name").GetString()!;
            var loaded = name switch
            {
                "PresentationCore" => typeof(MouseActionConverter).Assembly,
                "MouseAction.Genuine" => typeof(Calls).Assembly,
                "System.Xaml" => typeof(ValueSerializer).Assembly,
                _ => System.Reflection.Assembly.Load(new AssemblyName(name)),
            };
            Equal(true, module.GetProperty("byteComparison").GetBoolean());
            Equal(module.GetProperty("executionPath").GetString(), loaded.Location);
            Equal(module.GetProperty("originalMvid").GetGuid(), loaded.ManifestModule.ModuleVersionId);
            Equal(module.GetProperty("originalSha256").GetString(), receipt.RootElement.GetProperty("files").GetProperty(loaded.Location).GetString());
            if (!coverage) Equal(module.GetProperty("originalSha256").GetString(), Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(loaded.Location))));
            modules.Add(new { name, loaded.Location, mvid = loaded.ManifestModule.ModuleVersionId, independentlyPinnedOriginal = module.GetProperty("originalPath").GetString(), originalSha256 = module.GetProperty("originalSha256").GetString() });
        }
        File.WriteAllText(Environment.GetEnvironmentVariable("MOUSE_ACTION_OBSERVATION")!, JsonSerializer.Serialize(new { coverage, modules }, new JsonSerializerOptions { WriteIndented = true }));
    }

    [Test]
    public void CompletePublicContractAndCurrentTypeDescriptorDelegation()
    {
        Declaration();
        foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(object), typeof(MouseAction), typeof(InstanceDescriptor) })
        {
            Equal(type == typeof(string), Calls.CanRead(new Context(), type));
            Equal(false, Calls.CanWrite(null, type));
            if (type != typeof(string)) Equal(false, Calls.CanWrite(new Context(), type));
        }
        var nullContext = new Context(null);
        Equal(false, Calls.CanWrite(nullContext, typeof(string)));
        Equal(1, nullContext.InstanceReads);
        foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR") })
        {
            for (var index = 0; index < Names.Length; index++)
            {
                var action = (MouseAction)index;
                var context = new Context(action);
                Equal(true, Calls.CanWrite(context, typeof(string)));
                Equal(2, context.InstanceReads);
                foreach (var text in new[] { Names[index], Names[index].ToLowerInvariant(), Names[index].ToUpperInvariant(), " \t" + Names[index] + "\r\n", "\u00a0" + Names[index] + "\u2000" }) Equal(action, Calls.Read(new Context(), culture, text));
                Equal(index == 0 ? "" : Names[index], Calls.Write(new Context(), culture, action, typeof(string)));
                Equal(true, Calls.CanSerialize(action, new Context()));
                Equal(action, Calls.Deserialize(Names[index], new Context()));
                Equal(index == 0 ? "" : Names[index], Calls.Serialize(action, new Context()));
            }
            foreach (var text in new[] { "", " ", "\t\r\n", "\u2000\u00a0" }) Equal(MouseAction.None, Calls.Read(new Context(), culture, text));
            foreach (var text in new[] { "0", "1", "7", "8", "-1", "256", "Left Click", "LeftClick,RightClick", "LeftClick\0", "LEFTCLİCK", " bad ", "+1" })
            {
                Equal($"Unsupported MouseAction '{text.Trim()}'.", Throws<NotSupportedException>(() => Calls.Read(new Context(), culture, text)).Message);
                Throws<NotSupportedException>(() => Calls.Deserialize(text, new Context()));
            }
        }
        foreach (var input in new object?[] { null, 1, (byte)1, MouseAction.LeftClick, new object(), true }) Throws<NotSupportedException>(() => Calls.Read(new Context(), null, input));
        foreach (var value in new object?[] { null, 1, (byte)1, "LeftClick", new object() })
        {
            Equal(false, Calls.CanSerialize(value, new Context()));
            foreach (var destination in new Type?[] { null, typeof(int), typeof(object), typeof(InstanceDescriptor) })
            {
                if (destination is null) Equal("destinationType", Throws<ArgumentNullException>(() => Calls.Write(new Context(), null, value, destination)).ParamName);
                else Throws<NotSupportedException>(() => Calls.Write(new Context(), null, value, destination));
            }
        }
        Throws<NotSupportedException>(() => Calls.Write(new Context(), null, null, typeof(string)));
        Throws<NotSupportedException>(() => Calls.Serialize(null, new Context()));
        foreach (var wrong in new object[] { "LeftClick", new object(), true, 1 })
        {
            Throws<InvalidCastException>(() => Calls.Write(new Context(), null, wrong, typeof(string)));
            Throws<InvalidCastException>(() => Calls.CanWrite(new Context(wrong), typeof(string)));
            Throws<InvalidCastException>(() => Calls.Serialize(wrong, new Context()));
        }
        // CLR enum unboxing accepts the exact underlying byte type.
        Equal("LeftClick", Calls.Write(new Context(), null, (byte)1, typeof(string)));
        Equal(true, Calls.CanWrite(new Context((byte)1), typeof(string)));
        for (var index = 8; index <= byte.MaxValue; index++)
        {
            var action = (MouseAction)index;
            Equal(false, Calls.CanWrite(new Context(action), typeof(string)));
            Equal(false, Calls.CanSerialize(action, new Context()));
            Equal("value", Throws<InvalidEnumArgumentException>(() => Calls.Write(new Context(), null, action, typeof(string))).ParamName);
            Throws<InvalidEnumArgumentException>(() => Calls.Serialize(action, new Context()));
        }
        foreach (var value in new string?[] { null, "", "bad", "None", "LeftClick" }) Equal(true, Calls.CanDeserialize(value, new Context()));
        Throws<NotSupportedException>(() => Calls.Deserialize(null, new Context()));
        Equal(typeof(MouseActionConverter), Calls.Converter().GetType());
        Equal(typeof(MouseActionValueSerializer), Calls.Serializer().GetType());
        Equal(typeof(MouseActionConverter), Calls.DiscoverConverter().GetType());
        Equal(typeof(MouseActionValueSerializer), Calls.DiscoverSerializer()!.GetType());
        Equal(MouseAction.LeftClick, Calls.DiscoverConverter().ConvertFromInvariantString("leftclick"));
        Equal("RightClick", Calls.DiscoverConverter().ConvertToInvariantString(MouseAction.RightClick));
        var changing = new Context(MouseAction.LeftClick) { SubsequentValue = (MouseAction)8 };
        Equal(false, Calls.CanWrite(changing, typeof(string)));
        Equal(2, changing.InstanceReads);
        var throwing = new Context();
        Throws<InvalidOperationException>(() => Calls.CanWrite(throwing, typeof(string)));
        Delegation();
    }

    private static void Declaration()
    {
        Equal(typeof(byte), Enum.GetUnderlyingType(typeof(MouseAction)));
        Equal(string.Join(",", Names), string.Join(",", Enum.GetNames<MouseAction>()));
        for (var index = 0; index < Names.Length; index++) Equal((byte)index, (byte)Enum.Parse<MouseAction>(Names[index]));
        var attrs = typeof(MouseAction).GetCustomAttributesData();
        foreach (var attrType in new[] { typeof(TypeConverterAttribute), typeof(ValueSerializerAttribute) }) Equal(typeof(Type), attrs.Single(a => a.AttributeType == attrType).Constructor.GetParameters().Single().ParameterType);
        Equal(typeof(MouseActionConverter), Type.GetType(typeof(MouseAction).GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName));
        Equal(typeof(MouseActionValueSerializer), typeof(MouseAction).GetCustomAttribute<ValueSerializerAttribute>()!.ValueSerializerType);
        var nullability = new NullabilityInfoContext();
        foreach (var type in new[] { typeof(MouseActionConverter), typeof(MouseActionValueSerializer) })
        {
            Equal(false, type.IsSealed);
            Equal(true, type.GetConstructor(Type.EmptyTypes)!.IsPublic);
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Equal(true, method.IsVirtual);
                foreach (var parameter in method.GetParameters()) Equal(NullabilityState.Unknown, nullability.Create(parameter).ReadState);
                if (!method.ReturnType.IsValueType) Equal(NullabilityState.Unknown, nullability.Create(method.ReturnParameter).ReadState);
            }
        }
        Equal("context,culture,source", string.Join(",", typeof(MouseActionConverter).GetMethod("ConvertFrom", [typeof(ITypeDescriptorContext), typeof(CultureInfo), typeof(object)])!.GetParameters().Select(p => p.Name)));
    }

    private static void Delegation()
    {
        var converter = new RecordingConverter();
        var provider = TypeDescriptor.AddAttributes(typeof(MouseAction), new TypeConverterAttribute(typeof(RecordingConverter)));
        RecordingConverter.Current = converter;
        var oldCulture = CultureInfo.CurrentCulture;
        try
        {
            var culture = CultureInfo.GetCultureInfo("tr-TR");
            CultureInfo.CurrentCulture = culture;
            Equal("read-result", Calls.Deserialize("arbitrary", new Context()));
            Equal("arbitrary", converter.LastValue);
            Equal(null, converter.LastContext);
            Equal(null, converter.LastCulture);
            var marker = new object();
            Equal("write-result", Calls.Serialize(marker, new Context()));
            Equal(marker, converter.LastValue);
            Equal(null, converter.LastContext);
            Equal(CultureInfo.InvariantCulture, converter.LastCulture);
            converter.Failure = new FormatException("callback");
            Equal(converter.Failure, Throws<FormatException>(() => Calls.Deserialize("x", null)));
            Equal(converter.Failure, Throws<FormatException>(() => Calls.Serialize(marker, null)));
            converter.Failure = null;
            converter.Result = null;
            Equal(null, Calls.Deserialize(null, null));
            Equal(null, Calls.Serialize(null, null));
            Equal(true, Calls.CanDeserialize("anything", null));
            Equal(false, Calls.CanSerialize(marker, null));
        }
        finally { CultureInfo.CurrentCulture = oldCulture; TypeDescriptor.RemoveProvider(provider, typeof(MouseAction)); TypeDescriptor.Refresh(typeof(MouseAction)); RecordingConverter.Current = null; }
        Equal(typeof(MouseActionConverter), Calls.DiscoverConverter().GetType());
    }

    private static void Equal(object? expected, object? actual) { if (!Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected ?? "<null>"}; got {actual ?? "<null>"}."); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T error) { return error; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    private sealed class Context : IValueSerializerContext
    {
        private readonly object? _instance;
        private readonly bool _allowInstance;
        public Context() { }
        public Context(object? instance) { _instance = instance; _allowInstance = true; }
        public object? SubsequentValue { get; init; }
        public int InstanceReads { get; private set; }
        public object? Instance { get { if (!_allowInstance) throw new InvalidOperationException("Unexpected instance access"); InstanceReads++; return InstanceReads > 1 && SubsequentValue is not null ? SubsequentValue : _instance; } }
        public IContainer? Container => throw new InvalidOperationException("Unexpected context access");
        public PropertyDescriptor? PropertyDescriptor => throw new InvalidOperationException("Unexpected context access");
        public object? GetService(Type serviceType) => throw new InvalidOperationException("Unexpected context access");
        public bool OnComponentChanging() => throw new InvalidOperationException("Unexpected context access");
        public void OnComponentChanged() => throw new InvalidOperationException("Unexpected context access");
        public ValueSerializer? GetValueSerializerFor(Type type) => throw new InvalidOperationException("Unexpected context access");
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor descriptor) => throw new InvalidOperationException("Unexpected context access");
    }
    public sealed class RecordingConverter : TypeConverter
    {
        public static RecordingConverter? Current { get; set; }
        public object? LastValue { get; private set; }
        public ITypeDescriptorContext? LastContext { get; private set; }
        public CultureInfo? LastCulture { get; private set; }
        public Exception? Failure { get; set; }
        public object? Result { get; set; } = "sentinel";
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => Record(context, culture, value, "read-result");
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) { Equal(typeof(string), destinationType); return Record(context, culture, value, "write-result"); }
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => throw new InvalidOperationException("Unexpected converter capability access");
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => throw new InvalidOperationException("Unexpected converter capability access");
        private static string? Record(ITypeDescriptorContext? context, CultureInfo? culture, object? value, string result)
        {
            var current = Current!; current.LastValue = value; current.LastContext = context; current.LastCulture = culture;
            if (current.Failure is not null) throw current.Failure;
            return current.Result is null ? null : result;
        }
    }
}
