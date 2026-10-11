// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Installs the authored delay modules after the common audio extension.</summary>
internal static class ServoDelayExtension
{
    /// <summary>The audio engine module registration path.</summary>
    private const string MediaModules = "components/media/audio/lib.rs";

    /// <summary>The audio engine construction and processing contract.</summary>
    private const string MediaNodes = "components/media/audio/audio_node.rs";

    /// <summary>The render-thread node factory path.</summary>
    private const string RenderThread = "components/media/audio/render_thread.rs";

    /// <summary>The DOM audio module registration path.</summary>
    private const string DomModules = "components/script/dom/audio/mod.rs";

    /// <summary>Gets owned sources paired with their external installation paths.</summary>
    internal static (string ExternalRelativePath, string RepositoryModuleName)[] Modules =>
    [
        ("components/media/audio/rpf_audio_delay.rs", "engine-audio-delay.rs"),
        ("components/script/dom/audio/rpf_dom_delay.rs", "engine-dom-delay.rs"),
    ];

    /// <summary>Gets paths requiring composed, reversible pinned-source edits.</summary>
    internal static string[] TextPaths =>
    [
        MediaModules,
        MediaNodes,
        RenderThread,
        DomModules,
    ];

    /// <summary>Normalizes source line endings and adds delay support to a composed snapshot.</summary>
    /// <param name="relativePath">The source path relative to the external checkout.</param>
    /// <param name="text">The snapshot after the common audio transform.</param>
    /// <returns>The snapshot with delay support installed.</returns>
    internal static string Transform(string relativePath, string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        relativePath = relativePath.Replace('\\', '/');
        return relativePath switch
        {
            MediaModules => ReplaceOnce(text, "pub mod delay_node;", "#[path = \"rpf_audio_delay.rs\"]\npub mod delay_node;"),
            MediaNodes => TransformMediaNodes(text),
            RenderThread => TransformRenderThread(text),
            DomModules => ReplaceOnce(text, "pub(crate) mod delaynode;", "#[path = \"rpf_dom_delay.rs\"]\npub(crate) mod delaynode;"),
            _ => text,
        };
    }

    /// <summary>Adds delay construction data and the two-phase cycle contract.</summary>
    /// <param name="text">The composed engine node source.</param>
    /// <returns>The extended engine contract.</returns>
    private static string TransformMediaNodes(string text) =>
        ReplaceOnce(
            text,
            "    fn process(&mut self, inputs: Chunk, info: &BlockInfo) -> Chunk;",
            "    fn process(&mut self, inputs: Chunk, info: &BlockInfo) -> Chunk;\n\n" +
            "    /// Reads a cyclic delay's history before evaluating its current inputs.\n" +
            "    fn delay_cycle_read(&mut self, _info: &BlockInfo) -> Chunk {\n" +
            "        panic!(\"Cycle delay read is unsupported for {:?}\", self.node_type())\n    }\n\n" +
            "    /// Writes current cyclic inputs and advances the delay exactly one quantum.\n" +
            "    fn delay_cycle_write(&mut self, _inputs: Chunk, _info: &BlockInfo) {\n" +
            "        panic!(\"Cycle delay write is unsupported for {:?}\", self.node_type())\n    }");

    /// <summary>Routes delay payloads to the independently authored engine.</summary>
    /// <param name="text">The composed render-thread source.</param>
    /// <returns>The source with delay node construction.</returns>
    private static string TransformRenderThread(string text) =>
        ReplaceOnce(
            text,
            "            AudioNodeInit::DelayNode(options) => Box::new(DelayNode::new(options, ch)),",
            "            AudioNodeInit::DelayNode(options) => {\n" +
            "                Box::new(DelayNode::new(options, ch, self.sample_rate))\n            },");

    /// <summary>Requires a unique pinned anchor before applying a source replacement.</summary>
    /// <param name="text">The normalized source snapshot.</param>
    /// <param name="anchor">The exact expected source fragment.</param>
    /// <param name="replacement">The independently authored replacement.</param>
    /// <returns>The transformed snapshot.</returns>
    /// <exception cref="InvalidDataException">The anchor is absent or duplicated.</exception>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"Pinned Servo delay source anchor is missing or duplicated: {anchor}");
        }

        return text.Replace(anchor, replacement, StringComparison.Ordinal);
    }
}
