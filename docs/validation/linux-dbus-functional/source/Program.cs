using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Channels;
using Tmds.DBus.Protocol;
using ProductBus = RPF.Linux.DBus.DBusConnection;
using ProductChange = RPF.Linux.DBus.DBusNameOwnerChange;

internal static class Program
{
    private static readonly List<object> Results = [];
    private static readonly ConcurrentQueue<object> Trace = new();
    private static int assertions;
    private static int failures;
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(4);
    private const string Root = "/dev/shm/rpf-dbus-independent-functional/sockets";
    public static async Task<int> Main(string[] args)
    {
        if (args is not [var report] || File.Exists(report)) throw new ArgumentException("NEW_REPORT_JSON");
        await Case("explicit-address-roundtrip-and-daemon-error", Roundtrip);
        await Case("fresh-session-and-private-system-override", Factories);
        await Case("watch-removal-and-token-lifetime", SignalRemoval);
        await Case("context-pump-signal-and-service-export", UiContextAndService);
        await Case("custom-service-unicode-and-error", CustomService);
        await Case("wait-cancellation-and-idempotent-disposal", CancellationAndDisposal);
        await Case("stalled-authentication-factory-cancellation", StalledAuthenticationCancellation);
        await Case("owned-daemon-disconnect", Disconnect);
        var assemblyInputs = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name is "RPF.Linux.DBus" or "Tmds.DBus.Protocol").Select(a => new { a.FullName, path = a.Location, sha256 = Hash(a.Location) }).ToArray();
        var result = new { passed = failures == 0, assertions, failures, cases = Results, trace = Trace.ToArray(), assemblyInputs,
            scope = "Real Linux private D-Bus only: own daemons, temporary names and own service. No real user/system bus, service activation, Browser, native WPF or AT-SPI provider certification." };
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(report))!);
        await using (var file = new FileStream(report, FileMode.CreateNew, FileAccess.Write)) await JsonSerializer.SerializeAsync(file, result, new JsonSerializerOptions { WriteIndented = true });
        Console.WriteLine(JsonSerializer.Serialize(new { result.passed, assertions, failures, caseCount = Results.Count }));
        return failures == 0 ? 0 : 1;
    }
    private static async Task Roundtrip()
    {
        await using var bus = await PrivateBus.StartAsync(Root);
        using var connection = await ProductBus.ConnectAsync(bus.Address).WaitAsync(Bound);
        Check(connection.Address == bus.Address, "explicit-address-retained");
        Check(connection.UniqueName is { Length: > 1 } name && name.StartsWith(':') && await connection.NameHasOwnerAsync(name).WaitAsync(Bound), "registered-unique-name");
        var id = await connection.GetIdAsync().WaitAsync(Bound);
        Check(id.Length > 0 && id == await connection.GetIdAsync().WaitAsync(Bound), "stable-bus-id");
        var names = await connection.ListNamesAsync().WaitAsync(Bound);
        Check(names.Contains("org.freedesktop.DBus") && names.Contains(connection.UniqueName!), "daemon-and-self-listed");
        var missing = TemporaryName();
        try { _ = await DaemonCalls.GetNameOwnerAsync(connection.ProtocolConnection, missing).WaitAsync(Bound); throw new InvalidOperationException("Expected genuine daemon error."); }
        catch (DBusErrorReplyException error)
        { Check(error.ErrorName == "org.freedesktop.DBus.Error.NameHasNoOwner", "exact-daemon-error-name"); Trace.Enqueue(new { phase = "daemon-error", error.ErrorName, error.ErrorMessage }); }
        Check(id == await connection.GetIdAsync().WaitAsync(Bound), "connection-healthy-after-error");
        Trace.Enqueue(new { phase = "roundtrip", bus.Address, bus.Pid, connection.UniqueName, id });
    }
    private static async Task Factories()
    {
        var sessionBefore = Environment.GetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS");
        var systemBefore = Environment.GetEnvironmentVariable("DBUS_SYSTEM_BUS_ADDRESS");
        await using var first = await PrivateBus.StartAsync(Root);
        await using var second = await PrivateBus.StartAsync(Root);
        try
        {
            Environment.SetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS", first.Address);
            using var a = await ProductBus.ConnectSessionAsync().WaitAsync(Bound);
            var firstId = await a.GetIdAsync().WaitAsync(Bound);
            Environment.SetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS", second.Address);
            using var b = await ProductBus.ConnectSessionAsync().WaitAsync(Bound);
            var secondId = await b.GetIdAsync().WaitAsync(Bound);
            Check(a.Address == first.Address && b.Address == second.Address && firstId != secondId, "session-address-read-fresh-no-cache");
            Environment.SetEnvironmentVariable("DBUS_SYSTEM_BUS_ADDRESS", second.Address);
            using var system = await ProductBus.ConnectSystemAsync().WaitAsync(Bound);
            Check(system.Address == second.Address && await system.GetIdAsync().WaitAsync(Bound) == secondId, "system-factory-private-override-only");
            Environment.SetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS", null);
            try { using var unexpected = await ProductBus.ConnectSessionAsync().WaitAsync(Bound); throw new Exception("Unset session unexpectedly opened a bus."); }
            catch (InvalidOperationException) { Check(true, "unset-session-no-autolaunch"); }
        }
        finally
        {
            Environment.SetEnvironmentVariable("DBUS_SESSION_BUS_ADDRESS", sessionBefore);
            Environment.SetEnvironmentVariable("DBUS_SYSTEM_BUS_ADDRESS", systemBefore);
        }
    }
    private static async Task SignalRemoval()
    {
        await using var bus = await PrivateBus.StartAsync(Root);
        using var receiver = await ProductBus.ConnectAsync(bus.Address).WaitAsync(Bound);
        using var publisher = await ProductBus.ConnectAsync(bus.Address).WaitAsync(Bound);
        var name = TemporaryName();
        var changes = Channel.CreateUnbounded<ProductChange>();
        var controlChanges = Channel.CreateUnbounded<ProductChange>();
        var rawChanges = Channel.CreateUnbounded<OwnerChange>();
        var delivered = 0;
        using var watch = await receiver.WatchNameOwnerChangedAsync(n => { if (n.HasValue && n.Value.Name == name) { Interlocked.Increment(ref delivered); changes.Writer.TryWrite(n.Value); } }).WaitAsync(Bound);
        using var control = await receiver.WatchNameOwnerChangedAsync(n => { if (n.HasValue && n.Value.Name == name) controlChanges.Writer.TryWrite(n.Value); }).WaitAsync(Bound);
        using var raw = await receiver.ProtocolConnection.AddMatchAsync(new MatchRule { Type = MessageType.Signal, Sender = "org.freedesktop.DBus", Interface = "org.freedesktop.DBus", Member = "NameOwnerChanged", Path = "/org/freedesktop/DBus", Arg0 = name }, DaemonCalls.ReadChange,
            (Notification<OwnerChange> n) => { if (n.HasValue) rawChanges.Writer.TryWrite(n.Value); }, synchronizationContext: null, flags: ObserverFlags.None, state: null).AsTask().WaitAsync(Bound);
        await publisher.ProtocolConnection.RequestNameAsync(name).WaitAsync(Bound);
        var accepted = await changes.Reader.ReadAsync().AsTask().WaitAsync(Bound);
        _ = await controlChanges.Reader.ReadAsync().AsTask().WaitAsync(Bound);
        var wire = await rawChanges.Reader.ReadAsync().AsTask().WaitAsync(Bound);
        Check(accepted.PreviousOwner == "" && accepted.NewOwner == publisher.UniqueName, "daemon-signal-body");
        Check(wire.Name == name && wire.OldOwner == "" && wire.NewOwner == publisher.UniqueName && wire.Sender == "org.freedesktop.DBus" && wire.Path == "/org/freedesktop/DBus" && wire.Interface == "org.freedesktop.DBus" && wire.Member == "NameOwnerChanged", "raw-daemon-signal-headers-and-payload");
        watch.Dispose();
        Check(await publisher.ProtocolConnection.ReleaseNameAsync(name).WaitAsync(Bound), "own-name-release");
        var released = await controlChanges.Reader.ReadAsync().AsTask().WaitAsync(Bound);
        Check(released.PreviousOwner == publisher.UniqueName && released.NewOwner == "", "positive-signal-after-removal-barrier");
        Check(Volatile.Read(ref delivered) == 1, "removed-watch-no-later-frame");
        using var token = new CancellationTokenSource();
        var cancelledDeliveries = 0;
        using var cancellable = await receiver.WatchNameOwnerChangedAsync(n => { if (n.HasValue && n.Value.Name == name) Interlocked.Increment(ref cancelledDeliveries); }, cancellationToken: token.Token).WaitAsync(Bound);
        token.Cancel();
        await publisher.ProtocolConnection.RequestNameAsync(name).WaitAsync(Bound);
        _ = await controlChanges.Reader.ReadAsync().AsTask().WaitAsync(Bound);
        Check(Volatile.Read(ref cancelledDeliveries) == 0, "watch-token-stops-future-frame");
        Trace.Enqueue(new { phase = "signals", accepted, wire, released, delivered, cancelledDeliveries });
    }
    private static async Task UiContextAndService()
    {
        await using var bus = await PrivateBus.StartAsync(Root);
        var observed = await ThreadContext.RunAsync(async () =>
        {
            var thread = Environment.CurrentManagedThreadId;
            var context = SynchronizationContext.Current!;
            await Task.Yield();
            Check(Environment.CurrentManagedThreadId == thread, "ui-pump-positive-yield");
            using var receiver = await ProductBus.ConnectAsync(bus.Address).WaitAsync(Bound);
            using var publisher = await ProductBus.ConnectAsync(bus.Address).WaitAsync(Bound);
            var name = TemporaryName();
            var completion = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var watch = await receiver.WatchNameOwnerChangedAsync(n => { if (n.HasValue && n.Value.Name == name) completion.TrySetResult(Environment.CurrentManagedThreadId); }, context).WaitAsync(Bound);
            await publisher.ProtocolConnection.RequestNameAsync(name).WaitAsync(Bound);
            Check(await completion.Task.WaitAsync(Bound) == thread, "explicit-ui-context-signal");
            Check(await receiver.GetIdAsync().WaitAsync(Bound) == await publisher.GetIdAsync().WaitAsync(Bound), "ui-context-daemon-roundtrip");
            var service = new EchoService(context);
            receiver.ProtocolConnection.AddMethodHandler(service);
            var ownServiceName = TemporaryName();
            await receiver.ProtocolConnection.RequestNameAsync(ownServiceName).WaitAsync(Bound);
            const string payload = "UI echo: 🌍 / Καλημέρα / 日本語";
            Check(await EchoService.EchoAsync(publisher.ProtocolConnection, ownServiceName, payload).WaitAsync(Bound) == payload, "ui-context-exported-service-roundtrip");
            Check(service.Calls.Count == 1 && service.Failures.IsEmpty && service.LastThread == thread, "ui-service-entered-once-on-owner-thread");
            Trace.Enqueue(new { phase = "ui-service", thread, calls = service.Calls.ToArray() });
            receiver.ProtocolConnection.RemoveMethodHandler(EchoService.ObjectPath);
        });
        Check(observed.Posts > 0, "ui-context-used-and-worker-joined");
        Trace.Enqueue(new { phase = "ui-context", observed.ThreadId, observed.Posts });
    }
    private static async Task CustomService()
    {
        await using var bus = await PrivateBus.StartAsync(Root);
        using var serviceConnection = await ProductBus.ConnectAsync(bus.Address).WaitAsync(Bound);
        using var client = await ProductBus.ConnectAsync(bus.Address).WaitAsync(Bound);
        var service = new EchoService();
        serviceConnection.ProtocolConnection.AddMethodHandler(service);
        var name = TemporaryName();
        await serviceConnection.ProtocolConnection.RequestNameAsync(name).WaitAsync(Bound);
        const string payload = "independent echo: é / 日本語 / 🌍";
        Check(await EchoService.EchoAsync(client.ProtocolConnection, name, payload).WaitAsync(Bound) == payload, "own-service-unicode-roundtrip");
        try { await EchoService.FailAsync(client.ProtocolConnection, name).WaitAsync(Bound); throw new Exception("Expected own service error."); }
        catch (DBusErrorReplyException error)
        { Check(error.ErrorName == EchoService.DeliberateError && error.ErrorMessage == EchoService.DeliberateMessage, "own-service-exact-error-name-and-message"); Trace.Enqueue(new { phase = "own-service-error", error.ErrorName, error.ErrorMessage }); }
        Check(await EchoService.EchoAsync(client.ProtocolConnection, name, payload).WaitAsync(Bound) == payload, "own-service-healthy-after-error");
        Check(service.Calls.Count == 3 && service.Failures.IsEmpty, "own-handler-entered-three-times");
        serviceConnection.ProtocolConnection.RemoveMethodHandler(EchoService.ObjectPath);
        Trace.Enqueue(new { phase = "own-service", name, calls = service.Calls.ToArray() });
    }
    private static async Task CancellationAndDisposal()
    {
        await using var bus = await PrivateBus.StartAsync(Root);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await ExpectCancellation(() => ProductBus.ConnectAsync(bus.Address, cancelled.Token), "pre-cancelled-factory");
        using var connection = await ProductBus.ConnectAsync(bus.Address).WaitAsync(Bound);
        await ExpectCancellation(() => connection.GetIdAsync(cancelled.Token), "pre-cancelled-method-wait");
        using var waitToken = new CancellationTokenSource();
        var wait = connection.WaitForDisconnectAsync(waitToken.Token);
        waitToken.Cancel();
        await ExpectCancellation(() => wait, "disconnect-wait-token");
        Check((await connection.GetIdAsync().WaitAsync(Bound)).Length > 0, "cancelled-wait-leaves-connection-usable");
        using var factoryToken = new CancellationTokenSource();
        using var factoryCompleted = await ProductBus.ConnectAsync(bus.Address, factoryToken.Token).WaitAsync(Bound);
        factoryToken.Cancel();
        Check((await factoryCompleted.GetIdAsync().WaitAsync(Bound)).Length > 0, "completed-factory-unregisters-cancellation");
        connection.Dispose(); connection.Dispose();
        try { _ = await connection.GetIdAsync().WaitAsync(Bound); throw new Exception("Disposed owner unexpectedly usable."); }
        catch (ObjectDisposedException) { Check(true, "idempotent-dispose-rejects-use"); }
    }
    private static async Task StalledAuthenticationCancellation()
    {
        Directory.CreateDirectory(Root);
        var path = Path.Combine(Root, "auth-" + Guid.NewGuid().ToString("N"));
        using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listener.Bind(new UnixDomainSocketEndPoint(path));
        listener.Listen(1);
        try
        {
            using var token = new CancellationTokenSource();
            var address = "unix:path=" + path;
            var accepted = listener.AcceptAsync(CancellationToken.None).AsTask();
            var opening = ProductBus.ConnectAsync(address, token.Token);
            using var peer = await accepted.WaitAsync(Bound);
            using var stream = new NetworkStream(peer, ownsSocket: false);
            var buffer = new byte[1024];
            var initial = await stream.ReadAsync(buffer.AsMemory(0, 1)).AsTask().WaitAsync(Bound);
            Check(initial == 1, "stalled-peer-authentication-really-entered");
            token.Cancel();
            await ExpectCancellation(() => opening, "in-flight-factory-authentication-cancel");
            var total = 0;
            while (true)
            {
                var read = await stream.ReadAsync(buffer).AsTask().WaitAsync(Bound);
                if (read == 0) break;
                total += read;
                Check(total < 4096, "stalled-peer-authentication-input-bound");
            }
            Check(true, "cancelled-factory-closes-owned-socket");
            Trace.Enqueue(new { phase = "stalled-peer", address, initial, drainedBytes = total });
        }
        finally { listener.Dispose(); if (File.Exists(path)) File.Delete(path); }
    }
    private static async Task Disconnect()
    {
        await using var bus = await PrivateBus.StartAsync(Root);
        using var connection = await ProductBus.ConnectAsync(bus.Address).WaitAsync(Bound);
        var wait = connection.WaitForDisconnectAsync();
        await bus.TerminateAsync();
        var reason = await wait.WaitAsync(Bound);
        Check(reason is not null, "owned-daemon-disconnect-observed");
        try { _ = await connection.GetIdAsync().WaitAsync(Bound); throw new Exception("Disconnected daemon unexpectedly answered."); }
        catch (Exception error) when (error is not TimeoutException && error.Message != "Disconnected daemon unexpectedly answered.")
        { Check(true, "post-disconnect-call-fails-without-hang"); Trace.Enqueue(new { phase = "disconnect", reason = Describe(reason!), afterCall = Describe(error) }); }
        connection.Dispose(); connection.Dispose();
    }
    private static async Task ExpectCancellation(Func<Task> operation, string label)
    {
        try { await operation().WaitAsync(Bound); throw new Exception("Expected cancellation: " + label); }
        catch (OperationCanceledException) { Check(true, label); }
    }
    private static async Task Case(string name, Func<Task> body)
    {
        var watch = Stopwatch.StartNew();
        try { await body(); Results.Add(new { name, passed = true, elapsedMs = watch.Elapsed.TotalMilliseconds }); }
        catch (Exception error) { failures++; Results.Add(new { name, passed = false, elapsedMs = watch.Elapsed.TotalMilliseconds, error = Describe(error) }); }
    }
    private static void Check(bool condition, string label)
    { Interlocked.Increment(ref assertions); if (!condition) throw new InvalidOperationException("Assertion failed: " + label); Trace.Enqueue(new { check = label, passed = true }); }
    private static object Describe(Exception error) => new { type = error.GetType().FullName, error.Message, error.HResult, stack = error.StackTrace, inner = error.InnerException is null ? null : Describe(error.InnerException) };
    private static string TemporaryName() => "org.rpf.CodexTest.n" + Guid.NewGuid().ToString("N");
    private static string Hash(string path) { using var input = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(input)); }
}
