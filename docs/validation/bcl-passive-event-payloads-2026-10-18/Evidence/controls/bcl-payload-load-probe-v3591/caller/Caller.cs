// SPDX-License-Identifier: MIT
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Documents.Serialization;
using System.Windows.Xps.Serialization;

// Compile once against genuine 10.0.13 REF owners; reuse these exact bytes.
public static class BclEventPayloadReferenceCaller
{
    private sealed class State { internal int Value; }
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
                    System.Runtime.Loader.AssemblyLoadContext.GetLoadContext(typeof(BclEventPayloadReferenceCaller).Assembly)!.LoadFromStream(probeStream);
                break;
            case "direct-native":
                // Observation-scope demonstration; no host-failure expectation is asserted.
                var native = System.Runtime.InteropServices.NativeLibrary.Load(probePath);
                System.Runtime.InteropServices.NativeLibrary.Free(native); break;
            default: throw new InvalidOperationException("Missing or unknown probe mode");
        }
        var state = new State(); var boxed = (object)42; var error = new InvalidOperationException("payload-error");
        foreach (var token in new object?[] { null, state, boxed })
        foreach (var cancelled in new[] { false, true })
        foreach (var failure in new Exception?[] { null, error })
            Exercise(cancelled, token, failure, -1, int.MinValue, int.MaxValue, cancelled ? null : state, false, false);
        (int Level, int Page, int Percent)[] raw =
        [ (int.MinValue, int.MinValue, int.MinValue), (-1, -1, -1), (0, 0, 0),
          (1, 1, 1), (2, 100, 100), (3, 101, 101), (int.MaxValue, int.MaxValue, int.MaxValue) ];
        foreach (var value in raw)
            Exercise(false, state, null, value.Level, value.Page, value.Percent, boxed, false, false);
        Exercise(true, null, error, -1, -1, -1, null, true, false);
        Exercise(false, boxed, null, 0, 0, 0, state, true, false);
        Exercise(true, state, error, int.MaxValue, int.MinValue, 101, state, false, true);
        Require(callbackCalls == 129, "Exactly 129 entered callbacks across 22 cases");
        Type[] types = [ typeof(WritingCompletedEventArgs), typeof(WritingCompletedEventHandler),
            typeof(XpsSerializationCompletedEventArgs), typeof(XpsSerializationCompletedEventHandler),
            typeof(XpsSerializationProgressChangedEventArgs), typeof(XpsSerializationProgressChangedEventHandler) ];
        Type[] bcl = [typeof(AsyncCompletedEventArgs), typeof(ProgressChangedEventArgs)];
        return JsonSerializer.Serialize(new
        {
            passed = true, callbackCalls, caseCount = 22, completionMatrixCases = 12, rawProgressCases = 7,
            nullArgsCases = 2, shortCircuitCases = 1,
            observations = types.Select(t => new { name = t.FullName, owner = t.Assembly.FullName, runtimeLocation = t.Assembly.Location, mvid = t.Assembly.ManifestModule.ModuleVersionId, fullPublicKey = Convert.ToHexString(t.Assembly.GetName().GetPublicKey() ?? []) }).ToArray(),
            owners = types.Select(t => t.Assembly).Distinct().Select(a => new { identity = a.FullName, runtimeLocation = a.Location, mvid = a.ManifestModule.ModuleVersionId, fullPublicKey = Convert.ToHexString(a.GetName().GetPublicKey() ?? []) }).ToArray(),
            bclBases = bcl.Select(t => new { name = t.FullName, owner = t.Assembly.FullName, runtimeLocation = t.Assembly.Location, mvid = t.Assembly.ManifestModule.ModuleVersionId, fullPublicKey = Convert.ToHexString(t.Assembly.GetName().GetPublicKey() ?? []) }).ToArray(),
            boundary = "Passive managed payloads and synchronous typed delegate callbacks only; no event producer, native backend, Windows serialization or asynchronous delegate support is claimed."
        });
    }

    // Every selected owner MemberRef occurs exactly once here. All cases use it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Exercise(bool cancelled, object? state, Exception? error, int level, int page, int percent, object? sender, bool nullArgs, bool throwFirst)
    {
        var writing = new WritingCompletedEventArgs(cancelled, state, error);
        var completed = new XpsSerializationCompletedEventArgs(cancelled, state, error);
        var progress = new XpsSerializationProgressChangedEventArgs((XpsWritingProgressChangeLevel)level, page, percent, state);
        if (state is State mutable) mutable.Value++;
        VerifyCompletion(writing, cancelled, state, error);
        VerifyCompletion(completed, cancelled, state, error);
        Require((int)progress.WritingLevel == level && progress.PageNumber == page, "Raw level/page retained");
        VerifyProgress(progress, percent, state);
        var expectedWriting = nullArgs ? null : writing;
        var expectedCompleted = nullArgs ? null : completed;
        var expectedProgress = nullArgs ? null : progress;
        var sentinel = new InvalidOperationException("callback-sentinel");
        var writingCalls = 0; var completedCalls = 0; var progressCalls = 0;
        WritingCompletedEventHandler writingHandler = [MethodImpl(MethodImplOptions.NoInlining)] (s, e) =>
        {
            callbackCalls++; writingCalls++;
            Require(ReferenceEquals(s, sender) && ReferenceEquals(e, expectedWriting), "Writing sender/args identity");
            if (throwFirst) throw sentinel;
        };
        XpsSerializationCompletedEventHandler completedHandler = [MethodImpl(MethodImplOptions.NoInlining)] (s, e) =>
        {
            callbackCalls++; completedCalls++;
            Require(ReferenceEquals(s, sender) && ReferenceEquals(e, expectedCompleted), "Completed sender/args identity");
            if (throwFirst) throw sentinel;
        };
        XpsSerializationProgressChangedEventHandler progressHandler = [MethodImpl(MethodImplOptions.NoInlining)] (s, e) =>
        {
            callbackCalls++; progressCalls++;
            Require(ReferenceEquals(s, sender) && ReferenceEquals(e, expectedProgress), "Progress sender/args identity");
            if (throwFirst) throw sentinel;
        };
        try { (writingHandler + writingHandler)(sender, expectedWriting); Require(!throwFirst, "Writing must throw"); }
        catch (InvalidOperationException ex) { Require(throwFirst && ReferenceEquals(ex, sentinel), "Writing throw identity"); }
        try { (completedHandler + completedHandler)(sender, expectedCompleted); Require(!throwFirst, "Completed must throw"); }
        catch (InvalidOperationException ex) { Require(throwFirst && ReferenceEquals(ex, sentinel), "Completed throw identity"); }
        try { (progressHandler + progressHandler)(sender, expectedProgress); Require(!throwFirst, "Progress must throw"); }
        catch (InvalidOperationException ex) { Require(throwFirst && ReferenceEquals(ex, sentinel), "Progress throw identity"); }
        var expectedCalls = throwFirst ? 1 : 2;
        Require(writingCalls == expectedCalls && completedCalls == expectedCalls && progressCalls == expectedCalls, "Multicast count/throw short circuit");
    }

    // Explicit BCL static parameter types keep inherited MemberRefs out of WPF counts.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void VerifyCompletion(AsyncCompletedEventArgs args, bool cancelled, object? state, Exception? error)
    {
        var actualState = args.UserState;
        Require(args.Cancelled == cancelled && ReferenceEquals(args.Error, error) && ReferenceEquals(actualState, state), "Completion cancellation/error/state identity without RaiseExceptionIfNecessary");
        if (state is State mutable) Require(((State)actualState!).Value == mutable.Value && mutable.Value > 0, "State mutation visible");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void VerifyProgress(ProgressChangedEventArgs args, int percent, object? state) =>
        Require(args.ProgressPercentage == percent && ReferenceEquals(args.UserState, state), "Unrestricted BCL progress and state identity");

    private static void Require(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }
}
