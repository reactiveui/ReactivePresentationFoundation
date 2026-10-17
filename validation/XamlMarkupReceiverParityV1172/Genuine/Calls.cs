using System.Windows.Markup;
using System.Xaml;

public static class ReceiverCalls
{
    public static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    public static void Run()
    {
        foreach (var handled in new[] { false, true }) Ordinary(handled);
        Inherited(); Attached(); NullHandler(); Exceptions(); ReuseAndReentry(); Root();
        ProvideValueException(); ForwardReference(false); ForwardReference(true); RootSelfReference(); MissingDeclaringType();
    }
    public static void Ordinary(bool handled)
    {
        var receiver = new Receiver { Handle = handled };
        using var writer = Create(receiver);
        Member(writer, typeof(Receiver), nameof(Receiver.Value));
        Require(receiver.Calls == 1 && receiver.Provides == (handled ? 0 : 1), "Dispatch/ProvideValue counts at EndObject");
        Require(receiver.Sets == (handled ? 0 : 1), "Handled must skip assignment");
        writer.WriteEndMember();
        Require(receiver.Calls == 1 && receiver.Sets == (handled ? 0 : 1), "EndMember must not repeat assignment");
        writer.WriteEndObject();
        Require(ReferenceEquals(writer.Result, receiver), "Root object result");
    }
    public static void Inherited()
    {
        foreach (Receiver receiver in new Receiver[] { new Derived(), new InheritedReceiver() })
        {
            using var writer = Create(receiver);
            Member(writer, receiver.GetType(), nameof(Receiver.Value));
            writer.WriteEndMember(); writer.WriteEndObject();
            Require(receiver.Calls == 1 && receiver.Provides == 1, "Inherited receiver/CallBase dispatch");
            if (receiver is Derived derived) Require(derived.DerivedCalls == 1, "Derived handler");
        }
    }
    public static void Attached()
    {
        var receiver = new Receiver(); using var writer = Create(receiver);
        writer.WriteStartMember(writer.SchemaContext.GetXamlType(typeof(AttachedOwner)).GetAttachableMember("Value"));
        Extension(writer); writer.WriteEndMember(); writer.WriteEndObject();
        Require(receiver.Calls == 10 && receiver.Provides == 0 && receiver.Sets == 0, "Attachable declaring-type receiver");
    }
    public static void NullHandler()
    {
        var receiver = new Plain(); using var writer = Create(receiver);
        Member(writer, typeof(Plain), nameof(Plain.Value)); writer.WriteEndMember(); writer.WriteEndObject();
        Require((string?)receiver.Value == "provided", "Null handler fallback");
    }
    public static void MissingDeclaringType()
    {
        var schema = new MissingOwnerSchema();
        var member = new MissingOwnerMember(schema);
        Require(member.IsAttachable && !member.IsUnknown && member.DeclaringType is null, "Known accessor can have unavailable declaring-type metadata");
        var receiver = new Plain();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = receiver });
        writer.WriteStartObject(schema.GetXamlType(typeof(Plain)));
        writer.WriteStartMember(member); Extension(writer); writer.WriteEndMember(); writer.WriteEndObject();
        Require((string?)receiver.Value == "provided", "Unavailable declaring type falls back to ProvideValue and real attached setter");
    }
    public static void Exceptions()
    {
        var receiver = new Receiver { Fail = true }; using var writer = Create(receiver);
        writer.SetLineInfo(17, 4);
        try { Member(writer, typeof(Receiver), nameof(Receiver.Value)); throw new Exception("Expected receiver failure"); }
        catch (ReceiverFailure) { Require(receiver.Provides == 0 && receiver.Sets == 0, "Receiver failure must precede ProvideValue"); }
        // A failed EndObject retains its active frame. Clear it before Dispose closes the writer.
        writer.Clear();
        Require(receiver.Calls == 1, "Receiver exception propagated exactly once");
    }
    public static void ProvideValueException()
    {
        using var writer = new XamlObjectWriter(new XamlSchemaContext());
        writer.SetLineInfo(23, 7);
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(FailingExtension)));
        try { writer.WriteEndObject(); throw new Exception("Expected ProvideValue failure"); }
        catch (XamlObjectWriterException error)
        {
            Require(error.InnerException is ReceiverFailure, "ProvideValue failure wraps the original exception");
            Require(error.LineNumber == 23 && error.LinePosition == 7, "ProvideValue failure preserves line information");
        }
        writer.Clear();
    }
    public static void ForwardReference(bool direct)
    {
        using var writer = new XamlObjectWriter(new XamlSchemaContext());
        var node = writer.SchemaContext.GetXamlType(typeof(ReferenceNode));
        writer.WriteStartObject(node);
        writer.WriteStartMember(node.GetMember(nameof(ReferenceNode.Value)));
        WriteReference(writer, direct, "later");
        writer.WriteEndMember();
        writer.WriteStartMember(node.GetMember(nameof(ReferenceNode.Child)));
        writer.WriteStartObject(node);
        writer.WriteStartMember(XamlLanguage.Name); writer.WriteValue("later"); writer.WriteEndMember();
        writer.WriteEndObject(); writer.WriteEndMember(); writer.WriteEndObject();
        var result = (ReferenceNode)writer.Result;
        Require(result.Child is ReferenceNode && ReferenceEquals(result.Value, result.Child), "Forward reference resolves to the completed child");
    }
    public static void RootSelfReference()
    {
        using var writer = new XamlObjectWriter(new XamlSchemaContext());
        var node = writer.SchemaContext.GetXamlType(typeof(ReferenceNode));
        writer.WriteStartObject(node);
        writer.WriteStartMember(XamlLanguage.Name); writer.WriteValue("root"); writer.WriteEndMember();
        writer.WriteStartMember(node.GetMember(nameof(ReferenceNode.Value)));
        WriteReference(writer, true, "root"); writer.WriteEndMember(); writer.WriteEndObject();
        var result = (ReferenceNode)writer.Result;
        Require(ReferenceEquals(result.Value, result), "Root completion resolves references to the initializing root");
    }
    private static void WriteReference(XamlObjectWriter writer, bool direct, string name)
    {
        var extension = writer.SchemaContext.GetXamlType(typeof(ReferenceExtension));
        writer.WriteStartObject(extension);
        writer.WriteStartMember(extension.GetMember(nameof(ReferenceExtension.Direct))); writer.WriteValue(direct); writer.WriteEndMember();
        writer.WriteStartMember(extension.GetMember(nameof(ReferenceExtension.Name))); writer.WriteValue(name); writer.WriteEndMember();
        writer.WriteEndObject();
    }
    public static void ReuseAndReentry()
    {
        var receiver = new Receiver { Reenter = true }; using var writer = Create(receiver);
        Member(writer, typeof(Receiver), nameof(Receiver.Value)); writer.WriteEndMember(); writer.WriteEndObject();
        Require(receiver.Calls == 1 && receiver.Provides == 1, "Nested independent writer must preserve outer service state");
        using var reusable = new XamlObjectWriter(new XamlSchemaContext());
        for (var index = 0; index < 2; index++)
        {
            reusable.WriteStartObject(reusable.SchemaContext.GetXamlType(typeof(Receiver)));
            Member(reusable, typeof(Receiver), nameof(Receiver.Value)); reusable.WriteEndMember(); reusable.WriteEndObject();
            var next = (Receiver)reusable.Result;
            Require(next.Calls == 1 && next.Provides == 1, "Writer clear/reuse");
            reusable.Clear();
        }
    }
    public static void Root()
    {
        using var writer = new XamlObjectWriter(new XamlSchemaContext(), new XamlObjectWriterSettings { SkipProvideValueOnRoot = true });
        Extension(writer); Require(writer.Result is CountingExtension, "Skipped root extension");
        using var normal = new XamlObjectWriter(new XamlSchemaContext()); Extension(normal);
        Require((string?)normal.Result == "provided", "Root ProvideValue");
    }
    private static XamlObjectWriter Create(object receiver)
    {
        var schema = new XamlSchemaContext();
        var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = receiver });
        writer.WriteStartObject(schema.GetXamlType(receiver.GetType())); return writer;
    }
    private static void Member(XamlObjectWriter writer, Type type, string name)
    {
        writer.WriteStartMember(writer.SchemaContext.GetXamlType(type).GetMember(name)); Extension(writer);
    }
    private static void Extension(XamlObjectWriter writer)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(CountingExtension))); writer.WriteEndObject();
    }
}
public sealed class ReceiverFailure : Exception { }
[XamlSetMarkupExtension(nameof(Receive))]
public class Receiver
{
    private object? _value;
    public object? Value { get => _value; set { Sets++; _value = value; } }
    public bool Handle { get; set; }
    public bool Fail { get; set; }
    public bool Reenter { get; set; }
    public int Calls, Provides, Sets;
    public IServiceProvider? Provider;
    public static void Receive(object sender, XamlSetMarkupExtensionEventArgs args)
    {
        var receiver = (Receiver)sender; receiver.Calls++;
        ReceiverCalls.Require(args.Member.Name == "Value" && args.MarkupExtension is CountingExtension, "Actual member/extension");
        var target = (IProvideValueTarget)args.ServiceProvider.GetService(typeof(IProvideValueTarget))!;
        ReceiverCalls.Require(ReferenceEquals(target.TargetObject, receiver), "Actual owning target");
        receiver.Provider = args.ServiceProvider;
        if (receiver.Fail) throw new ReceiverFailure();
        if (receiver.Reenter) ReceiverCalls.Ordinary(true);
        args.Handled = receiver.Handle;
    }
}
[XamlSetMarkupExtension(nameof(ReceiveDerived))]
public sealed class Derived : Receiver
{
    public int DerivedCalls;
    public static void ReceiveDerived(object sender, XamlSetMarkupExtensionEventArgs args)
    {
        ((Derived)sender).DerivedCalls++; args.CallBase();
    }
}
public sealed class InheritedReceiver : Receiver { }
public sealed class Plain { public object? Value { get; set; } }
public sealed class MissingOwnerSchema : XamlSchemaContext
{
    public override XamlType GetXamlType(Type type) => type == typeof(MissingOwner) ? null! : base.GetXamlType(type);
}
public sealed class MissingOwnerMember : XamlMember
{
    public MissingOwnerMember(XamlSchemaContext schema)
        : base("Value", typeof(MissingOwner).GetMethod(nameof(MissingOwner.GetValue)), typeof(MissingOwner).GetMethod(nameof(MissingOwner.SetValue)), schema) { }
    // Custom metadata must remain hashable when its schema cannot supply a declaring type.
    public override int GetHashCode() => Name.GetHashCode(StringComparison.Ordinal);
}
[XamlSetMarkupExtension(nameof(Receive))]
public static class MissingOwner
{
    public static object? GetValue(Plain target) => target.Value;
    public static void SetValue(Plain target, object? value) => target.Value = value;
    public static void Receive(object sender, XamlSetMarkupExtensionEventArgs args) => throw new Exception("Unavailable declaring type must not dispatch a receiver");
}
[XamlSetMarkupExtension(nameof(Receive))]
public static class AttachedOwner
{
    public static object? GetValue(Receiver target) => target.Value;
    public static void SetValue(Receiver target, object? value) => target.Value = value;
    public static void Receive(object sender, XamlSetMarkupExtensionEventArgs args)
    {
        ((Receiver)sender).Calls += 10; args.Handled = true;
    }
}
public sealed class CountingExtension : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var target = (IProvideValueTarget?)serviceProvider.GetService(typeof(IProvideValueTarget));
        if (target?.TargetObject is Receiver receiver)
        {
            receiver.Provides++;
            ReceiverCalls.Require(ReferenceEquals(receiver.Provider, serviceProvider), "Receiver and extension share services");
        }
        return "provided";
    }
}
public sealed class FailingExtension : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) => throw new ReceiverFailure();
}
public sealed class ReferenceNode
{
    public object? Value { get; set; }
    public object? Child { get; set; }
}
public sealed class ReferenceExtension : MarkupExtension
{
    public bool Direct { get; set; }
    public string Name { get; set; } = "later";
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var resolver = (IXamlNameResolver)serviceProvider.GetService(typeof(IXamlNameResolver))!;
        return resolver.Resolve(Name) ?? resolver.GetFixupToken(new[] { Name }, Direct);
    }
}
