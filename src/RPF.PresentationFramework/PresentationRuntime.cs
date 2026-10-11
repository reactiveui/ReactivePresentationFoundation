// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Provides presentation runtime behavior.</summary>
public static class PresentationRuntime
{
    /// <summary>Gets or sets the compiled component loader.</summary>
    public static ICompiledComponentLoader? ComponentLoader { get; set; }

    /// <summary>Gets or sets the host factory.</summary>
    public static IPresentationHostFactory? HostFactory { get; set; }

    /// <summary>Publishes a constructed application before its resources and pages are initialized.</summary>
    /// <param name="application">The application whose constructor has completed.</param>
    public static void ActivateApplication(System.Windows.Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        System.Windows.Application.SetCurrent(application);
    }
}
