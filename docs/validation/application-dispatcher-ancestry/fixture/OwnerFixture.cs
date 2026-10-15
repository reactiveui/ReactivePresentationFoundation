// Compiled only against the genuine Microsoft WPF reference pack, with no portable RPF references.
using System.Windows;
using System.Windows.Threading;

namespace WpfApplicationOwner;

public static class Entry
{
    public static int Run()
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        // The CLR enforces this constraint from the precompiled Microsoft-WPF reference at execution.
        var owner = RequireDispatcherObject(application);
        if (application.MainWindow is not null)
        {
            throw new InvalidOperationException("A new WPF application must have no assigned main window.");
        }

        var dispatcher = owner.Dispatcher;
        if (!ReferenceEquals(dispatcher, Dispatcher.CurrentDispatcher) || !owner.CheckAccess() ||
            !ReferenceEquals(Application.Current, application))
        {
            throw new InvalidOperationException("The precompiled WPF assignment did not preserve the actual creating owner.");
        }

        owner.VerifyAccess();
        var foreignDenied = false;
        var sameDispatcher = false;
        Exception? error = null;
        var foreign = new Thread(() =>
        {
            try
            {
                sameDispatcher = ReferenceEquals(owner.Dispatcher, dispatcher);
                foreignDenied = !owner.CheckAccess();
                try
                {
                    owner.VerifyAccess();
                    foreignDenied = false;
                }
                catch (InvalidOperationException)
                {
                    // Expected: an inherited DispatcherObject method rejects this actual foreign thread.
                }
            }
            catch (Exception failure)
            {
                error = failure;
            }
        });
        foreign.Start();
        if (!foreign.Join(TimeSpan.FromSeconds(10)))
        {
            throw new TimeoutException("The precompiled WPF owner observer did not finish.");
        }

        application.Shutdown();
        if (!foreignDenied || !sameDispatcher || error is not null)
        {
            throw new InvalidOperationException("The precompiled WPF inherited owner checks failed.", error);
        }

        return 23;
    }

    private static DispatcherObject RequireDispatcherObject<T>(T application)
        where T : DispatcherObject => application;
}
