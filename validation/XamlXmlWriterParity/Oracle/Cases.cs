using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Xaml;
using System.Xml;
using System.Windows.Markup;

namespace XamlXmlWriterParityV105;

public class PortableRecord
{
    public string? Name { get; set; }
    public object? Child { get; set; }
    public int Count { get; set; }
    public List<string> Items { get; } = new();
}
public sealed class TypeProbe : XamlType
{
    public readonly List<string> Calls = new();
    public bool Fail;
    public TypeProbe(XamlSchemaContext schema) : base("urn:portable", "Probed", null!, schema) { }
    public override IList<string> GetXamlNamespaces() { Calls.Add("GetXamlNamespaces"); if (Fail) throw new CallbackFailure("type-namespaces"); return base.GetXamlNamespaces(); }
}
public sealed class CallbackFailure : Exception { public CallbackFailure(string message) : base(message) { } }
public sealed class ValueProbe
{
    public static int Calls;
    public override string ToString() { Calls++; return "probe-value"; }
}
public sealed class SchemaProbe : XamlSchemaContext
{
    public readonly List<string> Calls = new();
    public bool Fail;
    public override string GetPreferredPrefix(string xmlns) { Calls.Add(xmlns); if (Fail) throw new CallbackFailure("schema-prefix"); return xmlns == "urn:portable" ? "p" : base.GetPreferredPrefix(xmlns); }
}
internal sealed class TextProbe : StringWriter
{
    public readonly List<string> Calls = new();
    public bool Closed;
    public override void Flush() { Calls.Add("Flush"); base.Flush(); }
    protected override void Dispose(bool disposing) { Calls.Add("Dispose:" + disposing); Closed = true; base.Dispose(disposing); }
}
internal sealed class StreamProbe : MemoryStream
{
    public readonly List<string> Calls = new();
    public bool Closed;
    public override void Flush() { Calls.Add("Flush"); base.Flush(); }
    protected override void Dispose(bool disposing) { Calls.Add("Dispose:" + disposing); Closed = true; base.Dispose(disposing); }
}
internal sealed class WriterProbe : XamlXmlWriter
{
    public WriterProbe(TextWriter output, XamlSchemaContext schema, XamlXmlWriterSettings settings) : base(output, schema, settings) { }
    public bool Disposed => IsDisposed;
    public void DisposeProbe(bool disposing) => base.Dispose(disposing);
}
internal sealed class XmlProbe : XmlWriter
{
    readonly XmlWriter inner;
    public readonly List<string> Calls = new();
    public string? ThrowOn;
    public XmlProbe(XmlWriter inner) => this.inner = inner;
    void Call(string method, params string?[] args) { Calls.Add(method + "(" + string.Join("|", args.Select(a => a ?? "<null>")) + ")"); if (ThrowOn == method) throw new CallbackFailure("xml-" + method); }
    public override WriteState WriteState { get { Call("WriteState"); return inner.WriteState; } }
    public override XmlWriterSettings? Settings { get { Call("Settings"); return inner.Settings; } }
    public override string? LookupPrefix(string ns) { Call("LookupPrefix", ns); return inner.LookupPrefix(ns); }
    public override void Flush() { Call("Flush"); inner.Flush(); }
    public override void Close() { Call("Close"); inner.Close(); }
    public override void WriteStartDocument() { Call("WriteStartDocument"); inner.WriteStartDocument(); }
    public override void WriteStartDocument(bool standalone) { Call("WriteStartDocument", standalone.ToString()); inner.WriteStartDocument(standalone); }
    public override void WriteEndDocument() { Call("WriteEndDocument"); inner.WriteEndDocument(); }
    public override void WriteDocType(string name, string? pubid, string? sysid, string? subset) { Call("WriteDocType", name, pubid, sysid, subset); inner.WriteDocType(name, pubid, sysid, subset); }
    public override void WriteStartElement(string? prefix, string localName, string? ns) { Call("WriteStartElement", prefix, localName, ns); inner.WriteStartElement(prefix, localName, ns); }
    public override void WriteEndElement() { Call("WriteEndElement"); inner.WriteEndElement(); }
    public override void WriteFullEndElement() { Call("WriteFullEndElement"); inner.WriteFullEndElement(); }
    public override void WriteStartAttribute(string? prefix, string localName, string? ns) { Call("WriteStartAttribute", prefix, localName, ns); inner.WriteStartAttribute(prefix, localName, ns); }
    public override void WriteEndAttribute() { Call("WriteEndAttribute"); inner.WriteEndAttribute(); }
    public override void WriteCData(string? text) { Call("WriteCData", text); inner.WriteCData(text); }
    public override void WriteComment(string? text) { Call("WriteComment", text); inner.WriteComment(text); }
    public override void WriteProcessingInstruction(string name, string? text) { Call("WriteProcessingInstruction", name, text); inner.WriteProcessingInstruction(name, text); }
    public override void WriteEntityRef(string name) { Call("WriteEntityRef", name); inner.WriteEntityRef(name); }
    public override void WriteCharEntity(char ch) { Call("WriteCharEntity", ch.ToString()); inner.WriteCharEntity(ch); }
    public override void WriteWhitespace(string? ws) { Call("WriteWhitespace", ws); inner.WriteWhitespace(ws); }
    public override void WriteString(string? text) { Call("WriteString", text); inner.WriteString(text); }
    public override void WriteSurrogateCharEntity(char lowChar, char highChar) { Call("WriteSurrogateCharEntity", lowChar.ToString(), highChar.ToString()); inner.WriteSurrogateCharEntity(lowChar, highChar); }
    public override void WriteChars(char[] buffer, int index, int count) { Call("WriteChars", new string(buffer,index,count)); inner.WriteChars(buffer,index,count); }
    public override void WriteRaw(char[] buffer, int index, int count) { Call("WriteRaw", new string(buffer,index,count)); inner.WriteRaw(buffer,index,count); }
    public override void WriteRaw(string data) { Call("WriteRaw", data); inner.WriteRaw(data); }
    public override void WriteBase64(byte[] buffer, int index, int count) { Call("WriteBase64", Convert.ToBase64String(buffer,index,count)); inner.WriteBase64(buffer,index,count); }
}

