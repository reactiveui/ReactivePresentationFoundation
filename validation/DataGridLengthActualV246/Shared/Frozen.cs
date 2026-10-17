using System.Reflection.Metadata;
internal static class Frozen
{
    internal const string Caller = "DataGridLengthReferenceCaller";
    internal const string CallerRelative = "closure/GenuineCaller/bin/Release/net10.0/DataGridLengthReferenceCaller.dll";
    internal static readonly string[] Actors = ["PresentationFramework", "PresentationCore", "WindowsBase", "System.Xaml", "System.Windows.Extensions"];
    internal const string FileListHash = "ed370b1bb5f2e6d3ccf366acc899594521c367096bf31e90702c8e84e8ce506b";
    internal const string OwnerListHash = "e02325f15d6e6ad4999a9aa65847eca8c2abf571bead9ceff1c5c055a072c853";
    internal static void Verify(string harness,string fixtures)
    {
        Guard.Require(Guard.Hash(Path.Combine(fixtures,"SHA256SUMS")) == FileListHash,"Frozen inventory pin mismatch.");
        Guard.Require(Guard.Hash(Path.Combine(harness,"records/product-source-owners.txt")) == OwnerListHash,"Owner scope mismatch.");
        foreach(string line in File.ReadAllLines(Path.Combine(fixtures,"SHA256SUMS")))
        { string file=Path.GetFullPath(Path.Combine(fixtures,line[66..])); Guard.Require(Guard.Under(file,fixtures) && Guard.Hash(file)==line[..64],"Frozen closure changed: "+file); }
        Guard.Pair(Path.Combine(fixtures,CallerRelative),Path.ChangeExtension(Path.Combine(fixtures,CallerRelative),".pdb"));
        using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.ChangeExtension(Path.Combine(fixtures,CallerRelative),".pdb")));
        var pdb=symbols.GetMetadataReader();
        foreach(var handle in pdb.Documents)
        {
            var doc=pdb.GetDocument(handle); string name=pdb.GetString(doc.Name).Replace('\\','/');
            var matches=Directory.GetFiles(Path.Combine(fixtures,"closure"),"*",SearchOption.AllDirectories).Where(p=>name.EndsWith("/"+Path.GetRelativePath(Path.Combine(fixtures,"closure"),p).Replace('\\','/'),StringComparison.Ordinal)).ToArray();
            Guard.Require(matches.Length==1 && pdb.GetGuid(doc.HashAlgorithm)==new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Guard.Hash(matches[0])==Convert.ToHexStringLower(pdb.GetBlobBytes(doc.Hash)),"Frozen caller PDB source mismatch: "+name);
        }

    }
    internal static void Sources(string actor,string product)
    {
        using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.Combine(actor,"PresentationFramework.pdb")));
        var pdb=symbols.GetMetadataReader();
        foreach(string file in new[]{"DataGridLength.cs","DataGridLengthConverter.cs"})
        {
            var docs=pdb.Documents.Select(h=>pdb.GetDocument(h)).Where(d=>Path.GetFileName(pdb.GetString(d.Name).Replace('\\','/'))==file).ToArray();
            Guard.Require(docs.Length==1,"Exactly one actual source document required: "+file);
            var doc=docs[0]; Guard.Require(pdb.GetGuid(doc.HashAlgorithm)==new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Convert.ToHexStringLower(pdb.GetBlobBytes(doc.Hash))==Guard.Hash(Path.Combine(product,"src/RPF.PresentationFramework/Controls",file)),"Actual source checksum mismatch: "+file);
        }
    }
}
