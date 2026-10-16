using System.Security.Cryptography;
using System.Text.Json;
public sealed class InputProofTests
{
    [Test]
    public void ActualProductLoadIsPinned()
    {
        var product = typeof(DispatcherSynchronizationContext).Assembly;
        var path = product.Location;
        if (product.GetName().Name != "RPF.WindowsBase" || path != Environment.GetEnvironmentVariable("HOOKS_EXPECTED_PRODUCT_PATH")) throw new InvalidOperationException("Actual product path mismatch.");
        using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("HOOKS_EXECUTION_RECEIPT")!));
        var expected = Environment.GetEnvironmentVariable("HOOKS_ACTOR_SHA256");
        if (receipt.RootElement.GetProperty("files").GetProperty(path).GetString() != expected) throw new InvalidOperationException("Independent launch pin mismatch.");
        var coverage = Environment.GetEnvironmentVariable("HOOKS_COVERAGE_RUN") == "1";
        var observed = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        if (receipt.RootElement.GetProperty("coverage").GetBoolean() != coverage || (!coverage && observed != expected)) throw new InvalidOperationException("Unexpected execution bytes.");
        Console.WriteLine(JsonSerializer.Serialize(new { path, expected, observed, coverage }));
    }
}
