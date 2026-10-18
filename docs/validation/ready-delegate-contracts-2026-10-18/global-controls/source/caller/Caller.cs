// SPDX-License-Identifier: MIT
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.CompilerServices;
using System.Text.Json;

// Compile once against pinned genuine REF owners; reuse these bytes on every candidate.
public static class ReadyDelegateContractsReferenceCaller
{
    private static int callbackCalls;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string Run()
    {
        callbackCalls = 0;
        // Explicit negative-control caller only; preserve the normal caller bytes elsewhere.
        var probePath = Environment.GetEnvironmentVariable("RPF_NEGATIVE_ASSEMBLY_PATH") ?? throw new InvalidOperationException("Missing probe path");
        switch (Environment.GetEnvironmentVariable("RPF_NEGATIVE_LOAD_MODE"))
        {
            case "unknown-default":
            case "no-default-wpf":
                System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(probePath); break;
            case "load-file":
                System.Reflection.Assembly.LoadFile(probePath); break;
            case "other-alc":
                var other = new System.Runtime.Loader.AssemblyLoadContext("RootNegativeOther", isCollectible: true);
                other.LoadFromAssemblyPath(probePath); other.Unload(); break;
            case "direct-guard-stream":
                using (var probeStream = File.OpenRead(probePath))
                    System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(ReadyDelegateContractsReferenceCaller).Assembly)!.LoadFromStream(probeStream);
                break;
            case "direct-native":
                // Observation-scope demonstration; no host-failure expectation is asserted.
                var native = System.Runtime.InteropServices.NativeLibrary.Load(probePath);
                System.Runtime.InteropServices.NativeLibrary.Free(native); break;
            default: throw new InvalidOperationException("Missing or unknown probe mode");
        }
        Verify();
        Require(callbackCalls == 34, "Expected exactly 34 entered callbacks");
        Type[] types = [typeof(MSG), typeof(ThreadMessageEventHandler), typeof(InitializingNewItemEventArgs), typeof(InitializingNewItemEventHandler)];
        return JsonSerializer.Serialize(new
        {
            passed = true, callbackCalls, threadMatrixCases = 16, itemIdentityCases = 12,
            observations = types.Select(t => new { name = t.FullName, owner = t.Assembly.FullName, runtimeLocation = t.Assembly.Location, mvid = t.Assembly.ManifestModule.ModuleVersionId, fullPublicKey = Convert.ToHexString(t.Assembly.GetName().GetPublicKey() ?? []) }).ToArray(),
            owners = types.Select(t => t.Assembly).Distinct().Select(a => new { identity = a.FullName, runtimeLocation = a.Location, mvid = a.ManifestModule.ModuleVersionId, fullPublicKey = Convert.ToHexString(a.GetName().GetPublicKey() ?? []) }).ToArray(),
            boundary = "Managed typed delegate callbacks only; no message pump, DataGrid producer, asynchronous delegate support, native or Windows behavior is claimed."
        });
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Verify()
    {
        ThreadMessageMutation();
        ThreadMessageMulticast();
        ThreadMessageException();
        InitializingItemIdentity();
        InitializingItemMulticast();
        InitializingItemException();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ThreadMessageMutation()
    {
        int[] values = [int.MinValue, -1, 0, 1, 17, 31, 65535, int.MaxValue];
        foreach (var value in values)
        foreach (var initialHandled in new[] { false, true })
        {
            var message = CreateMessage(value);
            var handled = initialHandled;
            var calls = 0;
            ThreadMessageEventHandler handler = [MethodImpl(MethodImplOptions.NoInlining)] (ref MSG msg, ref bool wasHandled) =>
            {
                callbackCalls++;
                AssertMessage(msg, value);
                Require(wasHandled == initialHandled, "Initial handled value");
                msg = CreateMessage(~value);
                wasHandled = !wasHandled;
                calls++;
            };
            handler(ref message, ref handled);
            Require(calls == 1 && handled == !initialHandled, "Both ref outputs reach caller");
            AssertMessage(message, ~value);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ThreadMessageMulticast()
    {
        var order = 0;
        ThreadMessageEventHandler first = [MethodImpl(MethodImplOptions.NoInlining)] (ref MSG msg, ref bool handled) =>
        {
            callbackCalls++;
            Require(order++ == 0 && !handled, "First callback order");
            msg = CreateMessage(31); handled = true;
        };
        ThreadMessageEventHandler second = [MethodImpl(MethodImplOptions.NoInlining)] (ref MSG msg, ref bool handled) =>
        {
            callbackCalls++;
            Require(order++ == 1 && handled, "Second callback observes handled");
            AssertMessage(msg, 31); msg = CreateMessage(17); handled = false;
        };
        var message = CreateMessage(0); var handled = false;
        (first + second)(ref message, ref handled);
        Require(order == 2 && !handled, "Multicast final ref output"); AssertMessage(message, 17);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ThreadMessageException()
    {
        var expected = new InvalidOperationException("sentinel"); var laterCalls = 0;
        ThreadMessageEventHandler first = [MethodImpl(MethodImplOptions.NoInlining)] (ref MSG msg, ref bool handled) =>
        { callbackCalls++; msg = CreateMessage(31); handled = true; throw expected; };
        ThreadMessageEventHandler second = [MethodImpl(MethodImplOptions.NoInlining)] (ref MSG msg, ref bool handled) => { callbackCalls++; laterCalls++; };
        var message = CreateMessage(17); var handled = false;
        try { (first + second)(ref message, ref handled); throw new Exception("Expected callback exception"); }
        catch (InvalidOperationException ex) { Require(ReferenceEquals(ex, expected), "Exception identity"); }
        Require(handled && laterCalls == 0, "Exception stops multicast with ref outputs preserved"); AssertMessage(message, 31);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void InitializingItemIdentity()
    {
        foreach (var item in new object?[] { new object(), null, 42 })
        foreach (var sender in new object?[] { new object(), null })
        foreach (var nullArgs in new[] { false, true })
        {
            var args = nullArgs ? null : new InitializingNewItemEventArgs(item);
            var calls = 0;
            InitializingNewItemEventHandler handler = [MethodImpl(MethodImplOptions.NoInlining)] (actualSender, e) =>
            {
                callbackCalls++;
                Require(ReferenceEquals(actualSender, sender) && ReferenceEquals(e, args), "Sender/args identity including null");
                if (e is not null) Require(ReferenceEquals(e.NewItem, item), "Item identity including null and boxed value");
                calls++;
            };
            handler(sender, args); Require(calls == 1, "Exactly one typed callback");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void InitializingItemMulticast()
    {
        var sender = new object(); var item = new object(); var args = new InitializingNewItemEventArgs(item); var order = 0;
        InitializingNewItemEventHandler first = [MethodImpl(MethodImplOptions.NoInlining)] (s, e) =>
        { callbackCalls++; Require(order++ == 0 && ReferenceEquals(s, sender) && ReferenceEquals(e, args), "First item callback"); };
        InitializingNewItemEventHandler second = [MethodImpl(MethodImplOptions.NoInlining)] (s, e) =>
        { callbackCalls++; Require(order++ == 1 && ReferenceEquals(s, sender) && ReferenceEquals(e.NewItem, item), "Second item callback"); };
        (first + second)(sender, args); Require(order == 2, "Item multicast count");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void InitializingItemException()
    {
        var expected = new InvalidOperationException("sentinel"); var laterCalls = 0;
        InitializingNewItemEventHandler first = [MethodImpl(MethodImplOptions.NoInlining)] (s, e) => { callbackCalls++; throw expected; };
        InitializingNewItemEventHandler second = [MethodImpl(MethodImplOptions.NoInlining)] (s, e) => { callbackCalls++; laterCalls++; };
        try { (first + second)(null, null); throw new Exception("Expected callback exception"); }
        catch (InvalidOperationException ex) { Require(ReferenceEquals(ex, expected), "Item exception identity"); }
        Require(laterCalls == 0, "Item exception stops multicast");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static MSG CreateMessage(int value) => new()
    {
        hwnd = new IntPtr(value), message = value, wParam = new IntPtr(~value),
        lParam = new IntPtr(value), time = ~value, pt_x = value, pt_y = ~value,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AssertMessage(MSG msg, int value) => Require(
        msg.hwnd == new IntPtr(value) && msg.message == value && msg.wParam == new IntPtr(~value) &&
        msg.lParam == new IntPtr(value) && msg.time == ~value && msg.pt_x == value && msg.pt_y == ~value,
        "Whole MSG round trip through ref parameter");

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
}