public static partial class Program
{
    sealed class Session
    {
        public readonly XamlSchemaContext Schema;
        public readonly XamlXmlWriter Writer;
        public readonly TextProbe Text = new();
        public readonly StreamProbe Stream = new();
        public readonly XmlProbe? Xml;
        public readonly List<object> Steps = new();
        public Session(string target, XamlXmlWriterSettings? settings, XamlSchemaContext? schema = null)
        {
            Schema = schema ?? new XamlSchemaContext();
            if (target == "stream") Writer = new XamlXmlWriter(Stream, Schema, settings!);
            else if (target == "xml") { Xml = new XmlProbe(XmlWriter.Create(Text, new XmlWriterSettings { OmitXmlDeclaration = true })); Writer = new XamlXmlWriter(Xml, Schema, settings!); }
            else if (target == "probe") Writer = new WriterProbe(Text, Schema, settings!);
            else Writer = new XamlXmlWriter(Text, Schema, settings!);
        }
        public string Output => Stream.ToArray().Length == 0 ? Text.ToString() : Encoding.UTF8.GetString(Stream.ToArray());
        public void Do(string op, Action action, object? input = null) { object? error = null; try { action(); } catch (Exception e) { error = Error(e); } Steps.Add(new { Op = op, Input = input, Error = error, Output, Text.Closed, StreamClosed = Stream.Closed, Disposed = Writer is WriterProbe p ? (bool?)p.Disposed : null }); }
        public void Observe(string op, Func<object?> get) { object? value = null; object? error = null; try { value = get(); } catch (Exception e) { error = Error(e); } Steps.Add(new { Op = op, Result = value, Error = error, Output }); }
        public void Start(Type? type = null) => Do("StartObject:" + (type?.FullName ?? "PortableRecord"), () => Writer.WriteStartObject(Schema.GetXamlType(type ?? typeof(PortableRecord))));
        public void Member(string name) => Do("StartMember:" + name, () => Writer.WriteStartMember(Schema.GetXamlType(typeof(PortableRecord)).GetMember(name)));
        public void Value(object? value) => Do("Value:" + (value is null ? "null" : value.GetType().FullName + ":" + (value is ValueProbe ? "probe" : Convert.ToString(value, CultureInfo.InvariantCulture))), () => Writer.WriteValue(value!), new { Type = value?.GetType().FullName, Value = value is ValueProbe ? null : value });
        public void EndMember() => Do("EndMember", Writer.WriteEndMember);
        public void EndObject() => Do("EndObject", Writer.WriteEndObject);
        public void Ns(string ns, string prefix) => Do("Namespace:" + prefix + "=" + ns, () => Writer.WriteNamespace(new NamespaceDeclaration(ns, prefix)));
    }
    public static void Collect(string output)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var rows = new List<object>();
        void Run(string id, Action<Session> act, bool assume = false, bool close = false, string target = "text", XamlSchemaContext? schema = null, bool nullSettings = false)
        {
            Session? s = null; object? error = null;
            try { s = new Session(target, nullSettings ? null : new() { AssumeValidInput = assume, CloseOutput = close }, schema); act(s); }
            catch (Exception e) { error = Error(e); }
            if (s is not null) s.Do("Cleanup.Close", s.Writer.Close);
            rows.Add(new { Id = id, Target = target, AssumeValidInput = assume, CloseOutput = close, NullSettings = nullSettings, Error = error, Steps = s?.Steps, Output = s?.Output, TextCallbacks = s?.Text.Calls, StreamCallbacks = s?.Stream.Calls, XmlCallbacks = s?.Xml?.Calls, SchemaCallbacks = (schema as SchemaProbe)?.Calls });
        }
        var schema = new XamlSchemaContext();
        void Ctor(string id, Func<XamlXmlWriter> ctor)
        {
            object? error = null; object? result = null; try { var w = ctor(); result = new { SchemaIdentity = ReferenceEquals(schema, w.SchemaContext), w.Settings.AssumeValidInput, w.Settings.CloseOutput }; w.Close(); } catch (Exception e) { error = Error(e); }
            rows.Add(new { Id = id, Result = result, Error = error });
        }
        foreach (bool settings in new[] { false, true })
        {
            Ctor("ctor.text.nullOutput." + settings, () => settings ? new XamlXmlWriter((TextWriter)null!, schema, null!) : new XamlXmlWriter((TextWriter)null!, schema));
            Ctor("ctor.stream.nullOutput." + settings, () => settings ? new XamlXmlWriter((Stream)null!, schema, null!) : new XamlXmlWriter((Stream)null!, schema));
            Ctor("ctor.xml.nullOutput." + settings, () => settings ? new XamlXmlWriter((XmlWriter)null!, schema, null!) : new XamlXmlWriter((XmlWriter)null!, schema));
            Ctor("ctor.text.nullSchema." + settings, () => settings ? new XamlXmlWriter(new StringWriter(), null!, null!) : new XamlXmlWriter(new StringWriter(), null!));
            Ctor("ctor.stream.nullSchema." + settings, () => settings ? new XamlXmlWriter(new MemoryStream(), null!, null!) : new XamlXmlWriter(new MemoryStream(), null!));
            Ctor("ctor.xml.nullSchema." + settings, () => settings ? new XamlXmlWriter(XmlWriter.Create(new StringWriter()), null!, null!) : new XamlXmlWriter(XmlWriter.Create(new StringWriter()), null!));
            Ctor("ctor.text.bothNull." + settings, () => settings ? new XamlXmlWriter((TextWriter)null!, null!, null!) : new XamlXmlWriter((TextWriter)null!, null!));
        }

