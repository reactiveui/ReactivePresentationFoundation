using System.Text.Json.Nodes;
namespace XamlServicesParityV178;
public static partial class Program
{
    static readonly HashSet<string> VariableMessages=new(StringComparer.Ordinal){"System.Xaml.XamlParseException","System.Xaml.XamlObjectWriterException","System.Xaml.XamlXmlWriterException","System.Xaml.XamlObjectReaderException"};
    static void Verify(string expected,string actual,string output)
    {
        var e=JsonNode.Parse(File.ReadAllText(expected))!;var a=JsonNode.Parse(File.ReadAllText(actual))!;var differences=new List<string>();
        foreach(var key in new[]{"Format","Culture","UICulture","RowCount"})if(!JsonNode.DeepEquals(e[key],a[key]))differences.Add(key);
        var er=e["Rows"]!.AsArray();var ar=a["Rows"]!.AsArray();
        if(er.Count!=ar.Count)differences.Add("Rows.Count");
        if(ar.Select(r=>r!["Id"]!.GetValue<string>()).Distinct().Count()!=ar.Count)differences.Add("Rows.DuplicateId");
        for(int i=0;i<Math.Min(er.Count,ar.Count);i++)Compare(er[i],ar[i],"Rows["+i+"]",differences,false);
        Save(output,new {Policy="v178: exact rows; recursive error Raw/StackTrace evidence-only; Message evidence-only for four explicit System.Xaml exception types; all other fields exact",ExpectedRows=er.Count,ActualRows=ar.Count,Pass=differences.Count==0,Differences=differences});
        if(differences.Count!=0)Environment.ExitCode=1;
    }
    static void Compare(JsonNode? e,JsonNode? a,string path,List<string> diffs,bool error)
    {
        if(e is JsonObject eo&&a is JsonObject ao)
        {
            if(!eo.Select(p=>p.Key).Order().SequenceEqual(ao.Select(p=>p.Key).Order()))diffs.Add(path+".Keys");
            foreach(var p in eo)
            {
                if(error&&(p.Key=="Raw"||p.Key=="StackTrace"))continue;
                if(error&&p.Key=="Message"&&VariableMessages.Contains(eo["Type"]!.GetValue<string>())&&JsonNode.DeepEquals(eo["Type"],ao["Type"]))continue;
                Compare(p.Value,ao[p.Key],path+"."+p.Key,diffs,p.Key=="Error"||p.Key=="Inner");
            }
        }
        else if(e is JsonArray ea&&a is JsonArray aa){if(ea.Count!=aa.Count)diffs.Add(path+".Count");for(int i=0;i<Math.Min(ea.Count,aa.Count);i++)Compare(ea[i],aa[i],path+"["+i+"]",diffs,false);}
        else if(!JsonNode.DeepEquals(e,a))diffs.Add(path);
    }
}
public static partial class Program
{
    static void Controls(string expected,string directory)
    {
        Directory.CreateDirectory(directory);var receipts=new List<object>();
        foreach(var name in new[]{"missing-row","extra-row","duplicate-id","error-type","error-hresult","error-param","inner-error","trace","result","state","line","raw-only","stack-only"})
        {
            var node=JsonNode.Parse(File.ReadAllText(expected))!;var rows=node["Rows"]!.AsArray();var firstError=rows.First(r=>r!["Error"] is JsonObject)!["Error"]!;
            switch(name)
            {
                case "missing-row":rows.RemoveAt(0);break;
                case "extra-row":rows.Add(rows[0]!.DeepClone());break;
                case "duplicate-id":rows[1]!["Id"]=rows[0]!["Id"]!.DeepClone();break;
                case "error-type":firstError["Type"]="Mutated";break;
                case "error-hresult":firstError["HResult"]=123;break;
                case "error-param":firstError["ParamName"]="mutated";break;
                case "inner-error":firstError["Inner"]=firstError.DeepClone();break;
                case "trace":rows.First(r=>r!["Trace"]!.AsArray().Count>0)!["Trace"]!.AsArray().Add("mutated");break;
                case "result":rows[0]!["Result"]="mutated";break;
                case "state":rows[0]!["State"]="mutated";break;
                case "line":firstError["XamlLineNumber"]=987;break;
                case "raw-only":firstError["Raw"]="different diagnostic evidence";break;
                case "stack-only":firstError["StackTrace"]="different independent implementation frames";break;
            }
            var input=Path.Combine(directory,name+".json");var result=Path.Combine(directory,name+".result.json");Save(input,node);Verify(expected,input,result);var pass=JsonNode.Parse(File.ReadAllText(result))!["Pass"]!.GetValue<bool>();var wanted=name=="raw-only"||name=="stack-only";receipts.Add(new {Name=name,ComparisonPass=pass,ExpectedPass=wanted,ControlPass=pass==wanted});if(pass!=wanted)throw new InvalidOperationException("Control failed "+name);Environment.ExitCode=0;
        }
        Save(Path.Combine(directory,"summary.json"),new{Pass=true,Count=receipts.Count,Controls=receipts});
    }
}
