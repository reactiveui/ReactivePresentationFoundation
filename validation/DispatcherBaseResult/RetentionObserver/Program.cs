using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Threading;

var method = typeof(DispatcherOperation).GetProperty("Result", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)?.GetMethod;
var getter = method?.CreateDelegate<Func<DispatcherOperation, object?>>();
var records = new List<object>();
var passed = true;
string[] scenarios = ["scalar-callback-owner", "generic-self-payload", "legacy-self-payload", "aborted-legacy-target-and-argument", "faulted-legacy-target-and-argument", "faulted-legacy-exception-owns-argument"];
foreach (var scenario in scenarios)
{
    var state = Create(scenario);
    var outcome = InspectTask(state);
    Collect();
    var ownerAliveWhileHeld = state.Owner.IsAlive;
    var argumentAliveWhileHeld = state.Argument?.IsAlive;
    var resultIdentity = ObserveResult(state, getter);
    state.Operation = null;
    Collect();
    var ownerAliveAfterRelease = state.Owner.IsAlive;
    var argumentAliveAfterRelease = state.Argument?.IsAlive;
    GC.KeepAlive(state.Dispatcher);
    var expectedOwnerHeld = scenario == "generic-self-payload" || (scenario == "legacy-self-payload" && getter is not null);
    var expectedArgumentHeld = scenario == "faulted-legacy-exception-owns-argument";
    passed &= ownerAliveWhileHeld == expectedOwnerHeld && !ownerAliveAfterRelease && (argumentAliveWhileHeld ?? false) == expectedArgumentHeld && argumentAliveAfterRelease != true;
    passed &= outcome.Faulted == scenario.StartsWith("faulted-", StringComparison.Ordinal);
    passed &= outcome.ExceptionOwnsArgument == expectedArgumentHeld;
    if (getter is not null && expectedOwnerHeld) passed &= resultIdentity == true;
    records.Add(new { scenario, ownerAliveWhileHeld, expectedOwnerHeld, resultIdentity, argumentAliveWhileHeld, expectedArgumentHeld, ownerAliveAfterRelease, argumentAliveAfterRelease, taskFaulted = outcome.Faulted, outcome.ExceptionType, outcome.ExceptionOwnsArgument });
}

var clock = ObserveClockAdmission(getter is not null);
passed &= clock.Passed;
var product = typeof(DispatcherOperation).Assembly.Location;
Console.WriteLine(JsonSerializer.Serialize(new { product, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(product))), baseResultAvailable = getter is not null, passed, records, clockAdmission = clock }));
return passed ? 0 : 1;

[MethodImpl(MethodImplOptions.NoInlining)]
static RetainedState Create(string scenario)
{
    var dispatcher = new Dispatcher();
    dispatcher.UnhandledException += static (_, arguments) => arguments.Handled = true;
    var owner = new Owner();
    DispatcherOperation operation;
    WeakReference? argument = null;
    switch (scenario)
    {
        case "scalar-callback-owner": operation = dispatcher.InvokeAsync(owner.ReadValue); break;
        case "generic-self-payload": operation = dispatcher.InvokeAsync(owner.ReadSelf); break;
        case "legacy-self-payload": operation = dispatcher.BeginInvoke((Delegate)(Func<Owner>)owner.ReadSelf); break;
        case "aborted-legacy-target-and-argument":
        case "faulted-legacy-target-and-argument":
        case "faulted-legacy-exception-owns-argument":
            var value = new object();
            argument = new(value);
            Func<object, object> callback = scenario == "faulted-legacy-exception-owns-argument" ? owner.ThrowRetainingArgument
                : scenario == "faulted-legacy-target-and-argument" ? owner.ThrowWithoutArgument : owner.ReadArgument;
            operation = dispatcher.BeginInvoke((Delegate)callback, value);
            if (scenario == "aborted-legacy-target-and-argument") _ = operation.Abort();
            break;
        default: throw new ArgumentException("Unknown retention scenario.");
    }

    dispatcher.Pump();
    return new(dispatcher, operation, new(owner), argument);
}

[MethodImpl(MethodImplOptions.NoInlining)]
static (bool Faulted, string? ExceptionType, bool ExceptionOwnsArgument) InspectTask(RetainedState state)
{
    var task = state.Operation!.Task;
    var exception = task.Exception?.InnerException;
    if (exception is TargetInvocationException invocation) exception = invocation.InnerException;
    return (task.IsFaulted, exception?.GetType().FullName, exception?.Data.Contains("payload") == true);
}

[MethodImpl(MethodImplOptions.NoInlining)]
static bool? ObserveResult(RetainedState state, Func<DispatcherOperation, object?>? getter)
{
    if (getter is null) return null;
    var target = state.Owner.Target;
    return target is null ? null : ReferenceEquals(getter(state.Operation!), target);
}

static ClockObservation ObserveClockAdmission(bool resultAvailable)
{
    var provider = new RejectingClock();
    var dispatcher = new Dispatcher(provider);
    Func<int> callback = static () => 42;
    DispatcherOperation? operation = null;
    var first = Capture(() => operation = dispatcher.BeginInvoke((Delegate)callback));
    var initialStatus = operation?.Status.ToString();
    dispatcher.InvokeShutdown();
    var stopped = Capture(() => _ = dispatcher.BeginInvoke((Delegate)callback));
    var missing = Capture(() => _ = dispatcher.BeginInvoke(method: null!, args: []));
    var passed = missing is ArgumentNullException { ParamName: "method" };
    passed &= resultAvailable
        ? first is null && initialStatus == "Pending" && operation!.Status == DispatcherOperationStatus.Aborted && stopped is InvalidOperationException && provider.Reads == 0
        : first is ClockRejectedException && stopped is ClockRejectedException && provider.Reads == 2;
    return new(passed, provider.Reads, first?.GetType().FullName, initialStatus, stopped?.GetType().FullName, missing?.GetType().FullName, "RPF TimeProvider extension only; native WPF has no such constructor");
}

static Exception? Capture(Action callback)
{
    try { callback(); return null; }
    catch (Exception exception) { return exception; }
}

[MethodImpl(MethodImplOptions.NoInlining)]
static void Collect()
{
    for (var index = 0; index < 3; index++)
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }
}

sealed class RetainedState(Dispatcher dispatcher, DispatcherOperation operation, WeakReference owner, WeakReference? argument)
{
    public Dispatcher Dispatcher { get; } = dispatcher;
    public DispatcherOperation? Operation { get; set; } = operation;
    public WeakReference Owner { get; } = owner;
    public WeakReference? Argument { get; } = argument;
}

sealed record ClockObservation(bool Passed, int TimestampReads, string? FirstAdmissionError, string? AdmittedStatus, string? StoppedAdmissionError, string? NullMethodError, string Scope);

sealed class RejectingClock : TimeProvider
{
    public int Reads { get; private set; }
    public override long GetTimestamp()
    {
        Reads++;
        throw new ClockRejectedException();
    }
}

sealed class ClockRejectedException : Exception;

sealed class Owner
{
    private readonly int _value = 42;
    public int ReadValue() => _value;
    public Owner ReadSelf() => this;
    public object ReadArgument(object value)
    {
        GC.KeepAlive(this);
        return value;
    }

    public object ThrowWithoutArgument(object value)
    {
        GC.KeepAlive(this);
        GC.KeepAlive(value);
        throw new InvalidOperationException("legacy failure without user payload");
    }

    public object ThrowRetainingArgument(object value)
    {
        GC.KeepAlive(this);
        var exception = new InvalidOperationException("legacy failure intentionally owning its argument");
        exception.Data["payload"] = value;
        throw exception;
    }
}
