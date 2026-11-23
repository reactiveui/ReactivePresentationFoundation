// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/StickyNote/StickyNoteAnnotations.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using MS.Internal.Annotations.Component;

namespace System.Windows.Controls;

/// <content>Bringing the note into view: keyboard navigation can move the focus to a note that is not in the viewport of the annotated element.</content>
public sealed partial class StickyNoteControl
{
    /// <summary>Scrolls the annotated element so that the note is in view.</summary>
    /// <param name="sender">The note.</param>
    /// <param name="e">The request.</param>
    /// <remarks>The adorner layer cannot scroll, so the element that the note annotates is scrolled to the area that the note covers.</remarks>
    private void OnRequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
    {
        if (((IAnnotationComponent)this).AnnotatedElement is not FrameworkElement target)
        {
            return;
        }

        if (target is IScrollInfo scrollInfo && StickyNoteBounds.IntersectsWith(new(0, 0, scrollInfo.ViewportWidth, scrollInfo.ViewportHeight)))
        {
            return;
        }

        if (TransformToVisual(target) is not { } toTarget)
        {
            return;
        }

        var rect = toTarget.TransformBounds(new(0, 0, double.IsNaN(Width) ? ActualWidth : Width, double.IsNaN(Height) ? ActualHeight : Height));

        // The call is scheduled: made from here it can be nested in the request that is being handled, and then it does nothing.
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() => target.BringIntoView(rect)));
    }
}
