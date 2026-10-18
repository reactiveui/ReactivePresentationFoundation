// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Represents a page returned by a document paginator.</summary>
[SuppressMessage("Design", "SST2300", Justification = "Preserves the canonical virtual Dispose method without adding a protected Dispose overload or finalizer.")]
public class DocumentPage : IDisposable
{
    /// <summary>Represents a page that does not exist.</summary>
    [SuppressMessage("Design", "SST1401", Justification = "WPF exposes Missing as a public static readonly field.")]
    public static readonly DocumentPage Missing = new MissingDocumentPage();

    /// <summary>Stores the page's visual representation.</summary>
    private Visual _visual;

    /// <summary>Stores the explicit page size or the empty fallback sentinel.</summary>
    private Size _pageSize;

    /// <summary>Stores the explicit bleed bounds or the empty fallback sentinel.</summary>
    private Rect _bleedBox;

    /// <summary>Stores the explicit content bounds or the empty fallback sentinel.</summary>
    private Rect _contentBox;

    /// <summary>Initializes a new instance of the <see cref="DocumentPage"/> class.</summary>
    /// <param name="visual">The visual representation of this page.</param>
    public DocumentPage(Visual visual)
    {
        _visual = visual;
        _pageSize = Size.Empty;
        _bleedBox = Rect.Empty;
        _contentBox = Rect.Empty;
    }

    /// <summary>Initializes a new instance of the <see cref="DocumentPage"/> class.</summary>
    /// <param name="visual">The visual representation of this page.</param>
    /// <param name="pageSize">The size of the page, including margins.</param>
    /// <param name="bleedBox">The bounds of the ink drawn by the page.</param>
    /// <param name="contentBox">The bounds of the content within the page.</param>
    public DocumentPage(Visual visual, Size pageSize, Rect bleedBox, Rect contentBox)
    {
        _visual = visual;
        _pageSize = pageSize;
        _bleedBox = bleedBox;
        _contentBox = contentBox;
    }

    /// <summary>Occurs when the page's visual can no longer be used for display.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "Preserves WPF's EventHandler delegate contract.")]
    public event EventHandler PageDestroyed;

    /// <summary>Gets the visual representation of this page.</summary>
    public virtual Visual Visual => _visual;

    /// <summary>Gets the page size, falling back to the visual's local content size.</summary>
    public virtual Size Size
    {
        get => _pageSize == Size.Empty && _visual is not null
            ? VisualTreeHelper.GetContentBounds(_visual).Size
            : _pageSize;
    }

    /// <summary>Gets the ink bounds, falling back to a rectangle of the virtual page size.</summary>
    public virtual Rect BleedBox
    {
        get => _bleedBox == Rect.Empty ? new(Size) : _bleedBox;
    }

    /// <summary>Gets the content bounds, falling back to a rectangle of the virtual page size.</summary>
    public virtual Rect ContentBox
    {
        get => _contentBox == Rect.Empty ? new(Size) : _contentBox;
    }

    /// <summary>Clears the page state and raises <see cref="PageDestroyed"/> on every call.</summary>
    [SuppressMessage("Usage", "CA1816", Justification = "The canonical virtual method has no finalization behavior and raises PageDestroyed on every call.")]
    public virtual void Dispose()
    {
        _visual = null;
        _pageSize = Size.Empty;
        _bleedBox = Rect.Empty;
        _contentBox = Rect.Empty;
        OnPageDestroyed(EventArgs.Empty);
    }

    /// <summary>Raises the <see cref="PageDestroyed"/> event.</summary>
    /// <param name="e">The event arguments passed to the subscribers.</param>
    [SuppressMessage("Style", "RCS1146", Justification = "Preserves the canonical event null check and invocation sequence.")]
    [SuppressMessage("Style", "RCS1208", Justification = "Preserves the canonical event null check and invocation sequence.")]
    [SuppressMessage("Style", "SST2240", Justification = "Conditional invocation would capture the delegate once instead of preserving WPF's separate event reads.")]
    protected void OnPageDestroyed(EventArgs e)
    {
        if (PageDestroyed is not null)
        {
            PageDestroyed(this, e);
        }
    }

    /// <summary>Sets the visual representation of this page.</summary>
    /// <param name="visual">The visual representation of this page.</param>
    protected void SetVisual(Visual visual) => _visual = visual;

    /// <summary>Sets the page size or the empty fallback sentinel.</summary>
    /// <param name="size">The size of the page, including margins.</param>
    protected void SetSize(Size size) => _pageSize = size;

    /// <summary>Sets the ink bounds or the empty fallback sentinel.</summary>
    /// <param name="bleedBox">The bounds of the ink drawn by the page.</param>
    protected void SetBleedBox(Rect bleedBox) => _bleedBox = bleedBox;

    /// <summary>Sets the content bounds or the empty fallback sentinel.</summary>
    /// <param name="contentBox">The bounds of the content within the page.</param>
    protected void SetContentBox(Rect contentBox) => _contentBox = contentBox;

    /// <summary>Provides the stable missing-page sentinel that ignores disposal.</summary>
    private sealed class MissingDocumentPage : DocumentPage
    {
        /// <summary>Initializes a new instance of the <see cref="MissingDocumentPage"/> class.</summary>
        public MissingDocumentPage()
            : base(null, Size.Empty, Rect.Empty, Rect.Empty)
        {
        }

        /// <summary>Leaves the missing-page sentinel and its subscribers unchanged.</summary>
        [SuppressMessage("Usage", "CA2215", Justification = "The canonical MissingDocumentPage intentionally does not clear state or raise PageDestroyed.")]
        [SuppressMessage("Style", "SST1438", Justification = "The canonical missing-page disposal override has an empty body.")]
        public override void Dispose()
        {
        }
    }
}
