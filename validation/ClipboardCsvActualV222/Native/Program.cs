using RPF.Platform.Rust;

if (args.Length != 3 || args[0] is not ("write" or "read")) throw new ArgumentException("Native write|read NONCE EXTERNAL_AUDIT_PATH");
using var audit = new InFlight();
var backend = new RustClipboardBackend();
bool passed = false;
string? failure = null;
try
{
    if (args[0] == "write")
    {
        NativePayload.Write(backend, args[1]);
        audit.Check(); audit.Native();
        Console.WriteLine("READY"); Console.Out.Flush();
        Guard.Require(Console.ReadLine() == "RELEASE", "Owner must remain alive until successful independent read.");
    }
    else
    {
        NativePayload.Read(backend, args[1]);
        audit.Check(); audit.Native();
    }
    passed = true;
}
catch (Exception error) { failure = error.ToString(); throw; }
finally { audit.Save(args[2], passed, new { mode = args[0], nonce = args[1], parentProcessId = Environment.GetEnvironmentVariable("CSV_V222_PARENT_PID"), formats = NativePayload.Names }, failure); }
Console.WriteLine("PASS");
