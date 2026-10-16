using System.Text.Json;

internal static class ObservationComparison
{
    internal static object Compare(string[] expected, string[] actual)
    {
        var failures = new List<string>();
        var blocked = new List<object>();
        if (expected.Length != actual.Length) throw new InvalidOperationException("Complete oracle row count differs.");
        int genuineCompared = 0;
        for (int index = 0; index < expected.Length; index++)
        {
            string row = expected[index];
            int separator = row.IndexOf('=');
            string key = row[..separator];
            if (!actual[index].StartsWith(key + "=", StringComparison.Ordinal)) throw new InvalidOperationException("Oracle row order differs: " + key);
            string target = row;
            if (row.Contains("=!System.TypeInitializationException::The type initializer for '<Module>' threw an exception.", StringComparison.Ordinal))
            {
                string? alias = key.StartsWith("child:", StringComparison.Ordinal) ? "protectedChild:" + key[6..] : key.StartsWith("text:", StringComparison.Ordinal) ? "protectedText:" + key[5..] : null;
                if (alias is not null)
                {
                    string peer = expected.Single(item => item.StartsWith(alias + "=", StringComparison.Ordinal));
                    target = key + peer[peer.IndexOf('=')..];
                }
                else if (key == "virtual:child") target = key + "=child:Object";
                else if (key == "virtual:text") target = key + "=text:abc";
                else throw new InvalidOperationException("Unrecognized blocked oracle row: " + row);
                blocked.Add(new { key, genuineFailure = row, actual = actual[index], supplementaryExpectation = target, evidence = alias is null ? "Actual interface dispatch integration; no genuine runtime dispatch claim" : "Actual interface dispatch compared to genuine protected hook; genuine dispatch blocked" });
            }
            else genuineCompared++;
            if (target != actual[index]) failures.Add("Expected " + target + "\nActual " + actual[index]);
        }
        if (blocked.Count != 13) throw new InvalidOperationException("Expected exactly 13 retained PresentationCore-native blocked rows; found " + blocked.Count);
        if (failures.Count != 0) throw new InvalidOperationException(string.Join("\n", failures));
        return new { totalRows = expected.Length, genuineCompared, blockedDispatchRows = blocked, scope = "Every raw oracle row retained. 13 native-blocked interface-dispatch rows are supplementary integration checks, not genuine runtime equivalence." };
    }
}
