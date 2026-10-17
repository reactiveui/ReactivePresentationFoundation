using System.Reflection;
using System.Globalization;
using System.Text;
using System.Xml;
using System.Windows.Markup;
using System.Xaml;

namespace XamlServicesParityV178;
public sealed class Record
{
    public string? Name { get; set; }
    public int Count { get; set; }
    public object? Child { get; set; }
    public object? Other { get; set; }
    public List<string> Items { get; } = new();
}
public sealed class ThrowingRecord
{
    public string? Name { get => throw new CallbackFailure("getter"); set => throw new CallbackFailure("setter"); }
}
public sealed class CallbackFailure(string message) : Exception(message);
public sealed class ErrorData
{
    public string Type {get;set;}="";
    public string Message {get;set;}="";
    public int HResult {get;set;}
    public string? ParamName {get;set;}
    public string? ObjectName {get;set;}
    public int? XamlLineNumber {get;set;}
    public int? XamlLinePosition {get;set;}
    public int? XmlLineNumber {get;set;}
    public int? XmlLinePosition {get;set;}
    public string? StackTrace {get;set;}
    public string Raw {get;set;}="";
    public ErrorData? Inner {get;set;}
}
public sealed class Observation
{
    public string Id {get;set;}="";
    public object? Result {get;set;}
    public ErrorData? Error {get;set;}
    public string[] Trace {get;set;}=[];
    public object? State {get;set;}
}
public static partial class Program
{
    static readonly List<Observation> Rows=new();
    static readonly List<string> Trace=new();
    const string X="http://schemas.microsoft.com/winfx/2006/xaml";
    const string C="clr-namespace:XamlServicesParityV178;assembly=XamlServicesParity.CanonicalV178";
    static readonly string Simple=$"<Record xmlns=\"{C}\" Name=\"alpha\" Count=\"7\" />";
    static ErrorData Error(Exception e)=>new() {Type=e.GetType().FullName!,Message=e.Message,HResult=e.HResult,ParamName=(e as ArgumentException)?.ParamName,ObjectName=(e as ObjectDisposedException)?.ObjectName,XamlLineNumber=(e as XamlException)?.LineNumber,XamlLinePosition=(e as XamlException)?.LinePosition,XmlLineNumber=(e as XmlException)?.LineNumber,XmlLinePosition=(e as XmlException)?.LinePosition,StackTrace=e.StackTrace,Raw=e.ToString(),Inner=e.InnerException is null?null:Error(e.InnerException)};
    static void Observe(string id,Func<object?> call,Func<object?>? state=null)
    {
        Console.Error.WriteLine(id);Trace.Clear(); var row=new Observation {Id=id};
        try {row.Result=call();}catch(Exception e){row.Error=Error(e);}
        try {row.State=state?.Invoke();}catch(Exception e){throw new InvalidOperationException("Fixture snapshot failed: "+id,e);}
        row.Trace=Trace.ToArray();Rows.Add(row);
    }
    static object? Graph(object? value)
    {
        var seen=new Dictionary<object,int>(ReferenceEqualityComparer.Instance);
        object? Visit(object? o)
        {
            if(o is null)return null;
            if(o is string||o.GetType().IsPrimitive)return new {Type=o.GetType().FullName,Value=o};
            if(seen.TryGetValue(o,out var old))return new {Ref=old};
            var id=seen.Count+1;seen.Add(o,id);
            if(o is Record r)return new {Id=id,Type=o.GetType().FullName,r.Name,r.Count,Child=Visit(r.Child),Other=Visit(r.Other),Items=r.Items.ToArray()};
            return new {Id=id,Type=o.GetType().FullName};
        }
        return Visit(value);
    }
    public static void Collect(string output)
    {
        CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("en-US");CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo("en-US");Rows.Clear();
        var pre=new[]{typeof(XamlServices).Assembly,Assembly.Load("WindowsBase"),typeof(object).Assembly,typeof(XmlReader).Assembly}.Distinct().Select(Identity).ToArray();
        NullCases();ParseCases();LoadCases();SaveCases();TransformCases();ObjectWriterCases();
        if(Rows.Select(r=>r.Id).Distinct().Count()!=Rows.Count)throw new InvalidOperationException("Duplicate case id");
        Save(output,new {Format="XamlServicesParityV178.public-api.v1",Culture=CultureInfo.CurrentCulture.Name,UICulture=CultureInfo.CurrentUICulture.Name,ReadyToRun=Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"),Caller=Identity(typeof(Program).Assembly),RuntimeBefore=pre,RuntimeAfter=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&!string.IsNullOrEmpty(a.Location)).OrderBy(a=>a.FullName,StringComparer.Ordinal).Select(Identity).ToArray(),RowCount=Rows.Count,Rows});
    }
    static void NullCases()
    {
        Observe("null.parse",()=>XamlServices.Parse(null!));
        Observe("null.load.path",()=>XamlServices.Load((string)null!));
        Observe("null.load.stream",()=>XamlServices.Load((Stream)null!));
        Observe("null.load.text",()=>XamlServices.Load((TextReader)null!));
        Observe("null.load.xml",()=>XamlServices.Load((XmlReader)null!));
        Observe("null.load.xaml",()=>XamlServices.Load((XamlReader)null!));
        Observe("null.save.path.object",()=>{XamlServices.Save((string)null!,new Record());return null;});
        Observe("null.save.path.null",()=>{XamlServices.Save((string)null!,null!);return null;});
        Observe("null.save.stream.object",()=>{XamlServices.Save((Stream)null!,new Record());return null;});
        Observe("null.save.stream.null",()=>{XamlServices.Save((Stream)null!,null!);return null;});
        Observe("null.save.text.object",()=>{XamlServices.Save((TextWriter)null!,new Record());return null;});
        Observe("null.save.text.null",()=>{XamlServices.Save((TextWriter)null!,null!);return null;});
        Observe("null.save.xml.object",()=>{XamlServices.Save((XmlWriter)null!,new Record());return null;});
        Observe("null.save.xml.null",()=>{XamlServices.Save((XmlWriter)null!,null!);return null;});
        Observe("null.save.xaml.object",()=>{XamlServices.Save((XamlWriter)null!,new Record());return null;});
        Observe("null.save.xaml.null",()=>{XamlServices.Save((XamlWriter)null!,null!);return null;});
        foreach(var close in new[]{false,true})
        {
            Observe("null.transform.both."+close,()=>{XamlServices.Transform(null!,null!,close);return null;});
            var w=new RecordingWriter(Trace);Observe("null.transform.reader."+close,()=>{XamlServices.Transform(null!,w,close);return null;},()=>new{w.Closed});
            var r=new ScriptReader(Trace,Nodes("simple"));Observe("null.transform.writer."+close,()=>{XamlServices.Transform(r,null!,close);return null;},()=>new{r.Closed,r.Index});
        }
        Observe("null.transform.default",()=>{XamlServices.Transform(null!,null!);return null;});
    }
    static void ParseCases()
    {
        var cases=new Dictionary<string,string>
        {
            ["poco"]=Simple,["empty"]="",["whitespace"]=" \n ",["broken"]="<",["mismatch"]=$"<Record xmlns=\"{C}\"></Other>",
            ["unknown"]="<Missing xmlns=\"urn:missing\"/>",["unknown-member"]=$"<Record xmlns=\"{C}\" Absent=\"x\"/>",
            ["bad-int"]=$"<Record xmlns=\"{C}\" Count=\"bad\"/>",["null"]=$"<x:Null xmlns:x=\"{X}\"/>",
            ["string"]=$"<x:String xmlns:x=\"{X}\">hello &amp; world</x:String>",
            ["nested"]=$"<Record xmlns=\"{C}\"><Record.Child><Record Name=\"child\"/></Record.Child></Record>",
            ["items"]=$"<Record xmlns=\"{C}\" xmlns:x=\"{X}\"><Record.Items><x:String>a</x:String><x:String>b</x:String></Record.Items></Record>",
            ["reference"]=$"<Record xmlns=\"{C}\" xmlns:x=\"{X}\"><Record.Child><Record x:Name=\"shared\" Name=\"child\"/></Record.Child><Record.Other><x:Reference Name=\"shared\"/></Record.Other></Record>",
            ["forward-reference"]=$"<Record xmlns=\"{C}\" xmlns:x=\"{X}\"><Record.Child><x:Reference Name=\"shared\"/></Record.Child><Record.Other><Record x:Name=\"shared\"/></Record.Other></Record>",
            ["setter-error"]=$"<ThrowingRecord xmlns=\"{C}\" Name=\"x\"/>",
            ["duplicate"]=$"<Record xmlns=\"{C}\" Name=\"one\"><Record.Name>two</Record.Name></Record>"
        };
        foreach(var pair in cases)Observe("parse."+pair.Key,()=>Graph(XamlServices.Parse(pair.Value)));
    }
    static void LoadCases()
    {
        foreach(var kind in new[]{"path","stream","text","xml","xaml"})foreach(var body in new[]{"simple","null","empty","broken","reference"})
        {
            var xml=body switch {"simple"=>Simple,"null"=>$"<x:Null xmlns:x=\"{X}\"/>","empty"=>"","broken"=>"<",_=>$"<Record xmlns=\"{C}\" xmlns:x=\"{X}\" x:Name=\"self\" Other=\"{{x:Reference self}}\"/>"};
            var s=new StreamProbe(Encoding.UTF8.GetBytes(xml),Trace);var t=new TextProbe(xml,Trace);XmlReader? xr=null;XamlReader? r=null;
            var path=Path.Combine(Base,"records","work","load.xaml");Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path,xml);
            Observe("load."+kind+"."+body,()=>Graph(kind switch {"path"=>XamlServices.Load(path),"stream"=>XamlServices.Load(s),"text"=>XamlServices.Load(t),"xml"=>XamlServices.Load(xr=XmlReader.Create(t)),_=>XamlServices.Load(r=new XamlXmlReader(t))}),()=>new {StreamClosed=s.Closed,TextClosed=t.Closed,XmlState=xr?.ReadState.ToString(),ReaderNode=r?.NodeType.ToString(),ReaderEof=r?.IsEof});
            xr?.Dispose();r?.Close();s.Dispose();t.Dispose();
        }
        foreach(var close in new[]{false,true})
        {
            var t=new TextProbe(Simple,Trace);var r=new XamlXmlReader(t,new XamlXmlReaderSettings{CloseInput=close});
            Observe("load.xaml.close-input."+close,()=>Graph(XamlServices.Load(r)),()=>new{t.Closed,r.IsEof,Node=r.NodeType.ToString()});r.Close();
        }
        Observe("load.path.missing",()=>XamlServices.Load(Path.Combine(Base,"records","work","absent.xaml")));
        Observe("load.path.empty-name",()=>XamlServices.Load(""));
    }
    static object? Value(string key)
    {
        var child=new Record{Name="shared"};
        return key switch {"null"=>null,"string"=>"a<&\n{b}","int"=>42,"record"=>new Record{Name="parent",Count=7,Child=new Record{Name="child"}},"shared"=>new Record{Child=child,Other=child},"items"=>Items(),_=>new ThrowingRecord()};
        static Record Items(){var r=new Record();r.Items.Add("a");r.Items.Add("b");return r;}
    }
    static void SaveCases()
    {
        foreach(var kind in new[]{"return","path","stream","text","xml","xaml"})foreach(var key in new[]{"null","string","int","record","shared","items","getter-error"})
        {
            var value=Value(key);var t=new TextOutput(Trace);var s=new StreamOutput(Trace);var w=new RecordingWriter(Trace);XmlWriter? xml=null;string? text=null;
            var path=Path.Combine(Base,"records","work","save.xaml");if(File.Exists(path))File.Delete(path);
            Observe("save."+kind+"."+key,()=>
            {
                switch(kind){case "return":text=XamlServices.Save(value!);break;case "path":XamlServices.Save(path,value!);break;case "stream":XamlServices.Save(s,value!);break;case "text":XamlServices.Save(t,value!);break;case "xml":xml=XmlWriter.Create(t,new XmlWriterSettings{OmitXmlDeclaration=true,Indent=false,CloseOutput=false});XamlServices.Save(xml,value!);break;default:XamlServices.Save(w,value!);break;}return null;
            },()=>new {Output=kind switch{"return"=>text,"path"=>File.Exists(path)?File.ReadAllText(path):null,"stream"=>Encoding.UTF8.GetString(s.ToArray()),_=>t.ToString()},Bytes=kind=="stream"?Convert.ToHexString(s.ToArray()):null,TextClosed=t.Closed,StreamClosed=s.Closed,WriterClosed=w.Closed,XmlState=xml?.WriteState.ToString(),Nodes=w.Nodes.ToArray()});
            xml?.Dispose();t.Dispose();s.Dispose();w.Close();
        }
        foreach(var point in new[]{"Write","Flush","Dispose"})
        {
            var t=new TextOutput(Trace){ThrowOn=point};Observe("save.text.failure."+point,()=>{XamlServices.Save(t,new Record{Name="alpha"});return null;},()=>new{Output=t.ToString(),t.Closed});
        }
        var closed=XmlWriter.Create(new StringWriter());closed.Close();Observe("save.xml.closed",()=>{XamlServices.Save(closed,new Record());return null;});
        var openText=new StringWriter();var open=XmlWriter.Create(openText,new XmlWriterSettings{OmitXmlDeclaration=true});open.WriteStartElement("outer");Observe("save.xml.inside-element",()=>{XamlServices.Save(open,new Record{Name="inner"});return null;},()=>new{Output=openText.ToString(),State=open.WriteState.ToString()});open.Dispose();
    }
    static List<Node> Nodes(string shape)
    {
        var sc=new XamlSchemaContext();var type=sc.GetXamlType(typeof(Record));var simple=new List<Node>{new(XamlNodeType.NamespaceDeclaration,Ns:new NamespaceDeclaration(C,"")),new(XamlNodeType.StartObject,Type:type),new(XamlNodeType.StartMember,Member:type.GetMember("Name")),new(XamlNodeType.Value,Value:"alpha"),new(XamlNodeType.EndMember),new(XamlNodeType.EndObject)};
        return shape switch {"empty"=>[],"value"=>[new(XamlNodeType.Value,Value:"loose")],"two-roots"=>simple.Concat(simple).ToList(),"unterminated"=>simple.Take(4).ToList(),"unknown"=>[new((XamlNodeType)99)],_=>simple};
    }
    static void TransformCases()
    {
        foreach(var shape in new[]{"simple","empty","value","two-roots","unterminated","unknown"})foreach(var close in new[]{false,true})
        {
            var r=new ScriptReader(Trace,Nodes(shape));var w=new RecordingWriter(Trace);
            Observe("transform."+shape+"."+close,()=>{XamlServices.Transform(r,w,close);return null;},()=>new{r.Index,ReaderClosed=r.Closed,WriterClosed=w.Closed,Nodes=w.Nodes.ToArray()});
        }
        foreach(var position in new[]{0,1,2,3,5,6})
        {
            var r=new ScriptReader(Trace,Nodes("simple"));for(var i=0;i<position;i++)r.Read();var w=new RecordingWriter(Trace);
            Observe("transform.position."+position,()=>{XamlServices.Transform(r,w);return null;},()=>new{r.Index,ReaderClosed=r.Closed,WriterClosed=w.Closed,Nodes=w.Nodes.ToArray()});
        }
        foreach(var point in new[]{"Read","NodeType","WriteStartObject","WriteValue","DisposeReader","DisposeWriter"})foreach(var close in new[]{false,true})
        {
            var r=new ScriptReader(Trace,Nodes("simple")){ThrowOn=point};var w=new RecordingWriter(Trace){ThrowOn=point};
            Observe("transform.failure."+point+"."+close,()=>{XamlServices.Transform(r,w,close);return null;},()=>new{r.Index,ReaderClosed=r.Closed,WriterClosed=w.Closed,Nodes=w.Nodes.ToArray()});
        }
        foreach(var consume in new[]{false,true})
        {
            var r=new ScriptReader(Trace,Nodes("simple")){HasLines=consume};var w=new RecordingWriter(Trace){ConsumeLines=consume};
            Observe("transform.line-info."+consume,()=>{XamlServices.Transform(r,w);return null;},()=>new{r.Index,Nodes=w.Nodes.ToArray()});
        }
    }
    static void ObjectWriterCases()
    {
        foreach(var close in new[]{false,true})
        {
            var schema=new XamlSchemaContext();var w=new XamlObjectWriter(schema);var r=new XamlXmlReader(new StringReader(Simple),schema);
            Observe("object-writer.transform."+close,()=>{XamlServices.Transform(r,w,close);return Graph(w.Result);},()=>new{r.IsEof,Node=r.NodeType.ToString()});
        }
        var root=new Record();var settings=new XamlObjectWriterSettings{RootObjectInstance=root};var writer=new XamlObjectWriter(new XamlSchemaContext(),settings);
        Observe("object-writer.root-instance",()=>{using var r=new XamlXmlReader(new StringReader(Simple),writer.SchemaContext);XamlServices.Transform(r,writer);return new{Same=ReferenceEquals(root,writer.Result),Graph=Graph(writer.Result)};});
        var named=new XamlObjectWriter(new XamlSchemaContext());Observe("object-writer.reference",()=>{using var r=new XamlXmlReader(new StringReader($"<Record xmlns=\"{C}\" xmlns:x=\"{X}\" x:Name=\"self\" Other=\"{{x:Reference self}}\"/>"),named.SchemaContext);XamlServices.Transform(r,named);return Graph(named.Result);});
    }
}
public sealed class TextProbe(string content,List<string> trace):StringReader(content)
{
    public bool Closed;protected override void Dispose(bool disposing){trace.Add("Text.Dispose:"+disposing);Closed=true;base.Dispose(disposing);}
}
public sealed class StreamProbe(byte[] bytes,List<string> trace):MemoryStream(bytes)
{
    public bool Closed;protected override void Dispose(bool disposing){trace.Add("Stream.Dispose:"+disposing);Closed=true;base.Dispose(disposing);}
}
public sealed class TextOutput(List<string> trace):StringWriter
{
    public bool Closed;public string? ThrowOn;
    void Call(string s){trace.Add("Text."+s);if(ThrowOn==s)throw new CallbackFailure("text-"+s);}
    public override void Write(char[] buffer,int index,int count){Call("Write");base.Write(buffer,index,count);}
    public override void Write(string? value){Call("Write");base.Write(value);}
    public override void Flush(){Call("Flush");base.Flush();}
    protected override void Dispose(bool disposing){Call("Dispose");Closed=true;base.Dispose(disposing);}
}
public sealed class StreamOutput(List<string> trace):MemoryStream
{
    public bool Closed;public override void Flush(){trace.Add("Stream.Flush");base.Flush();}protected override void Dispose(bool disposing){trace.Add("Stream.Dispose:"+disposing);Closed=true;base.Dispose(disposing);}
}
public sealed record Node(XamlNodeType Kind,XamlType? Type=null,XamlMember? Member=null,object? Value=null,NamespaceDeclaration? Ns=null);
public sealed class ScriptReader(List<string> trace,List<Node> nodes):XamlReader,IXamlLineInfo
{
    readonly XamlSchemaContext schema=new();public int Index=-1;public bool Closed;public string? ThrowOn;public bool HasLines=true;
    void Call(string s){trace.Add("Reader."+s);if(ThrowOn==s)throw new CallbackFailure("reader-"+s);}
    Node? Current=>Index>=0&&Index<nodes.Count?nodes[Index]:null;
    public override bool Read(){Call("Read");if(Index>nodes.Count+4)throw new CallbackFailure("read-budget");Index++;return Index<nodes.Count;}
    public override XamlNodeType NodeType{get{Call("NodeType");return Current?.Kind??XamlNodeType.None;}}
    public override bool IsEof{get{Call("IsEof");return Index>=nodes.Count;}}
    public override XamlType Type{get{Call("Type");return Current?.Type!;}}
    public override XamlMember Member{get{Call("Member");return Current?.Member!;}}
    public override object Value{get{Call("Value");return Current?.Value!;}}
    public override NamespaceDeclaration Namespace{get{Call("Namespace");return Current?.Ns!;}}
    public override XamlSchemaContext SchemaContext{get{Call("SchemaContext");return schema;}}
    public bool HasLineInfo{get{Call("HasLineInfo");return HasLines;}}
    public int LineNumber{get{Call("LineNumber");return Index+11;}}
    public int LinePosition{get{Call("LinePosition");return Index+21;}}
    protected override void Dispose(bool disposing){Call("DisposeReader");Closed=true;base.Dispose(disposing);}
}
public sealed class RecordingWriter(List<string> trace):XamlWriter,IXamlLineInfoConsumer
{
    readonly XamlSchemaContext schema=new();public readonly List<string> Nodes=new();public bool Closed;public bool ConsumeLines=true;public string? ThrowOn;
    void Call(string s,string? value=null){trace.Add("Writer."+s+(value is null?"":":"+value));if(ThrowOn==s)throw new CallbackFailure("writer-"+s);Nodes.Add(s+(value is null?"":":"+value));}
    public override XamlSchemaContext SchemaContext{get{trace.Add("Writer.SchemaContext");return schema;}}
    public override void WriteStartObject(XamlType type)=>Call("WriteStartObject",type?.Name);
    public override void WriteEndObject()=>Call("WriteEndObject");
    public override void WriteStartMember(XamlMember property)=>Call("WriteStartMember",property?.Name);
    public override void WriteEndMember()=>Call("WriteEndMember");
    public override void WriteGetObject()=>Call("WriteGetObject");
    public override void WriteValue(object value)=>Call("WriteValue",value is null?"<null>":value.GetType().FullName+"="+value);
    public override void WriteNamespace(NamespaceDeclaration ns)=>Call("WriteNamespace",ns?.Prefix+"="+ns?.Namespace);
    public bool ShouldProvideLineInfo{get{trace.Add("Writer.ShouldProvideLineInfo");return ConsumeLines;}}
    public void SetLineInfo(int lineNumber,int linePosition)=>Call("SetLineInfo",lineNumber+","+linePosition);
    protected override void Dispose(bool disposing){Call("DisposeWriter",disposing.ToString());Closed=true;base.Dispose(disposing);}
}
