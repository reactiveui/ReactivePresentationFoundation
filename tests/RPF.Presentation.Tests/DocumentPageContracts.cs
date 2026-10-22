// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Assertions are expected from the pinned WPF source; no Windows observations are claimed.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Tests document page metadata, stored state, fallback values, and disposal contracts.</summary>
[NotInParallel]
[SuppressMessage(
    "Style",
    "SST1471",
    Justification = "Distinct literal geometry vectors and expected event/read counts are intentional test inputs and assertions; named constants would obscure the values being compared.")]
public sealed class DocumentPageContracts
{
    /// <summary>Checks assembly ownership, member shape, and oblivious nullability metadata.</summary>
    [Test]
    [SuppressMessage("Performance", "PSH1100", Justification = "Single intentionally asserts exactly one one-parameter constructor while inspecting this small reflection metadata set.")]
    public void PhysicalOwnerAndObliviousContract()
    {
        var type = typeof(DocumentPage);
        Equal("PresentationCore", type.Assembly.GetName().Name);
        Equal(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "PresentationCore.dll")), Path.GetFullPath(type.Assembly.Location));
        var missing = type.GetField(nameof(DocumentPage.Missing), BindingFlags.Public | BindingFlags.Static)!;
        Check(missing.IsInitOnly, "Missing must remain a readonly field.");
        Check(!type.IsSealed && !type.IsAbstract, "DocumentPage remains derivable and concrete.");
        foreach (var name in new[] { "OnPageDestroyed", "SetVisual", "SetSize", "SetBleedBox", "SetContentBox" })
        {
            var method = type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!;
            Check(method.IsFamily && !method.IsVirtual, $"{name} remains protected and nonvirtual.");
        }

        var nullability = new NullabilityInfoContext();
        Equal(NullabilityState.Unknown, nullability.Create(type.GetProperty(nameof(DocumentPage.Visual))!).ReadState);
        Equal(NullabilityState.Unknown, nullability.Create(type.GetConstructors().Single(static c => c.GetParameters().Length == 1).GetParameters()[0]).ReadState);
    }

    /// <summary>Checks empty defaults for null visuals and visuals without drawing content.</summary>
    [Test]
    public void NullVisualAndEmptyVisualKeepEmptyDefaults()
    {
        using var nullPage = new DocumentPage(null!);
        Check(nullPage.Visual is null, "Null visual is accepted.");
        EmptyState(nullPage);
        var visual = new DrawingVisual();
        using var page = new DocumentPage(visual);
        Same(visual, page.Visual);
        Equal(Rect.Empty, VisualTreeHelper.GetContentBounds(visual));
        EmptyState(page);
    }

    /// <summary>Checks that fallback dimensions follow drawing content changes.</summary>
    [Test]
    public void FallbackReadsActualDrawingContentAndUpdates()
    {
        var visual = Draw(new(17, 23, 31, 47));
        using var page = new DocumentPage(visual);
        Equal(new(17, 23, 31, 47), VisualTreeHelper.GetContentBounds(visual));
        Equal(new(31, 47), page.Size);
        Equal(new(0, 0, 31, 47), page.BleedBox);
        Equal(new(0, 0, 31, 47), page.ContentBox);
        Paint(visual, new(-11, -19, 61, 73));
        Equal(new(61, 73), page.Size);
        Equal(new(0, 0, 61, 73), page.BleedBox);
        Equal(new(0, 0, 61, 73), page.ContentBox);
        ((IDisposable)visual.RenderOpen()).Dispose();

        EmptyState(page);
    }

    /// <summary>Checks that explicit constructor values are preserved with or without a visual.</summary>
    [Test]
    public void ExplicitConstructorPreservesEachValue()
    {
        var visual = Draw(new(7, 11, 13, 17));
        var size = new Size(101, 103);
        var bleed = new Rect(-5, -7, 107, 109);
        var content = new Rect(19, 23, 71, 73);
        using var page = new DocumentPage(visual, size, bleed, content);
        Same(visual, page.Visual);
        Equal(size, page.Size);
        Equal(bleed, page.BleedBox);
        Equal(content, page.ContentBox);
        using var noVisual = new DocumentPage(null!, size, bleed, content);
        Equal(size, noVisual.Size);
        Equal(bleed, noVisual.BleedBox);
        Equal(content, noVisual.ContentBox);
    }

    /// <summary>Checks independent explicit and fallback boxes, including empty and zero sizes.</summary>
    [Test]
    public void ExplicitAndFallbackBoxesAreIndependent()
    {
        var size = new Size(79, 83);
        var explicitBox = new Rect(3, 5, 11, 13);
        using var bleedExplicit = new DocumentPage(null!, size, explicitBox, Rect.Empty);
        Equal(explicitBox, bleedExplicit.BleedBox);
        Equal(new(size), bleedExplicit.ContentBox);
        using var contentExplicit = new DocumentPage(null!, size, Rect.Empty, explicitBox);
        Equal(new(size), contentExplicit.BleedBox);
        Equal(explicitBox, contentExplicit.ContentBox);
        using var emptySize = new DocumentPage(null!, Size.Empty, explicitBox, explicitBox);
        Equal(Size.Empty, emptySize.Size);
        Equal(explicitBox, emptySize.BleedBox);
        Equal(explicitBox, emptySize.ContentBox);
        using var zeroSize = new DocumentPage(null!, default, default, default);
        Equal(default(Size), zeroSize.Size);
        Equal(default(Rect), zeroSize.BleedBox);
        Equal(default(Rect), zeroSize.ContentBox);
    }

    /// <summary>Checks empty sentinels select fallbacks and nonfinite explicit values are retained.</summary>
    [Test]
    public void FullConstructorEmptySentinelsAndNonfiniteValuesAreNotNormalized()
    {
        var visual = Draw(new(7, 11, 13, 17));
        using var fallback = new DocumentPage(visual, Size.Empty, Rect.Empty, Rect.Empty);
        Equal(new(13, 17), fallback.Size);
        Equal(new(0, 0, 13, 17), fallback.BleedBox);
        Equal(new(0, 0, 13, 17), fallback.ContentBox);
        var size = new Size(double.NaN, double.PositiveInfinity);
        var bleed = new Rect(double.NaN, double.NegativeInfinity, double.PositiveInfinity, double.NaN);
        var content = new Rect(double.PositiveInfinity, double.NaN, double.NaN, double.PositiveInfinity);
        using var explicitValues = new DocumentPage(visual, size, bleed, content);
        Equal(size, explicitValues.Size);
        Equal(bleed, explicitValues.BleedBox);
        Equal(content, explicitValues.ContentBox);
    }

    /// <summary>Checks protected setters update stored values and restore fallback behavior.</summary>
    [Test]
    public void ProtectedSettersControlRealStoredState()
    {
        var first = Draw(new(1, 2, 3, 5));
        var second = Draw(new(7, 11, 13, 17));
        using var page = new ExposedPage(first);
        page.ChangeVisual(second);
        Same(second, page.Visual);
        Equal(new(13, 17), page.Size);
        page.ChangeSize(new(29, 31));
        Equal(new(29, 31), page.Size);
        page.ChangeBleed(new(3, 5, 7, 11));
        page.ChangeContent(new(13, 17, 19, 23));
        Equal(new(3, 5, 7, 11), page.BleedBox);
        Equal(new(13, 17, 19, 23), page.ContentBox);
        page.ChangeBleed(Rect.Empty);
        page.ChangeContent(Rect.Empty);
        Equal(new(0, 0, 29, 31), page.BleedBox);
        Equal(new(0, 0, 29, 31), page.ContentBox);
        page.ChangeSize(Size.Empty);
        Equal(new(13, 17), page.Size);
        page.ChangeVisual(null!);
        Check(page.Visual is null, "Protected SetVisual accepts null.");
        EmptyState(page);
        page.ChangeVisual(first);
        Equal(new(3, 5), page.Size);
    }

    /// <summary>Checks box fallbacks read the virtual size while explicit boxes bypass it.</summary>
    [Test]
    public void BoxFallbackDispatchesToVirtualSize()
    {
        using var page = new VirtualSizePage();
        Equal(new(149, 151), page.Size);
        Equal(new(0, 0, 149, 151), page.BleedBox);
        Equal(new(0, 0, 149, 151), page.ContentBox);
        Equal(3, page.SizeReads);
        Equal(new(41, 43), page.StoredSize);
        page.ChangeBleed(new(2, 3, 5, 7));
        page.ChangeContent(new(11, 13, 17, 19));
        Equal(new(2, 3, 5, 7), page.BleedBox);
        Equal(new(11, 13, 17, 19), page.ContentBox);
        Equal(3, page.SizeReads);
    }

    /// <summary>Checks size fallback reads the stored visual when the visual property is overridden.</summary>
    [Test]
    public void SizeFallbackUsesStoredVisualInsteadOfVirtualVisual()
    {
        var stored = Draw(new(1, 2, 3, 5));
        var returned = Draw(new(7, 11, 13, 17));
        using var page = new VirtualVisualPage(stored, returned);
        Same(returned, page.Visual);
        Equal(new(3, 5), page.Size);
        Equal(new(0, 0, 3, 5), page.BleedBox);
        Equal(new(0, 0, 3, 5), page.ContentBox);
    }

    /// <summary>Checks event sender, arguments, subscription order, and handler removal.</summary>
    [Test]
    [SuppressMessage(
        "Performance",
        "PSH1022",
        Justification = "A distinct EventArgs instance verifies that the protected event raiser forwards the supplied instance rather than replacing it with EventArgs.Empty.")]
    [SuppressMessage(
        "Style",
        "RCS1204",
        Justification = "A distinct EventArgs instance verifies that the protected event raiser forwards the supplied instance rather than replacing it with EventArgs.Empty.")]
    public void ProtectedEventRaiseRetainsSenderArgumentsAndSubscriptionOrder()
    {
        const string firstName = "first";
        const string secondName = "second";
        using var page = new ExposedPage(null!);
        var args = new EventArgs();
        page.Raise(args);
        var received = new List<(object? Sender, EventArgs Args, string Name)>();
        EventHandler first = (sender, e) => received.Add((sender, e, firstName));
        EventHandler second = (sender, e) => received.Add((sender, e, secondName));
        page.PageDestroyed += first;
        page.PageDestroyed += second;
        page.PageDestroyed += first;
        page.Raise(args);
        Equal(3, received.Count);
        Equal(firstName, received[0].Name);
        Equal(secondName, received[1].Name);
        Equal(firstName, received[2].Name);
        foreach (var item in received)
        {
            Same(page, item.Sender);
            Same(args, item.Args);
        }

        received.Clear();
        page.PageDestroyed -= first;
        page.Raise(null!);
        Equal(2, received.Count);
        Check(received.TrueForAll(static item => item.Args is null), "Null event arguments are forwarded unchanged.");
        Equal(firstName, received[0].Name);
        Equal(secondName, received[1].Name);
        page.PageDestroyed -= first;
        page.PageDestroyed -= second;
        page.Raise(args);
        Equal(2, received.Count);
    }

    /// <summary>Checks disposal clears state before every notification and retains drawing content.</summary>
    [Test]
    public void DisposeClearsBeforeNotificationAndNotifiesRepeatedly()
    {
        var visual = Draw(new(7, 11, 13, 17));
        var page = new DocumentPage(visual, new Size(19, 23), new Rect(1, 2, 3, 5), new Rect(7, 11, 13, 17));
        var notifications = 0;
        EventHandler handler = (sender, e) =>
        {
            Same(page, sender);
            Same(EventArgs.Empty, e);
            Check(page.Visual is null, "Dispose clears the visual before raising the event.");
            EmptyState(page);
            notifications++;
        };
        page.PageDestroyed += handler;
        ((IDisposable)page).Dispose();
        page.Dispose();
        Equal(2, notifications);
        page.PageDestroyed -= handler;
        page.Dispose();
        Equal(2, notifications);
        Equal(new(7, 11, 13, 17), VisualTreeHelper.GetContentBounds(visual));
    }

    /// <summary>Checks disposal propagates handler exceptions after clearing state.</summary>
    [Test]
    public void HandlerExceptionPropagatesAfterStateWasCleared()
    {
        var page = new DocumentPage(Draw(new(1, 2, 3, 5)), new Size(7, 11), new Rect(13, 17, 19, 23), new Rect(29, 31, 37, 41));
        var failure = new InvalidOperationException("sentinel");
        EventHandler handler = (_, _) => throw failure;
        page.PageDestroyed += handler;
        Exception? caught = null;
        try
        {
            page.Dispose();
        }
        catch (InvalidOperationException exception)
        {
            caught = exception;
        }

        Same(failure, caught);
        Check(page.Visual is null, "Throwing handlers do not restore the visual.");
        EmptyState(page);
        page.PageDestroyed -= handler;
        page.Dispose();
    }

    /// <summary>Checks a disposal handler can repopulate page state through protected setters.</summary>
    [Test]
    public void DisposalNotificationCanRepopulateState()
    {
        using var page = new ExposedPage(null!);
        var visual = Draw(new(1, 2, 3, 5));
        EventHandler handler = (_, _) =>
        {
            page.ChangeVisual(visual);
            page.ChangeSize(new(7, 11));
            page.ChangeBleed(new(13, 17, 19, 23));
            page.ChangeContent(new(29, 31, 37, 41));
        };
        page.PageDestroyed += handler;
        page.Dispose();
        Same(visual, page.Visual);
        Equal(new(7, 11), page.Size);
        Equal(new(13, 17, 19, 23), page.BleedBox);
        Equal(new(29, 31, 37, 41), page.ContentBox);
        page.PageDestroyed -= handler;
        page.Dispose();
        EmptyState(page);
    }

    /// <summary>Checks the missing page remains empty and stable without disposal notifications.</summary>
    [Test]
    public void MissingIsStableAndIgnoresDisposal()
    {
        var missing = DocumentPage.Missing;
        Same(missing, DocumentPage.Missing);
        Check(missing.Visual is null, "Missing has no visual.");
        EmptyState(missing);
        var notifications = 0;
        EventHandler handler = (_, _) => notifications++;
        missing.PageDestroyed += handler;
        try
        {
            missing.Dispose();
            ((IDisposable)missing).Dispose();
            Equal(0, notifications);
            Same(missing, DocumentPage.Missing);
            EmptyState(missing);
            Check(missing.Visual is null, "Missing remains empty.");
        }
        finally
        {
            missing.PageDestroyed -= handler;
        }
    }

    /// <summary>Creates a visual containing the supplied drawing rectangle.</summary>
    /// <param name="rect">The rectangle to draw.</param>
    /// <returns>The visual containing the rectangle.</returns>
    private static DrawingVisual Draw(Rect rect)
    {
        var visual = new DrawingVisual();
        Paint(visual, rect);
        return visual;
    }

    /// <summary>Replaces a visual's drawing content with the supplied rectangle.</summary>
    /// <param name="visual">The visual to paint.</param>
    /// <param name="rect">The rectangle to draw.</param>
    private static void Paint(DrawingVisual visual, Rect rect)
    {
        using var context = visual.RenderOpen();
        context.DrawRectangle(Brushes.Black, null, rect);
    }

    /// <summary>Asserts all stored or fallback geometry is empty.</summary>
    /// <param name="page">The page to inspect.</param>
    private static void EmptyState(DocumentPage page)
    {
        Equal(Size.Empty, page.Size);
        Equal(Rect.Empty, page.BleedBox);
        Equal(Rect.Empty, page.ContentBox);
    }

    /// <summary>Asserts that two values refer to the same instance.</summary>
    /// <param name="expected">The expected instance.</param>
    /// <param name="actual">The observed instance.</param>
    private static void Same(object? expected, object? actual) => Check(ReferenceEquals(expected, actual), "Reference identity differs.");

    /// <summary>Asserts that two values compare equal.</summary>
    /// <typeparam name="T">The compared value type.</typeparam>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The observed value.</param>
    private static void Equal<T>(T expected, T actual) => Check(EqualityComparer<T>.Default.Equals(expected, actual), $"Expected {expected}; actual {actual}.");

    /// <summary>Throws when a contract assertion fails.</summary>
    /// <param name="condition">Whether the assertion passed.</param>
    /// <param name="message">The failure diagnostic.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Exposes protected page mutation and notification members to the tests.</summary>
    private class ExposedPage : DocumentPage
    {
        /// <summary>Initializes a new instance of the <see cref="ExposedPage"/> class.</summary>
        /// <param name="visual">The stored visual.</param>
        public ExposedPage(Visual visual)
            : base(visual)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ExposedPage"/> class with explicit geometry.</summary>
        /// <param name="visual">The stored visual.</param>
        /// <param name="pageSize">The stored size.</param>
        /// <param name="bleedBox">The stored bleed box.</param>
        /// <param name="contentBox">The stored content box.</param>
        public ExposedPage(Visual visual, Size pageSize, Rect bleedBox, Rect contentBox)
            : base(visual, pageSize, bleedBox, contentBox)
        {
        }

        /// <summary>Changes the stored visual.</summary>
        /// <param name="visual">The replacement visual.</param>
        public void ChangeVisual(Visual visual) => SetVisual(visual);

        /// <summary>Changes the stored size.</summary>
        /// <param name="size">The replacement size.</param>
        public void ChangeSize(Size size) => SetSize(size);

        /// <summary>Changes the stored bleed box.</summary>
        /// <param name="bleedBox">The replacement bleed box.</param>
        public void ChangeBleed(Rect bleedBox) => SetBleedBox(bleedBox);

        /// <summary>Changes the stored content box.</summary>
        /// <param name="contentBox">The replacement content box.</param>
        public void ChangeContent(Rect contentBox) => SetContentBox(contentBox);

        /// <summary>Raises a destruction notification with the supplied arguments.</summary>
        /// <param name="e">The arguments to forward unchanged.</param>
        public void Raise(EventArgs e) => OnPageDestroyed(e);
    }

    /// <summary>Records virtual size reads while retaining independently stored size data.</summary>
    private sealed class VirtualSizePage : ExposedPage
    {
        /// <summary>Initializes a new instance of the <see cref="VirtualSizePage"/> class.</summary>
        public VirtualSizePage()
            : base(null!, new Size(41, 43), Rect.Empty, Rect.Empty)
        {
        }

        /// <summary>Gets the number of virtual size reads.</summary>
        public int SizeReads { get; private set; }

        /// <summary>Gets the base page's independently stored size.</summary>
        public Size StoredSize => base.Size;

        /// <inheritdoc/>
        public override Size Size
        {
            get
            {
                SizeReads++;
                return new(149, 151);
            }
        }
    }

    /// <summary>Returns a virtual visual that differs from the base page's stored visual.</summary>
    /// <param name="stored">The visual retained by the base page.</param>
    /// <param name="returned">The visual returned by the override.</param>
    private sealed class VirtualVisualPage(Visual stored, Visual returned) : DocumentPage(stored)
    {
        /// <inheritdoc/>
        public override Visual Visual => returned;
    }
}
