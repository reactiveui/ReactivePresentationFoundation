using ClipboardCsvParityV214;
using RPF.Platform.Rust;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Windows;

[NotInParallel]
public sealed class ClipboardCases
{
    private readonly List<object> _rows = new();

    [Test]
    public async Task FrozenPublicSourceAndActualOsTransport(CancellationToken cancellationToken)
    {
        using var audit = new InFlight();
        string output = Environment.GetEnvironmentVariable("CSV_V222_OUTPUT") ?? throw new InvalidOperationException("Independent launcher output required.");
        bool passed = false;
        string? failure = null;
        try
        {
            foreach (string name in Frozen.Actors.Append(Frozen.Name)) _ = System.Reflection.Assembly.Load(new AssemblyName(name));
            audit.Check();
            SourceMatrix();
            audit.Check();
            // Parent executes all whitelist paths in this one collector session. Independent
            // native processes then prove ownership/OS transfer without combining reports.
            var native = new RustClipboardBackend();
            string nonce = Guid.NewGuid().ToString("N");
            NativePayload.Write(native, nonce);
            NativePayload.Read(native, nonce);
            audit.Native(); audit.Check();
            await CrossProcess(audit, nonce, output, cancellationToken);
            audit.Check(); audit.Native();
            passed = true;
        }
        catch (Exception error) { failure = error.ToString(); throw; }
        finally { audit.Save(output, passed, new { rows = _rows, native = passed ? "PASS: actual FFI and independent owner/reader OS session" : "BLOCKED_OR_FAILED: no native or coverage acceptance" }, failure); }
    }

    private void SourceMatrix()
    {
        var backend = new RecordingBackend();
        Clipboard.Backend = backend;
        Check("frozen CSV public field", CanonicalCsvCalls.CsvName() == "Csv");
        string[] names = ["Text", "UnicodeText", "Rich Text Format", "HTML Format", "Csv", "Xaml"];
        for (int format = 0; format < names.Length; format++)
        {
            foreach (string payload in new[] { "", "a,b\r\n世界,😀", " ", "\t\r\n" })
            {
                backend.Clear();
                Check($"{format}: absent empty", CanonicalCsvCalls.Get(format) == string.Empty);
                Check($"{format}: absent false", !CanonicalCsvCalls.Contains(format));
                CanonicalCsvCalls.Set(payload, format);
                Check($"{format}: exact format", backend.Snapshot.GetFormats(false).SequenceEqual([names[format]]));
                Check($"{format}: exact stored payload", Equals(backend.Snapshot.GetData(names[format], false), payload));
                Check($"{format}: present", CanonicalCsvCalls.Contains(format));
                Check($"{format}: public roundtrip", CanonicalCsvCalls.Get(format) == payload);
                if (format is 4 or 5) Check($"{format}: CSV/Xaml independence", !backend.Snapshot.GetDataPresent(names[format == 4 ? 5 : 4], false));
                if (format == 4)
                {
                    Check("CSV no text aliases", !backend.Snapshot.GetDataPresent("Text") && !backend.Snapshot.GetDataPresent("UnicodeText"));
                    Check("CSV converted formats independent", backend.Snapshot.GetFormats(true).SequenceEqual(["Csv"]));
                }
            }
        }
        foreach (int invalid in new[] { -1, 6, int.MinValue, int.MaxValue })
        {
            Invalid("Set invalid", () => CanonicalCsvCalls.Set("payload", invalid));
            Invalid("Set empty invalid", () => CanonicalCsvCalls.Set("", invalid));
            Invalid("Get invalid", () => _ = CanonicalCsvCalls.Get(invalid));
            Invalid("Contains invalid", () => _ = CanonicalCsvCalls.Contains(invalid));
            Null("Null precedes invalid", () => CanonicalCsvCalls.Set(null!, invalid));
        }
        foreach (int valid in Enumerable.Range(0, 6)) Null("Null valid format", () => CanonicalCsvCalls.Set(null!, valid));
        void Invalid(string label, Action call)
        {
            int before = backend.Accesses;
            try { call(); throw new InvalidOperationException(label + ": no exception"); }
            catch (System.ComponentModel.InvalidEnumArgumentException error) { Check(label, error.ParamName == "format" && backend.Accesses == before); }
        }
        void Null(string label, Action call)
        {
            int before = backend.Accesses;
            try { call(); throw new InvalidOperationException(label + ": no exception"); }
            catch (ArgumentNullException error) { Check(label, error.ParamName == "text" && backend.Accesses == before); }
        }
    }

