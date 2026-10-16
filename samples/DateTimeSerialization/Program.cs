// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

const int FractionalTicks = 1_234_567;

var value = new DateTime(2026, 10, 16, 12, 34, 56, DateTimeKind.Utc).AddTicks(FractionalTicks);

ValueSerializer direct = new DateTimeValueSerializer();

var discovered = ValueSerializer.GetSerializerFor(typeof(DateTime)) ?? throw new InvalidOperationException("Missing date serializer.");

foreach (var serializer in new[] { direct, discovered })
{
    var text = serializer.ConvertToString(value, null);
    var roundtrip = (DateTime)serializer.ConvertFromString(text, null);
    if (roundtrip.Ticks != value.Ticks || roundtrip.Kind != value.Kind)
    {
        throw new InvalidOperationException("The date lost precision or kind information.");
    }

    await Console.Out.WriteLineAsync(text);
}
