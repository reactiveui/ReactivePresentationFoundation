using System.Text.Json;
using System.Windows.Media;
using MatrixConversionValidation;

if (Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_ACTOR_PATH") is { } actorPath)
{
    if(typeof(Matrix).Assembly.Location != actorPath || typeof(Matrix).Assembly.ManifestModule.ModuleVersionId != Guid.Parse(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_MVID")!)) throw new InvalidOperationException("Runtime actor identity mismatch.");
    if(typeof(Calls).Assembly.Location != Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_CALLER_PATH") || typeof(Calls).Assembly.ManifestModule.ModuleVersionId != Guid.Parse(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_CALLER_MVID")!)) throw new InvalidOperationException("Runtime canonical caller identity mismatch.");
}
var matrix = SerializerMatrix.Run();
if(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_OBSERVATION") is { } path) File.WriteAllText(path,matrix);
Console.WriteLine(matrix);
