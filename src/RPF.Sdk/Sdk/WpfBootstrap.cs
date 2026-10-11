internal static class RPFApplicationBootstrap
{
    [global::System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Initialize()
    {
#if RPF_STARTUP_TRACE
        global::System.IO.File.WriteAllText(global::System.IO.Path.Combine(global::System.AppContext.BaseDirectory, "startup.log"), "Bootstrap entered\n");
        global::System.AppDomain.CurrentDomain.FirstChanceException += static (_, args) =>
            global::System.IO.File.AppendAllText(global::System.IO.Path.Combine(global::System.AppContext.BaseDirectory, "startup.log"), args.Exception.ToString() + "\n");
#endif
        global::RPF.Platform.Rust.RustWpfBootstrap.Initialize();
    }
}
