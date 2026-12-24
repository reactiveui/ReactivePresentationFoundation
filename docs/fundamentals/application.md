# The application

[Docs](../README.md) > [Fundamentals](README.md) > The application

**In one line:** `Application` is the object that stands for your whole running app.

It opens the first window, holds values that every window shares and decides when the app ends.

An app has one `Application`. Reach it from anywhere with `Application.Current`.

> [!IMPORTANT]
> **Limit: `Application.Current` can throw.** On the `Portable` backend it throws `InvalidOperationException` when no app has started. Microsoft's WPF returns `null`.

It also throws inside your `App` constructor. Use `this` there, or move the code to `OnStartup`. `Application.Current?.Dispatcher` still throws in a test with no app.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
stateDiagram-v2
    state "Starting" as Starting
    state "Running" as Running
    state "Session ending" as Ending
    state "Shutting down" as Closing
    [*] --> Starting
    Starting --> Running: Startup, then first window
    Running --> Ending: SessionEnding
    Ending --> Running: Cancel = true
    Ending --> Closing: not canceled
    Running --> Closing: Shutdown or ShutdownMode
    Closing --> [*]: Exit
```

## Choose the first window in App.xaml

`App.xaml` describes your `Application`. The `StartupUri` attribute names the XAML file of the first window.

```xml
<Application x:Class="HelloApp.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="MainWindow.xaml">
</Application>
```

```csharp
using System.Windows;

namespace HelloApp;

public partial class App : Application
{
}
```

You do not write a `Main` method. The SDK generates one that creates `App` and runs it.

> [!IMPORTANT]
> **Limit: set `ShutdownMode` and application events in C#.** The portable XAML compiler does not accept them in `App.xaml` yet. It accepts `StartupUri` and resources.

## Run code when the app starts

The `Startup` event happens once, before the first window shows. Override `OnStartup` in `App` to use it. `StartupEventArgs.Args` holds the command line arguments.

```csharp
using System.Linq;
using System.Windows;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ShutdownMode = ShutdownMode.OnMainWindowClose;
        var safeMode = e.Args.Contains("--safe");
        Properties["SafeMode"] = safeMode;
    }
}
```

> [!NOTE]
> **Call `base.OnStartup(e)` in your override.** Other subscribers then still hear the event.

`Properties` is a dictionary for values that the whole app shares. A property on your own class is often clearer, because the compiler checks its name and type.

To choose the first window in code, leave `StartupUri` out of `App.xaml` and call `new MainWindow().Show()` in `OnStartup`.

## Show a picture while the app starts

A splash screen is a picture that shows while your app starts. Add a `SplashScreen` item to your project file.

```xml
<ItemGroup>
  <SplashScreen Include="Images/Splash.png" />
</ItemGroup>
```

In a `Portable` app project, the SDK shows the first item before it creates your `Application`. Libraries show no splash screen.

> [!IMPORTANT]
> **Limit: you cannot choose the position on Linux.** The Linux desktop decides where the picture appears.

## Run code when the app ends

The `Exit` event happens when the app is shutting down. Override `OnExit` to save settings.

```csharp
protected override void OnExit(ExitEventArgs e)
{
    SaveSettings();
    base.OnExit(e);
}
```

`SaveSettings` is your own method. `e.ApplicationExitCode` is the number that the app returns to the operating system. You can change it here.

## Decide when the app closes

`ShutdownMode` says which event ends the app. Set it in `OnStartup`.

| Value | The app ends when |
| --- | --- |
| `OnLastWindowClose` | The last window closes. This is the default. |
| `OnMainWindowClose` | The window in `MainWindow` closes. |
| `OnExplicitShutdown` | You call `Shutdown`. |

To end the app yourself, call `Shutdown`. You can pass an exit code:

```csharp
Application.Current.Shutdown(1);
```

Use `OnExplicitShutdown` for an app that keeps running with no window open.

## Stop the user logging off

The `SessionEnding` event happens when the operating system is about to log off or shut down. Set `Cancel` to ask it to stop.

```csharp
protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
{
    base.OnSessionEnding(e);
    e.Cancel = HasUnsavedWork;
}
```

`HasUnsavedWork` is your own property. `e.ReasonSessionEnding` is `Logoff` or `Shutdown`.

> [!IMPORTANT]
> **Limit: Linux may not let you cancel.** The login manager does not wait for an answer before a shutdown, so `Cancel` cannot stop it. KDE Plasma gives apps no way to cancel a logoff.

## Share resources across windows

[Resources](resources.md) in `App.xaml` are visible to every window.

```xml
<Application.Resources>
    <SolidColorBrush x:Key="Accent" Color="#FF2D7D9A" />
</Application.Resources>
```

## Catch unhandled errors

`DispatcherUnhandledException` happens when no code caught an error on the UI thread.

```csharp
public App()
{
    DispatcherUnhandledException += (_, e) =>
    {
        Console.Error.WriteLine(e.Exception);
        e.Handled = true;
    };
}
```

Set `Handled` only when your app can safely carry on. See [threading](threading.md).

## Watch the application reactively

This example observes the exit code when the app ends.

```csharp
using ReactiveUI.Primitives;

