// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.BuildTools;

/// <summary>Paths to the retained package-consumer verification projects.</summary>
public static class VerificationProjects
{
    /// <summary>The SDK-switch verification project.</summary>
    public static readonly string WpfSdkSwitch = "validation/WpfSdkSwitch/WpfSdkSwitch.csproj";

    /// <summary>The compatibility verification project.</summary>
    public static readonly string Compatibility = "validation/CompatibilityApp/CompatibilityApp.csproj";

    /// <summary>The desktop control verification project.</summary>
    public static readonly string DesktopControlLab = "validation/DesktopControlLab/DesktopControlLab.csproj";

    /// <summary>The migration verification project.</summary>
    public static readonly string Migration = "validation/RPF.MigrationSample/RPF.MigrationSample.csproj";

    /// <summary>The packaged reactive-frame regression fixture.</summary>
    public static readonly string ReactiveFrame = "tests/ReactiveFrame/ReactiveFrame.csproj";
}
