using System.Text.Json;
using System.ComponentModel.Design.Serialization;

if (args[0] == "--bcl-descriptor")
{
    var descriptor = new InstanceDescriptor(null, new object[] { 2 });
    Console.WriteLine(JsonSerializer.Serialize(new { descriptor.MemberInfo, arguments = descriptor.Arguments.Cast<object>().ToArray(), descriptor.IsComplete, invoked = descriptor.Invoke() }));
    return;
}

try
{
    Console.WriteLine(FontStretchPublicMatrix.Run(args[0]));
}
catch (Exception error)
{
    Console.WriteLine(JsonSerializer.Serialize(new { status = "blocked", actor = Path.GetFullPath(args[0]), scope = "Public converter construction; no observations produced", failure = error.ToString() }, new JsonSerializerOptions { WriteIndented = true }));
    Environment.ExitCode = 2;
}
