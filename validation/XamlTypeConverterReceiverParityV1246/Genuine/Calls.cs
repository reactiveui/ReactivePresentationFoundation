using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

public static class ReceiverCalls
{
    public static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Run()
    {
        Ordinary(false); Ordinary(true); Inherited(); Attached(false); Attached(true); MissingDeclaringType();
        Eligibility(); ConversionPolicy(false); ConversionPolicy(true); Exceptions(false); Exceptions(true);
        MetadataFallbacks(); UnknownMember(); Initialization(false); Initialization(true); ReuseAndReentry(); DirectiveBoundary();
    }
    public static void Ordinary(bool handled)
    {
        var target = new Receiver { Handle = handled };
        using var writer = Create(target);
        Write(writer, nameof(Receiver.Value), "17");
        Require(target.Calls == 1 && target.Sets == (handled ? 0 : 1), "Receiver precedes assignment and Handled suppresses setter");
        Require(target.Converts == (handled ? 0 : 1) && target.SetHooks == (handled ? 0 : 1), "Handled suppresses conversion and XamlSetValueHandler");
        if (!handled) Require((string?)target.Value == "converted:17", "String-to-object custom converter must run despite assignability");
        writer.WriteEndObject(); Require(ReferenceEquals(writer.Result, target), "Root instance result");
    }
    public static void Inherited()
    {
        foreach (var target in new Receiver[] { new Derived(), new InheritedReceiver() })
        {
            using var writer = Create(target); Write(writer, nameof(Receiver.Value), "17"); writer.WriteEndObject();
            Require(target.Calls == 1 && target.Converts == 1, "Inherited receiver");
            if (target is Derived derived) Require(derived.DerivedCalls == 1, "Actual parent type chooses derived receiver and CallBase");
        }
    }
    public static void Attached(bool handled)
    {
        var target = new Receiver { Handle = handled }; using var writer = Create(target);
        var member = writer.SchemaContext.GetXamlType(typeof(AttachedOwner)).GetAttachableMember("Value");
        writer.WriteStartMember(member); writer.WriteValue("17"); writer.WriteEndMember(); writer.WriteEndObject();
        Require(target.AttachedCalls == 1 && target.Calls == 0, "Attached declaring type wins over target handler");
        Require(target.Converts == (handled ? 0 : 1) && target.Sets == (handled ? 0 : 1), "Attached handled conversion and assignment");
    }
    public static void MissingDeclaringType()
    {
        var schema = new MissingOwnerSchema(); var member = new MissingOwnerMember(schema);
        Require(member.IsAttachable && !member.IsUnknown && member.DeclaringType is null, "Known custom schema with unavailable declaring type");
        var target = new Receiver(); using var writer = Create(target, schema: schema);
        try
        {
            writer.WriteStartMember(member); writer.WriteValue("17"); writer.WriteEndMember(); writer.WriteEndObject();
        }
        catch
        {
            // Preserve the original failure instead of closing an incomplete value during Dispose.
            writer.Clear();
            throw;
        }
        Require(target.Calls == 0 && target.Converts == 1 && target.Sets == 1, "Missing owner falls back to conversion and actual attached setter");
        Require((string?)target.Value == "converted:17", "Missing owner retains the converter result");
    }
    public static void Eligibility()
    {
        foreach (object? input in new object?[] { null, 17, new Token() })
        {
            var target = new Receiver(); using var writer = Create(target); Write(writer, nameof(Receiver.Value), input); writer.WriteEndObject();
            Require(target.Calls == 0 && target.Converts == 0 && ReferenceEquals(target.Value, input), "Null and directly assignable typed inputs bypass receiver");
        }
        var owner = new Receiver(); using var textWriter = Create(owner);
        Write(textWriter, nameof(Receiver.Text), "raw"); textWriter.WriteEndObject();
        Require(owner.Calls == 0 && owner.Text == "raw", "Built-in string converter is not offered");
        var numeric = new Receiver(); using var numericWriter = Create(numeric);
        Write(numericWriter, nameof(Receiver.Number), "23"); numericWriter.WriteEndObject();
        Require(numeric.Calls == 1 && numeric.Number == 23, "Non-string built-in converter is offered");
        var incompatible = new Receiver(); using var typedWriter = Create(incompatible);
        Write(typedWriter, nameof(Receiver.ConvertedNumber), new Token()); typedWriter.WriteEndObject();
        Require(incompatible.Calls == 1 && incompatible.ConvertedNumber == 29, "Nonassignable typed scalar is offered");
        var extension = new Receiver(); using var extensionWriter = Create(extension);
        var marker = new LiteralExtension(); Write(extensionWriter, nameof(Receiver.Value), marker); extensionWriter.WriteEndObject();
        Require(extension.Calls == 0, "MarkupExtension scalar must not enter type receiver path");
    }
    public static void ConversionPolicy(bool ignore)
    {
        var target = new Receiver { RejectConversion = true }; using var writer = Create(target, ignore);
        Write(writer, nameof(Receiver.Value), "17"); writer.WriteEndObject();
        Require(target.Calls == 1 && target.Converts == (ignore ? 1 : 0), "Receiver runs before CanConvertFrom and respects IgnoreCanConvert");
        Require((string?)target.Value == (ignore ? "converted:17" : "17"), "Conversion policy result");
    }
    public static void Exceptions(bool conversion)
    {
        var target = new Receiver { FailReceiver = !conversion, FailConversion = conversion }; using var writer = Create(target);
        writer.SetLineInfo(19, 7);
        try { Write(writer, nameof(Receiver.Value), "17"); throw new Exception("Expected failure"); }
        catch (ReceiverFailure) { Require(!conversion, "Receiver exception is direct"); }
        catch (XamlObjectWriterException error)
        {
            Require(conversion && error.InnerException is ReceiverFailure, "Converter exception is wrapped");
            Require(error.LineNumber == 19 && error.LinePosition == 7, "Converter failure line information");
        }
        Require(target.Calls == 1 && target.Sets == 0 && target.SetHooks == 0, "Failure occurs before assignment"); writer.Clear();
    }
    public static void MetadataFallbacks()
    {
        foreach (var mode in new[] { 0, 1, 2 })
        {
            var target = new Plain(); var schema = new XamlSchemaContext(); using var writer = Create(target, schema: schema);
            var member = new DescriptorMember(schema, mode); writer.WriteStartMember(member); writer.WriteValue("raw"); writer.WriteEndMember(); writer.WriteEndObject();
            Require((string?)target.Value == "raw", "Missing converter/type/instance falls back to ordinary assignment");
        }
        var opaque = new Plain(); var opaqueSchema = new XamlSchemaContext(); using var opaqueWriter = Create(opaque, schema: opaqueSchema);
        var token = new Token(); opaqueWriter.WriteStartMember(new OpaqueTypeMember(opaqueSchema)); opaqueWriter.WriteValue(token); opaqueWriter.WriteEndMember(); opaqueWriter.WriteEndObject();
        Require(ReferenceEquals(opaque.Value, token), "Unavailable CLR destination type preserves existing typed assignment");
        var plain = new Plain(); using var normal = Create(plain);
        Write(normal, nameof(Plain.Converted), "17"); normal.WriteEndObject(); Require(plain.Converted == "converted:17", "No receiver still converts");
    }
    public static void UnknownMember()
    {
        var target = new Receiver(); using var writer = Create(target);
        try { writer.WriteStartMember(new XamlMember("Absent", writer.SchemaContext.GetXamlType(typeof(Receiver)), false)); throw new Exception("Expected unknown-member rejection"); }
        catch (XamlObjectWriterException) { Require(target.Calls == 0, "Unknown member cannot dispatch a receiver"); }
        writer.Clear();
    }
    public static void Initialization(bool nested)
    {
        using var writer = new XamlObjectWriter(new XamlSchemaContext());
        if (nested) { writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(Plain))); writer.WriteStartMember(writer.SchemaContext.GetXamlType(typeof(Plain)).GetMember(nameof(Plain.Value))); }
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(int))); writer.WriteStartMember(XamlLanguage.Initialization); writer.WriteValue("41"); writer.WriteEndMember(); writer.WriteEndObject();
        if (nested) { writer.WriteEndMember(); writer.WriteEndObject(); Require((int)((Plain)writer.Result).Value! == 41, "Nested initialization"); }
        else Require((int)writer.Result == 41, "Root initialization");
    }
    public static void ReuseAndReentry()
    {
        var target = new Receiver { Reenter = true }; using var writer = Create(target); Write(writer, nameof(Receiver.Value), "17"); writer.WriteEndObject();
        Require(target.Calls == 1 && target.Converts == 1, "Independent writer reentry preserves outer context");
        using var reusable = new XamlObjectWriter(new XamlSchemaContext());
        for (int i = 0; i < 2; i++)
        {
            reusable.WriteStartObject(reusable.SchemaContext.GetXamlType(typeof(Receiver))); Write(reusable, nameof(Receiver.Value), "17"); reusable.WriteEndObject();
            Require(((Receiver)reusable.Result).Calls == 1, "Clear reuses receiver writer"); reusable.Clear();
        }
    }
    public static void DirectiveBoundary()
    {
        var target = new Receiver(); using var writer = Create(target);
        writer.WriteStartMember(XamlLanguage.Name); writer.WriteValue("named"); writer.WriteEndMember(); writer.WriteEndObject();
        Require(target.Calls == 0, "Ordinary name directive does not dispatch");
        using var dictionary = new XamlObjectWriter(new XamlSchemaContext());
        dictionary.WriteStartObject(dictionary.SchemaContext.GetXamlType(typeof(Dictionary<int, Receiver>)));
        dictionary.WriteStartMember(XamlLanguage.Items); dictionary.WriteStartObject(dictionary.SchemaContext.GetXamlType(typeof(Receiver)));
        dictionary.WriteStartMember(XamlLanguage.Key); dictionary.WriteValue("7"); dictionary.WriteEndMember(); dictionary.WriteEndObject(); dictionary.WriteEndMember(); dictionary.WriteEndObject();
        var result = (Dictionary<int, Receiver>)dictionary.Result;
        Require(result[7].Calls == 0, "Existing dictionary key conversion remains outside this bounded receiver slice");
    }
    private static XamlObjectWriter Create(object target, bool ignore = false, XamlSchemaContext? schema = null)
    {
        schema ??= new XamlSchemaContext(); var settings = new XamlObjectWriterSettings { RootObjectInstance = target, IgnoreCanConvert = ignore };
        settings.XamlSetValueHandler = (sender, args) => { if (sender is Receiver owner) owner.SetHooks++; };
        var writer = new XamlObjectWriter(schema, settings); writer.WriteStartObject(schema.GetXamlType(target.GetType())); return writer;
    }
    private static void Write(XamlObjectWriter writer, string member, object? value)
    {
        var type = member == nameof(Plain.Converted) ? typeof(Plain) : typeof(Receiver);
        writer.WriteStartMember(writer.SchemaContext.GetXamlType(type).GetMember(member)); writer.WriteValue(value); writer.WriteEndMember();
    }
}
public sealed class ReceiverFailure : Exception { }
public sealed class Token { }
public sealed class LiteralExtension : MarkupExtension { public override object ProvideValue(IServiceProvider serviceProvider) => "literal"; }
[XamlSetTypeConverter(nameof(Receive))]
public class Receiver
{
    private object? _value;
    [TypeConverter(typeof(CountingConverter))]
    public object? Value { get => _value; set { Sets++; _value = value; } }
    public string? Text { get; set; }
    public int Number { get; set; }
    [TypeConverter(typeof(CountingConverter))]
    public int ConvertedNumber { get; set; }
    public bool Handle, RejectConversion, FailReceiver, FailConversion, Reenter;
    public int Calls, AttachedCalls, Converts, Sets, SetHooks;
    public ITypeDescriptorContext? Context;
    public TypeConverter? Converter;
    public static void Receive(object sender, XamlSetTypeConverterEventArgs args)
    {
        var target = (Receiver)sender; target.Calls++; Capture(target, args);
    }
    public static void Capture(Receiver target, XamlSetTypeConverterEventArgs args)
    {
        var serviceTarget = (IProvideValueTarget)args.ServiceProvider.GetService(typeof(IProvideValueTarget))!;
        ReceiverCalls.Require(ReferenceEquals(serviceTarget.TargetObject, target), "Actual target object service");
        ReceiverCalls.Require(args.CultureInfo.Equals(CultureInfo.InvariantCulture), "Canonical helper uses invariant culture");
        ReceiverCalls.Require(args.Value is string or Token, "Original unconverted input");
        ReceiverCalls.Require(args.Member.Name is "Value" or "Number" or "ConvertedNumber", "Actual destination member");
        target.Context = args.ServiceProvider; target.Converter = args.TypeConverter;
        if (target.FailReceiver) throw new ReceiverFailure();
        if (target.Reenter) ReceiverCalls.Ordinary(true);
        args.Handled = target.Handle;
    }
}
[XamlSetTypeConverter(nameof(ReceiveDerived))]
public sealed class Derived : Receiver
{
    public int DerivedCalls;
    public static void ReceiveDerived(object sender, XamlSetTypeConverterEventArgs args) { ((Derived)sender).DerivedCalls++; args.CallBase(); }
}
public sealed class InheritedReceiver : Receiver { }
public sealed class CountingConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        var target = (IProvideValueTarget?)context?.GetService(typeof(IProvideValueTarget));
        return target?.TargetObject is not Receiver receiver || !receiver.RejectConversion;
    }
    public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        var target = (IProvideValueTarget?)context?.GetService(typeof(IProvideValueTarget));
        if (target?.TargetObject is Receiver receiver)
        {
            receiver.Converts++;
            if (receiver.Context is not null)
            {
                ReceiverCalls.Require(ReferenceEquals(context, receiver.Context) && ReferenceEquals(this, receiver.Converter), "Receiver and converter share actual instance and context");
                ReceiverCalls.Require(culture!.Equals(CultureInfo.InvariantCulture), "Shared canonical conversion culture");
            }
            if (receiver.FailConversion) throw new ReceiverFailure();
        }
        return value is Token ? 29 : "converted:" + value;
    }
}
public sealed class Plain
{
    public object? Value { get; set; }
    [TypeConverter(typeof(CountingConverter))] public string? Converted { get; set; }
}
[XamlSetTypeConverter(nameof(Receive))]
public static class AttachedOwner
{
    [TypeConverter(typeof(CountingConverter))] public static object? GetValue(Receiver target) => target.Value;
    public static void SetValue(Receiver target, object? value) => target.Value = value;
    public static void Receive(object sender, XamlSetTypeConverterEventArgs args) { var target = (Receiver)sender; target.AttachedCalls++; Receiver.Capture(target, args); }
}
public sealed class MissingOwnerSchema : XamlSchemaContext
{
    public override XamlType GetXamlType(Type type) => type == typeof(MissingOwner) ? null! : base.GetXamlType(type);
}
public sealed class MissingOwnerMember : XamlMember
{
    private readonly XamlSchemaContext _schema;
    public MissingOwnerMember(XamlSchemaContext schema) : base("Value", typeof(MissingOwner).GetMethod(nameof(MissingOwner.GetValue)), typeof(MissingOwner).GetMethod(nameof(MissingOwner.SetValue)), schema) => _schema = schema;
    // Supply usable custom metadata without resolving it through the unavailable declaring type.
    protected override XamlType LookupType() => _schema.GetXamlType(typeof(object));
    protected override XamlValueConverter<TypeConverter> LookupTypeConverter() => new(typeof(CountingConverter), null);
    public override int GetHashCode() => Name.GetHashCode(StringComparison.Ordinal);
}
[XamlSetTypeConverter(nameof(Receive))]
public static class MissingOwner
{
    [TypeConverter(typeof(CountingConverter))] public static object? GetValue(Receiver target) => target.Value;
    public static void SetValue(Receiver target, object? value) => target.Value = value;
    public static void Receive(object sender, XamlSetTypeConverterEventArgs args) => throw new Exception("Unavailable declaring type must not dispatch");
}
public sealed class DescriptorMember : XamlMember
{
    private readonly int _mode;
    public DescriptorMember(XamlSchemaContext schema, int mode) : base(typeof(Plain).GetProperty(nameof(Plain.Value)), schema) => _mode = mode;
    protected override XamlValueConverter<TypeConverter>? LookupTypeConverter() => _mode switch
    {
        0 => null,
        1 => new XamlValueConverter<TypeConverter>(null, XamlLanguage.Object),
        _ => new NullInstanceConverter(),
    };
}
public sealed class NullInstanceConverter : XamlValueConverter<TypeConverter>
{
    public NullInstanceConverter() : base(typeof(CountingConverter), null) { }
    protected override TypeConverter? CreateInstance() => null;
}

public sealed class OpaqueTypeMember : XamlMember
{
    public OpaqueTypeMember(XamlSchemaContext schema) : base(typeof(Plain).GetProperty(nameof(Plain.Value)), schema) { }
    protected override XamlType LookupType() => new XamlType("urn:opaque", "Unresolved", null, new XamlSchemaContext());
}
