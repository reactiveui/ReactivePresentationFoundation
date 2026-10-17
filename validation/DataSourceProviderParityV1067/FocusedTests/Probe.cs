using System.ComponentModel;
using System.Windows.Threading;

public static class Probe
{
    public static void Lifecycle()
    {
        var provider = new Caller.Provider();
        Check(provider.Data is null && provider.Error is null && provider.IsInitialLoadEnabled && !provider.Deferred, "Initial state");
        Check(ReferenceEquals(provider.Owner, Dispatcher.CurrentDispatcher), "Constructor captures current dispatcher");
        provider.Owner = provider.Owner;
        var changes = new List<string?>();
        PropertyChangedEventHandler handler = (_, e) => changes.Add(e.PropertyName);
        Caller.Subscribe(provider, handler);
        provider.IsInitialLoadEnabled = false;
        provider.IsInitialLoadEnabled = false;
        Check(provider.Deferred && changes.SequenceEqual(new[] { "IsInitialLoadEnabled", "IsInitialLoadEnabled" }), "Repeated setter notifications and initial suppression");
        provider.InitialLoad();
        Check(provider.Queries == 0, "Disabled initial query");
        provider.Refresh();
        Check(provider.Queries == 1 && !provider.Deferred, "Explicit refresh overrides suppression");
        provider.IsInitialLoadEnabled = true;
        provider.InitialLoad();
        Check(provider.Queries == 1, "Explicit refresh suppresses initial query");
        provider.Refresh();
        Check(provider.Queries == 2, "Explicit refresh always queries");
        Caller.Unsubscribe(provider, handler);
        var count = changes.Count;
        provider.IsInitialLoadEnabled = true;
        Check(changes.Count == count, "Interface event removal");
        var initial = new Caller.Provider();
        initial.Query = initial.InitialLoad;
        initial.InitialLoad();
        initial.InitialLoad();
        Check(initial.Queries == 1, "Initial query guarded before virtual dispatch");
        initial.Publish(new object());
        initial.InitialLoad();
        Check(initial.Queries == 1, "Successful publication retains initial-load guard");
        initial.Publish(new object(), new InvalidOperationException());
        initial.InitialLoad();
        Check(initial.Queries == 2, "Failure permits initial-load retry");
        var thrown = new Caller.Provider { Query = () => throw new ApplicationException() };
        try { thrown.InitialLoad(); } catch (ApplicationException) { }
        thrown.Query = null;
        thrown.InitialLoad();
        Check(thrown.Queries == 1, "Synchronous BeginQuery exception retains guard");
    }

    public static void Deferrals()
    {
        var provider = new Caller.Provider { IsInitialLoadEnabled = false };
        var outer = provider.DeferRefresh();
        Caller.Initialize(provider);
        var inner = provider.DeferRefresh();
        Caller.Initialize(provider);
        Check(provider.Deferred && provider.Queries == 0, "Nested begin does not query");
        inner.Dispose();
        inner.Dispose();
        Caller.EndInitialize(provider);
        Check(provider.Deferred && provider.Queries == 0, "Remaining nested scopes defer");
        outer.Dispose();
        Caller.EndInitialize(provider);
        Check(!provider.Deferred && provider.Queries == 1 && provider.Begins == 2 && provider.Ends == 2, "Last scope refreshes even when initial load disabled");
        outer.Dispose();
        Check(provider.Queries == 1, "Dispose idempotence");
        using (provider.DeferRefresh())
        {
            provider.Refresh();
            Check(provider.Queries == 2 && provider.Deferred, "Explicit refresh bypasses active scope");
        }
        Check(provider.Queries == 3, "Scope completion refreshes independently");
        var initial = new Caller.Provider();
        using (initial.DeferRefresh())
        {
            initial.InitialLoad();
            Check(initial.Queries == 1, "InitialLoad does not inspect defer level");
        }
        Check(initial.Queries == 2, "Initial query inside deferral still refreshes on exit");
        var unbalanced = new Caller.Provider();
        Caller.EndInitialize(unbalanced);
        Check(!unbalanced.Deferred && unbalanced.Queries == 0, "Unmatched EndInit follows canonical decrement semantics");
    }

    public static void Publication()
    {
        var provider = new Caller.Provider();
        var events = new List<string?>();
        var data = new object();
        var error = new InvalidOperationException("query failure");
        PropertyChangedEventHandler propertyHandler = (sender, e) => { Check(ReferenceEquals(sender, provider), "Property sender"); events.Add(e.PropertyName); };
        Caller.Subscribe(provider, propertyHandler);
        EventHandler dataHandler = (sender, e) => { Check(ReferenceEquals(sender, provider) && ReferenceEquals(e, EventArgs.Empty), "Data event arguments"); events.Add("DataChanged"); };
        provider.DataChanged += dataHandler;
        provider.Publish(data);
        Check(ReferenceEquals(provider.Data, data) && provider.Error is null && provider.Completions == 1, "Simple overload dispatches virtually");
        Check(events.SequenceEqual(new[] { "Data", "DataChanged" }), "Success notification order");
        events.Clear();
        var argument = new object();
        provider.Publish(data, error, arg =>
        {
            Check(ReferenceEquals(arg, argument) && provider.Data is null && ReferenceEquals(provider.Error, error), "Completion sees committed error state and exact argument");
            events.Add("Completion");
            return new object();
        }, argument);
        Check(events.SequenceEqual(new[] { "Completion", "Data", "DataChanged", "Error" }), "Error callback and notification order");
        events.Clear();
        provider.Publish(data, error);
        Check(events.SequenceEqual(new[] { "Data", "DataChanged" }), "Identical error reference does not notify Error again");
        events.Clear();
        provider.Publish(data, new InvalidOperationException("query failure"));
        Check(events.SequenceEqual(new[] { "Data", "DataChanged", "Error" }), "Different error identity notifies");
        events.Clear();
        provider.Publish(data);
        Check(ReferenceEquals(provider.Data, data) && provider.Error is null && events.SequenceEqual(new[] { "Data", "DataChanged", "Error" }), "Recovery clears error");
        events.Clear();
        provider.Publish(data);
        Check(events.SequenceEqual(new[] { "Data", "DataChanged" }), "Same data still notifies");
        provider.DataChanged -= dataHandler;
        Caller.Unsubscribe(provider, propertyHandler);
        provider.Publish(null);
        Check(provider.Data is null, "Null success with no listeners");
    }

