using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

internal static partial class CoverageConfiguration
{
    internal const string FileName = "localCoverage.runsettings";
    internal const string Sha256 = "7231657ae5d37fba89e64bb1fb30fbab705e61e40717714d8164671852fb94d9";
    internal const string Exclusion = @"^(.*[\\/])?PivotReferenceCaller\.dll$";
    private static Regex Excluded => ExcludedModules();

    [GeneratedRegex(Exclusion, RegexOptions.ECMAScript | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ExcludedModules();

    internal static string Verify(string harness)
    {
        string path = Path.Combine(harness, FileName);
        Guard.Require(Guard.Hash(path) == Sha256, "Exact pinned caller-only coverage configuration required.");
        using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreWhitespace = true });
        var xml = XDocument.Load(reader);
        var expected = new XElement("RunSettings", new XElement("DataCollectionRunSettings", new XElement("DataCollectors",
            new XElement("DataCollector", new XAttribute("friendlyName", "Code Coverage"), new XElement("Configuration",
                new XElement("CodeCoverage", new XElement("ModulePaths", new XElement("Exclude", new XElement("ModulePath", Exclusion)))))))));
        Guard.Require(xml.Root is not null && XNode.DeepEquals(xml.Root, expected)
            && xml.Nodes().All(n => n is XElement), "Complete XML node/attribute whitelist permits only one exact harness-caller ModulePath exclusion; no other settings, filters or modes.");
        return path;
    }

    internal sealed record ModuleSelection(string path, string assembly, string mvid, string sha256, bool excluded, bool actualProductActor);

    internal static ModuleSelection[] Selection(string actor, string runner, IEnumerable<string> managed)
    {
        var actorRuntime = Directory.GetFiles(actor, "*", SearchOption.AllDirectories).Where(p => Guard.ManagedMvid(p) is not null)
            .Select(p => Path.Combine(runner, Path.GetRelativePath(actor, p))).ToHashSet(StringComparer.Ordinal);
        var selection = managed.Where(p => Guard.Under(p, runner)).Order(StringComparer.Ordinal).Select(p =>
            new ModuleSelection(p, AssemblyName.GetAssemblyName(p).Name!, Guard.Mvid(p), Guard.Hash(p), Excluded.IsMatch(p), actorRuntime.Contains(p))).ToArray();
        var excluded = selection.Where(p => p.excluded).ToArray();
        Guard.Require(excluded.Length == 1 && excluded[0].path == Path.Combine(runner, Frozen.Caller + ".dll")
            && excluded[0].assembly == Frozen.Caller && excluded[0].sha256 == Frozen.CallerHash && !excluded[0].actualProductActor,
            "Independent prelaunch proof requires the sole excluded runner managed module to be the exact unchanged frozen harness caller.");
        Guard.Require(actorRuntime.Count > 0 && selection.Count(p => p.actualProductActor) == actorRuntime.Count
            && selection.Where(p => p.actualProductActor).All(p => !p.excluded)
            && Guard.Actors.All(name => selection.Any(p => p.actualProductActor && p.assembly == name && !p.excluded)),
            "Caller exclusion must match ZERO actual product actors; all actor managed modules must remain selected.");
        return selection;
    }

    internal static object VerifyRaw(string path)
    {
        string hash = Guard.Hash(path);
        var xml = XDocument.Load(path);
        Guard.Require(xml.Root?.Name == "coverage", "Original raw Cobertura required for caller noninstrumentation receipt.");
        var packages = xml.Descendants("package").Where(p => p.Attribute("name")?.Value is Frozen.Caller or "PivotReferenceCaller.dll").ToArray();
        var classes = xml.Descendants("class").Where(c => (c.Attribute("name")?.Value ?? "").StartsWith("PivotReferenceCalls", StringComparison.Ordinal)
            || (c.Attribute("filename")?.Value.Replace('\\', '/') ?? "").EndsWith("/ManipulationPivotParityV413/GenuineCaller/Calls.cs", StringComparison.Ordinal)).ToArray();
        int lines = packages.Cast<XContainer>().Concat(classes).SelectMany(p => p.Descendants("line")).Distinct().Count();
        Guard.Require(packages.Length == 0 && classes.Length == 0 && lines == 0, "Frozen genuine caller must have ZERO instrumented entries/lines in unchanged raw coverage.");
        Guard.Require(Guard.Hash(path) == hash, "Raw coverage changed during caller exclusion audit.");
        return new { path, sha256 = hash, callerPackages = packages.Length, callerClasses = classes.Length, instrumentedCallerLines = lines, pass = true };
    }
}
