using System.Xml.Linq;
using ChangedCodeCoverage;

public sealed class CoverageGateTests
{
    [Test]
    public void ExactThresholdRequiresBothMetrics()
    {
        using var fixture = new Fixture();
        fixture.Write(Enumerable.Range(1, 100).Select(number => Line(number, number <= 98, number == 1 ? "98% (98/100)" : null)));
        var result = fixture.Evaluate();
        Check(result.Passed && result.Lines == new Metric(98, 100) && result.Branches == new Metric(98, 100));
        fixture.Write(Enumerable.Range(1, 100).Select(number => Line(number, true, number == 1 ? "97% (97/100)" : null)));
        Check(!fixture.Evaluate().Passed);
        fixture.Write(Enumerable.Range(1, 100).Select(number => Line(number, number <= 97, number == 1 ? "100% (100/100)" : null)));
        Check(!fixture.Evaluate().Passed);
        Check(!new Metric(979, 1000).Meets(98));
        Check(new Metric(98, 100).Percent == 98);
    }

    [Test]
    public void ManifestSelectsExecutableChangedLinesAndPreservesUncoveredBranches()
    {
        using var fixture = new Fixture();
        fixture.Write([Line(1, false), Line(3, true, "50% (1/2)"), Line(10, false)]);
        var result = fixture.Evaluate([new(2, 4)]);
        Check(result.Lines == new Metric(1, 1) && result.Branches == new Metric(1, 2) && !result.Passed);
        Check(result.Files[0].ExecutableLines.Single().Number == 3 && result.ReportSha256.Length == 64 && result.Files[0].SourceSha256.Length == 64);
    }

    [Test]
    public void NoBranchesIsExplicitAndDoesNotInventDenominator()
    {
        using var fixture = new Fixture();
        fixture.Write([Line(1, true)]);
        var result = fixture.Evaluate();
        Check(result.Passed && result.Branches == new Metric(0, 0) && result.Branches.Percent is null);
    }

    [Test]
    public void MethodsAreNotDoubleCountedAndNestedClassBranchesRemainDistinct()
    {
        using var fixture = new Fixture();
        fixture.Write([Line(1, false, "50% (1/2)")]);
        var document = XDocument.Load(fixture.Report);
        var type = document.Descendants("class").Single();
        type.Add(new XElement("methods", new XElement("method", new XElement("lines", Line(1, true, "100% (2/2)")))));
        type.Parent!.Add(new XElement("class", new XAttribute("name", "Nested"), new XAttribute("filename", "Product.cs"), new XElement("lines", Line(1, true, "100% (2/2)"))));
        document.Save(fixture.Report);
        var result = fixture.Evaluate();
        Check(result.Lines == new Metric(1, 1) && result.Branches == new Metric(3, 4));
        document.Descendants("class").First().Element("lines")!.Elements("line").Single().SetAttributeValue("hits", 1);
        document.Save(fixture.Report);
        Check(fixture.Evaluate().Lines.Covered == 1);
    }

    [Test]
    public void MissingSourceAndEmptyExecutableScopeFailClosed()
    {
        using var fixture = new Fixture();
        fixture.Write([Line(1, true)]);
        Reject(() => CoverageGate.Evaluate(fixture.Report, fixture.Root, new([new("Missing.cs", null)])));
        File.WriteAllText(Path.Combine(fixture.Root, "Missing.cs"), "// present but not instrumented");
        Reject(() => CoverageGate.Evaluate(fixture.Report, fixture.Root, new([new("Missing.cs", null)])));
        Reject(() => fixture.Evaluate([new(2, 5)]));
        Reject(() => fixture.Evaluate([]));
        Reject(() => fixture.Evaluate([new(0, 5)]));
        Reject(() => fixture.Evaluate([new(5, 2)]));
        Reject(() => fixture.Evaluate([new(1, 1001)]));
        Reject(() => CoverageGate.Evaluate(fixture.Report, fixture.Root, new([new("Product.cs", null), new("Product.cs", null)])));
    }

