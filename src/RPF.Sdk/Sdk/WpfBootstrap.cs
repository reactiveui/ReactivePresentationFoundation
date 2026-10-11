internal static class RPFBootstrap
{
    internal static void Initialize()
    {
        global::RPF.Platform.Rust.RustWpfBootstrap.Initialize();
        global::RPF.Presentation.PresentationRuntime.ComponentLoader = new global::RPF.Baml.BamlComponentLoader();
    }
}

