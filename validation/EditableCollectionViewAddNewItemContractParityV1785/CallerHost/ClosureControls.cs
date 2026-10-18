internal static class ClosureControls
{
    internal static void Run(string manifest)
    {
        ClosureGuard.Verify(["--closure-manifest", manifest]);
        var lines = File.ReadAllLines(manifest).Where(line => !string.IsNullOrWhiteSpace(line)).ToArray();
        var changedHash = lines.ToArray();
        changedHash[0] = (lines[0][0] == '0' ? "1" : "0") + lines[0][1..];
        var cases = new Dictionary<string, string[]>
        {
            ["missing physical closure entry"] = lines[1..],
            ["duplicate physical closure entry"] = [..lines, lines[0]],
            ["extra physical closure entry"] = [..lines, new string('0', 64) + "  Extra.dll"],
            ["mismatched actual assembly SHA256"] = changedHash,
            ["invalid digest format"] = ["invalid  WindowsBase.dll", ..lines[1..]],
        };
        var temp = Path.Combine(Path.GetTempPath(), "editable-add-item-v1785-guard-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            foreach (var pair in cases)
            {
                var control = Path.Combine(temp, "CONTROL-SHA256SUMS");
                File.WriteAllLines(control, pair.Value);
                var rejected = false;
                try { ClosureGuard.Verify(["--closure-manifest", control]); }
                catch (InvalidDataException) { rejected = true; }
                catch (InvalidOperationException) { rejected = true; }
                if (!rejected) throw new InvalidOperationException("Accepted negative closure control: " + pair.Key);
            }
        }
        finally { Directory.Delete(temp, true); }
        Console.WriteLine("PASS five negative manifest controls against unchanged physical actual-eight baseline.");
    }
}
