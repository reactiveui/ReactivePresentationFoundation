using System.Windows.Threading;

namespace RPF.Validation.DispatcherBeginInvokeShutdown;

public static class ShutdownCaller
{
    public static void Execute(Action callback)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, callback);
        dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
        if (dispatcher.HasShutdownStarted) throw new InvalidOperationException("Shutdown ran synchronously.");
        Dispatcher.Run();
        if (!dispatcher.HasShutdownFinished) throw new InvalidOperationException("Shutdown did not finish.");
    }
}