    private void Check(string label, bool passed) { _rows.Add(new { label, passed }); Guard.Require(passed, label); }

    private async Task CrossProcess(InFlight audit, string nonce, string output, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(45));
        using var writer = Start("write");
        Task<string> writerError = writer.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            string? ready = await writer.StandardOutput.ReadLineAsync(timeout.Token);
            Guard.Require(ready == "READY", "Actual owner failed publication: " + ready);
            using var reader = Start("read");
            Task<string> readOut = reader.StandardOutput.ReadToEndAsync(timeout.Token), readError = reader.StandardError.ReadToEndAsync(timeout.Token);
            try
            {
                await reader.WaitForExitAsync(timeout.Token);
                Guard.Require(reader.ExitCode == 0 && (await readOut).Trim() == "PASS", "Independent actual OS reader failed: " + await readError);
                Guard.Require(!writer.HasExited, "Native selection owner exited before independent read.");
                await writer.StandardInput.WriteLineAsync("RELEASE".AsMemory(), timeout.Token);
                await writer.StandardInput.FlushAsync(timeout.Token);
                await writer.WaitForExitAsync(timeout.Token);
                Guard.Require(writer.ExitCode == 0 && (await writer.StandardOutput.ReadToEndAsync(timeout.Token)).Trim() == "PASS", "Actual owner failed: " + await writerError);
                ValidateReceipt(output + ".native-write.json", writer.Id, "write");
                ValidateReceipt(output + ".native-read.json", reader.Id, "read");
                _rows.Add(new { label = "native independent writer/reader", passed = true, writerProcessId = writer.Id, readerProcessId = reader.Id });
            }
            finally { await Stop(reader); }
        }
        finally { await Stop(writer); }

        Process Start(string mode)
        {
            var start = new ProcessStartInfo(Environment.ProcessPath!) { WorkingDirectory = audit.Runner, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            start.ArgumentList.Add(Path.Combine(audit.Runner, "ClipboardCsvNativeV222.dll"));
            start.ArgumentList.Add(mode); start.ArgumentList.Add(nonce); start.ArgumentList.Add(output + ".native-" + mode + ".json");
            start.Environment["CSV_V222_PARENT_PID"] = Environment.ProcessId.ToString();
            return Process.Start(start)!;
        }
        void ValidateReceipt(string path, int processId, string mode)
        {
            using var receipt = JsonDocument.Parse(File.ReadAllText(path));
            var root = receipt.RootElement;
            Guard.Require(root.GetProperty("passed").GetBoolean() && root.GetProperty("processId").GetInt32() == processId && root.GetProperty("observations").GetProperty("parentProcessId").GetString() == Environment.ProcessId.ToString() && root.GetProperty("observations").GetProperty("nonce").GetString() == nonce && root.GetProperty("observations").GetProperty("mode").GetString() == mode, "Native receipt must match parent-owned child PID, nonce and mode.");
        }
    }

    private static async Task Stop(Process process)
    {
        if (process.HasExited) return;
        process.Kill(true);
        await process.WaitForExitAsync(CancellationToken.None);
    }

    private sealed class RecordingBackend : IClipboardBackend
    {
        public DataObject Snapshot { get; private set; } = new();
        public int Accesses { get; private set; }
        public IDataObject GetDataObject() { Accesses++; return new DataObject(Snapshot); }
        public void SetDataObject(IDataObject data, bool copy) { Accesses++; Guard.Require(!copy, "RPF transient transport baseline changed."); Snapshot = new DataObject(data); }
        public void Clear() => Snapshot = new();
    }
}
