using System.Text.Json;
using System.Xml.Linq;
if (args is not [var root, var expected, var output]) throw new ArgumentException("Use REPLAY WORKER-OBSERVATIONS NEW-REPORT.");
var checks = new List<object>(); var failed = 0;
var methods = new[] { "CoerceNestedLocalSet", "CoerceNestedLocalClear", "RawSetNestedLocalSetDuringCoercion", "FirstSetNestedLocalSetDuringInitialization", "AcceptedRawWriteAfterNestedValidationControl", "RejectedNestedRequestControl", "AcceptedThenRejectedNestedRequests", "UnrelatedTargetControl", "UnrelatedPropertyControl", "NestedFirstExceptionControl", "EqualityNestedLocalSet" };
foreach (var method in methods) {
 var observed = Result("after-Genuine-" + method);
 foreach (var actor in new[] { "SourceSdk", "RootSdk" }) Check("after " + actor + " agrees " + method, Equal(observed, Result("after-" + actor + "-" + method)));
 Check("after expected " + method, Equal(observed, Read(Path.Combine(expected,"Genuine-"+method+".json")).GetProperty("result")));
 Check("before actor agreement " + method, Equal(Result("before-Genuine-"+method), Result("before-SourceSdk-"+method)));
}
var coerce=Result("after-Genuine-CoerceNestedLocalSet"); Check("nested raw/effective2", Number(coerce,"raw",2)&&Number(coerce,"effective",2));
Check("initial raw acceptance actual previous", Result("after-Genuine-FirstSetNestedLocalSetDuringInitialization").GetProperty("transitions").GetRawText()=="[[0,2],[2,1]]");
var equality=Result("after-Genuine-EqualityNestedLocalSet"); Check("Equals keeps nested winner", equality.GetProperty("raw").GetString()=="nested-winner"&&equality.GetProperty("effective").GetString()=="nested-winner");
foreach(var actor in new[]{"StyleGenuine","StyleSourceSdk","RootStyleSdk"}) {
 var style=Result("after-"+actor); var before=style.GetProperty("beforeExplicitRefresh");
 Check(actor+" immediate binding3",Number(style,"Callbacks",1)&&Number(before,"effective",3)&&Number(before,"local",3)&&before.GetProperty("expressionPreserved").GetBoolean());
 Check(actor+" reveals retained style4",Number(style.GetProperty("cleared"),"effective",4));
 Check(actor+" frozen style observation", Equal(style,Read(Path.Combine(expected,"StyleGenuine-HiddenLowerStyle.json")).GetProperty("result")));
}
foreach(var (name,bytes) in new[]{("construction",120),("get-value",0),("coerce",48),("current",104),("depth-1",48),("depth-16",768),("depth-64",3072),("allocation-control",4120)}) {
 var measure=Result("after-Measure-"+name); Check("allocation "+name,measure.GetProperty("bytesPerOperation").GetDouble()==bytes&&measure.GetProperty("sameThread").GetBoolean());
 Check("layout "+name,Number(measure,"frameShallowBytes",48)&&Number(measure,"publicationStackBytes",88)&&Number(measure,"currentRequestShallowBytes",56)&&Number(measure,"sourceStampStackBytes",24));
}
var api=Read(Path.Combine(root,"api-layout.json")); Check("existing public/protected metadata unchanged",api.GetProperty("publicSurfaceUnchanged").GetBoolean()&&api.GetProperty("previousDeclarationCount").GetInt32()==api.GetProperty("currentDeclarationCount").GetInt32()); Check("DO twelve fields unchanged",api.GetProperty("dependencyObjectFieldsUnchanged").GetBoolean()&&api.GetProperty("currentFields").GetArrayLength()==12);
var trx=Directory.GetFiles(Path.Combine(root,"lifetime-results"),"*.trx").Single(); var counters=XDocument.Load(trx).Descendants().Single(x=>x.Name.LocalName=="Counters"); Check("live idle thread lifetime",(int?)counters.Attribute("total")==1&&(int?)counters.Attribute("passed")==1&&(int?)counters.Attribute("failed")==0&&(int?)counters.Attribute("notExecuted")==0);
var report=new {scope="Independent Linux root composition replay; genuine reference callers execute RPF, not native WPF.",checks,failed,success=failed==0}; using(var stream=new FileStream(output,FileMode.CreateNew,FileAccess.Write))JsonSerializer.Serialize(stream,report,new JsonSerializerOptions{WriteIndented=true}); Console.WriteLine($"Checks {checks.Count}, failed {failed}."); return failed==0?0:1;
JsonElement Result(string name)=>Read(Path.Combine(root,name+".json")).GetProperty("result");
static JsonElement Read(string file){using var doc=JsonDocument.Parse(File.ReadAllText(file));return doc.RootElement.Clone();}
static bool Number(JsonElement value,string property,int expected)=>value.GetProperty(property).GetInt32()==expected;
static bool Equal(JsonElement a,JsonElement b)=>a.GetRawText()==b.GetRawText();
void Check(string name,bool passed){checks.Add(new{name,passed});if(!passed)failed++;}
