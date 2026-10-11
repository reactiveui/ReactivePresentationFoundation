namespace RPF.Platform.Rust;

/// <summary>Selects portable WPF media and installs the Skia/Rust window host before application startup.</summary>
public static class RustWpfBootstrap
{
    private static bool _initialized;

    /// <summary>Installs the host on the application's main thread.</summary>
    public static void Initialize()
    {
        if (OperatingSystem.IsMacOS() && NativeMethods.IsMainThread() == 0)
        {
            throw new InvalidOperationException("The macOS WPF host must initialize on the process main thread.");
        }

        if (_initialized)
        {
            return;
        }

        AppContext.SetSwitch("ReactiveWpf.UsePortableDispatcher", true);
        PortableWpfRuntime.SelectMediaBackend(PortableWpfMediaBackend.Portable);
        PortableWpfServiceRegistry.EnsureGeometryOperations(new SkiaGeometryOperations());
        PortableWpfServiceRegistry.EnsureTextFormatting(new SkiaTextFormatting());
        RuntimeHelpers.RunModuleConstructor(typeof(Window).Module.ModuleHandle);
        if (!PortableWpfServiceRegistry.TryGetWindowActivationService(PortableWpfServiceKey.PresentationFramework, out var registrar))
        {
            throw new PlatformNotSupportedException("The managed WPF transport did not publish its window activation service.");
        }

        registrar.Register(new PortableWindowActivationCallbacks(
            activate: window => new RustWpfWindow((Window)window, registrar),
            show: static activation => ((RustWpfWindow)activation).Show(),
            setTopmost: static (activation, value) => ((RustWpfWindow)activation).SetTopmost(value),
            close: static activation => ((RustWpfWindow)activation).Dispose(),
            run: static activation => ((RustWpfWindow)activation).Run(),
            dispose: static activation => ((RustWpfWindow)activation).Dispose(),
            getHandle: static activation => ((RustWpfWindow)activation).Handle));
        _initialized = true;
    }
}
