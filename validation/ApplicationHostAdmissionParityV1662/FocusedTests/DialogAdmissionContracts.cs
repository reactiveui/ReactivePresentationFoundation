using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

[NotInParallel]
public sealed class DialogAdmissionContracts
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void PresentingDialogVetoPreservesSessionForLaterDisposal(bool shutdown)
    {
        Owner(() =>
        {
            var app = new Application();
            using var session = PresentationRuntime.StartExternalApplication(app);
            using var browser = new WebBrowser();
            var backend = new Backend(); browser.AttachBackend(backend);
            var exits = 0; app.Exit += (_, _) => exits++;
            var context = SynchronizationContext.Current;
            browser.SetBrowserDialogHandler(_ =>
            {
                var failure = Capture(() => { if (shutdown) session.Shutdown(19); else session.Dispose(); });
                Check(failure is InvalidOperationException && exits == 0 && backend.Disposals == 0, "dialog veto before commitment");
                Check(ReferenceEquals(context, SynchronizationContext.Current), "veto retains active context");
                return new(true);
            });
            backend.DialogHandler!(new(BrowserDialogKind.Confirm, "test", string.Empty));
            Check(session.Pump(), "veto leaves session live");
            session.Shutdown(27);
            Check(session.ExitCode == 27 && exits == 1 && backend.Disposals == 1 && !session.Pump(), "later valid shutdown");
        });
    }

    [Test] public void PumpFailureDuringDialogPreservesOriginalAndAllowsLaterDispose() => Owner(() =>
    {
        var app = new Application();
        using var session = PresentationRuntime.StartExternalApplication(app);
        using var browser = new WebBrowser();
        var backend = new Backend(); browser.AttachBackend(backend);
        var first = new Exception("queued during dialog");
        browser.SetBrowserDialogHandler(_ =>
        {
            session.Dispatcher.BeginInvoke(() => throw first);
            Check(ReferenceEquals(Capture(() => session.Pump()), first), "Pump preserves queued failure over dialog disposal veto");
            Check(!session.Dispatcher.HasShutdownStarted && backend.Disposals == 0, "veto prevents committed disposal");
            return new(true);
        });
        backend.DialogHandler!(new(BrowserDialogKind.Confirm, "test", string.Empty));
        Check(session.Pump(), "session remains live after failed cleanup");
        session.Dispose();
        Check(!session.Pump() && backend.Disposals == 1, "later disposal completes");
    });

    private static Exception? Capture(Action action) { try { action(); return null; } catch (Exception ex) { return ex; } }
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Owner(Action action)
    {
        var field = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var prior = field.GetValue(null); field.SetValue(null, null);
        Exception? failure = null;
        var thread = new Thread(() => { try { action(); } catch (Exception ex) { failure = ex; } finally { try { Dispatcher.CurrentDispatcher.InvokeShutdown(); } catch (Exception ex) { failure ??= ex; } } }) { IsBackground = true };
        thread.Start(); Check(thread.Join(TimeSpan.FromSeconds(20)), "owner deadline"); field.SetValue(null, prior);
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
