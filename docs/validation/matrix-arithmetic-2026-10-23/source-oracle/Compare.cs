using System.Reflection;
using System.Runtime.Loader;
using C=Oracle.Windows.Media.Matrix;
if(args.Length==0){Console.WriteLine("Harness compiled; pass fresh RPF WindowsBase.dll to compare.");return;}
var asm=new ProductContext(args[0]).LoadFromAssemblyPath(Path.GetFullPath(args[0]));
var rt=asm.GetType("System.Windows.Media.Matrix",true)!;
var ct=typeof(C);
string[] names={"M11","M12","M21","M22","OffsetX","OffsetY"};
long checks=0; int diffs=0; var rng=new Random(24023); var cases=new List<(object c,object r,string label)>(); var typePairs=new HashSet<string>();
double[] special={0.0,-0.0,1,-1,2,-2,double.Epsilon,-double.Epsilon,1e-300,1e300,double.MaxValue,double.MinValue,double.PositiveInfinity,double.NegativeInfinity,double.NaN};
double Num()=>rng.Next(3)==0?special[rng.Next(special.Length)]:(rng.NextDouble()-.5)*100;
object New(Type t,double[] a)=>Activator.CreateInstance(t,a.Cast<object>().ToArray())!;
object Call(Type t,object o,string n,params double[] a){t.GetMethod(n,a.Select(_=>typeof(double)).ToArray())!.Invoke(o,a.Cast<object>().ToArray());return o;}
void Diff(string l,string field,object a,object b){diffs++;if(diffs<=25)Console.WriteLine($"DIFF {l} {field} canonical={a} product={b}");}
bool Same(double a,double b)=>double.IsNaN(a)&&double.IsNaN(b)||BitConverter.DoubleToInt64Bits(a)==BitConverter.DoubleToInt64Bits(b);
void Compare(object c,object r,string label){foreach(var n in names.Append("Determinant")){double a=(double)ct.GetProperty(n)!.GetValue(c)!,b=(double)rt.GetProperty(n)!.GetValue(r)!;checks++;if(!Same(a,b))Diff(label,n,$"{a:R}/0x{BitConverter.DoubleToInt64Bits(a):X16}",$"{b:R}/0x{BitConverter.DoubleToInt64Bits(b):X16}");}foreach(var n in new[]{"IsIdentity","HasInverse"}){checks++;var a=ct.GetProperty(n)!.GetValue(c)!;var b=rt.GetProperty(n)!.GetValue(r)!;if(!a.Equals(b))Diff(label,n,a,b);}}
void Add(object c,object r,string l){cases.Add((c,r,l));Compare(c,r,l);}
foreach(var flavor in Enumerable.Range(0,12))foreach(var k in Enumerable.Range(0,40)){
 var vals=Enumerable.Range(0,6).Select(_=>Num()).ToArray(); object c=default(C),r=Activator.CreateInstance(rt)!;string label=$"type/history flavor={flavor} values=[{string.Join(',',vals.Select(x=>x.ToString("R")))}]";
 if(flavor<5){double[] a=flavor switch{0=>new double[]{1,0,0,1,0,0},1=>new[]{1,0,0,1,vals[4],vals[5]},2=>new[]{vals[0],0,0,vals[3],0,0},3=>new[]{vals[0],0,0,vals[3],vals[4],vals[5]},_=>vals};c=New(ct,a);r=New(rt,a);}
 else if(flavor<11){int p=flavor-5;ct.GetProperty(names[p])!.SetValue(c,vals[p]);rt.GetProperty(names[p])!.SetValue(r,vals[p]);}
 else {c=New(ct,vals);r=New(rt,vals);Call(ct,c,"SetIdentity");Call(rt,r,"SetIdentity");}
 Add(c,r,label);
}
var mutations=new[]{("Scale",2),("ScalePrepend",2),("ScaleAt",4),("ScaleAtPrepend",4),("Rotate",1),("RotatePrepend",1),("RotateAt",3),("RotateAtPrepend",3),("Translate",2),("TranslatePrepend",2),("Skew",2),("SkewPrepend",2)};
for(int i=0;i<3000;i++){
 object c=default(C),r=Activator.CreateInstance(rt)!;var hist=new List<string>();
 for(int s=0;s<5;s++) {if(rng.Next(4)==0){int p=rng.Next(6);double v=Num();ct.GetProperty(names[p])!.SetValue(c,v);rt.GetProperty(names[p])!.SetValue(r,v);hist.Add($"{names[p]}={v:R}");}else{var (n,count)=mutations[rng.Next(mutations.Length)];var a=Enumerable.Range(0,count).Select(_=>Num()).ToArray();Call(ct,c,n,a);Call(rt,r,n,a);hist.Add($"{n}({string.Join(',',a.Select(x=>x.ToString("R")))})");}Compare(c,r,string.Join(';',hist));}
 if(i<800)Add(c,r,string.Join(';',hist));
}
for(int i=0;i<40000;i++){
 var a=cases[rng.Next(cases.Count)];var b=cases[rng.Next(cases.Count)];
 typePairs.Add(ct.GetField("_type",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(a.c)+" * "+ct.GetField("_type",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(b.c));
 var c=ct.GetMethod("Multiply")!.Invoke(null,new[]{a.c,b.c})!;var r=rt.GetMethod("Multiply")!.Invoke(null,new[]{a.r,b.r})!;Compare(c,r,$"Multiply({a.label})({b.label})");
 if(i<3000){var f=mutations[rng.Next(mutations.Length)];var vs=Enumerable.Range(0,f.Item2).Select(_=>Num()).ToArray();Call(ct,c,f.Item1,vs);Call(rt,r,f.Item1,vs);Compare(c,r,$"postmultiply {f.Item1}: ({a.label})({b.label})");}
}
foreach(var p in cases){
 object c=System.Runtime.CompilerServices.RuntimeHelpers.GetObjectValue(p.c),r=System.Runtime.CompilerServices.RuntimeHelpers.GetObjectValue(p.r);Exception ce=null,re=null;try{Call(ct,c,"Invert");}catch(TargetInvocationException e){ce=e.InnerException;}try{Call(rt,r,"Invert");}catch(TargetInvocationException e){re=e.InnerException;}checks++;if(ce?.GetType().Name!=re?.GetType().Name)Diff(p.label,"InvertException",ce?.GetType().Name??"none",re?.GetType().Name??"none");if(ce==null&&re==null)Compare(c,r,"Invert "+p.label);
 foreach(var kind in new[]{"Point","Vector"}){var cpt=typeof(C).Assembly.GetType("Oracle.Windows."+kind)!;var rpt=asm.GetType("System.Windows."+kind,true)!;for(int i=0;i<8;i++){double x=Num(),y=Num();var cp=ct.GetMethod("Transform",new[]{cpt})!.Invoke(p.c,new[]{Activator.CreateInstance(cpt,x,y)})!;var rp=rt.GetMethod("Transform",new[]{rpt})!.Invoke(p.r,new[]{Activator.CreateInstance(rpt,x,y)})!;foreach(var n in new[]{"X","Y"}){double ca=(double)cpt.GetProperty(n)!.GetValue(cp)!,ra=(double)rpt.GetProperty(n)!.GetValue(rp)!;checks++;if(!Same(ca,ra))Diff(p.label,$"Transform{kind}({x:R},{y:R}).{n}",ca,ra);}}}
}
Console.WriteLine($"DONE cases={cases.Count} coefficient/property checks={checks} differences={diffs} typePairs={typePairs.Count}/25; NaN payload ignored; other coefficients bitwise incl signed zero.");Environment.ExitCode=diffs==0&&typePairs.Count==25?0:1;
sealed class ProductContext(string main):AssemblyLoadContext {protected override Assembly Load(AssemblyName name){var p=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(main))!,name.Name+".dll");return File.Exists(p)?LoadFromAssemblyPath(p):null;}}