    [Test]
    public void InvalidAndDuplicateBranchDataFailClosed()
    {
        using var fixture = new Fixture();
        foreach (var value in new[] { "50%", "100% (3/2)", "0% (0/0)", "50% (-1/2)" })
        {
            fixture.Write([Line(1, true, value)]);
            Reject(() => fixture.Evaluate());
        }

        fixture.Write([Line(1, true), Line(1, false)]);
        Reject(() => fixture.Evaluate());
        fixture.Write([Line(1, true)]);
        var document = XDocument.Load(fixture.Report);
        var type = document.Descendants("class").Single();
        type.Parent!.Add(new XElement(type));
        document.Save(fixture.Report);
        Reject(() => fixture.Evaluate());
    }

    [Test]
    public void SourceRootsResolveRelativeReportPaths()
    {
        using var fixture = new Fixture();
        fixture.Write([Line(1, true)]);
        var result = CoverageGate.Evaluate(fixture.Report, Path.GetTempPath(), new([new(Path.Combine(fixture.Root, "Product.cs"), null)]));
        Check(result.Passed);
    }

    [Test]
    public void InvalidSelectionsAndUnusableXmlAreRejected()
    {
        using var fixture = new Fixture();
        fixture.Write([Line(1, true)]);
        Reject(() => CoverageGate.Evaluate(fixture.Report, fixture.Root, new(null!)));
        Reject(() => CoverageGate.Evaluate(fixture.Report, fixture.Root, new([])));
        File.WriteAllText(fixture.Report, "<other />");
        Reject(() => fixture.Evaluate());
        fixture.Write([Line(0, true)]);
        Reject(() => fixture.Evaluate());
        fixture.Write([Line(1, true)]);
        var document = XDocument.Load(fixture.Report);
        var line = document.Descendants("class").Single().Element("lines")!.Elements("line").Single();
        foreach (var (attribute, value) in new[] { ("hits", "-1"), ("hits", "not-a-count"), ("branch", "perhaps") })
        {
            var original = (string?)line.Attribute(attribute);
            line.SetAttributeValue(attribute, value);
            document.Save(fixture.Report);
            Reject(() => fixture.Evaluate());
            line.SetAttributeValue(attribute, original);
        }

        line.SetAttributeValue("branch", null);
        document.Save(fixture.Report);
        Check(fixture.Evaluate().Passed);
        line.SetAttributeValue("condition-coverage", "100% (2/2)");
        document.Save(fixture.Report);
        Reject(() => fixture.Evaluate());
        line.SetAttributeValue("condition-coverage", null);
        line.SetAttributeValue("hits", null);
        document.Save(fixture.Report);
        Reject(() => fixture.Evaluate());
    }

    [Test]
    public void AbsentAndAbsoluteSourcesAndClassesWithoutLinesAreHandled()
    {
        using var fixture = new Fixture();
        fixture.Write([Line(1, true)]);
        var document = XDocument.Load(fixture.Report);
        document.Root!.Element("sources")!.Remove();
        document.Descendants("class").Single().SetAttributeValue("filename", Path.Combine(fixture.Root, "Product.cs"));
        document.Save(fixture.Report);
        Check(fixture.Evaluate().Passed);
        document.Descendants("class").Single().Element("lines")!.Remove();
        document.Save(fixture.Report);
        Reject(() => fixture.Evaluate());
        fixture.Write([Line(1, true)]);
        document = XDocument.Load(fixture.Report);
        document.Descendants("class").Single().SetAttributeValue("filename", "Another.cs");
        document.Save(fixture.Report);
        Reject(() => fixture.Evaluate());
    }

    [Test]
    public void AmbiguousSourceRootsCannotSilentlyChooseAFile()
    {
        using var first = new Fixture();
        using var second = new Fixture();
        first.Write([Line(1, true)]);
        var document = XDocument.Load(first.Report);
        document.Root!.Element("sources")!.Add(new XElement("source", second.Root));
        document.Save(first.Report);
        Reject(() => CoverageGate.Evaluate(first.Report, first.Root, new([new(Path.Combine(first.Root, "Product.cs"), null), new(Path.Combine(second.Root, "Product.cs"), null)])));
    }

