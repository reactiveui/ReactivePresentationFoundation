using ThemeDictionaryGenerator;

var options = new Options();
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--xaml": options.Xaml = args[++i]; break;
        case "--out": options.OutDir = args[++i]; break;
        case "--class": options.ClassName = args[++i]; break;
        case "--namespace": options.Namespace = args[++i]; break;
        case "--assembly": options.AssemblyName = args[++i]; break;
        case "--resource": options.ResourceName = args[++i]; break;
        case "--source-label": options.SourceLabel = args[++i]; break;
        case "--named-control": options.NamedControls.Add(args[++i]); break;
        case "--test-mode": options.TestMode = true; break;
        case "--initializer-only": options.InitializerOnly = true; break;
        case "--extern-alias": options.ExternAlias = args[++i]; break;
        case "--uri": options.Uris.Add(args[++i]); break;
        case "--skip-using": _ = options.SkipUsings.Add(args[++i]); break;
        case "--refs": options.RefDirectories.AddRange(args[++i].Split(';', StringSplitOptions.RemoveEmptyEntries)); break;
        case "--theme-assembly": options.ThemeAssemblies.Add(args[++i]); break;
        default: Console.Error.WriteLine("unknown argument " + args[i]); return 2;
    }
}

if (options.InitializerOnly)
{
    Initializer.Write(options);
    return 0;
}

var assemblies = new List<string> { "PresentationFramework", "PresentationCore", "WindowsBase", "System.Xaml", "PresentationUI" };
assemblies.AddRange(options.ThemeAssemblies);
using var model = new TypeModel(options.RefDirectories, assemblies);
var generator = new Generator(options, model);
generator.Run();
generator.WriteFiles();
foreach (var warning in generator.Warnings)
{
    Console.WriteLine("WARNING " + warning);
}

return generator.Errors == 0 ? 0 : 1;
