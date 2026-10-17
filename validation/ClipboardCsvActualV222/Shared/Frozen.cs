internal static class Frozen
{
    internal const string Name = "FrozenCanonicalCaller";
    internal const string DllSha = "25d699f8b07644e3ec680a74328ef305b3206953e1cfe9ef0a6d461ab348902a";
    internal const string PdbSha = "766a8131454d767ad089c7c80d8ca5e8f963d0e77d4c5a07ba6e4bd9379e2736";
    internal static readonly string[] Actors = ["PresentationCore", "PresentationFramework", "WindowsBase", "RPF.WindowsBase", "System.Xaml", "RPF.Core", "RPF.Wpf.Skia", "RPF.Platform.Rust", "System.Windows.Extensions"];
    internal static readonly string[] Files = [Name + ".dll", Name + ".pdb"];
    internal static void Verify(string fixture)
    {
        Guard.Require(Directory.GetFiles(fixture, "*", SearchOption.AllDirectories).Select(Path.GetFileName).Order(StringComparer.Ordinal).SequenceEqual(Files.Order(StringComparer.Ordinal)), "Exactly the two unchanged frozen V214 caller DLL/PDB files required.");
        Guard.Require(Guard.Hash(Path.Combine(fixture, Files[0])) == DllSha && Guard.Hash(Path.Combine(fixture, Files[1])) == PdbSha, "V214 frozen genuine-reference caller bytes changed.");
        Guard.PairSources(Path.Combine(fixture, Files[0]), Path.Combine(fixture, Files[1]), fixture);
    }
}
