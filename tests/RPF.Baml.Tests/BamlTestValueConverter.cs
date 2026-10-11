// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Baml.Tests;

/// <summary>A converter that is not a known type, which the property of <see cref="BamlTestConvertedExtension"/> names with a type converter attribute.</summary>
public sealed class BamlTestValueConverter : TypeConverter
{
}
