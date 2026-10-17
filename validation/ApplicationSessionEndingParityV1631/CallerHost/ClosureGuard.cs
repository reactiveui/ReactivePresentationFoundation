using System.Reflection;
using System.Security.Cryptography;

internal static class ClosureGuard
{
    internal static void Verify()
    {
        foreach (var name in new[] { "PresentationFramework", "PresentationCore", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "System.Xaml", "ReactiveUI.Primitives", "AngleSharp" })
        {
            var path = Path.Combine(AppContext.BaseDirectory, name + ".dll");
            if (!File.Exists(path)) throw new FileNotFoundException("Physical candidate closure incomplete", path);
            var loaded = System.Reflection.Assembly.Load(new AssemblyName(name));
            if (Path.GetFullPath(loaded.Location) != Path.GetFullPath(path))
                throw new InvalidOperationException("Fallback assembly loaded: " + loaded.Location);
            Console.WriteLine(name + " " + Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))));
        }
    }
}
