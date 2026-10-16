// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using SerializerDirect;

const double ExampleMeters = 12.5;

var serializer = ValueSerializer.GetSerializerFor(typeof(Distance)) ?? throw new InvalidOperationException("No distance serializer.");

var original = new Distance(ExampleMeters);

if (!serializer.CanConvertToString(original, null))
{
    throw new InvalidOperationException("The distance cannot be serialized.");
}

var text = serializer.ConvertToString(original, null);

if (!serializer.CanConvertFromString(text, null) || !Equals(serializer.ConvertFromString(text, null), original))
{
    throw new InvalidOperationException("Distance roundtrip failed.");
}

await Console.Out.WriteLineAsync(text);
