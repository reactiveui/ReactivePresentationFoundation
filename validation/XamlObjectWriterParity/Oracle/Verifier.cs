using System.Text.Json.Nodes;
namespace XamlObjectWriterParityV186;
public static partial class Program
{
    static JsonNode Read(string path){using var f=File.OpenRead(path);if(path.EndsWith(".gz")){using var z=new System.IO.Compression.GZipStream(f,System.IO.Compression.CompressionMode.Decompress);return JsonNode.Parse(z)!;}return JsonNode.Parse(f)!;}
    static void Keys(JsonNode? n,string[] keys,string path,List<string> differences){if(n is not JsonObject o||!o.Select(p=>p.Key).Order().SequenceEqual(keys.Order()))differences.Add(path+".SchemaKeys");}
    static void ErrorSchema(JsonNode? n,string path,List<string> d)
    {
        if(n is null)return;Keys(n,["Type","Message","HResult","ParamName","ObjectName","LineNumber","LinePosition","Raw","Inner"],path,d);
        if(n is not JsonObject o)return;
        foreach(var k in new[]{"Type","Message","Raw"})if(o[k] is not JsonValue v||!v.TryGetValue<string>(out _))d.Add(path+"."+k+".SchemaType");
        if(o["HResult"] is not JsonValue h||!h.TryGetValue<int>(out _))d.Add(path+".HResult.SchemaType");
        foreach(var k in new[]{"ParamName","ObjectName"})if(o[k] is not null&&(o[k] is not JsonValue v||!v.TryGetValue<string>(out _)))d.Add(path+"."+k+".SchemaType");
        foreach(var k in new[]{"LineNumber","LinePosition"})if(o[k] is not null&&(o[k] is not JsonValue v||!v.TryGetValue<int>(out _)))d.Add(path+"."+k+".SchemaType");
        ErrorSchema(o["Inner"],path+".Inner",d);
    }
    static void Schema(JsonNode n,string path,List<string> d)
    {
        Keys(n,["Format","Culture","UICulture","RowCount","Rows"],path,d);
        if(n["Format"]?.GetValue<string>()!="XamlObjectWriterParityV186.public-api.v1")d.Add(path+".Format.Schema");
        if(n["Rows"] is not JsonArray rows){d.Add(path+".Rows.Schema");return;}
        if(n["RowCount"]?.GetValue<int>()!=rows.Count)d.Add(path+".RowCount.Schema");
        var ids=new HashSet<string>(StringComparer.Ordinal);
        for(int i=0;i<rows.Count;i++){var r=rows[i];var p=path+".Rows["+i+"]";Keys(r,["Id","Result","Error","Trace","State"],p,d);if(r is not JsonObject o)continue;if(o["Id"] is not JsonValue id||!id.TryGetValue<string>(out var s)||!ids.Add(s))d.Add(p+".Id.Schema");if(o["Trace"] is not JsonArray trace||trace.Any(t=>t is not JsonValue tv||!tv.TryGetValue<string>(out _)))d.Add(p+".Trace.Schema");ErrorSchema(o["Error"],p+".Error",d);}
    }
    static void Compare(JsonNode? e,JsonNode? a,string path,List<string> d,bool error=false)
    {
        if(e is JsonObject eo&&a is JsonObject ao){if(!eo.Select(p=>p.Key).Order().SequenceEqual(ao.Select(p=>p.Key).Order()))d.Add(path+".Keys");foreach(var p in eo){if(error&&p.Key=="Raw")continue;Compare(p.Value,ao[p.Key],path+"."+p.Key,d,p.Key=="Error"||p.Key=="Inner");}}
        else if(e is JsonArray ea&&a is JsonArray aa){if(ea.Count!=aa.Count)d.Add(path+".Count");for(int i=0;i<Math.Min(ea.Count,aa.Count);i++)Compare(ea[i],aa[i],path+"["+i+"]",d);}
        else if(!JsonNode.DeepEquals(e,a))d.Add(path);
    }
    static void Verify(string expected,string actual,string output){var e=Read(expected);var a=Read(actual);var d=new List<string>();Schema(e,"Expected",d);Schema(a,"Actual",d);Compare(e,a,"$",d);Save(output,new{Policy="Exact entire public observation schema and recursive structured values; ONLY Error.Raw and recursive Inner.Raw diagnostic text excluded. Provenance is in separate sidecars.",Pass=d.Count==0,ExpectedRows=e["RowCount"],ActualRows=a["RowCount"],Differences=d});if(d.Count!=0)Environment.ExitCode=1;}
    static void Controls(string expected,string directory)
    {
        Directory.CreateDirectory(directory);var receipts=new List<object>();
        foreach(var name in new[]{"missing-row","extra-row","duplicate-id","extra-field","error-type","error-message","error-hresult","error-param","inner-error","trace","result","state","line","raw-only"})
        {
            var n=Read(expected);var rows=n["Rows"]!.AsArray();var err=rows.First(r=>r!["Error"] is JsonObject)!["Error"]!;
            switch(name){case"missing-row":rows.RemoveAt(0);break;case"extra-row":rows.Add(rows[0]!.DeepClone());break;case"duplicate-id":rows[1]!["Id"]=rows[0]!["Id"]!.DeepClone();break;case"extra-field":rows[0]!["Surprise"]=1;break;case"error-type":err["Type"]="mutated";break;case"error-message":err["Message"]="mutated";break;case"error-hresult":err["HResult"]=1;break;case"error-param":err["ParamName"]="mutated";break;case"inner-error":err["Inner"]=err.DeepClone();break;case"trace":rows[0]!["Trace"]!.AsArray().Add("mutated");break;case"result":rows[0]!["Result"]="mutated";break;case"state":rows[0]!["State"]="mutated";break;case"line":err["LineNumber"]=99;break;case"raw-only":err["Raw"]="diagnostic mutation";break;}
            var input=Path.Combine(directory,name+".json");var result=Path.Combine(directory,name+".result.json");Save(input,n);Verify(expected,input,result);bool pass=Read(result)["Pass"]!.GetValue<bool>();bool wanted=name=="raw-only";receipts.Add(new{Name=name,ComparisonPass=pass,ExpectedPass=wanted,ControlPass=pass==wanted});if(pass!=wanted)throw new InvalidOperationException("Bad control "+name);Environment.ExitCode=0;File.Delete(input);
        }
        Save(Path.Combine(directory,"summary.json"),new{Pass=true,Count=receipts.Count,Controls=receipts});
    }
}
