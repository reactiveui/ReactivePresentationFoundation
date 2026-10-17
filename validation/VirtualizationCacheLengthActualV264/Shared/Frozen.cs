using System.Reflection.Metadata;
internal static class Frozen
{
    internal const string Caller = "VirtualizationCacheLengthReferenceCaller";
    internal const string CallerRelative = "closure/GenuineCaller/bin/Release/net10.0/VirtualizationCacheLengthReferenceCaller.dll";
    internal static readonly string[] Actors = ["PresentationFramework", "PresentationCore", "WindowsBase", "System.Xaml", "System.Windows.Extensions"];
    internal const string FileListHash = "f42931bea382bba74dccb15c2440bdb30b5e848e20cec9d5225dedb3ac5601c9";
    internal const string OwnerListHash = "338ebe73ab16832895805f18229885805a8d0635725ccdd8d5d4906a2d4832c4";
    internal static void Verify(string harness,string fixtures)
    {
        Guard.Require(Guard.Hash(Path.Combine(fixtures,"SHA256SUMS")) == FileListHash,"Frozen inventory pin mismatch.");
        Guard.Require(Guard.Hash(Path.Combine(harness,"records/product-source-owners.txt")) == OwnerListHash,"Owner scope mismatch.");
        var inventory=File.ReadAllLines(Path.Combine(fixtures,"SHA256SUMS"));
        Guard.Require(inventory.Select(l=>l[66..]).Order(StringComparer.Ordinal).SequenceEqual(Directory.GetFiles(fixtures,"*",SearchOption.AllDirectories).Where(p=>Path.GetFileName(p)!="SHA256SUMS").Select(p=>Path.GetRelativePath(fixtures,p).Replace('\\','/')).Order(StringComparer.Ordinal)),"Frozen inventory completeness mismatch.");
        foreach(string line in inventory)
        { string file=Path.GetFullPath(Path.Combine(fixtures,line[66..])); Guard.Require(Guard.Under(file,fixtures) && Guard.Hash(file)==line[..64],"Frozen closure changed: "+file); }
        using(var capture=System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(fixtures,"capture/genuine-full.envelope.json"))))
        {
            var root=capture.RootElement;
            Guard.Require(root.GetProperty("callerHash").GetString()==Guard.Hash(Path.Combine(fixtures,CallerRelative)),"Genuine capture caller identity mismatch.");
            string official=Path.Combine(fixtures,"closure/official-runtime/PresentationFramework.dll");
            Guard.Require(root.GetProperty("actorHash").GetString()==Guard.Hash(official) && root.GetProperty("actorMvid").GetString()==Guard.Mvid(official),"Genuine official actor identity mismatch.");
            Guard.Require(System.Text.Json.Nodes.JsonNode.DeepEquals(System.Text.Json.Nodes.JsonNode.Parse(root.GetProperty("result").GetString()!),System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(fixtures,"capture/genuine-full.rows.json")))) ,"Frozen row extraction differs from original raw envelope.");
        }
        foreach(string assembly in new[]{CallerRelative,"closure/CallerHost/bin/Release/net10.0/CallerHost.dll"})
        {
        Guard.Pair(Path.Combine(fixtures,assembly),Path.ChangeExtension(Path.Combine(fixtures,assembly),".pdb"));
        using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.ChangeExtension(Path.Combine(fixtures,assembly),".pdb")));
        var pdb=symbols.GetMetadataReader();
        foreach(var handle in pdb.Documents)
        {
            var doc=pdb.GetDocument(handle); string name=pdb.GetString(doc.Name).Replace('\\','/');
            var matches=Directory.GetFiles(Path.Combine(fixtures,"closure"),"*",SearchOption.AllDirectories).Where(p=>name.EndsWith("/"+Path.GetRelativePath(Path.Combine(fixtures,"closure"),p).Replace('\\','/'),StringComparison.Ordinal)).ToArray();
            Guard.Require(matches.Length==1 && pdb.GetGuid(doc.HashAlgorithm)==new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Guard.Hash(matches[0])==Convert.ToHexStringLower(pdb.GetBlobBytes(doc.Hash)),"Frozen caller PDB source mismatch: "+name);
        }
        }
    }
    internal static void Sources(string actor,string product)
    {
        using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.Combine(actor,"PresentationFramework.pdb")));
        var pdb=symbols.GetMetadataReader();
        foreach(string file in new[]{"VirtualizationCacheLength.cs","VirtualizationCacheLengthConverter.cs"})
        {
            var docs=pdb.Documents.Select(h=>pdb.GetDocument(h)).Where(d=>Path.GetFileName(pdb.GetString(d.Name).Replace('\\','/'))==file).ToArray();
            Guard.Require(docs.Length==1,"Exactly one actual source document required: "+file);
            var doc=docs[0]; Guard.Require(pdb.GetGuid(doc.HashAlgorithm)==new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Convert.ToHexStringLower(pdb.GetBlobBytes(doc.Hash))==Guard.Hash(Path.Combine(product,"src/RPF.PresentationFramework/Controls",file)),"Actual source checksum mismatch: "+file);
        }
    }
}
