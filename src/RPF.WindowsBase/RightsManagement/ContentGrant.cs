// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;

namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents a (user, right) pair with an optional validity period.</summary>
public class ContentGrant
{
    /// <summary>The thirteen rights that WPF Grant.cs accepts. A ContentRight value that is not listed here is rejected.</summary>
    private static readonly FrozenSet<ContentRight> WpfGrantableRights = new ContentRight[]
    {
        ContentRight.View, ContentRight.Edit, ContentRight.Print, ContentRight.Extract, ContentRight.ObjectModel,
        ContentRight.Owner, ContentRight.ViewRightsData, ContentRight.Forward, ContentRight.Reply, ContentRight.ReplyAll,
        ContentRight.Sign, ContentRight.DocumentEdit, ContentRight.Export,
    }.ToFrozenSet();

    /// <summary>The user that receives the right.</summary>
    private readonly ContentUser _user;

    /// <summary>The granted right.</summary>
    private readonly ContentRight _right;

    /// <summary>The start of the validity period, in UTC.</summary>
    private readonly DateTime _validFrom;

    /// <summary>The end of the validity period, in UTC.</summary>
    private readonly DateTime _validUntil;

    /// <summary>Initializes a new instance of the <see cref="ContentGrant"/> class with an unbounded validity period.</summary>
    /// <param name="user">The user that receives the right.</param>
    /// <param name="right">The granted right.</param>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="right"/> is not a supported right.</exception>
    public ContentGrant(ContentUser user, ContentRight right)
        : this(user, right, DateTime.MinValue, DateTime.MaxValue)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ContentGrant"/> class with a validity period.</summary>
    /// <param name="user">The user that receives the right.</param>
    /// <param name="right">The granted right.</param>
    /// <param name="validFrom">The start of the validity period, in UTC.</param>
    /// <param name="validUntil">The end of the validity period, in UTC.</param>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="right"/> is not a supported right, or <paramref name="validFrom"/> is later than <paramref name="validUntil"/>.
    /// </exception>
    [SuppressMessage("Style", "SST2016", Justification = "The canonical WPF ContentGrant constructor exposes DateTime validity bounds.")]
    public ContentGrant(ContentUser user, ContentRight right, DateTime validFrom, DateTime validUntil)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!WpfGrantableRights.Contains(right))
        {
            throw new ArgumentOutOfRangeException(nameof(right));
        }

        ArgumentOutOfRangeException.ThrowIfGreaterThan(validFrom, validUntil);

        _user = user;
        _right = right;
        _validFrom = validFrom;
        _validUntil = validUntil;
    }

    /// <summary>Gets the user that receives the right.</summary>
    public ContentUser User => _user;

    /// <summary>Gets the granted right.</summary>
    public ContentRight Right => _right;

    /// <summary>Gets the start of the validity period, in UTC.</summary>
    [SuppressMessage("Style", "SST2016", Justification = "The canonical WPF ContentGrant.ValidFrom property exposes a DateTime.")]
    public DateTime ValidFrom => _validFrom;

    /// <summary>Gets the end of the validity period, in UTC.</summary>
    [SuppressMessage("Style", "SST2016", Justification = "The canonical WPF ContentGrant.ValidUntil property exposes a DateTime.")]
    public DateTime ValidUntil => _validUntil;
}
