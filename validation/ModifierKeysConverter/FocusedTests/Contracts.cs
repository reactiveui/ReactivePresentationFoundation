using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Input;
using ModifierKeysValidation;

public sealed class Contracts
{
    private static readonly string[] Output = ["", "Alt", "Ctrl", "Ctrl+Alt", "Shift", "Alt+Shift", "Ctrl+Shift", "Ctrl+Alt+Shift", "Windows", "Alt+Windows", "Ctrl+Windows", "Ctrl+Alt+Windows", "Windows+Shift", "Alt+Windows+Shift", "Ctrl+Windows+Shift", "Ctrl+Alt+Windows+Shift"];

    [Test]
    public void IndependentPrelaunchIdentity()
    {
        var actor = typeof(ModifierKeysConverter).Assembly;
        Equal(Environment.GetEnvironmentVariable("MODIFIER_KEYS_EXPECTED_ACTOR_PATH"), actor.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("MODIFIER_KEYS_EXPECTED_MVID")!), actor.ManifestModule.ModuleVersionId);
        var caller = typeof(Calls).Assembly;
        Equal(Environment.GetEnvironmentVariable("MODIFIER_KEYS_EXPECTED_CALLER_PATH"), caller.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("MODIFIER_KEYS_EXPECTED_CALLER_MVID")!), caller.ManifestModule.ModuleVersionId);
        var coverage = Environment.GetEnvironmentVariable("MODIFIER_KEYS_COVERAGE") == "1";
        using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("MODIFIER_KEYS_EXECUTION_RECEIPT")!));
        Equal(coverage, receipt.RootElement.GetProperty("coverage").GetBoolean());
        if (!coverage) Equal(receipt.RootElement.GetProperty("files").GetProperty(actor.Location).GetString(), Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor.Location))));
    }

    [Test]
    public void CanonicalCallersAndConsumerConversion()
    {
        var converterType = typeof(ModifierKeysConverter);
        Equal(typeof(TypeConverter), converterType.BaseType);
        Equal(false, converterType.IsSealed);
        Equal(true, converterType.GetConstructor(Type.EmptyTypes)!.IsPublic);
        Equal(5, converterType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length);
        var nullability = new NullabilityInfoContext();
        foreach (var method in converterType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            foreach (var parameter in method.GetParameters().Where(p => !p.ParameterType.IsValueType)) Equal(NullabilityState.Unknown, nullability.Create(parameter).ReadState);
            if (!method.ReturnType.IsValueType) Equal(NullabilityState.Unknown, nullability.Create(method.ReturnParameter).ReadState);
        }
        Equal("context,culture,source", string.Join(",", converterType.GetMethod("ConvertFrom", [typeof(ITypeDescriptorContext), typeof(CultureInfo), typeof(object)])!.GetParameters().Select(p => p.Name)));
        var attribute = typeof(ModifierKeys).GetCustomAttributesData().Single(a => a.AttributeType == typeof(TypeConverterAttribute));
        Equal(typeof(Type), attribute.Constructor.GetParameters().Single().ParameterType);
        Equal(converterType, attribute.ConstructorArguments.Single().Value);
        Equal(converterType, Calls.Discover().GetType());
        Equal(ModifierKeys.Control | ModifierKeys.Alt, Calls.Discover().ConvertFromInvariantString("ctrl+alt"));
        Equal("Ctrl+Alt", Calls.Discover().ConvertToInvariantString(ModifierKeys.Control | ModifierKeys.Alt));
        var property = TypeDescriptor.GetProperties(typeof(Shortcut))[nameof(Shortcut.Modifiers)]!;
        var shortcut = new Shortcut();
        property.SetValue(shortcut, property.Converter.ConvertFromInvariantString("Win+Shift"));
        Equal(ModifierKeys.Windows | ModifierKeys.Shift, shortcut.Modifiers);
        Equal("Windows+Shift", property.Converter.ConvertToInvariantString(property.GetValue(shortcut)));
        foreach (var type in new Type?[] { null, typeof(string), typeof(int), typeof(object), typeof(ModifierKeys), typeof(InstanceDescriptor) })
        {
            Equal(type == typeof(string), Calls.CanRead(new Context(), type));
            Equal(false, Calls.CanWrite(null, type));
            if (type != typeof(string)) Equal(false, Calls.CanWrite(new Context(), type));
        }
        foreach (var wrong in new object?[] { null, 1, "Ctrl", new object(), true }) Equal(false, Calls.CanWrite(new Context(wrong), typeof(string)));
        for (var value = 0; value < 16; value++)
        {
            var modifiers = (ModifierKeys)value;
            Equal(true, Calls.IsDefined(modifiers));
            var context = new Context(modifiers);
            Equal(true, Calls.CanWrite(context, typeof(string)));
            Equal(1, context.InstanceReads);
            foreach (var culture in new CultureInfo?[] { null, CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-FR"), CultureInfo.GetCultureInfo("tr-TR") })
            {
                Equal(Output[value], Calls.Write(new Context(), culture, modifiers, typeof(string)));
                Equal(modifiers, Calls.Read(new Context(), culture, Output[value]));
                Equal(modifiers, Calls.Read(new Context(), culture, " \t" + Output[value].ToLowerInvariant() + "\r\n"));
                Equal(modifiers, Calls.Read(new Context(), culture, "\u2000" + Output[value].ToUpperInvariant() + "\u00a0"));
            }
        }
        foreach (var value in new[] { -1, int.MinValue, int.MaxValue, 16, 17, 31, 255, 256, 65536 })
        {
            Equal(false, Calls.IsDefined((ModifierKeys)value));
            Equal(false, Calls.CanWrite(new Context((ModifierKeys)value), typeof(string)));
            var error = Throws<InvalidEnumArgumentException>(() => Calls.Write(null, null, (ModifierKeys)value, typeof(string)));
            Equal("value", error.ParamName);
        }
        foreach (var token in new[] { "ctrl", "control", "CTRL", "Control" }) Equal(ModifierKeys.Control, Calls.Read(null, null, token));
        foreach (var token in new[] { "win", "windows", "WIN", "Windows" }) Equal(ModifierKeys.Windows, Calls.Read(null, null, token));
        foreach (var text in new[] { "", " ", "\t\r\n", "+Ctrl", " +bad", "+", "++" }) Equal(ModifierKeys.None, Calls.Read(null, null, text));
        foreach (var text in new[] { "Ctrl+", "Ctrl++Alt", "Ctrl+ +bad", "Ctrl+   ", "Ctrl+Ctrl", "Ctrl + Control +" }) Equal(ModifierKeys.Control, Calls.Read(null, null, text));
        Equal((ModifierKeys)15, Calls.Read(null, null, " Shift + WiN + Alt + Control "));
        foreach (var token in new[] { "None", "none", "bad", "1", "0", "16", "Ctrl,Alt", "cmd", "apple", "SHİFT", "\0", "ControlAlt" })
        {
            foreach (var text in new[] { token, " \t" + token + "\r\n", "Ctrl+" + token + "+Alt" })
                Equal($"Unrecognized ModifierKeys '{token}'.", Throws<NotSupportedException>(() => Calls.Read(null, null, text)).Message);
        }
        foreach (var source in new object?[] { null, 1, new object(), true, ModifierKeys.Control }) Throws<NotSupportedException>(() => Calls.Read(null, null, source));
        foreach (var value in new object?[] { null, "Ctrl", new object(), ModifierKeys.Control, 1 })
        {
            Equal("destinationType", Throws<ArgumentNullException>(() => Calls.Write(null, null, value, null)).ParamName);
            foreach (var destination in new[] { typeof(int), typeof(object), typeof(InstanceDescriptor) }) Throws<NotSupportedException>(() => Calls.Write(null, null, value, destination));
        }
        Throws<NullReferenceException>(() => Calls.Write(null, null, null, typeof(string)));
        foreach (var wrong in new object[] { "Ctrl", new object(), true, (short)1, (byte)1 }) Throws<InvalidCastException>(() => Calls.Write(null, null, wrong, typeof(string)));
        Equal("Alt", Calls.Write(null, null, 1, typeof(string)));
        Equal(typeof(ModifierKeysConverter), Calls.Converter().GetType());
        Throws<InvalidOperationException>(() => Calls.CanWrite(new Context(), typeof(string)));
        var changing = new Context(ModifierKeys.Control) { SubsequentValue = (ModifierKeys)16 };
        Equal(true, Calls.CanWrite(changing, typeof(string)));
        Equal(1, changing.InstanceReads);
    }

    private static void Equal(object? expected, object? actual) { if (!Equals(expected, actual)) throw new InvalidOperationException($"Expected {expected ?? "<null>"}; got {actual ?? "<null>"}."); }
    private static T Throws<T>(Action action) where T : Exception { try { action(); } catch (T error) { return error; } throw new InvalidOperationException("Expected " + typeof(T).Name); }
    public sealed class Shortcut { public ModifierKeys Modifiers { get; set; } }
    private sealed class Context : ITypeDescriptorContext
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
    }
}
