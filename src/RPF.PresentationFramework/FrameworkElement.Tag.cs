// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf FrameworkElement.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Windows;

#nullable disable annotations

/// <content>Provides arbitrary application data associated with an element.</content>
public partial class FrameworkElement
{
    /// <summary>Identifies the <see cref="Tag"/> dependency property.</summary>
    public static readonly DependencyProperty TagProperty = DependencyProperty.Register(
        nameof(Tag),
        typeof(object),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata((object)null, FrameworkPropertyMetadataOptions.None));

    /// <summary>Gets or sets an arbitrary object associated with this element.</summary>
    [Localizability(LocalizationCategory.NeverLocalize)]
    public object Tag
    {
        get => GetValue(TagProperty);
        set => SetValue(TagProperty, value);
    }
}
