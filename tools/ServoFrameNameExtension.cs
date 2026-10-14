// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Publishes live iframe name changes through the native window proxy.</summary>
internal static class ServoFrameNameExtension
{
    /// <summary>Adds the owned attribute mutation hook to the composed pinned source.</summary>
    /// <param name="relativePath">The external source path.</param>
    /// <param name="text">The composed source snapshot.</param>
    /// <returns>The transformed source.</returns>
    internal static string Transform(string relativePath, string text)
    {
        if (!string.Equals(relativePath.Replace('\\', '/'), "components/script/dom/html/embedded_content/htmliframeelement.rs", StringComparison.Ordinal))
        {
            return text;
        }

        const string Anchor = "            local_name!(\"sandbox\") if self.browsing_context_id.get().is_some() => {";
        var index = text.IndexOf(Anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(Anchor, index + Anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException("Pinned iframe attribute mutation anchor is missing or duplicated.");
        }

        const string MutationHook = "            local_name!(\"name\") => { self.rpf_update_frame_name(); },\n";
        return text.Replace(Anchor, $"{MutationHook}{Anchor}", StringComparison.Ordinal);
    }
}
