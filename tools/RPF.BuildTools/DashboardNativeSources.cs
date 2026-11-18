// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.BuildTools;

/// <summary>Copies the dashboard's external source dependencies for its native WPF baseline.</summary>
public static class DashboardNativeSources
{
    /// <summary>The repository sample directory.</summary>
    private const string Samples = "samples";

    /// <summary>The reusable control library directory.</summary>
    private const string CompatibilityControls = "CompatibilityControls";

    /// <summary>The theme resource directory.</summary>
    private const string Themes = "Themes";

    /// <summary>Copies linked sources and the native compatibility-control project into empty destination directories.</summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="baselineRoot">The native-baseline parent directory.</param>
    public static void Copy(string repositoryRoot, string baselineRoot)
    {
        CopyFiles(repositoryRoot, baselineRoot, "DesktopControlLab", ["MainWindow.*", "InteractionWindow.xaml*", "MediaViewportLabWindow*.cs"]);
        CopyFiles(repositoryRoot, baselineRoot, "RuntimeXamlSample", ["MainWindow.xaml.cs", "RuntimeXamlAdapter.cs"]);
        CopyFiles(repositoryRoot, baselineRoot, "ProgressFeedbackCard", ["ProgressFeedbackView.xaml", "ProgressFeedbackView.xaml.cs"]);
        CopyFiles(repositoryRoot, baselineRoot, CompatibilityControls, ["*.cs", "*.xaml"]);
        string[] layoutSources =
        [
            "LayoutProbeControl.cs", "LayoutSceneGeometry.cs", "IContentLayoutProbe.cs", "ContentLayoutProbe.cs",
            "UserLayoutProbe.cs", "ItemsLayoutProbe.cs", "HeaderedLayoutProbe.cs", "HeaderedContentLayoutProbe.cs", "TemplateProbeControl.cs",
        ];
        CopyFiles(repositoryRoot, baselineRoot, "LayoutControlLab", layoutSources);

        var compatibility = Path.Combine(baselineRoot, CompatibilityControls);
        File.Copy(Path.Combine(repositoryRoot, Samples, CompatibilityControls, "CompatibilityControls.csproj.before"), Path.Combine(compatibility, "CompatibilityControls.csproj"));
        File.Copy(Path.Combine(repositoryRoot, Samples, "Directory.Build.props"), Path.Combine(compatibility, "Directory.Build.props"));
        _ = Directory.CreateDirectory(Path.Combine(compatibility, Themes));
        File.Copy(Path.Combine(repositoryRoot, Samples, CompatibilityControls, Themes, "Colors.xaml"), Path.Combine(compatibility, Themes, "Colors.xaml"));
    }

    /// <summary>Copies the selected top-level source files for one dashboard dependency.</summary>
    /// <param name="repositoryRoot">The repository root.</param>
    /// <param name="baselineRoot">The native-baseline parent directory.</param>
    /// <param name="name">The sample source directory.</param>
    /// <param name="patterns">The source file patterns.</param>
    private static void CopyFiles(string repositoryRoot, string baselineRoot, string name, IEnumerable<string> patterns)
    {
        var source = Path.Combine(repositoryRoot, Samples, name);
        var destination = Path.Combine(baselineRoot, name);
        _ = Directory.CreateDirectory(destination);
        foreach (var pattern in patterns)
        {
            foreach (var file in Directory.EnumerateFiles(source, pattern, SearchOption.TopDirectoryOnly))
            {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
            }
        }
    }
}