    public static void WorkerPublication()
    {
        var owner = Dispatcher.CurrentDispatcher;
        var provider = new Caller.Provider();
        var ownerThread = Environment.CurrentManagedThreadId;
        var value = new object();
        var error = new ApplicationException("worker failure");
        var log = new List<string?>();
        var callbackThread = 0;
        var worker = new Thread(() => provider.Publish(value, error, _ =>
        {
            callbackThread = Environment.CurrentManagedThreadId;
            log.Add("Completion");
            return null!;
        }));
        Caller.Subscribe(provider, (_, e) => { Check(Environment.CurrentManagedThreadId == ownerThread, "Property callback thread"); log.Add(e.PropertyName); });
        provider.DataChanged += (_, _) => { Check(Environment.CurrentManagedThreadId == ownerThread, "Data event thread"); log.Add("DataChanged"); };
        worker.Start();
        Check(worker.Join(TimeSpan.FromSeconds(10)), "Worker completes without awaiting publication");
        Check(provider.Data is null && provider.Error is null && log.Count == 0, "Worker publication is queued");
        Drain(owner);
        Check(callbackThread == ownerThread && ReferenceEquals(provider.Error, error) && log.SequenceEqual(new[] { "Completion", "Data", "DataChanged", "Error" }), "Worker callback ordering on captured dispatcher");
        Caller.Provider? reassigned = null;
        var creator = new Thread(() => reassigned = new Caller.Provider());
        creator.Start();
        Check(creator.Join(TimeSpan.FromSeconds(10)), "Provider creation thread completes");
        Check(!ReferenceEquals(reassigned!.Owner, owner), "Different creation dispatcher");
        reassigned.Owner = owner;
        reassigned.Publish(value);
        Check(ReferenceEquals(reassigned.Data, value), "Protected dispatcher setter changes publication target");
    }

    public static void ExtensionPoints()
    {
        var empty = new Caller.EmptyProvider();
        empty.InitialLoad();
        empty.Refresh();
        Check(empty.Data is null && empty.Error is null, "Base BeginQuery is a no-op extension point");
        var provider = new Caller.EventProvider();
        var count = 0;
        PropertyChangedEventHandler handler = (_, _) => count++;
        Caller.Subscribe(provider, handler);
        provider.IsInitialLoadEnabled = false;
        Caller.Unsubscribe(provider, handler);
        provider.IsInitialLoadEnabled = true;
        Check(provider.Adds == 1 && provider.Removes == 1 && count == 1, "Interface event routes virtual protected accessors");
        using (provider.DeferRefresh()) { }
        var protectedEvents = new Caller.Provider();
        PropertyChangedEventArgs? actual = null;
        PropertyChangedEventHandler protectedHandler = (_, e) => actual = e;
        protectedEvents.AddProtected(protectedHandler);
        var args = new PropertyChangedEventArgs(null);
        protectedEvents.Notify(args);
        Check(ReferenceEquals(actual, args), "OnPropertyChanged retains argument identity");
        protectedEvents.RemoveProtected(protectedHandler);
        actual = null;
        protectedEvents.Notify(args);
        Check(actual is null, "Protected event removal");
    }

    public static void CompletionFailure()
    {
        var provider = new Caller.Provider();
        var failure = new ApplicationException("completion");
        var queryError = new InvalidOperationException("query");
        var notified = false;
        Caller.Subscribe(provider, (_, _) => notified = true);
        try
        {
            provider.Publish(new object(), queryError, _ => throw failure);
            throw new InvalidOperationException("Expected completion failure");
        }
        catch (ApplicationException actual) { Check(ReferenceEquals(actual, failure), "Exact completion exception"); }
        Check(provider.Data is null && ReferenceEquals(provider.Error, queryError) && !notified, "Completion failure retains state and suppresses subsequent notifications");
        provider.InitialLoad();
        Check(provider.Queries == 1, "Retry enabled before completion callback");
    }

    public static void NotificationFailure()
    {
        var provider = new Caller.Provider();
        var failure = new ApplicationException("notification");
        var dataChanged = false;
        var properties = new List<string?>();
        Caller.Subscribe(provider, (_, e) => { properties.Add(e.PropertyName); throw failure; });
        provider.DataChanged += (_, _) => dataChanged = true;
        try
        {
            provider.Publish(new object(), new InvalidOperationException());
            throw new InvalidOperationException("Expected notification failure");
        }
        catch (ApplicationException actual) { Check(ReferenceEquals(actual, failure), "Exact notification exception"); }
        Check(!dataChanged && properties.SequenceEqual(new[] { "Data" }) && provider.Error is not null, "Property notification failure stops later events after state commit");
    }

    private static void Drain(Dispatcher dispatcher)
    {
        var frame = new DispatcherFrame();
        dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
