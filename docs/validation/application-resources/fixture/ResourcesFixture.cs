// Compiled against genuine Microsoft WindowsDesktop references only, without RPF references.
using System.Windows;

namespace WpfApplicationResources;

public static class Entry
{
    public static int Run()
    {
        var application = new Application();
        var scope = new ResourceDictionary { ["fixture-width"] = 41d };
        application.Resources = scope;
        if (!ReferenceEquals(application.Resources, scope)) throw new InvalidOperationException("Assigned scope identity changed.");
        var element = new FrameworkElement();
        element.SetResourceReference(FrameworkElement.WidthProperty, "fixture-width");
        if (element.Width != 41d) throw new InvalidOperationException("The precompiled dynamic expression did not resolve.");
        Exception exceptionKey = new InvalidOperationException("This exception is the exact resource key.");
        var diagnostic = new ResourceReferenceKeyNotFoundException("Missing fixture key.", exceptionKey);
        if (!ReferenceEquals(diagnostic.Key, exceptionKey)) throw new InvalidOperationException("The compiled constructor overload lost the exception-valued key.");
        Exception? foreignFailure = null;
        var replacement = new ResourceDictionary { ["fixture-width"] = 43d };
        var foreign = new Thread(() =>
        {
            try
            {
                application.Resources = replacement;
                if (!ReferenceEquals(application.Resources, replacement) || !Equals(application.FindResource("fixture-width"), 43d) ||
                    application.TryFindResource(exceptionKey) is not null) throw new InvalidOperationException("Foreign scope lookup failed.");
                try { _ = application.FindResource(exceptionKey); throw new InvalidOperationException("Missing key did not throw."); }
                catch (ResourceReferenceKeyNotFoundException error)
                {
                    if (!ReferenceEquals(error.Key, exceptionKey)) throw new InvalidOperationException("FindResource lost the exact missing key.");
                }
            }
            catch (Exception error) { foreignFailure = error; }
        });
        foreign.Start();
        if (!foreign.Join(TimeSpan.FromSeconds(30))) throw new TimeoutException("Foreign Microsoft-reference fixture did not finish.");
        if (foreignFailure is not null) throw new InvalidOperationException("Foreign Microsoft-reference fixture failed.", foreignFailure);
        if (element.Width != 43d) throw new InvalidOperationException("Owner read did not observe the foreign scope replacement.");
        application.Resources = null!;
        if (ReferenceEquals(application.Resources, replacement) || application.Resources.Count != 0) throw new InvalidOperationException("Clearing the application scope failed.");
        application.Shutdown();
        return 29;
    }
}