public partial class App : Application
{
    private IDisposable? _exitLog;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _exitLog = this.ObserveExit()
            .Subscribe(static args => Console.WriteLine($"Exit code {args.ApplicationExitCode}"));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        _exitLog?.Dispose();
    }
}
```

Also available: `ObserveStartup`, `ObserveSessionEnding`, `ObserveActivated`, `ObserveDeactivated` and `ObserveDispatcherUnhandledException`. See [the reactive pages](../reactive/README.md).

## Look up a member

| Member | Use it to |
| --- | --- |
| `Current` | Reach the running `Application`. |
| `MainWindow` | Read or set the main window. |
| `Windows` | List the open windows. |
| `Resources` | Share values with every window. |
| `Properties` | Share your own values. |
| `ShutdownMode` | Decide when the app ends. |
| `Shutdown()` | End the app now. |
| `Activated`, `Deactivated` | Learn when the app gains or loses the user's attention. |

## Limits

- On macOS, quitting with Command-Q raises `SessionEnding` with the reason `Logoff`.

## Go deeper

### How it works

In a `Portable` app, the SDK generates the entry point. It runs these steps in order.

1. It starts the platform backend for your operating system.
2. It shows the splash screen, if the project has one.
3. It creates your `App` and makes it `Application.Current`.
4. It calls `Run`.

The [`Application`](../reference/system-windows-framework.md) constructor queues the startup work but does not run it. `Run` releases it. Startup then does the following.

1. `OnStartup` raises `Startup`.
2. RPF picks the first window: the one passed to `Run`, then `MainWindow`, then `StartupUri`.
3. It calls `Show` on that window.

The first window shown becomes `MainWindow`, unless you set it first.

### How shutdown works

`Shutdown` does the following.

1. It records the exit code and sets `Environment.ExitCode`.
2. It closes every window. `Closing` is raised, but canceling it has no effect.
3. It calls `OnExit`. A new `ApplicationExitCode` replaces the exit code.
4. It stops the dispatcher, if `Run` started the loop.

A second call to `Shutdown` does nothing. `Run` returns the exit code.

| `ShutdownMode` | Checked when a window closes |
| --- | --- |
| `OnLastWindowClose` | No window is left in `Windows`. |
| `OnMainWindowClose` | The closed window is `MainWindow`. |
| `OnExplicitShutdown` | Never. |

### How session ending works

Windows tells a window that the session ends. On Linux and macOS, RPF also listens for signals while `SessionEnding` has a handler.

| Signal | Reason |
| --- | --- |
| `SIGTERM` | `Shutdown` |
| `SIGHUP` | `Logoff` |

If your handler does not set `Cancel`, the app calls `Shutdown`. A UI thread that does not answer in 10 seconds cannot stop the signal.

### Every option

| Member | Default | Effect |
| --- | --- | --- |
| `Run()`, `Run(window)` | | Runs the message loop and returns the exit code. |
| `StartupUri` | `null` | The XAML of the first window. |
| `RegisterPage(uri, factory)` | | Creates the window for a `StartupUri` in code. RPF adds this member. |
| `FindResource`, `TryFindResource` | | Search application resources, then theme and system resources. |
| `LoadComponent` | | Loads compiled XAML. |
| `GetResourceStream`, `GetContentStream` | | Read packed resources and loose files. |
| `ThemeMode` | | Chooses the Fluent theme mode. See [themes](themes.md). |

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `InvalidOperationException` | `Current` is read before an app is active. |
| `InvalidOperationException` | You create a second `Application`. |
| `InvalidOperationException` | You call `Run` twice, or after shutdown. |
| `InvalidOperationException` | A window is shown after shutdown. |
| `ArgumentOutOfRangeException` | `ShutdownMode` gets an undefined value. |
| `ResourceReferenceKeyNotFoundException` | `FindResource` finds nothing. |
| `ArgumentException` | `ThemeMode` gets an invalid value. |

A `StartupUri` whose root is not a window opens inside a `NavigationWindow`.

### Threading

Most members need the application's UI thread. `Current`, `Resources` and `Properties` do not check the thread. Call `Run` on the thread that created the `Application`.

### Extend or replace it

- Override `OnStartup`, `OnExit`, `OnSessionEnding`, `OnActivated` or `OnDeactivated`.
- To run your own loop, call `PresentationRuntime.StartExternalApplication(app)`. Then call `Pump` on the returned `ApplicationSession` until it returns `false`.

### Differences from WPF

- `Application.Current` throws when no app is active. WPF returns `null`.
- `RegisterPage` and `ApplicationSession` are RPF additions.
- Linux and macOS report session ending through signals, as above.

### Source

- `src/RPF.PresentationFramework/Application.cs`
- `src/RPF.PresentationFramework/Application.ShutdownCore.cs`
- `src/RPF.PresentationFramework/Application.Startup.cs`
- `src/RPF.PresentationFramework/SessionEndSignals.cs`
- `src/RPF.Sdk/Sdk/WpfBootstrap.cs`

## See also

- [Windows](windows.md)
- [Resources](resources.md)
- [Threading](threading.md)
- [Themes](themes.md)
