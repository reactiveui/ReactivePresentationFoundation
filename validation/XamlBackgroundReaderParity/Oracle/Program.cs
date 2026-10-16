using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;

internal static class Program
{
    static readonly string[] Cases = ["null", "initial", "schema", "empty", "values", "nodepayloads", "lineinfo", "nolineinfo", "lineinfofalse", "thread-default", "thread-name", "thread-null", "thread-empty", "start-twice", "read-no-start", "error-first", "error-after", "close-initial", "close-after", "close-active", "close-twice", "read-after-close", "start-after-close", "skip", "subtree"];
    static object Safe(Func<object> f) { try { return f(); } catch(Exception e) { return new { error=e.GetType().FullName, param=(e as ArgumentException)?.ParamName, message=e.Message }; } }
    static object Shape(XamlBackgroundReader b) => new { node=b.NodeType.ToString(), eof=b.IsEof, ns=b.Namespace?.Namespace, prefix=b.Namespace?.Prefix, type=b.Type?.Name, member=b.Member?.Name, value=b.Value, hasLine=b.HasLineInfo, line=b.LineNumber, position=b.LinePosition };
    static void Main(string[] args)
    {
        if(args.Length == 1) { Console.WriteLine(JsonSerializer.Serialize(Safe(()=>Run(args[0])))); return; }
        var rows=new Dictionary<string,object>();
        foreach(var name in Cases) {
            var p=new Process { StartInfo=new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput=true, RedirectStandardError=true, UseShellExecute=false } };
            p.StartInfo.ArgumentList.Add(Assembly.GetExecutingAssembly().Location); p.StartInfo.ArgumentList.Add(name);
            p.Start(); var stdout=p.StandardOutput.ReadToEndAsync(); var stderr=p.StandardError.ReadToEndAsync();
            if(!p.WaitForExit(12000)) { p.Kill(true); p.WaitForExit(); rows[name]=new { timeout=true, stdout=stdout.Result, stderr=stderr.Result }; }
            else { var s=stdout.Result; try { rows[name]=JsonSerializer.Deserialize<JsonElement>(s); } catch { rows[name]=new { exit=p.ExitCode, stdout=s, stderr=stderr.Result }; } }
        }
        Console.WriteLine(JsonSerializer.Serialize(new { caller=new {mvid=typeof(Program).Module.ModuleVersionId, sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Assembly.GetExecutingAssembly().Location)))}, actor=new {identity=typeof(XamlBackgroundReader).Assembly.FullName, mvid=typeof(XamlBackgroundReader).Module.ModuleVersionId, sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(typeof(XamlBackgroundReader).Assembly.Location)))}, rows }, new JsonSerializerOptions {WriteIndented=true}));
    }
    static object Run(string name)
    {
        if(name=="null") return Safe(()=>new XamlBackgroundReader(null));
        Source s = name=="nolineinfo" ? new Source() : new Lines { Advertise=name!="lineinfofalse" };
        s.Nodes = name is "empty" or "initial" or "schema" ? [] : [XamlNodeType.Value, XamlNodeType.Value];
        if(name=="nodepayloads") s.Nodes=[XamlNodeType.NamespaceDeclaration,XamlNodeType.StartObject,XamlNodeType.StartMember,XamlNodeType.Value,XamlNodeType.EndMember,XamlNodeType.GetObject,XamlNodeType.EndObject];
        if(name=="skip" || name=="subtree") s.Nodes=[XamlNodeType.StartObject,XamlNodeType.StartMember,XamlNodeType.Value,XamlNodeType.EndMember,XamlNodeType.EndObject,XamlNodeType.Value];
        if(name=="error-first") s.ErrorAt=0;
        if(name=="error-after") s.ErrorAt=1;
        var b=new XamlBackgroundReader(s);
        if(name=="initial") return new {state=Shape(b), s.ReadCalls, s.DisposeCalls};
        if(name=="schema") return new {same=ReferenceEquals(s.SchemaContext,b.SchemaContext), s.SchemaCalls};
        if(name.StartsWith("thread-") || name=="start-twice" || name=="close-active") {
            s.Gate=true;
            if(name=="thread-name") b.StartThread("canonical-background"); else if(name=="thread-null") b.StartThread(null); else if(name=="thread-empty") b.StartThread(""); else b.StartThread();
            if(!s.Entered.Wait(3000)) throw new TimeoutException("Worker did not enter source Read.");
            var before=new { s.WorkerName, s.WorkerBackground, otherThread=s.WorkerId!=Environment.CurrentManagedThreadId, state=Shape(b) };
            var action=name=="start-twice" ? Safe(()=>{b.StartThread("again");return "ok";}) : name=="close-active" ? Safe(()=>{b.Close();return "ok";}) : "none";
            s.Release.Set();
            if(name=="close-active") { if(!s.Returned.Wait(3000)) throw new TimeoutException("Source Read did not return after gate release."); return new {before,action,state=Safe(()=>Shape(b)),s.DisposeCalls}; }
            var result=Drain(b); return new {before,action,result,s.DisposeCalls};
        }
        if(name is "close-initial" or "close-twice" or "read-after-close" or "start-after-close") {
            b.Close();
            object action=name=="close-twice" ? Safe(()=>{b.Close();return "ok";}) : name=="read-after-close" ? Safe(()=>b.Read()) : name=="start-after-close" ? Safe(()=>{b.StartThread(); return "ok";}) : "none";
            return new {state=Safe(()=>Shape(b)),action,s.DisposeCalls};
        }
        if(name!="read-no-start") b.StartThread();
        if(name=="skip") { b.Read(); b.Skip(); return new {state=Shape(b),remaining=Drain(b)}; }
        if(name=="subtree") {b.Read(); var c=b.ReadSubtree(); var states=new List<string>(); while(c.Read()) states.Add(c.NodeType.ToString()); return new {states,parent=Shape(b),next=b.Read(),nextState=Shape(b)};}
        var drain=Drain(b);
        if(name=="close-after") b.Close();
        return new {drain, state=Safe(()=>Shape(b)), s.ReadCalls, s.DisposeCalls, sourceDisposed=s.Disposed};
    }
    static object Drain(XamlBackgroundReader b) { var values=new List<object>(); for(var i=0;i<20;i++) {object r=Safe(()=>b.Read()); if(r is not bool ok) {values.Add(r);break;} values.Add(new {read=ok,state=Safe(()=>Shape(b))}); if(!ok) {values.Add(new {readAgain=Safe(()=>b.Read()), state=Safe(()=>Shape(b))});break;} } return values; }
    class Source : XamlReader {
        public XamlNodeType[] Nodes=[]; public int ReadCalls,DisposeCalls,SchemaCalls; public bool Gate,WorkerBackground; public string WorkerName; public int WorkerId,ErrorAt=-1; int index=-1;
        public readonly ManualResetEventSlim Entered=new(), Release=new(), Done=new(), Returned=new(); readonly XamlSchemaContext schema=new();
        public bool Disposed=>IsDisposed;
        public override XamlSchemaContext SchemaContext {get {SchemaCalls++;return schema;} }
        public override bool Read(){ ReadCalls++; WorkerName=Thread.CurrentThread.Name;WorkerId=Environment.CurrentManagedThreadId;WorkerBackground=Thread.CurrentThread.IsBackground;Entered.Set(); if(Gate&&!Release.Wait(5000))throw new TimeoutException("Gate"); index++; if(index==ErrorAt) {Done.Set();throw new InvalidOperationException("source boom");} if(index>=Nodes.Length)Done.Set();Returned.Set();return index<Nodes.Length; }
        public override XamlNodeType NodeType=>index<0||index>=Nodes.Length?XamlNodeType.None:Nodes[index];
        public override bool IsEof=>index>=Nodes.Length;
        public override object Value=>NodeType==XamlNodeType.Value?"value-"+index:null;
        public override NamespaceDeclaration Namespace=>NodeType==XamlNodeType.NamespaceDeclaration?new("urn:test","p"):null;
        public override XamlType Type=>NodeType==XamlNodeType.StartObject?new XamlType("urn:test","Thing",null,schema):null;
        public override XamlMember Member=>NodeType==XamlNodeType.StartMember?new XamlMember("Part",new XamlType("urn:test","Thing",null,schema),false):null;
        protected override void Dispose(bool disposing){DisposeCalls++;base.Dispose(disposing);}
        public int Current=>index;
    }
    sealed class Lines:Source,IXamlLineInfo {public bool Advertise=true; public bool HasLineInfo=>Advertise; public int LineNumber=>Current+10;public int LinePosition=>Current+20;}
}
