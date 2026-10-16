// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace SerializerDirect;

/// <summary>A custom CLR value with its own lossless text serializer.</summary>
/// <param name="Meters">The distance in meters.</param>
[ValueSerializer(typeof(DistanceSerializer))]
public sealed record Distance(double Meters);
