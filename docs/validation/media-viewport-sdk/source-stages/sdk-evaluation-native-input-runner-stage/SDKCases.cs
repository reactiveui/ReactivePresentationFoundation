using System.Text.Json.Nodes;
using System.Xml.Linq;

namespace SDKVerification;

internal sealed record EvaluationCase(string Id, string OutputType, string Backend = "Portable", string? Media = null, string? Viewport = null, bool Central = false);

internal static class SDKCases
{
    internal const string Version = "99.0.0-sdk-evaluation";

    private static readonly EvaluationCase[] Definitions =
    [
        new("portable-exe-default", "Exe"),
        new("portable-winexe-default", "WinExe"),
        new("portable-media-off", "Exe", Media: "false"),
        new("portable-viewport-off", "Exe", Viewport: "false"),
        new("portable-both-off", "Exe", Media: "false", Viewport: "false"),
        new("portable-library", "Library"),
        new("windows-wpf-exe", "Exe", "WindowsWpf"),
        new("portable-central-version", "Exe", Central: true),
    ];

    internal static async Task RunAsync(RunContext context)
    {
        foreach (var definition in Definitions)
        {
            var properties = Properties(definition);
            var project = Consumer(context, definition.Id, properties);
            var result = await ProcessRunner.RunAsync(context, definition.Id,
                ["msbuild", project, "-nologo", "-verbosity:quiet", "-getProperty:RPFEnableMedia,RPFEnableViewport3D,RPFEffectiveBackend,DefineConstants,RPFVersion,TargetFramework,NETCoreSdkVersion,MSBuildVersion,MSBuildSDKsPath", "-getItem:PackageReference,Compile"]).ConfigureAwait(false);
            Program.Require(result.ExitCode == 0, $"Evaluation failed: {definition.Id}");
            var query = ParseQuery(result.Stdout);
            CheckProperties(definition, query);
            CheckPackages(definition, query);
            CheckBootstrap(context, definition, query);
            result.Record["consumer"] = Program.Identity(project);
            context.Passed(result);
        }
    }

