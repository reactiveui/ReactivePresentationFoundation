// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.BuildTools;

/// <summary>Resolves package identities to the projects that produce them.</summary>
public static class PackageProjectMap
{
    /// <summary>Gets the first-party package identities in packaging order.</summary>
    /// <value>The ordered package identities supplied to dotnet pack.</value>
    public static IReadOnlyList<string> PackageIds =>
    [
        "RPF.Core",
        "RPF.System.Xaml",
        "RPF.WindowsBase.Canonical",
        "RPF.PresentationCore",
        "RPF.PresentationFramework",
        "RPF.PresentationFramework.Aero",
        "RPF.PresentationFramework.Aero2",
        "RPF.PresentationFramework.AeroLite",
        "RPF.PresentationFramework.Classic",
        "RPF.PresentationFramework.Luna",
        "RPF.PresentationFramework.Royale",
        "RPF.PresentationUI",
        "RPF.PresentationFramework.Fluent",
        "RPF.Ribbon",
        "RPF.UIAutomationTypes",
        "RPF.UIAutomationClient",
        "RPF.UIAutomationProvider",
        "RPF.ReachFramework",
        "RPF.System.Printing",
        "RPF.Input.Manipulations",
        "RPF.WindowsBase",
        "RPF.WindowsBase.Facade",
        "RPF.Reactive",
        "RPF.Baml",
        "RPF.Wpf.Compatibility",
        "RPF.Rendering",
        "RPF.Rendering.Skia",
        "RPF.Native",
        "RPF.Wpf.Skia",
        "RPF.Platform.Input",
        "RPF.Gpu",
        "RPF.Platform",
        "RPF.Wayland",
        "RPF.Platform.Linux",
        "RPF.Linux.DBus",
        "RPF.Accessibility",
        "RPF.Linux.AtSpi",
        "RPF.Media",
        "RPF.Viewport",
        "RPF.Browser.Servo",
        "ReactiveUI.RPF.Sdk",
    ];

    /// <summary>Returns the repository-relative project path for a first-party package.</summary>
    /// <param name="packageId">The first-party package identity.</param>
    /// <returns>The project path supplied to dotnet pack.</returns>
    public static string GetProjectPath(string packageId)
    {
        var projectName = packageId switch
        {
            "RPF.WindowsBase.Canonical" => "RPF.WindowsBase",
            "RPF.WindowsBase" => "RPF.WindowsBase.LegacyShim",
            "ReactiveUI.RPF.Sdk" => "RPF.Sdk",
            _ => packageId,
        };
        return $"src/{projectName}/{projectName}.csproj";
    }
}
