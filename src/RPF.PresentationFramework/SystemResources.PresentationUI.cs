// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/SystemResources.cs.
namespace System.Windows;

/// <content>Registers the generic dictionary of the PresentationUI assembly.</content>
internal static partial class SystemResources
{
    /// <summary>The simple name of the PresentationUI assembly, which holds the styles of the flow document viewers.</summary>
    private const string PresentationUIName = "PresentationUI";

    /// <summary>
    /// Initializes static members of the <see cref="SystemResources"/> class. PresentationUI references nothing but WindowsBase in RPF, so it
    /// cannot register its generic dictionary through a provider attribute; PresentationFramework, which builds the dictionary, registers it.
    /// </summary>
    static SystemResources() =>
        Registrations[CreateRegistrationKey(PresentationUIName, GenericResourceName)] = Controls.PresentationUIResources.CreateGenericDictionary;
}
