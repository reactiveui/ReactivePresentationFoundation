namespace RPF.Platform.Rust;

public static class RustWpfBootstrap
{
    public static void Initialize()
    {
        System.Windows.Media.TextServices.Measurer = new SkiaTextMeasurer();
        RPF.Presentation.PresentationRuntime.HostFactory = new RustPresentationHostFactory();
    }

    private sealed class RustPresentationHostFactory : RPF.Presentation.IPresentationHostFactory
    {
        public RPF.Presentation.IWindowHost Create(Window window) => new RustWpfWindow(window);
    }
}