    internal static Dictionary<string, string> Properties(EvaluationCase definition)
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["OutputType"] = definition.OutputType,
            ["UseWPF"] = "true",
            ["RPFBackend"] = definition.Backend,
            ["TargetFramework"] = definition.Backend == "WindowsWpf" ? "net10.0-windows" : "net10.0",
            ["RPFVersion"] = Version,
            ["RPFIncludeNativeGeometry"] = "false",
            ["ManagePackageVersionsCentrally"] = definition.Central ? "true" : "false",
        };
        if (definition.Media is not null)
        {
            properties["RPFEnableMedia"] = definition.Media;
        }

        if (definition.Viewport is not null)
        {
            properties["RPFEnableViewport3D"] = definition.Viewport;
        }

        return properties;
    }

    internal static string Consumer(RunContext context, string id, Dictionary<string, string> properties, IEnumerable<string>? dependencies = null)
    {
        var directory = Path.Combine(context.Output, id);
        Directory.CreateDirectory(directory);
        var sdk = Path.Combine(context.Source, "src", "RPF.Sdk", "Sdk");
        var project = new XElement("Project",
            new XElement("PropertyGroup", new XElement("ImportDirectoryBuildProps", "false"), new XElement("ImportDirectoryBuildTargets", "false"), new XElement("ImportDirectoryPackagesProps", "false")),
            new XElement("Import", new XAttribute("Project", Path.Combine(sdk, "Sdk.props"))),
            new XElement("PropertyGroup", properties.Select(static pair => new XElement(pair.Key, pair.Value))));
        if (dependencies is not null)
        {
            project.Add(new XElement("ItemGroup", dependencies.Select(static path => new XElement("RPFOptionalNativeDependency", new XAttribute("Include", path)))));
        }

        project.Add(new XElement("Import", new XAttribute("Project", Path.Combine(sdk, "Sdk.targets"))));
        var path = Path.Combine(directory, "ExternalConsumer.csproj");
        new XDocument(project).Save(path);
        return path;
    }

    internal static JsonObject ParseQuery(string text)
    {
        var first = text.IndexOf('{', StringComparison.Ordinal);
        var last = text.LastIndexOf('}');
        Program.Require(first >= 0 && last >= first, "MSBuild returned no property/item JSON.");
        return JsonNode.Parse(text[first..(last + 1)])!.AsObject();
    }

    private static void CheckProperties(EvaluationCase definition, JsonObject query)
    {
        var values = query["Properties"]!;
        var executable = definition.Backend == "Portable" && definition.OutputType != "Library";
        Program.Require(Text(values, "RPFEffectiveBackend") == definition.Backend, "Backend mismatch.");
        Program.Require(Text(values, "RPFVersion") == Version, "SDK version input was not preserved.");
        Program.Require(Text(values, "TargetFramework") == (definition.Backend == "WindowsWpf" ? "net10.0-windows" : "net10.0"), "Target framework mismatch.");
        Program.Require(Text(values, "RPFEnableMedia") == (executable ? definition.Media ?? "true" : string.Empty), "Media feature property mismatch.");
        Program.Require(Text(values, "RPFEnableViewport3D") == (executable ? definition.Viewport ?? "true" : string.Empty), "Viewport feature property mismatch.");
        var expected = new List<string>();
        if (executable && definition.Media != "false")
        {
            expected.Add("RPF_RUST_MEDIA");
        }

        if (executable && definition.Viewport != "false")
        {
            expected.Add("RPF_RUST_VIEWPORT");
        }

        var actual = Text(values, "DefineConstants").Split(';', StringSplitOptions.RemoveEmptyEntries).Where(static value => value.StartsWith("RPF_", StringComparison.Ordinal)).Order(StringComparer.Ordinal);
        Program.Require(actual.SequenceEqual(expected.Order(StringComparer.Ordinal), StringComparer.Ordinal), "Exact RPF feature defines mismatch.");
    }

    private static void CheckPackages(EvaluationCase definition, JsonObject query)
    {
        var packages = query["Items"]!["PackageReference"]!.AsArray();
        var actual = packages.Select(static item => Text(item!, "Identity")).Order(StringComparer.Ordinal);
        Program.Require(actual.SequenceEqual(ExpectedPackages(definition).Order(StringComparer.Ordinal), StringComparer.Ordinal), "Exact SDK package references mismatch.");
        foreach (var package in packages)
        {
            Program.Require(Text(package!, definition.Central ? "VersionOverride" : "Version") == Version, "Selected package version metadata mismatch.");
            Program.Require(Text(package!, definition.Central ? "Version" : "VersionOverride") == string.Empty, "Unexpected alternate package version metadata.");
        }
    }

    private static List<string> ExpectedPackages(EvaluationCase definition)
    {
        if (definition.Backend == "WindowsWpf")
        {
            return ["RPF.Reactive"];
        }

        List<string> packages = ["RPF.PresentationFramework", "RPF.Reactive", "RPF.System.Xaml", "RPF.WindowsBase.Facade"];
        if (definition.OutputType == "Library")
        {
            return packages;
        }

        packages.AddRange(["RPF.Wpf.Skia", "RPF.Platform.Rust", "RPF.Wpf.Compatibility", "RPF.Baml"]);
        if (definition.Media != "false")
        {
            packages.Add("RPF.Media.Rust");
        }

        if (definition.Viewport != "false")
        {
            packages.Add("RPF.Viewport.Rust");
        }

        return packages;
    }

    private static void CheckBootstrap(RunContext context, EvaluationCase definition, JsonObject query)
    {
        var bootstrap = Path.GetFullPath(Path.Combine(context.Source, "src", "RPF.Sdk", "Sdk", "WpfBootstrap.cs"));
        var items = query["Items"]!["Compile"]!.AsArray();
        var actual = items.Count(item => Path.GetFullPath(Text(item!, "FullPath")) == bootstrap);
        var expected = definition.Backend == "Portable" && definition.OutputType != "Library" ? 1 : 0;
        Program.Require(actual == expected, "Actual bootstrap compile inclusion mismatch.");
    }

    internal static string Text(JsonNode node, string name) => node[name]?.GetValue<string>() ?? string.Empty;
}