        Ctor("ctor.text.valid.two", () => new XamlXmlWriter(new StringWriter(), schema));
        Ctor("ctor.stream.valid.two", () => new XamlXmlWriter(new MemoryStream(), schema));
        Ctor("ctor.xml.valid.two", () => new XamlXmlWriter(XmlWriter.Create(new StringWriter()), schema));
        Ctor("ctor.text.valid.three", () => new XamlXmlWriter(new StringWriter(), schema, new()));
        Ctor("ctor.stream.valid.three", () => new XamlXmlWriter(new MemoryStream(), schema, new()));
        Ctor("ctor.xml.valid.three", () => new XamlXmlWriter(XmlWriter.Create(new StringWriter()), schema, new()));
        foreach (var target in new[] { "text", "stream", "xml" }) foreach (bool close in new[] { false, true })
        {
            Run("ownership.empty." + target + "." + close, s => s.Do("Flush", s.Writer.Flush), close: close, target: target);
            Run("ownership.complete." + target + "." + close, s => { s.Start(); s.EndObject(); s.Do("Flush", s.Writer.Flush); s.Do("Close", s.Writer.Close); s.Do("Close.again", s.Writer.Close); s.Do("Flush.afterClose", s.Writer.Flush); s.Observe("Properties.afterClose", () => new { SchemaIdentity = ReferenceEquals(s.Schema, s.Writer.SchemaContext), s.Writer.Settings.CloseOutput, s.Writer.Settings.AssumeValidInput }); s.Do("Start.afterClose", () => s.Writer.WriteStartObject(XamlLanguage.String)); }, close: close, target: target);
            Run("ownership.incomplete." + target + "." + close, s => { s.Start(); s.Member("Name"); s.Value("unfinished"); }, close: close, target: target);
        }
        Run("settings.null", s => { s.Start(); s.EndObject(); }, nullSettings: true);
        Run("settings.snapshot", s => { var a = s.Writer.Settings; a.CloseOutput = true; a.AssumeValidInput = true; s.Observe("Settings.identity", () => new { SameInstance = ReferenceEquals(a, s.Writer.Settings), s.Writer.Settings.CloseOutput, s.Writer.Settings.AssumeValidInput }); s.Start(); s.EndObject(); });
        var sourceSettings = new XamlXmlWriterSettings();
        Ctor("settings.inputMutation", () => { var w = new XamlXmlWriter(new StringWriter(), schema, sourceSettings); sourceSettings.CloseOutput = true; sourceSettings.AssumeValidInput = true; return w; });
        Run("protected.disposeFalse", s => { s.Start(); s.Do("Dispose(false)", () => ((WriterProbe)s.Writer).DisposeProbe(false)); s.Do("Flush", s.Writer.Flush); s.EndObject(); }, target: "probe");
        Run("protected.disposeTrue", s => { s.Start(); s.Do("Dispose(true)", () => ((WriterProbe)s.Writer).DisposeProbe(true)); s.EndObject(); }, target: "probe");
        foreach (var v in new object?[] { null, "", "simple", " a  b\n\t", "{Binding Path=X}", "a<&\"'\r\nb", 42, true, 1.25, new ValueProbe() })
            Run("initialization." + (v?.GetType().Name ?? "null") + "." + (v is string str ? Array.IndexOf(new[] { "", "simple", " a  b\n\t", "{Binding Path=X}", "a<&\"'\r\nb" }, str).ToString() : "value"), s => { s.Start(typeof(string)); s.Do("StartMember:Initialization", () => s.Writer.WriteStartMember(XamlLanguage.Initialization)); s.Value(v); s.EndMember(); s.EndObject(); });
        Run("member.scalarOrder", s => { s.Start(); s.Member("Name"); s.Value("first"); s.EndMember(); s.Member("Count"); s.Value("2"); s.EndMember(); s.EndObject(); });
        Run("member.objectThenScalar", s => { s.Start(); s.Member("Child"); s.Start(); s.EndObject(); s.EndMember(); s.Member("Name"); s.Value("after"); s.EndMember(); s.EndObject(); });
        Run("member.nullObject", s => { s.Start(); s.Member("Child"); s.Do("StartObject:Null", () => s.Writer.WriteStartObject(XamlLanguage.Null)); s.EndObject(); s.EndMember(); s.EndObject(); });
        Run("member.markupExtension", s => { s.Start(); s.Member("Child"); s.Start(typeof(NullExtension)); s.EndObject(); s.EndMember(); s.EndObject(); });
        Run("member.collectionGetObject", s => { s.Start(); s.Member("Items"); s.Do("GetObject", s.Writer.WriteGetObject); s.Do("StartMember:Items", () => s.Writer.WriteStartMember(XamlLanguage.Items)); s.Start(typeof(string)); s.Do("StartMember:Initialization", () => s.Writer.WriteStartMember(XamlLanguage.Initialization)); s.Value("one"); s.EndMember(); s.EndObject(); s.EndMember(); s.EndObject(); s.EndMember(); s.EndObject(); });
        Run("type.generic", s => { s.Start(typeof(List<string>)); s.EndObject(); });
        Run("type.unknown", s => { s.Do("StartObject:Unknown", () => s.Writer.WriteStartObject(new XamlType("urn:portable", "Widget", null!, s.Schema))); s.Do("StartMember:Unknown", () => s.Writer.WriteStartMember(new XamlMember("Text", new XamlType("urn:portable", "Widget", null!, s.Schema), false))); s.Value("unknown"); s.EndMember(); s.EndObject(); });
        foreach (bool assume in new[] { false, true })
        {
            Run("duplicate.member." + assume, s => { s.Start(); for (int i = 0; i < 2; i++) { s.Member("Name"); s.Value("value" + i); s.EndMember(); } s.EndObject(); }, assume);
            Run("duplicate.namespaceSame." + assume, s => { s.Ns("urn:portable", "p"); s.Ns("urn:portable", "p"); s.Start(); s.EndObject(); }, assume);
            Run("duplicate.namespaceConflict." + assume, s => { s.Ns("urn:one", "p"); s.Ns("urn:two", "p"); s.Start(); s.EndObject(); }, assume);
            foreach (string state in new[] { "initial", "namespace", "object", "member", "value", "complete", "closed" })
            foreach (string op in new[] { "StartObject", "GetObject", "EndObject", "StartMember", "EndMember", "Value", "Namespace", "NullType", "NullMember", "NullNamespace", "Flush" })
                Run("transition." + assume + "." + state + "." + op, s => {
                    if (state == "namespace") s.Ns("urn:seed", "seed");
                    if (state is "object" or "member" or "value" or "complete") s.Start();
                    if (state is "member" or "value") s.Member("Name");
                    if (state == "value") s.Value("seed");
                    if (state == "complete") s.EndObject();
                    if (state == "closed") s.Do("Close", s.Writer.Close);
                    s.Do("Candidate:" + op, () => { switch (op) { case "StartObject": s.Writer.WriteStartObject(XamlLanguage.String); break; case "GetObject": s.Writer.WriteGetObject(); break; case "EndObject": s.Writer.WriteEndObject(); break; case "StartMember": s.Writer.WriteStartMember(s.Schema.GetXamlType(typeof(PortableRecord)).GetMember("Name")); break; case "EndMember": s.Writer.WriteEndMember(); break; case "Value": s.Writer.WriteValue("candidate"); break; case "Namespace": s.Writer.WriteNamespace(new NamespaceDeclaration("urn:new", "n")); break; case "NullType": s.Writer.WriteStartObject(null!); break; case "NullMember": s.Writer.WriteStartMember(null!); break; case "NullNamespace": s.Writer.WriteNamespace(null!); break; case "Flush": s.Writer.Flush(); break; } });
                }, assume);
        }
        foreach (var pair in new[] { ("urn:portable", ""), ("urn:portable", "p"), ("urn:portable", "xml"), ("urn:portable", "xmlns"), ("urn:portable", "a:b"), ("", "p"), ("http://www.w3.org/XML/1998/namespace", "xml") })
            Run("prefix." + pair.Item2 + "." + pair.Item1, s => { s.Ns(pair.Item1, pair.Item2); s.Do("StartObject:Unknown", () => s.Writer.WriteStartObject(new XamlType("urn:portable", "Widget", null!, s.Schema))); s.EndObject(); });
        Run("member.attributeEscaping", s => { s.Start(); s.Member("Name"); s.Value("{Binding}<>&\"'\t\n\r"); s.EndMember(); s.EndObject(); });
        Run("member.empty", s => { s.Start(); s.Member("Name"); s.EndMember(); s.EndObject(); });
        Run("member.multipleValues", s => { s.Start(); s.Member("Name"); s.Value("one"); s.Value("two"); s.EndMember(); s.EndObject(); });
        Run("member.nullValue", s => { s.Start(); s.Member("Name"); s.Value(null); s.EndMember(); s.EndObject(); });
        Run("directive.name", s => { s.Start(); s.Do("StartMember:Name", () => s.Writer.WriteStartMember(XamlLanguage.Name)); s.Value("named"); s.EndMember(); s.EndObject(); });
        Run("namespace.nestedShadow", s => { s.Ns("urn:outer", "p"); s.Start(); s.Member("Child"); s.Ns("urn:inner", "p"); s.Do("StartObject:Unknown", () => s.Writer.WriteStartObject(new XamlType("urn:inner", "Child", null!, s.Schema))); s.EndObject(); s.EndMember(); s.EndObject(); });
        Run("namespace.sorting", s => { s.Ns("urn:z", "z"); s.Ns("urn:a", "a"); s.Ns("urn:def", ""); s.Ns("urn:b", "b"); s.Do("StartObject:Unknown", () => s.Writer.WriteStartObject(new XamlType("urn:def", "Root", null!, s.Schema))); s.EndObject(); });
        foreach (bool fail in new[] { false, true })
        {
            var sp = new SchemaProbe { Fail = fail };
            Run("callback.schemaPrefix." + fail, s => { s.Start(); s.Member("Child"); s.Do("StartObject:Unknown", () => s.Writer.WriteStartObject(new XamlType("urn:portable", "Widget", null!, s.Schema))); s.EndObject(); s.EndMember(); s.EndObject(); }, schema: sp);
        }
        foreach (bool fail in new[] { false, true })
            Run("callback.typeNamespaces." + fail, s => { var t = new TypeProbe(s.Schema) { Fail = fail }; s.Do("StartObject:TypeProbe", () => s.Writer.WriteStartObject(t)); s.EndObject(); s.Observe("TypeCallbacks", () => t.Calls.ToArray()); });
        var collision = new SchemaProbe();
        Run("prefix.preferredCollision", s => { s.Ns("urn:occupied", "p"); s.Start(); s.Member("Child"); s.Do("StartObject:Unknown", () => s.Writer.WriteStartObject(new XamlType("urn:portable", "Widget", null!, s.Schema))); s.EndObject(); s.EndMember(); s.EndObject(); }, schema: collision);
        Run("dispose.explicitInterface", s => { s.Start(); s.EndObject(); s.Do("IDisposable.Dispose", () => ((IDisposable)s.Writer).Dispose()); s.Do("Flush", s.Writer.Flush); s.Do("IDisposable.Dispose.again", () => ((IDisposable)s.Writer).Dispose()); });
        foreach (string? fail in new string?[] { null, "WriteStartElement", "WriteStartAttribute", "WriteString", "Flush", "Close" })
            Run("callback.xml." + (fail ?? "none"), s => { s.Xml!.ThrowOn = fail; s.Start(); s.Member("Name"); s.Value("callback"); s.EndMember(); s.EndObject(); s.Do("Flush", s.Writer.Flush); }, target: "xml", close: true);
        Save(output, new { Format = "XamlXmlWriterParityV105.public-api.v1", Culture = CultureInfo.CurrentCulture.Name, UICulture = CultureInfo.CurrentUICulture.Name, ReadyToRun = Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"), Caller = Identity(Assembly.GetExecutingAssembly()), Runtime = new[] { typeof(XamlXmlWriter).Assembly, System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "WindowsBase.dll")), typeof(object).Assembly, typeof(XmlWriter).Assembly }.Select(Identity).ToArray(), RuntimePublicMetadata = Metadata(typeof(XamlXmlWriter)), ValueProbeToStringCalls = ValueProbe.Calls, RowCount = rows.Count, Rows = rows });
    }
}
