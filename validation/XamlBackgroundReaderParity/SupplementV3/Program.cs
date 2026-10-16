using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;

public static class CasesV3
{
    public static readonly string[] Names=["close-prefetch","close-waiting-consumer","long4096","null-schema","payload-error","line-error","position-error","node-error","none-only","none-trailing","unknown-repeat","unknown-first"];
    public static object Safe(Func<object> f){try{return f();}catch(Exception e){return new {error=e.GetType().FullName,message=e.Message,param=(e as ArgumentException)?.ParamName,objectName=(e as ObjectDisposedException)?.ObjectName};}}
    static object Shape(XamlBackgroundReader b)=>new {node=b.NodeType.ToString(),eof=b.IsEof,value=b.Value,hasLine=b.HasLineInfo,line=b.LineNumber,position=b.LinePosition};
    public static object Run(string name)
    {
        var s=new Source {NullSchema=name=="null-schema",Infinite=name=="close-prefetch",Count=name=="long4096"?4096:3,Failure=name};
        if(name=="none-only")s.Nodes=[XamlNodeType.None,XamlNodeType.None];
        if(name=="none-trailing")s.Nodes=[XamlNodeType.Value,XamlNodeType.None];
        if(name=="unknown-repeat")s.Nodes=[XamlNodeType.Value,(XamlNodeType)255,XamlNodeType.Value];
        if(name=="unknown-first")s.Nodes=[(XamlNodeType)255,XamlNodeType.Value];
        var b=new XamlBackgroundReader(s);
        if(name=="null-schema")return new {sameNull=b.SchemaContext==null,state=Shape(b)};
        if(name=="close-prefetch"){
            b.StartThread();if(!s.Entered.Wait(3000))throw new TimeoutException("producer entry");
            bool waiting=SpinWait.SpinUntil(()=>(s.Producer.ThreadState&System.Threading.ThreadState.WaitSleepJoin)!=0,3000);
            var close=Safe(()=>{b.Close();return "ok";});bool joined=s.Producer.Join(3000);
            return new {waiting,close,joined,s.DisposeCalls};
        }
        if(name=="close-waiting-consumer"){
            object read=null;var entered=new ManualResetEventSlim();var consumer=new Thread(()=>{entered.Set();read=Safe(()=>b.Read());}){IsBackground=true};consumer.Start();if(!entered.Wait(3000))throw new TimeoutException("consumer entry");
            bool waiting=SpinWait.SpinUntil(()=>(consumer.ThreadState&System.Threading.ThreadState.WaitSleepJoin)!=0,3000);
            var close=Safe(()=>{b.Close();return "ok";});bool joined=consumer.Join(3000);
            return new {waiting,close,joined,read=joined?read:null,s.DisposeCalls};
        }
        b.StartThread();
        if(name=="long4096"){
            int count=0;long sum=0;bool ordered=true;object final=null;
            for(int i=0;i<4100;i++){object r=Safe(()=>b.Read());if(r is not bool ok){final=r;break;}if(!ok){final=Shape(b);break;}ordered&=b.NodeType==XamlNodeType.Value&&Equals(b.Value,count);sum+=(int)b.Value;count++;}
            return new {count,sum,ordered,final,readAgain=Safe(()=>b.Read()),s.ReadCalls,s.DisposeCalls};
        }
        var rows=new List<object>();
        for(int i=0;i<8;i++){object result=Safe(()=>b.Read());rows.Add(new {result,state=Safe(()=>Shape(b))});if(result is bool ok&&!ok)break;}
        return new {rows,s.ReadCalls,s.DisposeCalls};
    }
    sealed class Source:XamlReader,IXamlLineInfo {
        public bool Infinite,NullSchema;public int Count=3,ReadCalls,DisposeCalls;public string Failure;public XamlNodeType[] Nodes;int index=-1;readonly XamlSchemaContext schema=new();public Thread Producer;public readonly ManualResetEventSlim Entered=new();
        public override bool Read(){ReadCalls++;Producer=Thread.CurrentThread;Entered.Set();index++;return Infinite||index<(Nodes?.Length??Count);}
        public bool HasLineInfo=>true;
        public int LineNumber {get {if(Failure=="line-error"&&index==1)throw new InvalidOperationException("line boom");return index+100;}}
        public int LinePosition {get {if(Failure=="position-error"&&index==1)throw new InvalidOperationException("position boom");return index+200;}}
        public override XamlSchemaContext SchemaContext=>NullSchema?null:schema;
        public override XamlNodeType NodeType {get {if(Failure=="node-error"&&index==1)throw new InvalidOperationException("node boom");return index<0||(!Infinite&&index>=(Nodes?.Length??Count))?XamlNodeType.None:Nodes?[index]??XamlNodeType.Value;}}
        public override bool IsEof=>!Infinite&&index>=(Nodes?.Length??Count);
        public override object Value {get {if(Failure=="payload-error"&&index==1)throw new InvalidOperationException("payload boom");return index;}}
        public override XamlType Type=>null;public override XamlMember Member=>null;public override NamespaceDeclaration Namespace=>null;
        protected override void Dispose(bool disposing){DisposeCalls++;base.Dispose(disposing);}
    }
}
internal static class Program
{
    static void Main(string[] args){
        if(args.Length==1){Console.WriteLine(JsonSerializer.Serialize(CasesV3.Safe(()=>CasesV3.Run(args[0]))));return;}
        var rows=new Dictionary<string,object>();foreach(var name in CasesV3.Names){var p=new Process{StartInfo=new ProcessStartInfo(Environment.ProcessPath!){RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false}};p.StartInfo.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);p.StartInfo.ArgumentList.Add(name);p.Start();var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(12000)){p.Kill(true);p.WaitForExit();rows[name]=new{timeout=true,stdout=stdout.Result,stderr=stderr.Result};}else{try{rows[name]=JsonSerializer.Deserialize<JsonElement>(stdout.Result);}catch{rows[name]=new{exit=p.ExitCode,stdout=stdout.Result,stderr=stderr.Result};}}}
        Console.WriteLine(JsonSerializer.Serialize(new{caller=new{mvid=typeof(CasesV3).Module.ModuleVersionId,sha256=Hash(typeof(CasesV3).Assembly.Location)},actor=new{identity=typeof(XamlBackgroundReader).Assembly.FullName,mvid=typeof(XamlBackgroundReader).Module.ModuleVersionId,sha256=Hash(typeof(XamlBackgroundReader).Assembly.Location)},rows},new JsonSerializerOptions{WriteIndented=true}));
    }
    static string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
}
