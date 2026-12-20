// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/FlowDocumentScrollViewer.cs (AttachTextEditor).
using System.Windows.Annotations;

namespace System.Windows.Controls;

/// <content>Restarts the annotation service around a change of the text editor of the viewer, as WPF does.</content>
public partial class FlowDocumentScrollViewer
{
    /// <summary>Enables a service that <see cref="SuspendAnnotationService"/> disabled again, with its store.</summary>
    /// <param name="service">The service, or null when none was disabled.</param>
    private static void ResumeAnnotationService(AnnotationService? service) => service?.Enable(service.Store!);

    /// <summary>
    /// Disables the annotation service of the viewer when it is enabled. WPF disables it before the text editor of the viewer changes (a new document, a new
    /// template or a change of <see cref="IsSelectionEnabled"/>) and enables it again afterwards, so the annotations of the content are loaded again by the
    /// background operation that <see cref="AnnotationService.Enable"/> starts.
    /// </summary>
    /// <returns>The service that was disabled, or null when none was enabled.</returns>
    private AnnotationService? SuspendAnnotationService()
    {
        var service = AnnotationService.GetService(this);
        if (service is not { IsEnabled: true })
        {
            return null;
        }

        service.Disable();
        return service;
    }
}
