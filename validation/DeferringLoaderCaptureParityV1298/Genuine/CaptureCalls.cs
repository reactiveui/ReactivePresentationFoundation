using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Markup;
using System.Xaml;

public static class CaptureCalls
{
    public static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Replay(bool typeAttribute)
    {
        Leaf.Constructions = 0;
        var schema = new XamlSchemaContext();
        var ownerType = schema.GetXamlType(typeof(Owner));
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { SourceBamlUri = new Uri("https://example.test/template.xaml") });
        writer.WriteNamespace(new NamespaceDeclaration("urn:outer", "p"));
        writer.WriteNamespace(new NamespaceDeclaration("urn:parent", "q"));
        writer.WriteStartObject(ownerType);
        var member = ownerType.GetMember(typeAttribute ? nameof(Owner.Typed) : nameof(Owner.Content));
        writer.WriteStartMember(member);
        writer.SetLineInfo(17, 9);
        writer.WriteNamespace(new NamespaceDeclaration("urn:inner", "p"));
        writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
        writer.WriteStartMember(schema.GetXamlType(typeof(Leaf)).GetMember(nameof(Leaf.Text)));
        writer.WriteValue("hello");
        writer.WriteEndMember();
        writer.WriteStartMember(schema.GetXamlType(typeof(Leaf)).GetMember(nameof(Leaf.Resolved)));
        writer.WriteStartObject(schema.GetXamlType(typeof(NamespaceExtension)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteStartMember(schema.GetXamlType(typeof(Leaf)).GetMember(nameof(Leaf.Children)));
        writer.WriteGetObject();
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        Require(Leaf.Constructions == 0, "Deferred constructors ran before Load.");
        writer.WriteEndMember();
        writer.WriteEndObject();
        var owner = (Owner)writer.Result;
        var content = (typeAttribute ? owner.Typed : (Content)owner.Content!)!;
        Require(content.Target == owner && ReferenceEquals(content.Destination, member.UnderlyingMember), "Load target services changed.");
        Require(content.Schema == schema && content.BaseUri is null, "Schema/context URI service mismatch.");
        Require(content.Settings.SourceBamlUri == new Uri("https://example.test/template.xaml"), "SourceBamlUri settings snapshot changed.");
        Require(content.OuterNamespace == "urn:outer", "Captured namespace escaped into live services.");
        Require(content.Nodes.Any(n => n == "NamespaceDeclaration:p=urn:inner"), "Local namespace not captured.");
        Require(content.SawLine, "Line info not retained.");
        Require(Leaf.Constructions == 0, "Capture instantiated deferred content.");
        var first = (Leaf)content.Replay();
        var second = (Leaf)content.Replay();
        Require(first != second && first.Children[0] != second.Children[0], "Replay reused constructed instances.");
        Require(first.Text == "hello" && first.Children.Count == 1, "Replay lost nodes.");
        Require(first.Resolved == "urn:parent", "Child writer lost inherited namespace context.");
        writer.Clear();
        Require(((Leaf)content.Replay()).Text == "hello", "Captured nodes did not survive parent Clear.");
        writer.Close();
        Require(((Leaf)content.Replay()).Resolved == "urn:parent", "Factory namespace snapshot did not survive parent Dispose.");
        content.Factory.GetParentSettings().SourceBamlUri = new Uri("https://changed.test/");
        Require(content.Factory.GetParentSettings().SourceBamlUri == new Uri("https://example.test/template.xaml"), "Factory settings snapshot was mutable through a returned copy.");
    }

    public static void FactoryRequestSnapshots()
    {
        var schema = new XamlSchemaContext();
        var originalUri = new Uri("https://example.test/original.xaml");
        var changedUri = new Uri("https://example.test/changed.xaml");
        var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { SourceBamlUri = originalUri });
        writer.WriteStartObject(schema.GetXamlType(typeof(Owner)));
        writer.WriteStartMember(schema.GetXamlType(typeof(Owner)).GetMember(nameof(Owner.Snapshot)));
        writer.WriteStartObject(schema.GetXamlType(typeof(FactorySnapshotExtension)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        var snapshots = (FactorySnapshotExtension)((Owner)writer.Result).Snapshot!;
        Require(!ReferenceEquals(snapshots.First, snapshots.Second), "Factory requests reused a service instance.");
        snapshots.First.GetParentSettings().SourceBamlUri = new Uri("https://example.test/copy.xaml");
        foreach (var phase in new[] { "completed", "cleared", "disposed" })
        {
            if (phase == "cleared") writer.Clear();
            if (phase == "disposed") ((IDisposable)writer).Dispose();
            Require(snapshots.First.GetParentSettings().SourceBamlUri == originalUri, "Earlier factory settings changed after parent " + phase + ".");
            Require(snapshots.Second.GetParentSettings().SourceBamlUri == originalUri, "Context URI mutation changed later factory settings after parent " + phase + ".");
            foreach (var factory in new[] { snapshots.First, snapshots.Second })
            {
                var childSettings = factory.GetParentSettings();
                var childSourceUri = new Uri("https://example.test/child-source.xaml");
                childSettings.SourceBamlUri = childSourceUri;
                using var child = factory.GetXamlObjectWriter(childSettings);
                child.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
                child.WriteStartMember(schema.GetXamlType(typeof(Leaf)).GetMember(nameof(Leaf.Snapshot)));
                child.WriteStartObject(schema.GetXamlType(typeof(UriSnapshotExtension)));
                child.WriteEndObject();
                child.WriteEndMember();
                child.WriteEndObject();
                Require(child.Result is Leaf, "Retained factory could not create a child after parent " + phase + ".");
                var childSnapshot = (UriSnapshotExtension)((Leaf)child.Result).Snapshot!;
                Require(childSnapshot.BaseUri == (ReferenceEquals(factory, snapshots.First) ? null : changedUri), "Factory did not retain request-time context URI after parent " + phase + ".");
                Require(childSnapshot.SourceBamlUri == childSourceUri, "Child settings were replaced by captured context URI after parent " + phase + ".");
                Require(factory.GetParentSettings().SourceBamlUri == originalUri, "Child settings changed parent settings after parent " + phase + ".");
            }
        }
    }

    public static void Values()
    {
        var schema = new XamlSchemaContext();
        foreach (object? value in new object?[] { "text", null, 42 })
        {
            using var writer = Start(schema, nameof(Owner.Content));
            writer.WriteValue(ValueList(schema, value));
            writer.WriteEndMember();
            writer.WriteEndObject();
            var result = (Content)((Owner)writer.Result).Content!;
            Require(result.Values.Count == 1 && Equals(result.Values[0], value), "Deferred scalar changed.");
        }
    }

    public static void UnknownNodes()
    {
        var schema = new XamlSchemaContext();
        using var writer = Start(schema, nameof(Owner.Content));
        writer.WriteStartObject(new XamlType("urn:unknown", "Unknown", null, schema));
        writer.WriteStartMember(new XamlMember("Unknown", new XamlType("urn:unknown", "Unknown", null, schema), false));
        writer.WriteValue("unresolved");
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        Require(((Content)((Owner)writer.Result).Content!).Values.Single() as string == "unresolved", "Unknown deferred schema nodes rejected.");
    }

    public static void HookAndNull()
    {
        var schema = new XamlSchemaContext();
        var handled = 0;
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings
        {
            XamlSetValueHandler = (sender, args) => { handled++; args.Handled = true; }
        });
        writer.WriteStartObject(schema.GetXamlType(typeof(Owner)));
        writer.WriteStartMember(schema.GetXamlType(typeof(Owner)).GetMember(nameof(Owner.Null)));
        writer.WriteValue(ValueList(schema, "ignored"));
        writer.WriteEndMember();
        writer.WriteEndObject();
        Require(handled == 1 && ((Owner)writer.Result).Null == null, "Deferred result bypassed assignment hook.");
    }

    public static void LoaderFailure()
    {
        var schema = new XamlSchemaContext();
        var writer = Start(schema, nameof(Owner.Throwing));
        writer.WriteValue(ValueList(schema, "ignored"));
        try { writer.WriteEndMember(); throw new InvalidOperationException("Loader failure swallowed."); }
        catch (XamlObjectWriterException error) { Require(error.InnerException is FormatException, "Loader failure cause lost."); }
        writer.Clear();
        writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
        writer.WriteEndObject();
        Require(writer.Result is Leaf, "Failed capture poisoned Clear.");
        writer.Close();
    }

    public static void ClearCapture()
    {
        var schema = new XamlSchemaContext();
        using var writer = Start(schema, nameof(Owner.Content));
        writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
        writer.Clear();
        writer.WriteStartObject(schema.GetXamlType(typeof(Owner)));
        writer.WriteStartMember(schema.GetXamlType(typeof(Owner)).GetMember(nameof(Owner.Content)));
        writer.WriteValue(ValueList(schema, "new"));
        writer.WriteEndMember();
        writer.WriteEndObject();
        Require(((Content)((Owner)writer.Result).Content!).Values.Single() as string == "new", "Clear retained captured nodes.");
    }

    public static XamlObjectWriter Start(XamlSchemaContext schema, string name)
    {
        var writer = new XamlObjectWriter(schema);
        writer.WriteStartObject(schema.GetXamlType(typeof(Owner)));
        writer.WriteStartMember(schema.GetXamlType(typeof(Owner)).GetMember(name));
        return writer;
    }

    public static XamlNodeList ValueList(XamlSchemaContext schema, object? value)
    {
        var list = new XamlNodeList(schema);
        list.Writer.WriteValue(value);
        list.Writer.Close();
        return list;
    }

    public static void CloseCompleted()
    {
        var schema = new XamlSchemaContext();
        var writer = Start(schema, nameof(Owner.Content));
        writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
        writer.WriteEndObject();
        writer.Close();
        Require(((Content)((Owner)writer.Result).Content!).Replay() is Leaf, "Close did not finish a completed deferred subtree.");
        writer.Close();
    }

    public static void Nested()
    {
        var schema = new XamlSchemaContext();
        using var writer = Start(schema, nameof(Owner.Content));
        writer.WriteStartObject(schema.GetXamlType(typeof(Owner)));
        writer.WriteStartMember(schema.GetXamlType(typeof(Owner)).GetMember(nameof(Owner.Content)));
        writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        var first = (Content)((Owner)writer.Result).Content!;
        var second = (Content)((Owner)first.Replay()).Content!;
        Require(second.Replay() is Leaf, "Nested deferred content was not replayable.");
    }

    public static void RetainedReader()
    {
        var schema = new XamlSchemaContext();
        using var writer = Start(schema, nameof(Owner.Reader));
        writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        using var reader = (XamlReader)((Owner)writer.Result).Reader!;
        Require(reader.Read() && reader.NodeType == XamlNodeType.StartObject, "Loader could not retain reader.");
    }

    public static void Malformed(int mode)
    {
        var schema = new XamlSchemaContext();
        var writer = Start(schema, nameof(Owner.Content));
        Action operation;
        switch (mode)
        {
            case 0: operation = writer.WriteEndMember; break;
            case 1: operation = writer.WriteEndObject; break;
            case 2:
                writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
                operation = writer.WriteEndMember;
                break;
            case 3:
                writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
                operation = writer.Close;
                break;
            case 4:
                writer.WriteStartObject(schema.GetXamlType(typeof(Leaf)));
                writer.WriteEndObject();
                operation = () => writer.WriteValue("second");
                break;
            default:
                writer.WriteValue("scalar");
                writer.WriteEndMember();
                operation = writer.WriteEndObject;
                break;
        }
        try { operation(); throw new InvalidOperationException("Malformed deferred tree accepted."); }
        catch (XamlException) { }
        if (mode != 3) writer.Clear();
        writer.Close();
    }

    public static void LoaderConstruction(bool missing)
    {
        var schema = new XamlSchemaContext();
        var writer = new XamlObjectWriter(schema);
        writer.WriteStartObject(schema.GetXamlType(typeof(Owner)));
        writer.WriteStartMember(new CustomMember(schema, missing));
        writer.WriteValue(ValueList(schema, "anything"));
        try { writer.WriteEndMember(); throw new InvalidOperationException("Invalid loader accepted."); }
        catch (XamlException) { }
        writer.Clear();
        writer.Close();
    }

    public static void RetryFailure()
    {
        RetryLoader.Attempts = 0;
        var schema = new XamlSchemaContext();
        using var writer = Start(schema, nameof(Owner.Retry));
        writer.WriteValue(ValueList(schema, "retry"));
        try { writer.WriteEndMember(); throw new InvalidOperationException("Expected loader failure."); }
        catch (XamlException error) { Require(ReferenceEquals(error, RetryLoader.Error), "XamlException was wrapped."); }
        Require(((IXamlIndexingReader)RetryLoader.Reader!).CurrentIndex == -1, "Failed loader reader was not rewound.");
        writer.WriteEndMember();
        Require(writer.Result == null, "Deferred member published a premature root result.");
        writer.WriteEndObject();
        Require((string)((Owner)writer.Result!).Retry! == "retry" && RetryLoader.Attempts == 2, "Loader retry failed.");
    }
}

public sealed class Owner
{
    public object? Snapshot { get; set; }
    [XamlDeferLoad(typeof(CaptureLoader), typeof(Leaf))] public object? Content { get; set; }
    public Content? Typed { get; set; }
    [XamlDeferLoad(typeof(NullLoader), typeof(Leaf))] public object? Null { get; set; }
    [XamlDeferLoad(typeof(ThrowLoader), typeof(Leaf))] public object? Throwing { get; set; }
    [XamlDeferLoad(typeof(ReaderLoader), typeof(Leaf))] public object? Reader { get; set; }
    [XamlDeferLoad(typeof(RetryLoader), typeof(Leaf))] public object? Retry { get; set; }
}

public sealed class Leaf
{
    public static int Constructions;
    public Leaf() { Constructions++; }
    public string? Text { get; set; }
    public string? Resolved { get; set; }
    public object? Snapshot { get; set; }
    public List<Leaf> Children { get; } = new();
}

[XamlDeferLoad(typeof(CaptureLoader), typeof(Leaf))]
public sealed class Content
{
    public XamlNodeList Buffer = null!;
    public IXamlObjectWriterFactory Factory = null!;
    public XamlObjectWriterSettings Settings = null!;
    public object? Target;
    public object? Destination;
    public XamlSchemaContext? Schema;
    public Uri? BaseUri;
    public string? OuterNamespace;
    public bool SawLine;
    public List<string> Nodes = new();
    public List<object?> Values = new();
    public object Replay()
    {
        using var reader = Buffer.GetReader();
        using var writer = Factory.GetXamlObjectWriter(Settings);
        while (reader.Read()) writer.WriteNode(reader);
        return writer.Result;
    }
}

public sealed class CaptureLoader : XamlDeferringLoader
{
    public override object Load(XamlReader reader, IServiceProvider serviceProvider)
    {
        var target = (IProvideValueTarget)serviceProvider.GetService(typeof(IProvideValueTarget))!;
        var factory = (IXamlObjectWriterFactory)serviceProvider.GetService(typeof(IXamlObjectWriterFactory))!;
        var content = new Content
        {
            Buffer = new XamlNodeList(reader.SchemaContext), Factory = factory, Settings = factory.GetParentSettings(),
            Target = target.TargetObject, Destination = target.TargetProperty,
            Schema = ((IXamlSchemaContextProvider)serviceProvider.GetService(typeof(IXamlSchemaContextProvider))!).SchemaContext,
            BaseUri = ((IUriContext)serviceProvider.GetService(typeof(IUriContext))!).BaseUri,
            OuterNamespace = ((IXamlNamespaceResolver)serviceProvider.GetService(typeof(IXamlNamespaceResolver))!).GetNamespace("p")
        };
        while (reader.Read())
        {
            content.Nodes.Add(reader.NodeType + (reader.NodeType == XamlNodeType.NamespaceDeclaration ? ":" + reader.Namespace.Prefix + "=" + reader.Namespace.Namespace : ""));
            if (reader.NodeType == XamlNodeType.Value) content.Values.Add(reader.Value);
            if (reader is IXamlLineInfo line && line.HasLineInfo && line.LineNumber == 17) content.SawLine = true;
            content.Buffer.Writer.WriteNode(reader);
        }
        content.Buffer.Writer.Close();
        return content;
    }
    public override XamlReader Save(object value, IServiceProvider serviceProvider) => ((Content)value).Buffer.GetReader();
}

public sealed class NullLoader : XamlDeferringLoader
{
    public override object Load(XamlReader reader, IServiceProvider serviceProvider) => null!;
    public override XamlReader Save(object value, IServiceProvider serviceProvider) => new XamlNodeList(new XamlSchemaContext()).GetReader();
}

public sealed class ThrowLoader : XamlDeferringLoader
{
    public override object Load(XamlReader reader, IServiceProvider serviceProvider) => throw new FormatException("loader failure");
    public override XamlReader Save(object value, IServiceProvider serviceProvider) => throw new NotSupportedException();
}

public sealed class ReaderLoader : XamlDeferringLoader
{
    public override object Load(XamlReader reader, IServiceProvider serviceProvider) => reader;
    public override XamlReader Save(object value, IServiceProvider serviceProvider) => (XamlReader)value;
}

public sealed class FactorySnapshotExtension : MarkupExtension
{
    public IXamlObjectWriterFactory First = null!;
    public IXamlObjectWriterFactory Second = null!;
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        First = (IXamlObjectWriterFactory)serviceProvider.GetService(typeof(IXamlObjectWriterFactory))!;
        var context = (IUriContext)serviceProvider.GetService(typeof(IUriContext))!;
        context.BaseUri = new Uri("https://example.test/changed.xaml");
        Second = (IXamlObjectWriterFactory)serviceProvider.GetService(typeof(IXamlObjectWriterFactory))!;
        return this;
    }
}

