// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Represents the image source type converter.</summary>
[SuppressMessage("Design", "SST1436", Justification = "WPF declares this type without public members.")]
public class ImageSourceTypeConverter : ExpandableObjectConverter;
