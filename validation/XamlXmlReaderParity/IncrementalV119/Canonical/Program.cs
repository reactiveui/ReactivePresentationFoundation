using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xaml;

internal static class Program
{
    const string Ns = "clr-namespace:OracleTypes;assembly=XamlXmlReaderParity.SupplementV119";
    const string X = "http://schemas.microsoft.com/winfx/2006/xaml";
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static readonly string[] InputKinds = ["path", "text", "stream", "xml"];
    static readonly string[] Overloads = ["plain", "settings", "schema", "schema-settings"];
    const string Mc = "http://schemas.openxmlformats.org/markup-compatibility/2006";
    static readonly Dictionary<string, string> Documents = new()
    {
        ["generic-known"] = $"<GenericRoot xmlns='{Ns}' xmlns:x='{X}' x:TypeArguments='x:String' Title='generic'/>",
        ["generic-nested-unknown"] = $"<Unknown xmlns='urn:unknown' xmlns:x='{X}' x:TypeArguments='x:String, Unknown(x:Int32)'/>",
        ["generic-malformed"] = $"<GenericRoot xmlns='{Ns}' xmlns:x='{X}' x:TypeArguments='x:String('/>",
        ["content-collection"] = $"<ContentRoot xmlns='{Ns}'><Leaf Text='one'/><Leaf Text='two'/><Root.Title>end</Root.Title></ContentRoot>",
        ["base-property"] = $"<DerivedRoot xmlns='{Ns}'><Root.Title>base</Root.Title></DerivedRoot>",
        ["empty-property"] = $"<Root xmlns='{Ns}'><Root.Title/><Root.Children/></Root>",
        ["empty-property-paired"] = $"<Root xmlns='{Ns}'><Root.Children></Root.Children></Root>",
        ["property-namespace"] = $"<Root xmlns='{Ns}'><Root.Title xmlns:z='urn:z'>value</Root.Title></Root>",
        ["property-bad-attribute"] = $"<Root xmlns='{Ns}'><Root.Title Other='bad'>value</Root.Title></Root>",
        ["dictionary-property"] = $"<Root xmlns='{Ns}' xmlns:x='{X}'><Root.Entries><Leaf x:Key='key'/></Root.Entries></Root>",
        ["foreign-attribute"] = $"<Root xmlns='{Ns}' xmlns:z='urn:z' z:Foreign='value'/>",
        ["unknown-attached"] = $"<Root xmlns='{Ns}' Unknown.Attached='value'/>",
        ["whitespace-cdata"] = $"<Leaf xmlns='{Ns}'><![CDATA[  ]]></Leaf>",
        ["mixed-text-cdata"] = $"<Leaf xmlns='{Ns}'>alpha<![CDATA[ beta]]> gamma</Leaf>",
        ["space-reset"] = $"<Root xmlns='{Ns}' xml:space='preserve'><Root.Child><Leaf xml:space='default'> alpha  beta </Leaf></Root.Child></Root>",
        ["protected-missing"] = $"<Root xmlns='{Ns}' Missing='v'/>",
        ["protected-nested"] = $"<Root xmlns='{Ns}'><Root.Child><Root ProtectedText='v'/></Root.Child></Root>",
        ["markup-quoted"] = $"<Root xmlns='{Ns}' Title=\"{{Echo Text='a,b=c'}}\"/>",
        ["markup-double-quoted"] = $"<Root xmlns='{Ns}' Title='{{Echo Text=&quot;a,b=c&quot;}}'/>",
        ["markup-backslash"] = $"<Root xmlns='{Ns}' Title='{{Echo a\\,b\\=c}}'/>",
        ["markup-empty"] = $"<Root xmlns='{Ns}' Title='{{ }}'/>",
        ["markup-close-extra"] = $"<Root xmlns='{Ns}' Title='{{Echo a}}}}'/>",
        ["markup-open-unmatched"] = $"<Root xmlns='{Ns}' Title='{{Echo Text={{Echo a}}'/>",
        ["markup-quote-unmatched"] = $"<Root xmlns='{Ns}' Title=\"{{Echo Text='abc}}\"/>",
        ["markup-positional-after-named"] = $"<Root xmlns='{Ns}' Title='{{Echo Text=a, b}}'/>",
        ["markup-empty-name"] = $"<Root xmlns='{Ns}' Title='{{Echo =a}}'/>",
        ["markup-empty-value"] = $"<Root xmlns='{Ns}' Title='{{Echo Text=}}'/>",
        ["markup-no-args"] = $"<Root xmlns='{Ns}' Child='{{Echo}}'/>",
        ["markup-unknown"] = $"<Root xmlns='{Ns}' xmlns:z='urn:z' Child='{{z:Missing value}}'/>",
        ["markup-child-error"] = $"<Root xmlns='{Ns}'><Root.Child><Leaf Text='{{Echo Text=}}'/></Root.Child></Root>",
        ["compat-supported-x"] = $"<Root xmlns='{Ns}' xmlns:x='{X}' xmlns:mc='{Mc}'><mc:AlternateContent><mc:Choice Requires='x'><Leaf Text='first'/></mc:Choice><mc:Choice Requires='x'><Leaf Text='second'/></mc:Choice><mc:Fallback><Leaf Text='fallback'/></mc:Fallback></mc:AlternateContent></Root>",
        ["compat-supported-clr"] = $"<Root xmlns='{Ns}' xmlns:p='{Ns}' xmlns:mc='{Mc}'><mc:AlternateContent><mc:Choice Requires='p'><Leaf Text='choice'/></mc:Choice><mc:Fallback><Leaf Text='fallback'/></mc:Fallback></mc:AlternateContent></Root>",
        ["compat-supported-xml"] = $"<Root xmlns='{Ns}' xmlns:mc='{Mc}'><mc:AlternateContent><mc:Choice Requires='xml'><Leaf Text='choice'/></mc:Choice></mc:AlternateContent></Root>",
        ["compat-missing-requires"] = $"<Root xmlns='{Ns}' xmlns:mc='{Mc}'><mc:AlternateContent><mc:Choice><Leaf/></mc:Choice><mc:Fallback><Leaf Text='fallback'/></mc:Fallback></mc:AlternateContent></Root>",
        ["compat-unbound-requires"] = $"<Root xmlns='{Ns}' xmlns:mc='{Mc}'><mc:AlternateContent><mc:Choice Requires='unbound'><Leaf/></mc:Choice><mc:Fallback><Leaf/></mc:Fallback></mc:AlternateContent></Root>",
        ["compat-nonempty-ignored"] = $"<Root xmlns='{Ns}' xmlns:mc='{Mc}' xmlns:z='urn:z' mc:Ignorable='z'><z:Outer><z:Inner/><Leaf Text='ignored'/></z:Outer><Leaf Text='kept'/></Root>",
        ["compat-unknown-wrapper"] = $"<Root xmlns='{Ns}' xmlns:mc='{Mc}'><mc:Other><Leaf Text='hidden'/></mc:Other><Leaf Text='kept'/></Root>",
        ["compat-known-ignorable"] = $"<Root xmlns='{Ns}' xmlns:x='{X}' xmlns:mc='{Mc}' mc:Ignorable='x'><Leaf/></Root>",
        ["compat-unbound-ignorable"] = $"<Root xmlns='{Ns}' xmlns:mc='{Mc}' mc:Ignorable='unbound'><Leaf/></Root>",
        ["fragment-two-roots"] = $"<Root xmlns='{Ns}'/><Root xmlns='{Ns}'/>",
        ["stream-base-uri"] = $"<Root xmlns='{Ns}' Title='stream'/>",
        ["settings-all-defaults"] = $"<Leaf xmlns='{Ns}'> alpha  beta </Leaf>",
        ["settings-all-source-overrides"] = $"<Leaf xmlns='{Ns}' xml:base='https://source.invalid/override.xaml' xml:lang='de-DE' xml:space='default'> alpha  beta </Leaf>",
        ["owner-qualified-attribute"] = $"<Root xmlns='{Ns}' xmlns:p='{Ns}' p:Root.Title='qualified'/>",
        ["access-visibility"] = $"<VisibilityRoot xmlns='{Ns}' ProtectedGetter='get' ProtectedInternalText='internal' PrivateText='private'/>",
        ["access-unknown-root"] = "<Unknown xmlns='urn:unknown' ProtectedText='unknown'/>",
        ["whitespace-multiline-cdata"] = $"<Leaf xmlns='{Ns}'>\n  <![CDATA[\t \r\n  ]]>\n </Leaf>",
        ["property-namespace-empty"] = $"<Root xmlns='{Ns}'><Root.Title xmlns:z='urn:z'/></Root>",
        ["property-namespace-paired"] = $"<Root xmlns='{Ns}'><Root.Title xmlns:z='urn:z'></Root.Title></Root>",
        ["nested-error-recovery"] = $"<Root xmlns='{Ns}'><Root.Child><Leaf Text='{{Echo Text=}}'/></Root.Child><Root.Title>after</Root.Title></Root>",
        ["xml-without-line-info"] = $"<Root xmlns='{Ns}'>\n<Root.Title>v</Root.Title>\n</Root>",
        ["owner-qualified-nondotted-attribute"] = $"<Root xmlns='{Ns}' xmlns:p='{Ns}' p:Title='v'/>",
        ["ignore-uids-property-name"] = $"<Root xmlns='{Ns}' xmlns:x='{X}'><Root.Title x:Name='n'>v</Root.Title></Root>",
        ["ignore-uids-property-other"] = $"<Root xmlns='{Ns}'><Root.Title Other='v'>v</Root.Title></Root>",
    };

