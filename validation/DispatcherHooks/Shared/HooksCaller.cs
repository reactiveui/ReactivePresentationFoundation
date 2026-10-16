using System.Windows.Threading;

namespace RPF.Validation.DispatcherHooks;

public static class HooksCaller
{
    public static string Exercise(Dispatcher dispatcher)
    {
        System.Windows.Threading.DispatcherHooks hooks = dispatcher.Hooks;
        if (!ReferenceEquals(hooks, dispatcher.Hooks)) throw new InvalidOperationException("Hooks identity changed.");
        var trace = new List<string>();
        DispatcherHookEventHandler operation = (object sender, DispatcherHookEventArgs e) =>
        {
            if (!ReferenceEquals(sender, hooks) || !ReferenceEquals(e.Dispatcher, dispatcher)) throw new InvalidOperationException("Wrong owner.");
            DispatcherOperation observed = e.Operation;
            trace.Add(observed.Status.ToString());
        };
        DispatcherFrame? idleFrame = null;
        EventHandler inactive = (object? sender, EventArgs e) => { if (!ReferenceEquals(sender, hooks) || !ReferenceEquals(e, EventArgs.Empty)) throw new InvalidOperationException("Wrong inactive source."); trace.Add("Inactive"); if (idleFrame is not null) idleFrame.Continue = false; };
        hooks.OperationPosted += operation;
        hooks.OperationStarted += operation;
        hooks.OperationCompleted += operation;
        hooks.OperationAborted += operation;
        hooks.OperationPriorityChanged += operation;
        hooks.DispatcherInactive += inactive;
        var completed = dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)(() => trace.Add("Callback")));
        var args = new DispatcherHookEventArgs(completed);
        if (!ReferenceEquals(args.Operation, completed) || !ReferenceEquals(args.Dispatcher, dispatcher)) throw new InvalidOperationException("Args identity changed.");
        completed.Priority = DispatcherPriority.Normal;
        if (completed.Wait(TimeSpan.FromSeconds(5)) != DispatcherOperationStatus.Completed) throw new InvalidOperationException("Completion failed.");
        var aborted = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Action)(() => throw new InvalidOperationException("Aborted callback ran.")));
        if (!aborted.Abort()) throw new InvalidOperationException("Abort failed.");
        idleFrame = new DispatcherFrame();
        Dispatcher.PushFrame(idleFrame);
        hooks.OperationPosted -= operation;
        hooks.OperationStarted -= operation;
        hooks.OperationCompleted -= operation;
        hooks.OperationAborted -= operation;
        hooks.OperationPriorityChanged -= operation;
        hooks.DispatcherInactive -= inactive;
        return string.Join(",", trace);
    }
}
