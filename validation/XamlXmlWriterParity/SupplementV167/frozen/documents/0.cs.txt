using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Xaml;
using System.Xml;
using System.Windows.Markup;

namespace XamlXmlWriterParityV167;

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
    sealed class ArgumentSchema : XamlSchemaContext
    {
        public readonly List<string> Calls = new();
        public override string GetPreferredPrefix(string ns)
        {
            Calls.Add(ns);
            return ns == "urn:v145:default-argument" ? "" : ns.StartsWith("urn:v145:", StringComparison.Ordinal) ? "a" : base.GetPreferredPrefix(ns);
        }
    }
    public static void Collect(string output)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        var rows = new List<object>();
        void Run(string id, Action<Session> act, string target = "text")
        {
            var schema = new ArgumentSchema();
            Session? s = null; object? error = null;
            try { s = new Session(target, new() { AssumeValidInput = false, CloseOutput = false }, schema); act(s); }
            catch (Exception e) { error = Error(e); }
            if (s is not null) s.Do("Cleanup.Close", s.Writer.Close);
            rows.Add(new { Id = id.StartsWith("v167.", StringComparison.Ordinal) ? id : "v145.generic." + id, Target = target, AssumeValidInput = false, CloseOutput = false, NullSettings = false, Error = error, Steps = s?.Steps, Output = s?.Output, TextCallbacks = s?.Text.Calls, StreamCallbacks = s?.Stream.Calls, XmlCallbacks = s?.Xml?.Calls, SchemaCallbacks = schema.Calls });
        }
        XamlType Named(Session s, string ns, string name) => new(ns, name, null!, s.Schema);
        void Generic(Session s, params XamlType[] arguments) => s.Do("StartObject:Envelope(" + string.Join(",", arguments.Select(t => t.PreferredXamlNamespace + ":" + t.Name)) + ")", () => s.Writer.WriteStartObject(new XamlType("urn:v145:envelope", "Envelope", arguments, s.Schema)));
        Run("known.string.unbound", s => { s.Start(typeof(List<string>)); s.EndObject(); });
        Run("known.string.xalias", s => { s.Ns(XamlLanguage.Xaml2006Namespace, "x"); s.Start(typeof(List<string>)); s.EndObject(); });
        Run("known.string.default", s => { s.Ns(XamlLanguage.Xaml2006Namespace, ""); s.Ns(s.Schema.GetXamlType(typeof(List<string>)).PreferredXamlNamespace, "g"); s.Start(typeof(List<string>)); s.EndObject(); });
        Run("known.dictionary.aliases", s => { s.Ns(XamlLanguage.Xaml2006Namespace, "lang"); s.Ns(s.Schema.GetXamlType(typeof(Dictionary<string,int>)).PreferredXamlNamespace, "g"); s.Start(typeof(Dictionary<string,int>)); s.EndObject(); });
        Run("same.default", s => { Generic(s, Named(s,"urn:v145:envelope","Leaf")); s.EndObject(); });
        Run("same.prefixed", s => { s.Ns("urn:v145:envelope", "g"); Generic(s, Named(s,"urn:v145:envelope","Leaf")); s.EndObject(); });
        Run("external.alias", s => { s.Ns("urn:v145:argument", "t"); Generic(s, Named(s,"urn:v145:argument","Leaf")); s.EndObject(); });
        Run("external.default", s => { s.Ns("urn:v145:argument", ""); s.Ns("urn:v145:envelope", "g"); Generic(s, Named(s,"urn:v145:argument","Leaf")); s.EndObject(); });
        Run("external.new.prefix", s => { Generic(s, Named(s,"urn:v145:argument","Leaf")); s.EndObject(); });
        Run("external.new.default", s => { s.Ns("urn:v145:envelope", "g"); Generic(s, Named(s,"urn:v145:default-argument","Leaf")); s.EndObject(); });
        Run("external.prefix.collision", s => { s.Ns("urn:v145:occupied", "a"); Generic(s, Named(s,"urn:v145:argument","Leaf")); s.EndObject(); });
        Run("external.default.collision", s => { Generic(s, Named(s,"urn:v145:default-argument","Leaf")); s.EndObject(); });
        Run("multiple.reused.prefix", s => { Generic(s, Named(s,"urn:v145:argument","Left"), Named(s,"urn:v145:argument","Right")); s.EndObject(); });
        Run("multiple.reused.default", s => { s.Ns("urn:v145:envelope", "g"); Generic(s, Named(s,"urn:v145:default-argument","Left"), Named(s,"urn:v145:default-argument","Right")); s.EndObject(); });
        Run("multiple.different.namespaces", s => { s.Ns("urn:v145:argument", "a"); Generic(s, Named(s,"urn:v145:argument","Left"), Named(s,"urn:v145:second","Right")); s.EndObject(); });
        Run("nested.inherited.alias", s => { s.Ns("urn:v145:argument", "t"); s.Start(); s.Member("Child"); Generic(s, Named(s,"urn:v145:argument","Leaf")); s.EndObject(); s.EndMember(); s.EndObject(); });
        Run("v167.generic.xalias.new.argument", s => { s.Ns(XamlLanguage.Xaml2006Namespace, "x"); s.Start(typeof(List<PortableRecord>)); s.EndObject(); });
        Run("v167.generic.xalias.dictionary.new.argument", s => {
            s.Ns(XamlLanguage.Xaml2006Namespace, "x");
            s.Start(typeof(Dictionary<string,PortableRecord>));
            s.EndObject();
        }, "xml");
        Run("v167.generic.xalias.nested.new.arguments", s => {
            s.Ns(XamlLanguage.Xaml2006Namespace, "x");
            s.Start(typeof(Dictionary<PortableRecord,List<PortableRecord>>));
            s.EndObject();
        }, "xml");
        Save(output, new { Format = "XamlXmlWriterParityV105.public-api.v1", Culture = CultureInfo.CurrentCulture.Name, UICulture = CultureInfo.CurrentUICulture.Name, ReadyToRun = Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"), Caller = Identity(Assembly.GetExecutingAssembly()), Runtime = new[] { typeof(XamlXmlWriter).Assembly, System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "WindowsBase.dll")), typeof(object).Assembly, typeof(XmlWriter).Assembly }.Select(Identity).ToArray(), RuntimePublicMetadata = Metadata(typeof(XamlXmlWriter)), ValueProbeToStringCalls = ValueProbe.Calls, RowCount = rows.Count, Rows = rows });
    }
}