    [Test]
    public void CommandWritesReceiptsForPassAndFailAndManifest()
    {
        using var fixture = new Fixture();
        fixture.Write([Line(1, true, "100% (2/2)")]);
        var receipt = Path.Combine(fixture.Root, "receipts", "receipt.json");
        Check(ChangedCodeCoverage.Program.Main(["--report", fixture.Report, "--receipt", receipt, "--source-root", fixture.Root, "--file", "Product.cs"]) == 0);
        Check(File.ReadAllText(receipt).Contains("\"passed\": true", StringComparison.Ordinal));
        fixture.Write([Line(1, false)]);
        Check(ChangedCodeCoverage.Program.Main(["--report", fixture.Report, "--receipt", receipt, "--file", Path.Combine(fixture.Root, "Product.cs")]) == 1);
        Check(File.ReadAllText(receipt).Contains("\"passed\": false", StringComparison.Ordinal));
        var manifest = Path.Combine(fixture.Root, "manifest.json");
        File.WriteAllText(manifest, "{\"files\":[{\"path\":\"Product.cs\",\"ranges\":[{\"start\":1,\"end\":3}]}]}");
        fixture.Write([Line(1, true)]);
        Check(ChangedCodeCoverage.Program.Main(["--report", fixture.Report, "--receipt", receipt, "--source-root", fixture.Root, "--manifest", manifest]) == 0);
    }

    [Test]
    public void CommandRejectsMalformedArgumentsAndInputs()
    {
        using var fixture = new Fixture();
        fixture.Write([Line(1, true)]);
        var receipt = Path.Combine(fixture.Root, "receipt.json");
        foreach (var args in new string[][]
        {
            [], ["--report"], ["--unknown", "value"], ["--report", fixture.Report],
            ["--report", fixture.Report, "--receipt", receipt],
            ["--report", fixture.Report, "--receipt", receipt, "--manifest", "manifest.json", "--file", "Product.cs"],
            ["--report", fixture.Report, "--receipt", receipt, "--manifest", Path.Combine(fixture.Root, "absent.json")],
            ["--report", fixture.Report, "--receipt", receipt, "--source-root", "\0", "--file", "Product.cs"]
        }) Check(ChangedCodeCoverage.Program.Main(args) == 2);
        var manifest = Path.Combine(fixture.Root, "manifest.json");
        foreach (var contents in new[] { "null", "{ bad json", "{\"files\":null}" })
        {
            File.WriteAllText(manifest, contents);
            Check(ChangedCodeCoverage.Program.Main(["--report", fixture.Report, "--receipt", receipt, "--manifest", manifest]) == 2);
        }

        File.WriteAllText(fixture.Report, "not XML");
        Check(ChangedCodeCoverage.Program.Main(["--report", fixture.Report, "--receipt", receipt, "--source-root", fixture.Root, "--file", "Product.cs"]) == 2);
    }

    private static XElement Line(int number, bool covered, string? branch = null) => new("line", new XAttribute("number", number), new XAttribute("hits", covered ? 1 : 0),
        new XAttribute("branch", branch is null ? "False" : "True"), branch is null ? null : new XAttribute("condition-coverage", branch));

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Coverage assertion failed.");
    }

    private static void Reject(Action action)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("Expected invalid coverage to be rejected.");
    }

    private sealed class Fixture : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "changed-coverage-" + Guid.NewGuid().ToString("N"));
        public string Report => Path.Combine(Root, "coverage.xml");
        public Fixture()
        {
            Directory.CreateDirectory(Root);
            File.WriteAllLines(Path.Combine(Root, "Product.cs"), Enumerable.Repeat("// fixture source", 1000));
        }

        public void Write(IEnumerable<XElement> lines) => new XDocument(new XElement("coverage",
            new XElement("sources", new XElement("source", Root)),
            new XElement("packages", new XElement("package", new XElement("classes", new XElement("class", new XAttribute("name", "Product"), new XAttribute("filename", "Product.cs"), new XElement("lines", lines))))))).Save(Report);

        public CoverageReceipt Evaluate(LineRange[]? ranges = null) => CoverageGate.Evaluate(Report, Root, new([new("Product.cs", ranges)]));
        public void Dispose() => Directory.Delete(Root, true);
    }
}
