// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Annotations;
using System.Windows.Annotations.Storage;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the store content change event arguments and the handler that receives them.</summary>
public sealed class StoreContentChangedEventArgsTests
{
    /// <summary>The event arguments report the action and annotation they were created with.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ArgumentsReportTheActionAndAnnotation()
    {
        Annotation annotation = new();

        StoreContentChangedEventArgs args = new(StoreContentAction.Deleted, annotation);

        await Assert.That(args.Action).IsEqualTo(StoreContentAction.Deleted);
        await Assert.That(args.Annotation).IsSameReferenceAs(annotation);
    }

    /// <summary>A handler receives the change as its event arguments.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task HandlerReceivesTheChange()
    {
        Annotation annotation = new();
        StoreContentChangedEventArgs? received = null;

        RaiseChange((_, e) => received = e, annotation);

        await Assert.That(received).IsNotNull();
        await Assert.That(received!.Annotation).IsSameReferenceAs(annotation);
    }

    /// <summary>Raises a store content change through a handler.</summary>
    /// <param name="handler">The handler to raise the change through.</param>
    /// <param name="annotation">The annotation whose content changed.</param>
    private static void RaiseChange(StoreContentChangedEventHandler handler, Annotation annotation) =>
        handler(new(), new(StoreContentAction.Added, annotation));
}
