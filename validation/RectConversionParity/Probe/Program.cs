using System.Text.Json;
using System.Windows;
using RectConversionValidation;

if (Environment.GetEnvironmentVariable("RECT_CONVERSION_EXPECTED_ACTOR_PATH") is { } actorPath)
{
    if(typeof(Rect).Assembly.Location != actorPath || typeof(Rect).Assembly.ManifestModule.ModuleVersionId != Guid.Parse(Environment.GetEnvironmentVariable("RECT_CONVERSION_EXPECTED_MVID")!)) throw new InvalidOperationException("Runtime actor identity mismatch.");
    if(typeof(Calls).Assembly.Location != Environment.GetEnvironmentVariable("RECT_CONVERSION_EXPECTED_CALLER_PATH") || typeof(Calls).Assembly.ManifestModule.ModuleVersionId != Guid.Parse(Environment.GetEnvironmentVariable("RECT_CONVERSION_EXPECTED_CALLER_MVID")!)) throw new InvalidOperationException("Runtime canonical caller identity mismatch.");
}
var matrix = SerializerMatrix.Run();
if(Environment.GetEnvironmentVariable("RECT_CONVERSION_OBSERVATION") is { } path) File.WriteAllText(path,matrix);
Console.WriteLine(matrix);
