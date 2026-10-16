using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;

public static class Cases
{
    public static readonly string[] Names=["dispose-false", "dispose-false-twice", "dispose-false-close", "dispose-false-after-read", "dispose-false-after-close", "error-repeat", "dynamic-true-false", "dynamic-false-true", "none-node", "unknown-node"];
    public static object Safe(Func<object> f) {try{return f();}catch(Exception e){return new {error=e.GetType().FullName, message=e.Message, objectName=(e as ObjectDisposedException)?.ObjectName};}}
    static object Shape(Exposed b)=>new {node=b.NodeType.ToString(),eof=b.IsEof,value=b.Value,hasLine=b.HasLineInfo,line=b.LineNumber,position=b.LinePosition,disposed=b.Disposed};
    public static object Run(string name)
    {
        var s=new Source();
        if(name=="none-node")s.Nodes=[XamlNodeType.Value,XamlNodeType.None,XamlNodeType.Value];
        if(name=="unknown-node")s.Nodes=[XamlNodeType.Value,(XamlNodeType)255,XamlNodeType.Value];
        if(name=="error-repeat")s.ErrorAt=1;
        if(name=="dynamic-false-true")s.Advertise=false;
        var b=new Exposed(s);
        if(name.StartsWith("dispose-false")){
            if(name=="dispose-false-after-close")b.Close();
            if(name=="dispose-false-after-read"){b.StartThread();b.Read();}
            object first=Safe(()=>{b.Release(false);return "ok";});
            var state=Safe(()=>Shape(b));
            object second=name=="dispose-false-twice"?Safe(()=>{b.Release(false);return "ok";}):name=="dispose-false-close"?Safe(()=>{b.Close();return "ok";}):"none";
            return new {first,state,second,final=Safe(()=>Shape(b)),s.DisposeCalls};
        }
        if(name.StartsWith("dynamic-")){
            var before=Shape(b);s.Advertise=!s.Advertise;
            var toggled=Shape(b);b.StartThread();return new {before,toggled,drain=Drain(b),s.HasCalls,s.LineCalls,s.PositionCalls};
        }
        b.StartThread();
        if(name=="error-repeat"){
            var first=Safe(()=>b.Read());var firstState=Shape(b);var error=Safe(()=>b.Read());var errorState=Shape(b);
            object repeat=null;var entered=new ManualResetEventSlim();var t=new Thread(()=>{entered.Set();repeat=Safe(()=>b.Read());}){IsBackground=true};t.Start();if(!entered.Wait(3000))throw new TimeoutException("repeat entry");
            var completed=t.Join(3000);return new {first,firstState,error,errorState,repeatCompleted=completed,repeat=completed?repeat:null,final=completed?Shape(b):null,s.DisposeCalls};
        }
        return new {drain=Drain(b),s.DisposeCalls};
    }
    static object Drain(Exposed b){var list=new List<object>();for(int i=0;i<12;i++){object r=Safe(()=>b.Read());list.Add(new {result=r,state=Safe(()=>Shape(b))});if(r is not bool ok||!ok)break;}return list;}
    sealed class Exposed: XamlBackgroundReader {public Exposed(XamlReader s):base(s){} public void Release(bool disposing)=>base.Dispose(disposing);public bool Disposed=>IsDisposed;}
    sealed class Source:XamlReader,IXamlLineInfo {
        public XamlNodeType[] Nodes=[XamlNodeType.Value,XamlNodeType.Value];public int ErrorAt=-1,DisposeCalls,HasCalls,LineCalls,PositionCalls;public bool Advertise=true;int index=-1;readonly XamlSchemaContext schema=new();
        public override bool Read(){index++;if(index==ErrorAt)throw new InvalidOperationException("supplement boom");return index<Nodes.Length;}
        public bool HasLineInfo {get {Interlocked.Increment(ref HasCalls);return Advertise;}}
        public int LineNumber {get {Interlocked.Increment(ref LineCalls);return index+100;}}
        public int LinePosition {get {Interlocked.Increment(ref PositionCalls);return index+200;}}
        public override XamlSchemaContext SchemaContext=>schema;
        public override XamlNodeType NodeType=>index<0||index>=Nodes.Length?XamlNodeType.None:Nodes[index];
        public override bool IsEof=>index>=Nodes.Length;
        public override object Value=>"payload-"+index;
        public override XamlType Type=>null;public override XamlMember Member=>null;public override NamespaceDeclaration Namespace=>null;
        protected override void Dispose(bool disposing){DisposeCalls++;base.Dispose(disposing);}
    }
}
internal static class Program
{
    static void Main(string[] args){
        if(args.Length==1){Console.WriteLine(JsonSerializer.Serialize(Cases.Safe(()=>Cases.Run(args[0]))));return;}
        var rows=new Dictionary<string,object>();foreach(var name in Cases.Names){var p=new Process {StartInfo=new ProcessStartInfo(Environment.ProcessPath!){RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false}};p.StartInfo.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);p.StartInfo.ArgumentList.Add(name);p.Start();var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(10000)){p.Kill(true);p.WaitForExit();rows[name]=new {timeout=true,stdout=stdout.Result,stderr=stderr.Result};}else{try{rows[name]=JsonSerializer.Deserialize<JsonElement>(stdout.Result);}catch{rows[name]=new {exit=p.ExitCode,stdout=stdout.Result,stderr=stderr.Result};}}}
        Console.WriteLine(JsonSerializer.Serialize(new {caller=new {mvid=typeof(Cases).Module.ModuleVersionId,sha256=Hash(typeof(Cases).Assembly.Location)},actor=new {identity=typeof(XamlBackgroundReader).Assembly.FullName,mvid=typeof(XamlBackgroundReader).Module.ModuleVersionId,sha256=Hash(typeof(XamlBackgroundReader).Assembly.Location)},rows},new JsonSerializerOptions{WriteIndented=true}));
    }
    static string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
}
