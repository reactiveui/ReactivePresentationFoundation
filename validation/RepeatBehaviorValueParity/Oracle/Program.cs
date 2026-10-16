using System.Text.Json;
try
{
    Console.WriteLine(JsonSerializer.Serialize(new { value = Calls.Text(Calls.Count(2.5)), hash = Calls.Hash(Calls.Forever()), managedSize = Calls.ManagedSize(), nativeSize = Calls.NativeSize() }));
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception);
    Environment.ExitCode = 1;
}
