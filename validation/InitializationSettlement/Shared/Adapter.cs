using System.Text.Json;
namespace InitializationSettlement;
public static class Adapter
{
    public static int Observe()
    {
        var result = JsonSerializer.SerializeToElement(PublicCalls.DictionaryFailure());
        var output = Environment.GetEnvironmentVariable("RPF_INITIALIZATION_OBSERVATION") ?? throw new InvalidOperationException("Observation output missing.");
        var expectedStuck = bool.Parse(Environment.GetEnvironmentVariable("RPF_INITIALIZATION_EXPECT_STUCK") ?? throw new InvalidOperationException("Expected state missing."));
        using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(file, result, new JsonSerializerOptions { WriteIndented = true });
        return result.GetProperty("phaseOpenInCallback").GetBoolean() && result.GetProperty("stuckAfterBody").GetBoolean() == expectedStuck &&
            result.GetProperty("firstErrorSame").GetBoolean() && result.GetProperty("firstErrorMessage").GetString() == "body-sentinel" &&
            result.GetProperty("constructedCallbacks").GetInt32() == 1 && result.GetProperty("entryCallbacks").GetInt32() == 1 &&
            result.GetProperty("ownerThread").GetInt32() == Environment.CurrentManagedThreadId ? 31 : -1;
    }
}
