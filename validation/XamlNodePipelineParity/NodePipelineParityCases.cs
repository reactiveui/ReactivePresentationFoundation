using System.Xaml;

namespace Rpf.Xaml.NodePipelineParity;

// Public API calls only. No Microsoft method body extraction or product dependencies.
public static class NodePipelineParityCases
{
    public static Dictionary<string, object> Run()
    {
        var result = new Dictionary<string, object>();
        void Record(string key, Func<object> action) => result.Add(key, Safe(action));
        foreach (var kind in Enum.GetValues<XamlNodeType>().Concat(new[] { (XamlNodeType)128, (XamlNodeType)255 }))
        {
            Record("writer.node." + kind, () =>
            {
                var writer = new Writer(); var reader = new ProbeReader(kind);
                var outcome = Safe(() => { writer.WriteNode(reader); return true; });
                return new object[] { outcome, writer.Calls, reader.Calls, reader.ReadCalls };
            });
        }
        Record("writer.node.null", () => { new Writer().WriteNode(null); return true; });
        foreach (var kind in new[] { XamlNodeType.NamespaceDeclaration, XamlNodeType.StartObject, XamlNodeType.StartMember, XamlNodeType.Value })
        {
            Record("writer.node.null.payload." + kind, () => { var writer = new Writer(); writer.WriteNode(new ProbeReader(kind) { NullPayload = true }); return writer.Calls; });
            Record("writer.node.throw.payload." + kind, () => { var writer = new Writer(); var reader = new ProbeReader(kind) { ThrowPayload = true }; return new object[] { Safe(() => { writer.WriteNode(reader); return true; }), writer.Calls, reader.Calls }; });
        }
        Record("writer.node.throw.nodekind", () => { var reader = new ProbeReader(XamlNodeType.Value) { ThrowKind = true }; return new object[] { Safe(() => { new Writer().WriteNode(reader); return true; }), reader.Calls }; });
        Record("writer.dispose", () => { var w = new Writer(); w.Core(false); w.Close(); ((IDisposable)w).Dispose(); w.Close(); w.WriteNode(new ProbeReader(XamlNodeType.Value)); return new object[] { w.Disposed, w.Disposals, w.Calls }; });
        Record("writer.dispose.no.base", () => { var w = new Writer { CallBase = false }; w.Close(); return new object[] { w.Disposed, w.Disposals }; });
        Record("writer.dispose.throw", () => { var w = new Writer { ThrowDispose = true }; var error = Safe(() => { w.Close(); return true; }); w.ThrowDispose = false; w.Close(); return new object[] { error, w.Disposed, w.Disposals }; });
        Record("list.ctor.null", () => new XamlNodeList(null));
        Record("list.ctor.null.negative", () => new XamlNodeList(null, -1));
        Record("list.ctor.negative", () => new XamlNodeList(new XamlSchemaContext(), -1));
        Record("queue.ctor.null", () => new XamlNodeQueue(null));
        foreach (var size in new[] { 0, 1, 32 }) Record("list.capacity." + size, () => { var list = new XamlNodeList(new XamlSchemaContext(), size); WriteAll(list.Writer); list.Writer.Close(); return new object[] { list.Count, Drain(list.GetReader()) }; });
        Record("list.empty.open", () => { var context = new XamlSchemaContext(); var list = new XamlNodeList(context); return new object[] { list.Count, ReferenceEquals(list.Writer, list.Writer), ReferenceEquals(list.Writer.SchemaContext, context), Safe(() => list.GetReader()) }; });
        Record("list.empty.closed", () => { var l = new XamlNodeList(new XamlSchemaContext()); l.Writer.Close(); var a = l.GetReader(); var b = l.GetReader(); return new object[] { l.Count, ReferenceEquals(a,b), ReferenceEquals(a.SchemaContext,l.Writer.SchemaContext), Drain(a), Drain(b) }; });
        Record("list.ownership", () => { var l = FilledList(); var a = l.GetReader(); var b = l.GetReader(); a.Read(); a.Read(); b.Read(); a.Close(); return new object[] { Shape(a), Shape(b), Safe(() => a.Read()), b.Read(), Shape(b), l.Count, ReferenceEquals(l.Writer, l.Writer) }; });
        Record("list.clear.open", () => { var l = new XamlNodeList(new XamlSchemaContext()); l.Writer.WriteValue("old"); l.Clear(); l.Writer.WriteValue("new"); l.Writer.Close(); return new object[] { l.Count, Drain(l.GetReader()) }; });
        Record("list.clear.closed", () => { var l = FilledList(); var w = l.Writer; l.Clear(); return new object[] { l.Count, ReferenceEquals(w,l.Writer), Safe(() => { w.WriteValue("new"); return true; }), Safe(() => { w.Close(); return true; }), Safe(() => l.GetReader()) }; });
        Record("list.clear.reader", () => { var l = FilledList(); var r = l.GetReader(); r.Read(); l.Clear(); return new object[] { Shape(r), Safe(() => r.Read()), Safe(() => l.GetReader()) }; });
        Record("list.clear.rewrite.stale.reader", () => { var l = new XamlNodeList(new XamlSchemaContext()); l.Writer.WriteValue("old"); l.Writer.Close(); var r=l.GetReader(); l.Clear(); return new object[] { Safe(() => r.Read()), Safe(() => { l.Writer.WriteValue("new"); return true; }), Safe(() => { l.Writer.Close(); return true; }), Safe(() => r.Read()) }; });
        foreach (var mode in new[] { "list", "queue" })
        {
            Record(mode + ".all.nodes", () => { var p = Pipeline(mode); WriteAll(p.Writer); p.Writer.Close(); return Drain(p.Reader()); });
            Record(mode + ".null.nodes", () => { var p=Pipeline(mode); p.Writer.WriteNamespace(null); p.Writer.WriteStartObject(null); p.Writer.WriteStartMember(null); p.Writer.WriteValue(null); p.Writer.Close(); return Drain(p.Reader()); });
            Record(mode + ".invalid.order", () => { var p=Pipeline(mode); p.Writer.WriteEndObject(); p.Writer.WriteEndMember(); p.Writer.WriteGetObject(); p.Writer.WriteValue(7); p.Writer.Close(); return Drain(p.Reader()); });
            Record(mode + ".reference.identity", () => { var p=Pipeline(mode); var value=new object(); var type=XamlLanguage.String; var member=XamlLanguage.Initialization; var ns=new NamespaceDeclaration("urn:identity","id"); p.Writer.WriteValue(value); p.Writer.WriteStartObject(type); p.Writer.WriteStartMember(member); p.Writer.WriteNamespace(ns); p.Writer.Close(); var r=p.Reader(); r.Read(); var a=ReferenceEquals(r.Value,value); r.Read(); var b=ReferenceEquals(r.Type,type); r.Read(); var c=ReferenceEquals(r.Member,member); r.Read(); return new object[] { a,b,c,ReferenceEquals(r.Namespace,ns) }; });
            Record(mode + ".lineinfo", () => { var p=Pipeline(mode); var line=p.Writer as IXamlLineInfoConsumer; var states=new List<object> { line != null, line?.ShouldProvideLineInfo }; line?.SetLineInfo(12,34); p.Writer.WriteValue("a"); line?.SetLineInfo(0,0); line?.SetLineInfo(-1,-2); p.Writer.WriteValue("b"); p.Writer.Close(); states.Add(Drain(p.Reader())); return states; });
            Record(mode + ".lineinfo.only", () => { var p=Pipeline(mode); ((IXamlLineInfoConsumer)p.Writer).SetLineInfo(5,6); p.Writer.Close(); return Drain(p.Reader()); });
            Record(mode + ".reader.close", () => { var p=Pipeline(mode); WriteAll(p.Writer); p.Writer.Close(); var r=p.Reader(); r.Read(); r.Close(); r.Close(); return new object[] { Shape(r), Safe(() => r.Read()), Safe(() => { r.Skip(); return true; }), Shape(r) }; });
            Record(mode + ".writer.close.twice", () => { var p=Pipeline(mode); p.Writer.WriteValue("a"); p.Writer.Close(); p.Writer.Close(); ((IDisposable)p.Writer).Dispose(); return Drain(p.Reader()); });
            foreach (var node in new[] { "object", "get", "endObject", "member", "endMember", "value", "namespace", "line", "node.none", "node.value", "node.null" })
            {
                Record(mode + ".closed.write." + node, () => { var p=Pipeline(mode); p.Writer.Close(); return Safe(() => { WriteOne(p.Writer,node); return true; }); });
            }
        }
        Record("list.index.states", () => { var l=FilledList(); var r=l.GetReader(); var i=(IXamlIndexingReader)r; var states=new List<object> { i.Count,i.CurrentIndex,Shape(r) }; r.Read(); states.Add(i.CurrentIndex); i.CurrentIndex=2; states.Add(Shape(r)); states.Add(i.CurrentIndex); states.Add(r.Read()); states.Add(Shape(r)); i.CurrentIndex=-1; states.Add(Shape(r)); states.Add(r.Read()); states.Add(Shape(r)); return states; });
        foreach (var index in new[] { -3,-2,-1,0,7,8,9,100 }) Record("list.index.set."+index, () => { var l=FilledList(); var r=l.GetReader(); var i=(IXamlIndexingReader)r; return new object[] { i.Count, Safe(() => { i.CurrentIndex=index; return true; }), i.CurrentIndex, Shape(r), Safe(() => r.Read()), Shape(r) }; });
        Record("list.index.after.close", () => { var l=FilledList(); var r=l.GetReader(); r.Close(); var i=(IXamlIndexingReader)r; return new object[] { i.Count,i.CurrentIndex,Safe(() => { i.CurrentIndex=0; return true; }),Shape(r),Safe(() => r.Read()) }; });
        Record("list.index.lineinfo", () => { var l=new XamlNodeList(new XamlSchemaContext()); var c=(IXamlLineInfoConsumer)l.Writer; c.SetLineInfo(10,20); l.Writer.WriteValue("a"); c.SetLineInfo(30,40); l.Writer.WriteValue("b"); l.Writer.Close(); var r=l.GetReader(); var i=(IXamlIndexingReader)r; var states=new List<object>{ i.Count }; foreach(var n in new[]{0,1,2,3,-1,3,1}) { states.Add(Safe(() => { i.CurrentIndex=n; return true; })); states.Add(i.CurrentIndex); states.Add(Shape(r)); } return states; });
        Record("queue.empty.live", () => { var q=new XamlNodeQueue(new XamlSchemaContext()); var r=q.Reader; return new object[] { q.Count,q.IsEmpty,ReferenceEquals(r,q.Reader),ReferenceEquals(q.Writer,q.Writer),ReferenceEquals(r.SchemaContext,q.Writer.SchemaContext),Shape(r),r.Read(),Shape(r),q.Count,q.IsEmpty,r.Read() }; });
        Record("queue.counts", () => { var q=new XamlNodeQueue(new XamlSchemaContext()); var states=new List<object>{q.Count,q.IsEmpty}; q.Writer.WriteValue("a"); states.Add(q.Count); q.Writer.Close(); states.Add(q.Count); var r=q.Reader; states.Add(Shape(r)); states.Add(r.Read()); states.Add(Shape(r)); states.Add(q.Count); states.Add(q.IsEmpty); states.Add(r.Read()); states.Add(Shape(r)); states.Add(q.Count); states.Add(q.IsEmpty); q.Writer.Close(); states.Add(q.Count); return states; });
        Record("queue.append.after.empty.eof", () => { var q=new XamlNodeQueue(new XamlSchemaContext()); var r=q.Reader; r.Read(); q.Writer.WriteValue("late"); return new object[] { Shape(r),q.Count,r.Read(),Shape(r),q.Count,r.Read(),Shape(r) }; });
        Record("queue.interleave", () => { var q=new XamlNodeQueue(new XamlSchemaContext()); var r=q.Reader; q.Writer.WriteValue("a"); r.Read(); var states=new List<object>{Shape(r),q.Count}; q.Writer.WriteValue("b"); states.Add(r.Read()); states.Add(Shape(r)); q.Writer.Close(); states.Add(q.Count); states.Add(r.Read()); states.Add(Shape(r)); return states; });
        Record("queue.reader.close.writer.live", () => { var q=new XamlNodeQueue(new XamlSchemaContext()); var r=q.Reader; r.Close(); q.Writer.WriteValue("a"); return new object[] { ReferenceEquals(r,q.Reader),q.Count,Safe(() => r.Read()),q.Count,Safe(() => { q.Writer.Close(); return true; }),q.Count }; });
        Record("queue.lineinfo.late", () => { var q=new XamlNodeQueue(new XamlSchemaContext()); var r=q.Reader; var states=new List<object>{Shape(r)}; ((IXamlLineInfoConsumer)q.Writer).SetLineInfo(4,8); states.Add(Shape(r)); states.Add(q.Count); q.Writer.WriteValue("late"); states.Add(q.Count); states.Add(r.Read()); states.Add(Shape(r)); states.Add(q.Count); return states; });
        Record("queue.lineinfo.empty", () => { var q=new XamlNodeQueue(new XamlSchemaContext()); var r=q.Reader; ((IXamlLineInfoConsumer)q.Writer).SetLineInfo(4,8); return new object[] {q.Count,r.Read(),Shape(r),q.Count}; });
        return result;
    }

