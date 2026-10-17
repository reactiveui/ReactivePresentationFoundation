using System.Text.Json;
internal static class ReportTool
{
 public static void Run(string dir) {
 int count=0,total=0,nodeCount=0,errors=0,bounds=0,native=0;
 foreach(var file in Directory.GetFiles(dir,"*.json").Order(StringComparer.Ordinal)) {
 using var doc=JsonDocument.Parse(File.ReadAllText(file));var root=doc.RootElement;var rows=root.GetProperty("rows");count++;total+=rows.GetArrayLength();
 var parts=new List<string>();var fail=new List<string>();
 foreach(var row in rows.EnumerateArray()) {
 string phase=row.GetProperty("phase").GetString()!;
 if(phase=="BOUND")bounds++;
 if(row.TryGetProperty("error",out var error)) {errors++;fail.Add(phase+":"+error.GetProperty("type").GetString()+":"+error.GetProperty("Message").GetString());}
 if(row.GetRawText().Contains("DllNotFoundException")||row.GetRawText().Contains("EntryPointNotFoundException")||row.GetRawText().Contains("PlatformNotSupportedException"))native++;
 if(!row.TryGetProperty("read",out var read)||read.ValueKind!=JsonValueKind.True)continue;
 nodeCount++;var kind=row.GetProperty("node").GetString();
 string label=kind switch {"NamespaceDeclaration"=>row.GetProperty("ns").GetProperty("Prefix").GetString()+"="+row.GetProperty("ns").GetProperty("Namespace").GetString(),"StartObject"=>row.GetProperty("type").GetProperty("Name").GetString()!,"StartMember"=>row.GetProperty("member").GetProperty("Name").GetString()!,"Value"=>row.GetProperty("value").TryGetProperty("scalar",out var scalar)?scalar.ToString():row.GetProperty("value").ToString(),_=>""};
 parts.Add(kind+(label.Length==0?"":"("+label+")"));
 }
 Console.WriteLine(Path.GetFileNameWithoutExtension(file)+"\trows="+rows.GetArrayLength()+"\t"+string.Join(" -> ",parts)+(fail.Count==0?"":"\tERROR "+string.Join(" | ",fail)));
 }
 Console.WriteLine($"TOTAL cases={count} rows={total} readTrueNodes={nodeCount} topLevelErrors={errors} bounds={bounds} nativeErrorRows={native}");
 }
}
