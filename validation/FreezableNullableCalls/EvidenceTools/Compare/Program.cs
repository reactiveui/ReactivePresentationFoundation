using System.Text.Json;
var snapshots=File.ReadAllLines(args[0]).Select(line=>JsonDocument.Parse(line).RootElement.Clone()).ToArray();
var expectedSnapshots=snapshots.Where(s=>s.GetProperty("snapshot").GetString()==(args.Length>1?"candidate":"reference")).ToArray();
var actualSnapshots=args.Length>1?File.ReadAllLines(args[1]).Select(line=>JsonDocument.Parse(line).RootElement.Clone()).ToArray():snapshots;
var reports=new List<Dictionary<string,object?>>();
foreach(var expected in expectedSnapshots)
{
    var name=expected.GetProperty("name").GetString();
    var actual=actualSnapshots.Single(s=>s.GetProperty("snapshot").GetString()=="candidate"&&s.GetProperty("name").GetString()==name);
    var missing=new List<string>();var extra=new List<string>();var shapes=new List<object>();var nrt=new List<object>();var attributes=new List<object>();
    foreach(var bucket in new[]{"members","properties","fields","events"})
    {
        var er=expected.GetProperty(bucket).EnumerateArray().ToDictionary(row=>Key(bucket,row));
        var ar=actual.GetProperty(bucket).EnumerateArray().ToDictionary(row=>Key(bucket,row));
        missing.AddRange(er.Keys.Except(ar.Keys).Select(key=>bucket+":"+key));
        extra.AddRange(ar.Keys.Except(er.Keys).Select(key=>bucket+":"+key));
        foreach(var key in er.Keys.Intersect(ar.Keys))
        {
            var path=bucket+":"+key;var e=er[key];var a=ar[key];
            ComparePositions(path,e,a,"nullable",nrt);
            ComparePositions(path,e,a,"customAttributes",attributes);
            if(Serialized(e)!=Serialized(a))shapes.Add(new{member=path,expected=Normalize(e),actual=Normalize(a)});
        }
    }
    var typeDifferences=new List<object>();
    foreach(var key in new[]{"attributes","baseType","interfaces","customAttributes"})
    {
        var e=expected.GetProperty(key);var a=actual.GetProperty(key);
        if(Serialized(e)!=Serialized(a))typeDifferences.Add(new{position=key,expected=Normalize(e),actual=Normalize(a)});
    }
    reports.Add(new Dictionary<string,object?>{{"name",name},{"expectedMethods",expected.GetProperty("members").GetArrayLength()},{"actualMethods",actual.GetProperty("members").GetArrayLength()},{"missing",missing},{"extra",extra},{"typeDifferences",typeDifferences},{"shapeDifferences",shapes},{"nullablePositions",nrt.Count},{"nullable",nrt},{"rawAttributeDifferences",attributes}});
}
Console.WriteLine(JsonSerializer.Serialize(reports,new JsonSerializerOptions{WriteIndented=true}));
static string Key(string bucket,JsonElement row)
{
    if(bucket!="members")return row.GetProperty("Name").GetString()!;
    var types=row.GetProperty("parameters").EnumerateArray().Select(p=>p.GetProperty("type").GetString());
    return row.GetProperty("name").GetString()+"("+string.Join(",",types)+")";
}
static void ComparePositions(string path,JsonElement e,JsonElement a,string selected,List<object> differences)
{
    if(e.ValueKind==JsonValueKind.Object&&a.ValueKind==JsonValueKind.Object)
    {
        foreach(var property in e.EnumerateObject())
        {
            if(!a.TryGetProperty(property.Name,out var value))continue;
            if(property.Name==selected)
            {
                if(property.Value.GetRawText()!=value.GetRawText())differences.Add(new{position=path,expected=property.Value.Clone(),actual=value.Clone()});
            }
            else ComparePositions(path+"/"+property.Name,property.Value,value,selected,differences);
        }
    }
    else if(e.ValueKind==JsonValueKind.Array&&a.ValueKind==JsonValueKind.Array)
    {
        var ev=e.EnumerateArray().ToArray();var av=a.EnumerateArray().ToArray();
        for(var i=0;i<Math.Min(ev.Length,av.Length);i++)ComparePositions(path+"/"+i,ev[i],av[i],selected,differences);
    }
}
static string Serialized(JsonElement value)=>JsonSerializer.Serialize(Normalize(value));
static object? Normalize(JsonElement value)
{
    if(value.ValueKind==JsonValueKind.Object)
    {
        var result=new Dictionary<string,object?>();
        foreach(var property in value.EnumerateObject())if(property.Name is not ("nullable" or "rawNullable"))result[property.Name]=Normalize(property.Value);
        return result;
    }
    if(value.ValueKind==JsonValueKind.Array)
    {
        var result=new List<object?>();
        foreach(var item in value.EnumerateArray())
        {
            if(item.ValueKind==JsonValueKind.Object&&item.TryGetProperty("type",out var type)&&type.GetString() is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute")continue;
            result.Add(Normalize(item));
        }
        return result;
    }
    return value.Clone();
}
