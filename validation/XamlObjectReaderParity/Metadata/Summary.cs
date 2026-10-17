using System.Text.Json;
internal static class SummaryTool
{
 public static void Run(string dir) {
 var records=new List<object>();
 foreach(var file in Directory.GetFiles(dir,"*.json").Order(StringComparer.Ordinal)) {
 try {
 using var doc=JsonDocument.Parse(File.ReadAllText(file));var root=doc.RootElement;var rows=root.GetProperty("rows");
 var errors=new List<object>();var nodes=new List<object>();
 foreach(var row in rows.EnumerateArray()) {
 if(row.TryGetProperty("error",out var err)) errors.Add(new {phase=row.GetProperty("phase").GetString(),error=err.Clone()});
 if(row.TryGetProperty("node",out var node)) nodes.Add(new {phase=row.GetProperty("phase").GetString(),node=node.Clone(),eof=row.GetProperty("eof").Clone(),type=row.GetProperty("type").Clone(),member=row.GetProperty("member").Clone(),value=row.GetProperty("value").Clone(),instance=row.GetProperty("instance").Clone()});
 }
 records.Add(new {file=Path.GetFileName(file),rows=rows.GetArrayLength(),errors,nodes});
 }catch(Exception e){records.Add(new {file=Path.GetFileName(file),parseFailure=e.GetType().FullName,e.Message});}
 }
 Console.WriteLine(JsonSerializer.Serialize(records,new JsonSerializerOptions {WriteIndented=true}));
 }
}
