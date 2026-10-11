// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents.Serialization;

/// <summary>Writes one serializer value at the point that its metadata is evaluated.</summary>
/// <param name="name">The registry metadata value name.</param>
/// <param name="value">The string or URI value, validated by the receiving store.</param>
internal delegate void SerializerMetadataSetter(string name, object value);
