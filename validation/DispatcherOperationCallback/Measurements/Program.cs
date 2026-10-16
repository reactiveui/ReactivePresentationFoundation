using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Threading;

const int warmup = 20000;
const int iterations = 200000;
var payload = new object();
DispatcherOperationCallback callback = Identity;
for (var index = 0; index < warmup; ++index) GC.KeepAlive(callback(payload));
for (var index = 0; index < warmup; ++index) GC.KeepAlive(new object());
var allocated = GC.GetAllocatedBytesForCurrentThread();
for (var index = 0; index < iterations; ++index) GC.KeepAlive(new object());
var positive = GC.GetAllocatedBytesForCurrentThread() - allocated;
_ = Stopwatch.GetTimestamp();
allocated = GC.GetAllocatedBytesForCurrentThread();
var started = Stopwatch.GetTimestamp();
var correct = true;
for (var index = 0; index < iterations; ++index) correct &= ReferenceEquals(callback(payload), payload);
var elapsed = Stopwatch.GetTimestamp() - started;
allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
var path = typeof(DispatcherOperationCallback).Assembly.Location;
Console.WriteLine(JsonSerializer.Serialize(new { passed = correct && allocated == 0 && positive >= iterations * 24L, product = path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), iterations, correct, bytesPerCachedInvocation = (double)allocated / iterations, positiveControlBytesPerObject = (double)positive / iterations, elapsedTicks = elapsed, frequency = Stopwatch.Frequency, scope = "Cached intrinsic delegate direct-call allocation, with positive allocation/identity controls. Post-only new API; no fabricated before API or native WPF timing claim." }));
return correct && allocated == 0 && positive >= iterations * 24L ? 0 : 1;

static object Identity(object arg) => arg;
