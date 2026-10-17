using System.Text.Json;
using System.Xaml;
foreach (var name in new[] { "direct", "all", "get", "get-after-all", "invoker", "flags" })
{
    var context = new LoggingContext();
    if (name == "direct")
    {
        foreach (var p in typeof(Poco).GetProperties()) _ = new XamlMember(p, context);
    }
    else
    {
        var type = context.GetXamlType(typeof(Poco));
        if (name == "get") { foreach (var p in typeof(Poco).GetProperties()) _ = type.GetMember(p.Name); }
        else
        {
            var members = type.GetAllMembers().ToArray();
            foreach (var member in members)
            {
                if (name == "get-after-all") _ = type.GetMember(member.Name);
                if (name == "invoker") { _ = member.Invoker.UnderlyingGetter; _ = member.Invoker.UnderlyingSetter; _ = member.TargetType; }
                if (name == "flags") { _ = member.IsReadPublic; _ = member.IsWritePublic; _ = member.Type; }
            }
        }
    }
    Console.WriteLine(JsonSerializer.Serialize(new { name, events = context.Events }));
}
public sealed class Poco { public string Text { get; set; } = "hello"; public int Number { get; set; } = 42; }
public sealed class LoggingContext : XamlSchemaContext
{
    public List<string> Events { get; } = [];
    public override XamlType GetXamlType(Type type) { Events.Add("GetXamlType:" + (type == typeof(Poco) ? "Poco" : type.FullName)); return base.GetXamlType(type); }
}
