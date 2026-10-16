using System;
using System.Windows;
using System.Windows.Controls;
namespace InitializationSettlement;

// Admission source only; not compiled or executed yet. No native WPF ordering claim.
public static class Journal
{
    public static ResourceDictionary? Captured;
    public static Action<ResourceDictionary>? Constructed;
    public static Action? EntryCallback;
    public static readonly Exception BodyError = new InvalidOperationException("body-sentinel");
}
public partial class FailureDictionary : ResourceDictionary
{
    public FailureDictionary()
    {
        Journal.Constructed?.Invoke(this);
        InitializeComponent();
    }
}
public partial class ResourceOwner : Grid
{
}
public sealed class Entry
{
    public Entry() => Journal.EntryCallback?.Invoke();
}
public static class PublicCalls
{
    // Planned portable-before diagnostic. A callback captures the not-yet-complete
    // dictionary from its constructor; a later entry constructor observes the phase.
    // Assertions must become observations from the actual private closure before approval.
    public static object DictionaryFailure()
    {
        Journal.Captured = null;
        var phaseOpenInCallback = false;
        var constructedCallbacks = 0;
        var entryCallbacks = 0;
        Journal.Constructed = dictionary => { constructedCallbacks++; Journal.Captured = dictionary; };
        Journal.EntryCallback = () =>
        {
            entryCallbacks++;
            var target = ReadCaptured() ?? throw new InvalidOperationException("Capture callback was not reached.");
            try { target.BeginInit(); }
            catch (InvalidOperationException) { phaseOpenInCallback = true; }
            throw Journal.BodyError;
        };
        Exception? first = null;
        try { _ = new FailureDictionary(); }
        catch (Exception error) { first = error; }
        var captured = ReadCaptured() ?? throw new InvalidOperationException("Capture callback was not reached.");
        var stuckAfterBody = false;
        try { captured.BeginInit(); }
        catch (InvalidOperationException) { stuckAfterBody = true; }
        // Explicit diagnostic cleanup, never a generated-code retry or claimed settlement.
        captured.EndInit();
        captured.BeginInit();
        captured.EndInit();
        Journal.Constructed = null;
        Journal.EntryCallback = null;
        Journal.Captured = null;
        return new { phaseOpenInCallback, stuckAfterBody, firstErrorSame = ReferenceEquals(first, Journal.BodyError),
            firstErrorType = first?.GetType().FullName, firstErrorMessage = first?.Message,
            constructedCallbacks, entryCallbacks, ownerThread = Environment.CurrentManagedThreadId };
    }

    private static ResourceDictionary? ReadCaptured() => System.Threading.Volatile.Read(ref Journal.Captured);
}
