if (args.Length == 3 && args[0] == "extract" && Path.GetFullPath(Path.GetDirectoryName(args[1])!) != Path.GetFullPath(Environment.GetEnvironmentVariable("OFFICIAL_DESKTOP_REF") ?? "missing"))
    foreach (string name in new[] { "System.Windows.Controls.Ribbon", "PresentationFramework", "PresentationCore", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "System.Xaml", "ReactiveUI.Primitives", "AngleSharp" })
        if (!File.Exists(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1]))!, name + ".dll")))
            throw new FileNotFoundException("Physical nine-assembly closure required; official fallback forbidden", name);
FullMetadata.Run(args);
