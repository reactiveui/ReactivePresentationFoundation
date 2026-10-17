using System.Reflection;
using System.Windows;
internal static class CandidateGuard
{
    public static void Verify()
    {
        var assembly = typeof(global::System.Windows.ThemeMode).Assembly;
        if (assembly.GetType("System.Windows.Application", false) is null || assembly.GetType("System.Windows.Controls.Control", false) is null)
            throw new InvalidOperationException("A full candidate PresentationFramework assembly is required; source-module substitutes are not accepted.");
        if (assembly.GetName().Name != "PresentationFramework" || assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Any(a => a.Key.Contains("SourceModule", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("SourceModule assemblies are not accepted.");
    }
}
