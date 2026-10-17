using System.Reflection;
using System.Text.Json;
[NotInParallel]
public sealed class DataGridLengthContracts
{
    [Test]
    public void All10784FrozenPublicCasesAgainstActualPF()
    {
        string manifest=Environment.GetEnvironmentVariable("DATAGRIDLENGTH_V246_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output=Environment.GetEnvironmentVariable("DATAGRIDLENGTH_V246_OUTPUT") ?? throw new InvalidOperationException("External receipt required.");
        string candidate=output+".candidate.json";
        string hash=Guard.Hash(manifest);
        using var document=JsonDocument.Parse(File.ReadAllText(manifest)); var root=document.RootElement;
        string harness=root.GetProperty("harness").GetString()!, fixtures=root.GetProperty("fixtures").GetString()!;
        void Audit()
        {
            Guard.Require(Guard.Hash(manifest) == hash, "Immutable prelaunch manifest changed.");
            Frozen.Verify(harness, fixtures);
            foreach (var source in root.GetProperty("sourceFiles").EnumerateObject())
                Guard.Require(Guard.Hash(source.Name) == source.Value.GetString(), "Immutable source changed: " + source.Name);
            foreach (var binding in root.GetProperty("bindings").EnumerateArray())
            {
                string source = binding.GetProperty("source").GetString()!;
                Guard.Require(Guard.Hash(source) == binding.GetProperty("sha256").GetString(), "Immutable actor/fixture source changed: " + source);
                if (binding.GetProperty("mvid").ValueKind != JsonValueKind.String) continue;
                string runtime = binding.GetProperty("runtime").GetString()!;
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime)).ToArray();
                if (loaded.Length != 0) Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded runner path/MVID mismatch: " + runtime);
            }
            foreach (var runtime in root.GetProperty("runnerManaged").EnumerateObject())
            {
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime.Name)).ToArray();
                if (loaded.Length != 0) Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime.Name && loaded[0].ManifestModule.ModuleVersionId.ToString() == runtime.Value.GetString(), "Loaded runner assembly path/MVID mismatch: " + runtime.Name);
            }
        }

        bool passed=false; Projection.Result? comparison=null; string? failure=null;
        try {
            foreach(string name in Frozen.Actors) _=System.Reflection.Assembly.Load(new AssemblyName(name));
            Audit();
            string raw=DataGridLengthReferenceCalls.Run();
            using(var file=new FileStream(candidate,FileMode.CreateNew)) using(var writer=new StreamWriter(file)) writer.Write(raw);
            Audit();
            comparison=Projection.Evaluate(Path.Combine(fixtures,"capture/genuine-full.rows.json"),candidate,Path.Combine(fixtures,"capture/ordered-ids.json"));
            Guard.Save(output+".comparison.json",comparison);
            Guard.Require(comparison.pass,"Frozen exact replay failed; full raw and differences retained.");

            // Source-guided supplementary assertions; these are not additional frozen reference cases.
            var converter = new System.Windows.Controls.DataGridLengthConverter();
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            var french = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
            var twoStars = new System.Windows.Controls.DataGridLength(2D, System.Windows.Controls.DataGridLengthUnitType.Star);
            Guard.Require((string)converter.ConvertTo(null, invariant, twoStars, typeof(string))! == "2*", "Supplementary two-star invariant formatting failed.");
            Guard.Require((string)converter.ConvertTo(null, null, twoStars, typeof(string))! == "2*", "Supplementary two-star null-culture formatting failed.");
            var fractionalStars = new System.Windows.Controls.DataGridLength(2.5D, System.Windows.Controls.DataGridLengthUnitType.Star);
            Guard.Require((string)converter.ConvertTo(null, french, fractionalStars, typeof(string))! == "2,5*", "Supplementary fractional-star French formatting failed.");
            var nearOneStar = new System.Windows.Controls.DataGridLength(1D + 1e-15D, System.Windows.Controls.DataGridLengthUnitType.Star);
            Guard.Require((string)converter.ConvertTo(null, invariant, nearOneStar, typeof(string))! == "*", "Supplementary near-one-star canonical formatting failed.");
            passed=true;
        } catch(Exception error) { failure=error.ToString(); throw; }
        finally { try { Audit(); } finally { Guard.Save(output,new { passed, processId=Environment.ProcessId, manifestSha256=hash, comparison, failure, loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic).Select(a=>new { path=a.Location,mvid=a.ManifestModule.ModuleVersionId }) }); } }
    }
}
