using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

internal static partial class CoverageConfiguration
{
    internal const string FileName = "localCoverage.runsettings";
    internal const string Sha256 = "f692b7a412d4b937cdb9ebff01f9c87754d454f4cd60ce68c4b855fc900b2485";
    internal const string Exclusion = @"^(.*[\\/])?InertiaProcessorReferenceCaller\.dll$";
    internal const string ManipExclusion = @"^(.*[\\/])?ManipulationProcessorReferenceCaller\.dll$";
    internal const string ThirdExclusion = @"^(.*[\\/])?ManipulationsSequenceSupplementCallerV557\.dll$";
    [GeneratedRegex(ThirdExclusion, RegexOptions.ECMAScript | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ThirdExcludedModules();
    private static Regex ManipExcluded => ManipulationExcludedModules();
    private static Regex Excluded => ExcludedModules();

    [GeneratedRegex(Exclusion, RegexOptions.ECMAScript | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ExcludedModules();

    [GeneratedRegex(ManipExclusion, RegexOptions.ECMAScript | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ManipulationExcludedModules();

    internal static string Verify(string harness)
    {
        string path = Path.Combine(harness, FileName);
        Guard.Require(Guard.Hash(path) == Sha256, "Exact pinned caller-only coverage configuration required.");
        using var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreWhitespace = true });
        var xml = XDocument.Load(reader);
        var expected = new XElement("RunSettings", new XElement("DataCollectionRunSettings", new XElement("DataCollectors",
            new XElement("DataCollector", new XAttribute("friendlyName", "Code Coverage"), new XElement("Configuration",
                new XElement("CodeCoverage", new XElement("SkipAutoProperties", "False"), new XElement("ModulePaths", new XElement("Exclude", new XElement("ModulePath", Exclusion), new XElement("ModulePath", ManipExclusion), new XElement("ModulePath", ThirdExclusion)))))))));
        Guard.Require(xml.Root is not null && XNode.DeepEquals(xml.Root, expected)
            && xml.Nodes().All(n => n is XElement), "Complete XML node/attribute whitelist permits only three exact frozen-caller ModulePath exclusions; SkipAutoProperties=False requires auto-property measurement; no other settings, filters or modes.");
        return path;
    }

    internal sealed record ModuleSelection(string path, string assembly, string mvid, string sha256, bool excluded, bool actualProductActor);

    internal static ModuleSelection[] Selection(string actor, string runner, IEnumerable<string> managed)
    {
        var actorRuntime = Directory.GetFiles(actor, "*", SearchOption.AllDirectories).Where(p => Guard.ManagedMvid(p) is not null)
            .Select(p => Path.Combine(runner, Path.GetRelativePath(actor, p))).ToHashSet(StringComparer.Ordinal);
        var selection = managed.Where(p => Guard.Under(p, runner)).Order(StringComparer.Ordinal).Select(p =>
            new ModuleSelection(p, AssemblyName.GetAssemblyName(p).Name!, Guard.Mvid(p), Guard.Hash(p), (Excluded.IsMatch(p) || ManipExcluded.IsMatch(p) || ThirdExcludedModules().IsMatch(p)), actorRuntime.Contains(p))).ToArray();
        var excluded = selection.Where(p => p.excluded).ToArray();
        Guard.Require(excluded.Length == 3 && new[] { (Frozen.Caller, Frozen.CallerHash), (ManipFrozen.Caller, ManipFrozen.CallerHash), (ThirdFrozen.Caller, ThirdFrozen.CallerHash) }.All(c => excluded.Count(e => e.path == Path.Combine(runner, c.Item1 + ".dll") && e.assembly == c.Item1 && e.sha256 == c.Item2 && !e.actualProductActor) == 1), "Exactly all three unchanged frozen callers must be the only excluded managed modules.");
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
        var packages = xml.Descendants("package").Where(p => p.Attribute("name")?.Value is Frozen.Caller or "InertiaProcessorReferenceCaller.dll" or ManipFrozen.Caller or "ManipulationProcessorReferenceCaller.dll" or ThirdFrozen.Caller or "ManipulationsSequenceSupplementCallerV557.dll").ToArray();
        var classes = xml.Descendants("class").Where(c => (c.Attribute("name")?.Value ?? "").StartsWith("InertiaProcessorReferenceCalls", StringComparison.Ordinal)
            || (c.Attribute("name")?.Value ?? "").StartsWith("ManipulationProcessorReferenceCalls", StringComparison.Ordinal)
            || (c.Attribute("filename")?.Value.Replace('\\', '/') ?? "").EndsWith("/InertiaProcessorParityV454/GenuineCaller/Calls.cs", StringComparison.Ordinal)).ToArray();
        classes = classes.Concat(xml.Descendants("class").Where(c => (c.Attribute("filename")?.Value.Replace('\\', '/') ?? "").EndsWith("/ManipulationsSequenceSupplementV557/GenuineCaller/Calls.cs", StringComparison.Ordinal) || (c.Attribute("filename")?.Value.Replace('\\', '/') ?? "").EndsWith("/ManipulationProcessorParityV459/GenuineCaller/Calls.cs", StringComparison.Ordinal))).Distinct().ToArray();
        int lines = packages.Cast<XContainer>().Concat(classes).SelectMany(p => p.Descendants("line")).Distinct().Count();
        Guard.Require(packages.Length == 0 && classes.Length == 0 && lines == 0, "Frozen genuine caller must have ZERO instrumented entries/lines in unchanged raw coverage.");
        Guard.Require(Guard.Hash(path) == hash, "Raw coverage changed during caller exclusion audit.");
        return new { path, sha256 = hash, callerPackages = packages.Length, callerClasses = classes.Length, instrumentedCallerLines = lines, pass = true };
    }
}
