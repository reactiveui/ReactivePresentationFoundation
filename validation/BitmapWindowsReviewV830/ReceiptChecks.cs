using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

// Receipt consistency and exact-commit byte comparisons only; never runs capture inputs.
internal static class ReceiptChecks
{
    internal const string Commit = "31ebb9a38d2808ad6df18bcfe4df8b3fb2863765";
    internal static void Check(string capture, string repo, Action<bool,string> require, Func<string,JsonDocument> read)
    {
        string native = Path.Combine(capture,"native");
        string Normalize(string s) => s.Replace('\\','/');
        string Name(string s) => Normalize(s).Split('/').Last();
        string Hash(string p) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
        void FileRecord(JsonElement r, string p) => require(new FileInfo(p).Length == r.GetProperty("bytes").GetInt64() && Hash(p) == r.GetProperty("sha256").GetString(), "file record mismatch: " + p);
        using var receipt = read(Path.Combine(native,"receipt.json"));
        var r = receipt.RootElement;
        require(r.GetProperty("status").GetString()=="CAPTURED_REVIEW_REQUIRED" && r.GetProperty("diagnostic").ValueKind==JsonValueKind.Null,"native receipt status");
        require(r.GetProperty("os").GetString()!.StartsWith("Microsoft Windows ") && r.GetProperty("osArchitecture").GetString()=="X64" && r.GetProperty("processArchitecture").GetString()=="X64" && r.GetProperty("runtime").GetString()==".NET 10.0.13" && r.GetProperty("environmentVersion").GetString()=="10.0.13", "native Windows x64 runtime");
        require(!r.GetProperty("unexpectedProductDependency").GetBoolean(),"unexpected product dependency");
        var assemblies=r.GetProperty("assemblies").EnumerateArray().ToArray();
        require(assemblies.All(a=>!a.GetProperty("fullName").GetString()!.StartsWith("ReactivePresentationFoundation",StringComparison.OrdinalIgnoreCase) && !a.GetProperty("fullName").GetString()!.StartsWith("RPF",StringComparison.OrdinalIgnoreCase)),"RPF runtime dependency");
        var pc=assemblies.Single(a=>a.GetProperty("fullName").GetString()!.StartsWith("PresentationCore,"));
        require(pc.GetProperty("fullName").GetString()=="PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35" && Normalize(pc.GetProperty("file").GetProperty("path").GetString()!).EndsWith("/shared/Microsoft.WindowsDesktop.App/10.0.13/PresentationCore.dll") && pc.GetProperty("peMachine").GetString()=="Amd64","PresentationCore runtime identity/path");
        string[] expected={"availability.raw.json","BitmapWindowsCapture.deps.json","BitmapWindowsCapture.dll","BitmapWindowsCapture.pdb","BitmapWindowsCapture.runtimeconfig.json","compile-identities.json","compile-references.txt","pdb-sources.json","run.raw.json"};
        var outputs=r.GetProperty("outputs").EnumerateArray().ToArray();
        require(outputs.Select(o=>Name(o.GetProperty("path").GetString()!)).Order().SequenceEqual(expected.Order()),"native output set");
        foreach(var o in outputs) FileRecord(o,Path.Combine(native,Name(o.GetProperty("path").GetString()!)));
        using var local=read(Path.Combine(capture,"local-receipt.json"));
        require(local.RootElement.GetProperty("status").GetString()=="CAPTURED_REVIEW_REQUIRED" && local.RootElement.GetProperty("diagnostic").ValueKind==JsonValueKind.Null,"local receipt status");
        using var provenance=read(Path.Combine(capture,"local-provenance.json"));
        var p=provenance.RootElement;
        require(p.GetProperty("commit").GetString()==Commit && p.GetProperty("os").GetString()!.StartsWith("Microsoft Windows ") && p.GetProperty("osArchitecture").GetString()=="X64" && p.GetProperty("processArchitecture").GetString()=="X64" && p.GetProperty("orchestratorRuntime").GetString()==".NET 10.0.13","local provenance");
        require(File.ReadAllText(Path.Combine(capture,"git-head.stdout.log")).Trim()==Commit && string.IsNullOrWhiteSpace(File.ReadAllText(Path.Combine(capture,"git-status.stdout.log"))),"clean captured HEAD");
        using var commands=read(Path.Combine(capture,"commands.json"));
        var cs=commands.RootElement.EnumerateArray().ToArray();
        require(cs.Select(c=>c.GetProperty("name").GetString()).SequenceEqual(new[]{"git-head","git-status","git-files","dotnet-info","dotnet-sdks","dotnet-runtimes","build","capture"}),"command order/set");
        foreach(var c in cs) require(c.GetProperty("started").GetBoolean() && !c.GetProperty("timedOut").GetBoolean() && c.GetProperty("exitCode").GetInt32()==0,"command unsuccessful");
        using var deps=read(Path.Combine(native,"BitmapWindowsCapture.deps.json"));
        require(deps.RootElement.GetProperty("libraries").EnumerateObject().Select(x=>x.Name).SequenceEqual(new[]{"BitmapWindowsCapture/1.0.0"}),"unexpected deps library");
        var maps=new Dictionary<string,string>{["Program.cs"]="validation/BitmapWindowsCaptureV558/Program.cs",["Calls.cs"]="validation/BitmapSizeOptionsParityV552/GenuineCaller/Calls.cs"};
        foreach(string n in new[]{"capture.ps1","BitmapWindowsCapture.csproj","Directory.Build.props","Directory.Build.targets","global.json"}) maps[n]="validation/BitmapWindowsCaptureV558/"+n;
        foreach(string n in new[]{"README.md","Program.cs","LocalWindowsCapture.csproj","global.json","Directory.Build.targets","Directory.Build.props"}) maps["local-runner/"+n]="validation/LocalWindowsCaptureV810/"+n;
        foreach(var map in maps) require(File.ReadAllBytes(Path.Combine(capture,"build-inputs",map.Key)).SequenceEqual(GitBytes(repo,map.Value)),"exact-commit build input: "+map.Key);
    }
    internal static byte[] GitBytes(string repo,string path)
    {
        var start=new ProcessStartInfo("git"){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(var a in new[]{"-C",repo,"cat-file","blob",Commit+":"+path}) start.ArgumentList.Add(a);
        using var process=Process.Start(start)!;
        using var bytes=new MemoryStream(); process.StandardOutput.BaseStream.CopyTo(bytes);
        string error=process.StandardError.ReadToEnd(); process.WaitForExit();
        if(process.ExitCode!=0) throw new InvalidDataException("git cat-file failed: "+error);
        return bytes.ToArray();
    }
}
