// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Produces the bytes of dragged records that are rendered when a target asks for them, for backends that cannot ask later.</summary>
internal static class DragRecordRenderers
{
    /// <summary>Renders every record that has a renderer, in place. A record whose renderer raises <see cref="NotSupportedException"/> is removed, as that object stays in the process.</summary>
    /// <param name="records">The records; a record with a renderer holds no bytes yet.</param>
    /// <param name="renderers">The renderers, by record name.</param>
    internal static void Materialize(List<(string Name, byte[] Data)> records, Dictionary<string, Func<byte[]>> renderers)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(renderers);
        if (renderers.Count == 0)
        {
            return;
        }

        for (var index = records.Count - 1; index >= 0; index--)
        {
            var name = records[index].Name;
            if (!renderers.TryGetValue(name, out var render))
            {
                continue;
            }

            try
            {
                records[index] = (name, render());
            }
            catch (NotSupportedException)
            {
                records.RemoveAt(index);
            }
        }
    }
}
