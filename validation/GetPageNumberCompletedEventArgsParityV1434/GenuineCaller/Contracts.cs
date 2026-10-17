using System.ComponentModel;
using System.Reflection;
using System.Windows.Documents;

public static class GetPageNumberCompletedEventArgsReferenceCaller
{
    public static void Verify()
    {
        Construction();
        IntegerBoundaries();
        CompletionMatrix();
        IndependentState();
        Inheritance();
        DelegateIdentity();
        DelegateMulticast();
    }

    public static void Construction()
    {
        var position = new Position();
        var state = new object();
        var args = new GetPageNumberCompletedEventArgs(contentPosition: position, pageNumber: 7, error: null!, cancelled: false, userState: state);
        Require(args is AsyncCompletedEventArgs, "AsyncCompletedEventArgs inheritance");
        Require(ReferenceEquals(args.ContentPosition, position) && args.PageNumber == 7, "Named arguments and result identity");
        Require(args.Error is null && !args.Cancelled && ReferenceEquals(args.UserState, state), "Completion state");
        Require(args.GetType().Assembly.GetName().Name == "PresentationCore", "Physical owner");
        Require(typeof(GetPageNumberCompletedEventHandler).Assembly == args.GetType().Assembly, "Delegate owner");
    }

    public static void IntegerBoundaries()
    {
        foreach (var page in new[] { int.MinValue, -1, 0, 1, int.MaxValue })
        {
            foreach (var position in new ContentPosition?[] { null, ContentPosition.Missing, new Position() })
            {
                var args = new GetPageNumberCompletedEventArgs(position!, page, null!, false, null!);
                Require(args.PageNumber == page && ReferenceEquals(args.ContentPosition, position), "Unvalidated null and signed boundary results");
                Require(args.PageNumber == page && ReferenceEquals(args.ContentPosition, position), "Repeated result reads");
                Require(args.UserState is null, "Null user state retained");
            }
        }
    }

    public static void CompletionMatrix()
    {
        foreach (var cancelled in new[] { false, true })
        {
            foreach (var error in new Exception?[] { null, new Exception("failure"), new OperationCanceledException("original cancellation") })
            {
                foreach (var position in new ContentPosition?[] { null, new Position() })
                {
                    var state = new object();
                    var args = new GetPageNumberCompletedEventArgs(position!, -23, error!, cancelled, state);
                    var baseline = new CompletionProbe(error, cancelled, state);
                    Require(ReferenceEquals(args.Error, error) && args.Cancelled == cancelled && ReferenceEquals(args.UserState, state), "Inherited state available even on failure");
                    for (var repeat = 0; repeat < 2; repeat++)
                    {
                        var expected = Capture(baseline.Check);
                        Compare(expected, Capture(() => { _ = args.ContentPosition; }), error);
                        Compare(expected, Capture(() => { _ = args.PageNumber; }), error);
                        if (expected is null)
                            Require(ReferenceEquals(args.ContentPosition, position) && args.PageNumber == -23, "Successful results retained");
                    }
                }
            }
        }
    }

    public static void IndependentState()
    {
        var first = new GetPageNumberCompletedEventArgs(new Position(), 17, null!, false, new object());
        var second = new GetPageNumberCompletedEventArgs(new Position(), 29, null!, false, new object());
        Require(!ReferenceEquals(first.ContentPosition, second.ContentPosition) && !ReferenceEquals(first.UserState, second.UserState), "Independent reference state");
        Require(first.PageNumber == 17 && second.PageNumber == 29, "Independent result state");
    }

    public static void Inheritance()
    {
        var position = new Position();
        var args = new Derived(position);
        Require(ReferenceEquals(args.ContentPosition, position) && args.PageNumber == int.MinValue, "Public unsealed class construction");
    }

    public static void DelegateIdentity()
    {
        var sender = new object();
        var args = new Derived(new Position());
        object? receivedSender = null;
        GetPageNumberCompletedEventArgs? receivedArgs = null;
        GetPageNumberCompletedEventHandler handler = (s, e) => { receivedSender = s; receivedArgs = e; };
        handler(sender, args);
        Require(ReferenceEquals(sender, receivedSender) && ReferenceEquals(args, receivedArgs), "Delegate reference identity");
        handler(null!, null!);
        Require(receivedSender is null && receivedArgs is null, "Null delegate arguments");
    }

    public static void DelegateMulticast()
    {
        var calls = new List<int>();
        GetPageNumberCompletedEventHandler first = (_, _) => calls.Add(1);
        GetPageNumberCompletedEventHandler second = (_, _) => calls.Add(2);
        var combined = first + second;
        combined(null!, null!);
        Require(calls.SequenceEqual(new[] { 1, 2 }), "Multicast order");
        calls.Clear();
        combined -= first;
        combined!(null!, null!);
        Require(calls.SequenceEqual(new[] { 2 }), "Delegate removal");
    }

    private static Exception? Capture(Action action)
    {
        try { action(); return null; }
        catch (Exception exception) { return exception; }
    }

    private static void Compare(Exception? expected, Exception? actual, Exception? error)
    {
        Require(expected?.GetType() == actual?.GetType() && expected?.Message == actual?.Message, "BCL error and cancellation precedence");
        if (error is not null)
            Require(actual is TargetInvocationException && ReferenceEquals(actual.InnerException, error), "Original error identity retained in wrapper");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Position : ContentPosition;
    private sealed class Derived(ContentPosition position) : GetPageNumberCompletedEventArgs(position, int.MinValue, null!, false, null!);
    private sealed class CompletionProbe(Exception? error, bool cancelled, object state) : AsyncCompletedEventArgs(error, cancelled, state)
    {
        public void Check() => RaiseExceptionIfNecessary();
    }
}