    static IEnumerable<string> Cases()
    {
        foreach (var doc in Documents.Keys) yield return "document/" + doc;
    }

    static void Main(string[] args)
    {
        if (args is ["collect", var folder]) { Collect(Path.GetFullPath(folder)); return; }
        if (args is ["freeze", var folder2]) { Freeze(Path.GetFullPath(folder2)); return; }
        if (args is ["export", var folder4])
        {
            using var report = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder4, "records/canonical/genuine-public-oracle.json")));
            var expected = report.RootElement.GetProperty("rows").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetProperty("observation").Clone());
            File.WriteAllText(Path.Combine(folder4, "expected-public-observations.json"), JsonSerializer.Serialize(new { scope = "54 genuine Microsoft System.Xaml public API observations. V119 preserves V108's 50 scenarios and adds four distinct residual scenarios; replaces V108, not additive. Raw recursive typed exceptions retained.", expected }, Json));
            File.WriteAllText(Path.Combine(folder4, "records/full-inputs-receipt.json"), JsonSerializer.Serialize(new
            {
                scenarioCount = Cases().Count(), preservedV108Scenarios = 50, addedScenarios = 4,
                combinedScenarioCount = 113 + Cases().Count(), documents = Documents,
                operations = "For every document: fresh tracking TextReader, UTF8 MemoryStream and XmlTextReader; fresh schema restricted to caller and genuine System.Xaml assemblies; default XamlXmlReaderSettings; schema-settings TextReader constructor unless specified below; snapshot initial state and ownership; enumerate Read through EOF or first exception; snapshot end; Read once; Close; snapshot closed and ownership.",
                settings = new Dictionary<string, object>
                {
                    ["protected-*"] = new { AllowProtectedMembersOnRoot = true },
                    ["access-*"] = new { AllowProtectedMembersOnRoot = true },
                    ["stream-base-uri"] = new { inputKind = "stream", BaseUri = "https://settings.invalid/stream.xaml" },
                    ["settings-all-*"] = new { BaseUri = "https://settings.invalid/default.xaml", XmlLang = "fr-FR", XmlSpacePreserve = true },
                    ["fragment-two-roots"] = new { inputKind = "xml", ConformanceLevel = "Fragment" },
                    ["nested-error-recovery"] = new { extraReads = "After normal readAgain, Read and snapshot up to 50 times, stopping at IsEof; preserve every exception and following node." },
                    ["xml-without-line-info"] = new { inputKind = "xml", ProvideLineInfo = true, source = "Forwarding XmlReader wrapper implementing no IXmlLineInfo; delegates public XmlReader operations to tracking XmlTextReader." },
                    ["owner-qualified-nondotted-attribute"] = new { inputKind = "text", ordinaryAttribute = "p:Title", ownerNamespace = Ns },
                    ["ignore-uids-property-name"] = new { IgnoreUidsOnPropertyElements = true, propertyAttribute = "x:Name" },
                    ["ignore-uids-property-other"] = new { IgnoreUidsOnPropertyElements = true, propertyAttribute = "Other" },
                },
                cases = Cases().ToArray(), ns = Ns, runtime = Identity(typeof(XamlXmlReader).Assembly.Location), caller = Identity(Assembly.GetExecutingAssembly().Location)
            }, Json));
            return;
        }
        if (args is ["write-inputs", var folder3])
        {
            Directory.CreateDirectory(folder3);
            foreach (var d in Documents) File.WriteAllText(Path.Combine(folder3, d.Key + ".xaml"), d.Value, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(folder3, "case-index.json"), JsonSerializer.Serialize(Cases().ToArray(), Json));
            return;
        }
        if (args.Length != 1) throw new ArgumentException("Use CASE, collect RECORDS, write-inputs INPUTS or freeze RECORDS.");
        object result;
        try { result = new { status = "observed", value = Run(args[0]) }; }
        catch (Exception e) { result = new { status = "managed-exception", error = Error(e) }; }
        Console.WriteLine(JsonSerializer.Serialize(result, Json));
    }

    static void Collect(string folder)
    {
        Directory.CreateDirectory(folder);
        var rows = new System.Collections.Concurrent.ConcurrentDictionary<string, object>();
        Parallel.ForEach(Cases(), new ParallelOptions { MaxDegreeOfParallelism = 2 }, name =>
        {
            using var p = new Process { StartInfo = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
            p.StartInfo.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
            p.StartInfo.ArgumentList.Add(name);
            p.StartInfo.Environment["COMPlus_ReadyToRun"] = "0";
            p.StartInfo.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
            p.Start();
            var output = p.StandardOutput.ReadToEndAsync(); var error = p.StandardError.ReadToEndAsync();
            bool timeout = !p.WaitForExit(10000);
            if (timeout) { p.Kill(true); p.WaitForExit(); }
            string stdout = output.Result, stderr = error.Result;
            string stem = name.Replace('/', '_');
            File.WriteAllText(Path.Combine(folder, stem + ".stdout.txt"), stdout);
            File.WriteAllText(Path.Combine(folder, stem + ".stderr.txt"), stderr);
            object? observation = null;
            try { observation = JsonSerializer.Deserialize<JsonElement>(stdout); } catch (JsonException) { }
            rows[name] = new { exitCode = p.ExitCode, timeout, stdout, stderr, observation };
        });
        var report = new
        {
            scope = "Genuine Microsoft System.Xaml public API only. Child failures retained verbatim; no substitute implementation or private IL/state inspection.",
            runtime = new { Environment.Version, framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription, os = System.Runtime.InteropServices.RuntimeInformation.OSDescription, readyToRun = Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"), processors = Environment.GetEnvironmentVariable("DOTNET_PROCESSOR_COUNT") },
            caller = Identity(Assembly.GetExecutingAssembly().Location), actor = Identity(typeof(XamlXmlReader).Assembly.Location),
            rows = rows.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => p.Value),
        };
        File.WriteAllText(Path.Combine(folder, "genuine-public-oracle.json"), JsonSerializer.Serialize(report, Json));
    }

    static object Run(string name)
    {
        string[] p = name.Split('/');
        string document = p[0] == "document" ? p[1] : p[0] == "setting" ? p[1] switch
        {
            "skip-compatibility" => "compatibility", "ignore-uids" => "uid-property", "allow-protected" => "protected-root", "local-assembly" => "local-assembly", "xml-space" => "text-content", "xml-lang" => "basic", _ => "lineinfo"
        } : "empty-property";
        var settings = new XamlXmlReaderSettings();
        if (p[0] == "setting")
        {
            switch (p[1])
            {
                case "provide-line": settings.ProvideLineInfo = true; break;
                case "values-string": settings.ValuesMustBeString = true; document = "xint"; break;
                case "base-uri": settings.BaseUri = new Uri("https://example.invalid/base.xaml"); break;
                case "xml-lang": settings.XmlLang = "fr-FR"; break;
                case "xml-space": settings.XmlSpacePreserve = true; break;
                case "skip-compatibility": settings.SkipXmlCompatibilityProcessing = true; break;
                case "ignore-uids": settings.IgnoreUidsOnPropertyElements = true; break;
                case "allow-protected": settings.AllowProtectedMembersOnRoot = true; break;
                case "local-assembly": settings.LocalAssembly = Assembly.GetExecutingAssembly(); break;
                case "copy-settings": settings.ProvideLineInfo = true; break;
            }
        }
        string kind = p[0] is "ctor" or "null" or "null-schema" or "null-settings" or "ownership" or "ownership-after-read" ? p[1] : "text";
        string overload = p[0] is "ctor" or "null" ? p[2] : "schema-settings";
        if (p[0] is "ownership" or "ownership-after-read") settings.CloseInput = p[2] == "true";
        bool isNull = p[0] == "null";
        var schema = p[0] == "null-schema" ? null : new XamlSchemaContext(new[] { Assembly.GetExecutingAssembly(), typeof(XamlXmlReader).Assembly });
        var input = new Input(Documents[document]);
        string path = "/workspace/ReactivePresentationFoundation/validation/XamlXmlReaderParity/Inputs/basic.xaml";
        if (p[0] == "path")
        {
            kind = "path";
            path = p[1] == "xml-text-is-not-content" ? Documents["empty-property"] : "/workspace/ReactivePresentationFoundation/validation/XamlXmlReaderParity/Inputs/does-not-exist.xaml";
        }
        // File input is part of the frozen input capsule, created once before any observation.
        XmlReader xml = input.Xml;
        if (document == "fragment-two-roots") { xml = XmlReader.Create(new StringReader(Documents[document]), new XmlReaderSettings { ConformanceLevel = ConformanceLevel.Fragment }); kind = "xml"; }
        if (document == "xml-without-line-info")
        {
            xml = new WithoutLineInfoXmlReader(input.Xml);
            if (xml is IXmlLineInfo) throw new InvalidOperationException("The no-line-info fixture must not implement IXmlLineInfo.");
            kind = "xml";
            settings.ProvideLineInfo = true;
        }
        if (document is "ignore-uids-property-name" or "ignore-uids-property-other") settings.IgnoreUidsOnPropertyElements = true;
        if (document.StartsWith("protected-", StringComparison.Ordinal)) settings.AllowProtectedMembersOnRoot = true;
        if (document == "stream-base-uri") { kind = "stream"; settings.BaseUri = new Uri("https://settings.invalid/stream.xaml"); }
        if (document.StartsWith("settings-all-", StringComparison.Ordinal))
        {
            settings.BaseUri = new Uri("https://settings.invalid/default.xaml");
            settings.XmlLang = "fr-FR";
            settings.XmlSpacePreserve = true;
        }
        if (document.StartsWith("access-", StringComparison.Ordinal)) settings.AllowProtectedMembersOnRoot = true;
        if (p[0] == "lifecycle" && p[1] is "xml-positioned" or "xml-subtree")
        {
            _ = xml.MoveToContent(); kind = "xml";
            if (p[1] == "xml-subtree") xml = xml.ReadSubtree();
        }
        XamlXmlReader reader = Create(kind, overload, isNull, path, input, xml, schema, p[0] == "null-settings" ? null : settings);
        var initial = Snapshot(reader);
        var ownershipBefore = input.State();
        bool sameSchema = ReferenceEquals(schema, reader.SchemaContext);
        if (p[0] == "setting" && p[1] == "copy-settings") { settings.ProvideLineInfo = false; settings.XmlLang = "changed"; settings.CloseInput = true; }
        if (p[0] == "ownership" || p[0] == "lifecycle" && p[1] is "close-initial" or "close-twice" or "dispose-false" or "read-after-close")
        {
            if (p[0] == "lifecycle" && p[1] == "dispose-false")
            {
                // Exercise the protected contract through a derived public probe.
                var separate = new TrackingText(Documents[document]);
                var derived = new Derived(separate, schema!, settings); derived.DisposeFalse();
                return new { initial, derived = Snapshot(derived), sourceDisposals = separate.Disposals, read = Safe(() => derived.Read()) };
            }
            reader.Close();
            var closed = Snapshot(reader);
            if (p[0] == "lifecycle" && p[1] == "close-twice") reader.Close();
            return new { initial, closed, ownershipBefore, ownershipAfter = input.State(), readAfterClose = p[0] == "lifecycle" && p[1] == "read-after-close" ? Safe(() => reader.Read()) : null };
        }
        var nodes = new List<object>();
        object? readError = null;
        try
        {
            if (p[0] == "lifecycle" && p[1] is "close-after-read")
            {
                bool read = reader.Read(); nodes.Add(new { read, node = Snapshot(reader) }); reader.Close();
            }
            else if (p[0] == "lifecycle" && p[1] == "skip")
            {
                reader.Skip(); nodes.Add(Snapshot(reader));
                while (reader.NodeType != XamlNodeType.StartObject && reader.Read()) nodes.Add(Snapshot(reader));
                reader.Skip(); nodes.Add(Snapshot(reader));
            }
            else if (p[0] == "lifecycle" && p[1] == "subtree")
            {
                while (reader.Read() && reader.NodeType != XamlNodeType.StartObject) nodes.Add(Snapshot(reader));
                using var subtree = reader.ReadSubtree();
                while (subtree.Read()) nodes.Add(Snapshot(subtree));
                nodes.Add(new { parent = Snapshot(reader) });
            }
            else while (reader.Read()) { nodes.Add(Snapshot(reader)); if (nodes.Count > 500) throw new InvalidOperationException("Node watchdog."); }
        }
        catch (Exception e) { readError = Error(e); }
        var end = Snapshot(reader);
        var readAgain = Safe(() => reader.Read());
        if (document == "nested-error-recovery")
        {
            var recovery = new List<object>();
            for (int attempt = 0; attempt < 50; attempt++)
            {
                bool advanced = false;
                var result = Safe(() => { advanced = reader.Read(); return advanced; });
                recovery.Add(new { attempt, result, node = Snapshot(reader) });
                if (reader.IsEof) break;
            }
            reader.Close();
            return new { initial, sameSchema, ownershipBefore, nodes, readError, end, readAgain, recovery, closed = Snapshot(reader), ownershipAfter = input.State() };
        }
        reader.Close();
        return new { initial, sameSchema, ownershipBefore, nodes, readError, end, readAgain, closed = Snapshot(reader), ownershipAfter = input.State() };
    }

    static XamlXmlReader Create(string kind, string overload, bool nil, string path, Input input, XmlReader xml, XamlSchemaContext? schema, XamlXmlReaderSettings? settings) => (kind, overload) switch
    {
        ("path", "plain") => new XamlXmlReader(nil ? null! : path),
        ("path", "settings") => new XamlXmlReader(nil ? null! : path, settings),
        ("path", "schema") => new XamlXmlReader(nil ? null! : path, schema),
        ("path", _) => new XamlXmlReader(nil ? null! : path, schema, settings),
        ("text", "plain") => new XamlXmlReader(nil ? null! : input.Text),
        ("text", "settings") => new XamlXmlReader(nil ? null! : input.Text, settings),
        ("text", "schema") => new XamlXmlReader(nil ? null! : input.Text, schema),
        ("text", _) => new XamlXmlReader(nil ? null! : input.Text, schema, settings),
        ("stream", "plain") => new XamlXmlReader(nil ? null! : input.Stream),
        ("stream", "settings") => new XamlXmlReader(nil ? null! : input.Stream, settings),
        ("stream", "schema") => new XamlXmlReader(nil ? null! : input.Stream, schema),
        ("stream", _) => new XamlXmlReader(nil ? null! : input.Stream, schema, settings),
        ("xml", "plain") => new XamlXmlReader(nil ? null! : xml),
        ("xml", "settings") => new XamlXmlReader(nil ? null! : xml, settings),
        ("xml", "schema") => new XamlXmlReader(nil ? null! : xml, schema),
        ("xml", _) => new XamlXmlReader(nil ? null! : xml, schema, settings),
        _ => throw new ArgumentException("Unknown input kind.")
    };

    static object Snapshot(XamlReader r)
    {
        if (r is XamlXmlReader concrete)
            return State(concrete.NodeType, concrete.IsEof, concrete.Namespace, concrete.Type, concrete.Member, concrete.Value, concrete.HasLineInfo, concrete.LineNumber, concrete.LinePosition);
        var line = r as IXamlLineInfo;
        return State(r.NodeType, r.IsEof, r.Namespace, r.Type, r.Member, r.Value, line?.HasLineInfo, line?.LineNumber, line?.LinePosition);
    }
    static object State(XamlNodeType node, bool eof, NamespaceDeclaration? currentNamespace, XamlType? currentType, XamlMember? currentMember, object? currentValue, bool? hasLine, int? line, int? position)
    {
        return new
        {
            node = node.ToString(), eof,
            ns = currentNamespace is { } ns ? new { prefix = ns.Prefix, value = ns.Namespace } : null,
            type = TypeShape(currentType),
            member = currentMember is { } m ? new { m.Name, m.IsDirective, m.IsAttachable, m.IsUnknown, declaringType = TypeShape(m.DeclaringType), preferredNamespace = m.PreferredXamlNamespace } : null,
            value = currentValue is { } value ? new { type = value.GetType().FullName, text = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) } : null,
            hasLine, line, position,
        };
    }
    static object? TypeShape(XamlType? t) => t is null ? null : new { t.Name, t.IsUnknown, underlyingType = t.UnderlyingType?.FullName, preferredNamespace = t.PreferredXamlNamespace };
    static object Error(Exception e) => new { type = e.GetType().FullName, param = (e as ArgumentException)?.ParamName, e.Message, line = (e as XamlException)?.LineNumber, position = (e as XamlException)?.LinePosition, raw = e.ToString(), HResult = e.HResult, inner = e.InnerException is null ? null : Error(e.InnerException) };
    static object Safe(Func<object> action) { try { return new { value = action() }; } catch (Exception e) { return new { error = Error(e) }; } }
    static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    static object Identity(string path)
    {
        using var pe = new PEReader(File.OpenRead(path)); var metadata = pe.GetMetadataReader();
        return new { path, sha256 = Hash(path), mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid), assembly = AssemblyName.GetAssemblyName(path).FullName, fileVersion = FileVersionInfo.GetVersionInfo(path).FileVersion };
    }
    static object CallerSymbols(string binary)
    {
        using var pe = new PEReader(File.OpenRead(binary));
        var codeView = pe.ReadDebugDirectory().Where(e => e.Type == DebugDirectoryEntryType.CodeView).Select(e =>
        {
            var cv = pe.ReadCodeViewDebugDirectoryData(e);
            return new { guid = cv.Guid, age = cv.Age, path = cv.Path, stamp = e.Stamp };
        }).ToArray();
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.ChangeExtension(binary, ".pdb")));
        var pdb = provider.GetMetadataReader();
        var documents = pdb.Documents.Select(handle =>
        {
            var doc = pdb.GetDocument(handle);
            string path = pdb.GetString(doc.Name);
            return new { path, algorithm = pdb.GetGuid(doc.HashAlgorithm), checksum = Convert.ToHexStringLower(pdb.GetBlobBytes(doc.Hash)), currentSha256 = File.Exists(path) ? Hash(path) : null };
        }).ToArray();
        return new { codeView, pdbId = Convert.ToHexStringLower(pdb.DebugMetadataHeader!.Id.ToArray()), documents };
    }
    static void Freeze(string folder)
    {
        string root = Directory.GetParent(folder)!.FullName;
        string binary = Assembly.GetExecutingAssembly().Location;
        string frozen = Path.Combine(folder, "frozen-caller"); Directory.CreateDirectory(frozen);
        foreach (string extension in new[] { ".dll", ".pdb" })
        {
            string source = Path.ChangeExtension(binary, extension);
            using var output = new GZipStream(File.Create(Path.Combine(frozen, Path.GetFileName(source) + ".gz")), CompressionLevel.SmallestSize);
            output.Write(File.ReadAllBytes(source));
        }
        foreach (string extension in new[] { ".deps.json", ".runtimeconfig.json" }) File.Copy(Path.ChangeExtension(binary, extension), Path.Combine(frozen, Path.GetFileName(Path.ChangeExtension(binary, extension))), true);
        var paths = Directory.GetFiles(root, "*", SearchOption.AllDirectories).Where(p => !p.Contains("/obj/", StringComparison.Ordinal) && !p.Contains("/bin/", StringComparison.Ordinal) && !p.EndsWith("pins.json", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
        var runtimePaths = Directory.GetFiles(Path.GetDirectoryName(binary)!).Order(StringComparer.Ordinal).ToArray();
        string reference = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll";
        string runtimeCore = typeof(object).Assembly.Location;
        File.WriteAllText(Path.Combine(folder, "pins.json"), JsonSerializer.Serialize(new
        {
            scope = "Frozen exact original canonical caller, PDB, public observations, inputs and source; reference is metadata/compile-only. No private Microsoft state or IL retained.",
            caller = Identity(binary), pdbSha256 = Hash(Path.ChangeExtension(binary, ".pdb")), symbols = CallerSymbols(binary),
            reference = Identity(reference), actor = Identity(typeof(XamlXmlReader).Assembly.Location),
            windowsBase = Identity(Path.Combine(Path.GetDirectoryName(binary)!, "WindowsBase.dll")), coreRuntime = Identity(runtimeCore), host = new { path = Environment.ProcessPath, sha256 = Hash(Environment.ProcessPath!) },
            settings = new { COMPlus_ReadyToRun = "0", DOTNET_PROCESSOR_COUNT = "2" },
            inputs = Documents, cases = Cases().ToArray(), scenarioCount = Cases().Count(),
            files = paths.ToDictionary(p => Path.GetRelativePath(root, p), Hash), runtimeFiles = runtimePaths.ToDictionary(p => p, Hash),
        }, Json));
    }

    sealed class Input
    {
        public TrackingText Text { get; }
        public TrackingStream Stream { get; }
        public TrackingXml Xml { get; }
        public Input(string source) { Text = new(source); Stream = new(Encoding.UTF8.GetBytes(source)); Xml = new(new StringReader(source)); }
        public object State() => new { textDisposals = Text.Disposals, streamDisposals = Stream.Disposals, xmlCloses = Xml.Closes, streamReadable = Stream.CanRead };
    }
    sealed class TrackingText(string value) : StringReader(value)
    {
        public int Disposals;
        protected override void Dispose(bool disposing) { if (disposing) Disposals++; base.Dispose(disposing); }
    }
    sealed class TrackingStream(byte[] value) : MemoryStream(value)
    {
        public int Disposals;
        protected override void Dispose(bool disposing) { if (disposing) Disposals++; base.Dispose(disposing); }
    }
    sealed class TrackingXml(TextReader value) : XmlTextReader(value)
    {
        public int Closes;
        public override void Close() { Closes++; base.Close(); }
    }
    sealed class WithoutLineInfoXmlReader(XmlReader source) : XmlReader
    {
        public override int AttributeCount => source.AttributeCount;
        public override string BaseURI => source.BaseURI;
        public override int Depth => source.Depth;
        public override bool EOF => source.EOF;
        public override bool HasValue => source.HasValue;
        public override bool IsEmptyElement => source.IsEmptyElement;
        public override string LocalName => source.LocalName;
        public override string NamespaceURI => source.NamespaceURI;
        public override XmlNameTable NameTable => source.NameTable;
        public override XmlNodeType NodeType => source.NodeType;
        public override string Prefix => source.Prefix;
        public override ReadState ReadState => source.ReadState;
        public override string Value => source.Value;
        public override string XmlLang => source.XmlLang;
        public override XmlSpace XmlSpace => source.XmlSpace;
        public override string? GetAttribute(string name) => source.GetAttribute(name);
        public override string? GetAttribute(string name, string? namespaceURI) => source.GetAttribute(name, namespaceURI);
        public override string GetAttribute(int i) => source.GetAttribute(i);
        public override string? LookupNamespace(string prefix) => source.LookupNamespace(prefix);
        public override bool MoveToAttribute(string name) => source.MoveToAttribute(name);
        public override bool MoveToAttribute(string name, string? ns) => source.MoveToAttribute(name, ns);
        public override void MoveToAttribute(int i) => source.MoveToAttribute(i);
        public override bool MoveToElement() => source.MoveToElement();
        public override bool MoveToFirstAttribute() => source.MoveToFirstAttribute();
        public override bool MoveToNextAttribute() => source.MoveToNextAttribute();
        public override bool Read() => source.Read();
        public override bool ReadAttributeValue() => source.ReadAttributeValue();
        public override void ResolveEntity() => source.ResolveEntity();
        public override void Close() => source.Close();
    }
    sealed class Derived(TextReader input, XamlSchemaContext schema, XamlXmlReaderSettings settings) : XamlXmlReader(input, schema, settings)
    {
        public void DisposeFalse() => Dispose(false);
    }
}