    private static XamlNodeList FilledList() { var list=new XamlNodeList(new XamlSchemaContext()); WriteAll(list.Writer); list.Writer.Close(); return list; }
    private static (XamlWriter Writer, Func<XamlReader> Reader) Pipeline(string mode)
    { if(mode=="list") { var l=new XamlNodeList(new XamlSchemaContext()); return (l.Writer,l.GetReader); } var q=new XamlNodeQueue(new XamlSchemaContext()); return (q.Writer,()=>q.Reader); }
    private static void WriteAll(XamlWriter w)
    { w.WriteNamespace(new NamespaceDeclaration("urn:node-pipeline","np")); w.WriteStartObject(XamlLanguage.String); w.WriteStartMember(XamlLanguage.Initialization); w.WriteValue("fixture"); w.WriteEndMember(); w.WriteGetObject(); w.WriteEndObject(); w.WriteEndObject(); }
    private static void WriteOne(XamlWriter w,string kind)
    { switch(kind) { case "object":w.WriteStartObject(XamlLanguage.String);break;case "get":w.WriteGetObject();break;case "endObject":w.WriteEndObject();break;case "member":w.WriteStartMember(XamlLanguage.Initialization);break;case "endMember":w.WriteEndMember();break;case "value":w.WriteValue("x");break;case "namespace":w.WriteNamespace(new NamespaceDeclaration("urn:x","x"));break;case "line":((IXamlLineInfoConsumer)w).SetLineInfo(1,2);break;case "node.none":w.WriteNode(new ProbeReader(XamlNodeType.None));break;case "node.value":w.WriteNode(new ProbeReader(XamlNodeType.Value));break;case "node.null":w.WriteNode(null);break;} }
    private static List<object> Drain(XamlReader r)
    { var states=new List<object>{Shape(r)};for(var i=0;i<32;i++){var next=r.Read();states.Add(next);states.Add(Shape(r));if(!next)break;} states.Add(r.Read());states.Add(Shape(r));return states; }
    private static object[] Shape(XamlReader r)
    { var l=r as IXamlLineInfo;var i=r as IXamlIndexingReader;return new object[]{r.NodeType.ToString(),r.IsEof,r.Namespace?.Prefix,r.Namespace?.Namespace,r.Type?.Name,Value(r.Value),r.Member?.Name,r.SchemaContext!=null,l?.HasLineInfo,l?.LineNumber,l?.LinePosition,i?.Count,i?.CurrentIndex}; }
    private static object Value(object value) => value is null or string or int ? value : value.GetType().FullName;
    private static object Safe(Func<object> action) { try{return action();}catch(Exception error){return new {error=error.GetType().FullName,param=(error as ArgumentException)?.ParamName,objectName=(error as ObjectDisposedException)?.ObjectName};} }
    private sealed class Writer:XamlWriter
    {
        public List<object> Calls {get;}=new();public List<bool> Disposals{get;}=new();public bool Disposed=>IsDisposed;public bool CallBase{get;set;}=true;public bool ThrowDispose{get;set;}
        public override XamlSchemaContext SchemaContext {get;}=new();
        public override void WriteGetObject()=>Calls.Add(new object[]{"GetObject"});
        public override void WriteStartObject(XamlType type)=>Calls.Add(new object[]{"StartObject",type?.Name});
        public override void WriteEndObject()=>Calls.Add(new object[]{"EndObject"});
        public override void WriteStartMember(XamlMember member)=>Calls.Add(new object[]{"StartMember",member?.Name});
        public override void WriteEndMember()=>Calls.Add(new object[]{"EndMember"});
        public override void WriteValue(object value)=>Calls.Add(new object[]{"Value",Value(value)});
        public override void WriteNamespace(NamespaceDeclaration ns)=>Calls.Add(new object[]{"Namespace",ns?.Prefix,ns?.Namespace});
        public void Core(bool disposing)=>Dispose(disposing);
        protected override void Dispose(bool disposing){Disposals.Add(disposing);if(ThrowDispose)throw new InvalidOperationException();if(CallBase)base.Dispose(disposing);}
    }
    private sealed class ProbeReader:XamlReader
    {
        private readonly XamlNodeType _kind;public ProbeReader(XamlNodeType kind){_kind=kind;}public List<string> Calls{get;}=new();public int ReadCalls{get;private set;}public bool NullPayload{get;set;}public bool ThrowPayload{get;set;}public bool ThrowKind{get;set;}
        public override XamlNodeType NodeType {get{Calls.Add("NodeType");if(ThrowKind)throw new InvalidOperationException();return _kind;}}
        private T Payload<T>(string name,T value)where T:class {Calls.Add(name);if(ThrowPayload)throw new InvalidOperationException();return NullPayload?null:value;}
        public override bool IsEof=>false;public override NamespaceDeclaration Namespace=>Payload("Namespace",new NamespaceDeclaration("urn:probe","p"));public override XamlType Type=>Payload("Type",XamlLanguage.String);public override object Value=>Payload("Value","probe");public override XamlMember Member=>Payload("Member",XamlLanguage.Initialization);public override XamlSchemaContext SchemaContext=>new();public override bool Read(){ReadCalls++;return false;}
    }
}
