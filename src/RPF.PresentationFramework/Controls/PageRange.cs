// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

#nullable disable

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Controls;

/// <summary>Defines a page range from a start page to an end page.</summary>
[SuppressMessage("Design", "CA1066", Justification = "Canonical WPF declares typed equality without IEquatable<T>.")]
public struct PageRange
{
    /// <summary>Stores the start page.</summary>
    private int _pageFrom;

    /// <summary>Stores the end page.</summary>
    private int _pageTo;

    /// <summary>Initializes a new instance of the <see cref="PageRange"/> struct containing one page.</summary>
    /// <param name="page">The single page.</param>
    public PageRange(int page)
    {
        _pageFrom = page;
        _pageTo = page;
    }

    /// <summary>Initializes a new instance of the <see cref="PageRange"/> struct with specified start and end pages.</summary>
    /// <param name="pageFrom">The start page.</param>
    /// <param name="pageTo">The end page.</param>
    public PageRange(int pageFrom, int pageTo)
    {
        _pageFrom = pageFrom;
        _pageTo = pageTo;
    }

    /// <summary>Gets or sets the start page.</summary>
    public int PageFrom
    {
        get => _pageFrom;
        set => _pageFrom = value;
    }

    /// <summary>Gets or sets the end page.</summary>
    public int PageTo
    {
        get => _pageTo;
        set => _pageTo = value;
    }

    /// <summary>Determines whether two page ranges are equal.</summary>
    /// <param name="pr1">The first range.</param>
    /// <param name="pr2">The second range.</param>
    /// <returns>Whether the ranges are equal.</returns>
    public static bool operator ==(PageRange pr1, PageRange pr2) => pr1.Equals(pr2);

    /// <summary>Determines whether two page ranges are unequal.</summary>
    /// <param name="pr1">The first range.</param>
    /// <param name="pr2">The second range.</param>
    /// <returns>Whether the ranges are unequal.</returns>
    public static bool operator !=(PageRange pr1, PageRange pr2) => !pr1.Equals(pr2);

    /// <summary>Returns the string representation of the range.</summary>
    /// <returns>The page or localized range of pages.</returns>
    public override string ToString()
    {
        return _pageTo != _pageFrom
            ? string.Format(CultureInfo.InvariantCulture, PageRangeResources.PrintDialogPageRange, _pageFrom, _pageTo)
            : _pageFrom.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Determines whether the specified object is an equal page range.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whether the object is an equal page range.</returns>
    public override bool Equals(object obj)
    {
        if (obj is null || obj.GetType() != typeof(PageRange))
        {
            return false;
        }

        return Equals((PageRange)obj);
    }

    /// <summary>Determines whether the specified page range has equal bounds.</summary>
    /// <param name="pageRange">The page range to compare.</param>
    /// <returns>Whether both page bounds are equal.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Preserves canonical method metadata without IsReadOnlyAttribute.")]
    public bool Equals(PageRange pageRange) => (pageRange.PageFrom == PageFrom) && (pageRange.PageTo == PageTo);

    /// <summary>Returns the value type hash code of the range.</summary>
    /// <returns>The hash code.</returns>
    [SuppressMessage("Style", "SST1181", Justification = "Canonical WPF explicitly declares this ValueType-forwarding override.")]
    public override int GetHashCode() => base.GetHashCode();
}
