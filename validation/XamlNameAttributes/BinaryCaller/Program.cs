// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

const int LongNameLength = 4096;

foreach (var value in new string?[] { null, string.Empty, " ", "Name", "a.b", "\0", "😀", new string('x', LongNameLength) })
{
    if (!ReferenceEquals(new RuntimeNamePropertyAttribute(value).Name, value)
        || !ReferenceEquals(new UidPropertyAttribute(value).Name, value)
        || !ReferenceEquals(new DictionaryKeyPropertyAttribute(value).Name, value))
    {
        throw new InvalidOperationException("Attribute constructor failed to preserve its input.");
    }
}

File.WriteAllText(args[0], "PASS: unchanged reference-compiled caller preserved all constructor inputs.");
