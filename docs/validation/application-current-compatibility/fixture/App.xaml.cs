using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using RPF.Presentation;

namespace CurrentConstructor;

public partial class App : Application
{
    public App()
    {
        // This is the exact operation the original runtime rejects inside the real derived constructor.
        var current = Application.Current;
        current.Resources["ConstructorMessage"] = "written inside actual App constructor";
        var owner = Environment.CurrentManagedThreadId;
        var ownCurrent = ReferenceEquals(current, this);
        var ownResources = ReferenceEquals(current.Resources, Resources);
        var factory = new FixtureFactory();
        PresentationRuntime.HostFactory = factory;
        Dispatcher.CurrentDispatcher.ShutdownFinished += (_, _) =>
        {
            var report = new
            {
                generatedEntryPointReachedOwnerShutdown = true,
                actualDerivedConstructorSawOwnCurrent = ownCurrent,
                actualDerivedConstructorSawOwnResources = ownResources,
                constructorResourceResolvedByGeneratedPage = factory.Host?.Resolved == true,
                loadedOnActualConstructorOwner = factory.Host?.Owner == owner,
                activationRetainedActualCurrent = ReferenceEquals(Application.Current, this),
                actualWindowClosed = factory.Host?.Window.IsVisible == false,
                actualHostDisposed = factory.Host?.Disposed == true,
                applicationWindowsAfterShutdown = Windows.Count,
                ownerDispatcherShutdownFinished = Dispatcher.CurrentDispatcher.HasShutdownFinished,
                constructorOwner = owner,
                nativeGuiClaim = false,
            };
            Console.WriteLine(JsonSerializer.Serialize(report));
            if (!ownCurrent || !ownResources || factory.Host?.Resolved != true || factory.Host.Owner != owner ||
                factory.Host.Window.IsVisible || !factory.Host.Disposed || Windows.Count != 0)
            {
                throw new InvalidOperationException("The generated SDK constructor/owner/resource/lifetime proof failed.");
            }
        };
    }
}

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();
    public bool ResolvedMessage => Message.Text == "written inside actual App constructor";
}

internal sealed class FixtureFactory : IPresentationHostFactory
{
    public FixtureHost? Host { get; private set; }
    public IWindowHost Create(Window window) => Host = new FixtureHost((MainWindow)window);
}

internal sealed class FixtureHost : IWindowHost
{
    public FixtureHost(MainWindow window)
    {
        Window = window;
        Window.Loaded += (_, _) =>
        {
            Resolved = Window.ResolvedMessage;
            Owner = Environment.CurrentManagedThreadId;
        };
    }

    public MainWindow Window { get; }
    public bool Resolved { get; private set; }
    public int Owner { get; private set; }
    public bool Disposed { get; private set; }
    public bool IsOpen { get; private set; }
    public bool Topmost { get; set; }
    public void Show() => IsOpen = true;
    public void Pump() => Window.Close();
    public void Invalidate() { }
    public void Dispose() { Disposed = true; IsOpen = false; }
}