public sealed class UriSnapshotExtension : MarkupExtension
{
    public Uri? BaseUri;
    public Uri? SourceBamlUri;
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        BaseUri = ((IUriContext)serviceProvider.GetService(typeof(IUriContext))!).BaseUri;
        SourceBamlUri = ((IXamlObjectWriterFactory)serviceProvider.GetService(typeof(IXamlObjectWriterFactory))!).GetParentSettings().SourceBamlUri;
        return this;
    }
}

public sealed class NamespaceExtension : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) =>
        ((IXamlNamespaceResolver)serviceProvider.GetService(typeof(IXamlNamespaceResolver))!).GetNamespace("q");
}

public sealed class CustomMember : XamlMember
{
    private readonly bool _missing;
    public CustomMember(XamlSchemaContext schema, bool missing) : base(typeof(Owner).GetProperty(nameof(Owner.Content))!, schema) { _missing = missing; }
    protected override System.Xaml.Schema.XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader() =>
        _missing ? new(null!, null!, "missing") : new(typeof(string), null!);
}

public sealed class RetryLoader : XamlDeferringLoader
{
    public static int Attempts;
    public static XamlReader? Reader;
    public static readonly XamlException Error = new("retry failure");
    public override object Load(XamlReader reader, IServiceProvider serviceProvider)
    {
        Reader = reader;
        CaptureCalls.Require(reader.Read(), "Missing retry payload.");
        if (++Attempts == 1) throw Error;
        return reader.Value;
    }
    public override XamlReader Save(object value, IServiceProvider serviceProvider) => CaptureCalls.ValueList(new XamlSchemaContext(), value).GetReader();
}
