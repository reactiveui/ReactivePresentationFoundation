// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text.Json.Nodes;

namespace RPF.BuildTools;

/// <summary>Compares receipts without rewriting either attestation.</summary>
internal static class AgentWorkReceipt
{
    /// <summary>Explicit-zone ISO formats with zero through seven fractional digits.</summary>
    private static readonly string[] InstantFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ss'Z'",
        "yyyy-MM-dd'T'HH:mm:sszzz",
        "yyyy-MM-dd'T'HH:mm:ss.f'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.fzzz",
        "yyyy-MM-dd'T'HH:mm:ss.ff'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.ffzzz",
        "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.fffzzz",
        "yyyy-MM-dd'T'HH:mm:ss.ffff'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.ffffzzz",
        "yyyy-MM-dd'T'HH:mm:ss.fffff'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.fffffzzz",
        "yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.ffffffzzz",
        "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'",
        "yyyy-MM-dd'T'HH:mm:ss.fffffffzzz",
    ];

    /// <summary>Requires identical fields, allowing only explicit-zone receipt instants to differ in spelling.</summary>
    /// <param name="left">The original receipt.</param>
    /// <param name="right">The independently published receipt.</param>
    /// <returns>Whether all attestations and their exact instants agree.</returns>
    internal static bool Equivalent(JsonNode? left, JsonNode? right)
    {
        if (left is not JsonObject first || right is not JsonObject second || first.Count != second.Count)
        {
            return false;
        }

        foreach (var field in first)
        {
            if (!second.TryGetPropertyValue(field.Key, out var other))
            {
                return false;
            }

            if (!FieldMatches(field.Key, field.Value, other))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares only top-level receipt timestamps as instants.</summary>
    /// <param name="key">The field name.</param>
    /// <param name="left">The original field value.</param>
    /// <param name="right">The independently published value.</param>
    /// <returns>Whether the receipt field matches.</returns>
    private static bool FieldMatches(string key, JsonNode? left, JsonNode? right) => key is "recordedUtc" or "completedUtc"
        ? TryInstant(left, out var actual) && TryInstant(right, out var expected) && actual == expected
        : JsonNode.DeepEquals(left, right);

    /// <summary>Rejects numeric offsets without a colon, which .NET otherwise accepts even with zzz.</summary>
    /// <param name="text">The timestamp spelling.</param>
    /// <returns>Whether an explicit ISO timezone suffix is present.</returns>
    private static bool ExplicitZone(string text)
    {
        const int numericZoneLength = 6;
        const int colonDistance = 3;
        return text.EndsWith('Z') ||
            (text.Length >= numericZoneLength && text[^numericZoneLength] is '+' or '-' && text[^colonDistance] == ':');
    }

    /// <summary>Accepts a precise ISO timestamp only when its timezone is explicit.</summary>
    /// <param name="node">The timestamp JSON value.</param>
    /// <param name="instant">The represented instant.</param>
    /// <returns>Whether the timestamp has an explicit UTC or numeric zone.</returns>
    private static bool TryInstant(JsonNode? node, out DateTimeOffset instant)
    {
        instant = default;
        if (node is not JsonValue value || !value.TryGetValue<string>(out var text))
        {
            return false;
        }

        return text is not null && ExplicitZone(text) &&
            DateTimeOffset.TryParseExact(text, InstantFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out instant);
    }
}
