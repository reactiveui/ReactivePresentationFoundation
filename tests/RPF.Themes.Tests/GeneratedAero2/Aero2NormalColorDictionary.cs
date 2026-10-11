// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero2/Themes/Aero2.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
extern alias aero2;

namespace RPF.Themes.Tests.GeneratedAero2;

/// <summary>The theme dictionary themes/aero2.normalcolor of PresentationFramework.Aero2, built in code from Aero2.NormalColor.xaml.</summary>
internal sealed partial class Aero2NormalColorDictionary
{
    /// <summary>The name of the assembly that holds the dictionary.</summary>
    internal const string AssemblyName = "PresentationFramework.Aero2";

    /// <summary>The resource name of the dictionary.</summary>
    internal const string ResourceName = "themes/aero2.normalcolor";

    /// <summary>The dictionary that is being built.</summary>
    private readonly ResourceDictionary _resources = new();

    /// <summary>Builds the dictionary in one initialization phase, as BAML does, so that consumers hear of it once.</summary>
    /// <returns>The dictionary.</returns>
    internal static ResourceDictionary Create() => new Aero2NormalColorDictionary().Build();

    /// <summary>Adds every top level resource of the XAML file to the dictionary.</summary>
    /// <returns>The dictionary.</returns>
    private ResourceDictionary Build()
    {
        _resources.BeginInit();
        Build694();
        Build695();
        Build696();
        Build697();
        Build698();
        Build699();
        Build700();
        Build701();
        Build702();
        Build703();
        Build704();
        Build705();
        Build706();
        Build707();
        Build708();
        Build709();
        _resources.EndInit();
        return _resources;
    }
}
