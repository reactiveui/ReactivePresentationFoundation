using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;

namespace ValueSerializerContextPublicTraces;

// Runs the SAME frozen public observer that produced the four official traces.
// Only this own wrapper projects/validates the actual RPF payload for the existing private host.
public static class Entry
{
    public static int NullTypeFallback() => Observe("null-type-fallback", "type", false);
    public static int NullPropertyFallback() => Observe("null-property-fallback", "descriptor", false);
    public static int NullTypeThrow() => Observe("null-type-throw", "type", true);
    public static int NullPropertyThrow() => Observe("null-property-throw", "descriptor", true);

    private static int Observe(string selector, string parameter, bool originalThrow)
    {
        var path = typeof(ValueSerializer).Assembly.Location;
        var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        var result = ValueSerializerNullContextAdmission.Oracle.Run(selector, path, hash);
        var json = JsonSerializer.Serialize(result);
        Console.WriteLine(json);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var context = root.GetProperty("context");
        var typeCall = parameter == "type";
        Require(context.GetProperty("TypeCalls").GetInt32() == (typeCall ? 1 : 0), "Type callback count");
        Require(context.GetProperty("PropertyCalls").GetInt32() == (typeCall ? 0 : 1), "Property callback count");
        Require(context.GetProperty("OtherCalls").GetInt32() == 0, "No unrelated context callbacks");
        var observation = root.GetProperty("observation");
        Require(!observation.GetProperty("success").GetBoolean(), "The observer must capture the public error.");
        var error = observation.GetProperty("error");
        Require(error.GetProperty("original").GetBoolean() == originalThrow, "Original callback exception identity");
        if (!originalThrow)
        {
            Require(error.GetProperty("type").GetString()?.StartsWith("System.ArgumentNullException,", StringComparison.Ordinal) == true, "Fallback argument error type");
            Require(error.GetProperty("parameter").GetString() == parameter, "Fallback parameter name");
        }

        Require(root.GetProperty("trace").GetArrayLength() == 1, "Exactly one public callback trace");
        return 31;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
