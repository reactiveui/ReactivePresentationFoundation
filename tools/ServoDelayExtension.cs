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

    /// <summary>The engine parameter identity path.</summary>
    private const string MediaParameters = "components/media/audio/param.rs";

    /// <summary>The render-thread node factory path.</summary>
    private const string RenderThread = "components/media/audio/render_thread.rs";

    /// <summary>The DOM audio module registration path.</summary>
    private const string DomModules = "components/script/dom/audio/mod.rs";

    /// <summary>The standard DOM context factory path.</summary>
    private const string DomContext = "components/script/dom/audio/baseaudiocontext.rs";

    /// <summary>The public context interface path.</summary>
    private const string ContextInterface = "components/script_bindings/webidls/BaseAudioContext.webidl";

    /// <summary>The generated binding context configuration path.</summary>
    private const string BindingConfiguration = "components/script_bindings/codegen/Bindings.conf";

    /// <summary>Gets owned sources paired with their external installation paths.</summary>
    internal static (string ExternalRelativePath, string RepositoryModuleName)[] Modules =>
    [
        ("components/media/audio/rpf_audio_delay.rs", "engine-audio-delay.rs"),
        ("components/script/dom/audio/rpf_dom_delay.rs", "engine-dom-delay.rs"),
        ("components/script_bindings/webidls/DelayNode.webidl", "engine-DelayNode.webidl"),
    ];

    /// <summary>Gets paths requiring composed, reversible pinned-source edits.</summary>
    internal static string[] TextPaths =>
    [
        MediaModules,
        MediaNodes,
        MediaParameters,
        RenderThread,
        DomModules,
        DomContext,
        ContextInterface,
        BindingConfiguration,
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
            MediaModules => ReplaceOnce(text, "pub mod gain_node;", "#[path = \"rpf_audio_delay.rs\"]\npub mod delay_node;\npub mod gain_node;"),
            MediaNodes => TransformMediaNodes(text),
            MediaParameters => ReplaceOnce(text, "pub enum ParamType {", "pub enum ParamType {\n    DelayTime,"),
            RenderThread => TransformRenderThread(text),
            DomModules => ReplaceOnce(text, "pub(crate) mod gainnode;", "#[path = \"rpf_dom_delay.rs\"]\npub(crate) mod delaynode;\npub(crate) mod gainnode;"),
            DomContext => TransformDomContext(text),
            ContextInterface => ReplaceOnce(text, "  // DelayNode createDelay(optional double maxDelayTime = 1);", "  [Throws] DelayNode createDelay(optional double maxDelayTime = 1);"),
            BindingConfiguration => ReplaceOnce(text, "['CreateBuffer', 'CreateDynamicsCompressor',", "['CreateBuffer', 'CreateDelay', 'CreateDynamicsCompressor',"),
            _ => text,
        };
    }

    /// <summary>Adds delay construction data and the two-phase cycle contract.</summary>
    /// <param name="text">The composed engine node source.</param>
    /// <returns>The extended engine contract.</returns>
    private static string TransformMediaNodes(string text)
    {
        text = ReplaceOnce(text, "use crate::gain_node::GainNodeOptions;", "use crate::delay_node::DelayNodeOptions;\nuse crate::gain_node::GainNodeOptions;");
        text = ReplaceOnce(
            text,
            "    ConvolverNode,\n    DelayNode,\n    DynamicsCompressionNode(DynamicsCompressorOptions),",
            "    ConvolverNode,\n    DelayNode(DelayNodeOptions),\n    DynamicsCompressionNode(DynamicsCompressorOptions),");
        return ReplaceOnce(
            text,
            "    fn process(&mut self, inputs: Chunk, info: &BlockInfo) -> Chunk;",
            "    fn process(&mut self, inputs: Chunk, info: &BlockInfo) -> Chunk;\n\n" +
            "    /// Reads a cyclic delay's history before evaluating its current inputs.\n" +
            "    fn delay_cycle_read(&mut self, _info: &BlockInfo) -> Chunk {\n" +
            "        panic!(\"Cycle delay read is unsupported for {:?}\", self.node_type())\n    }\n\n" +
            "    /// Writes current cyclic inputs and advances the delay exactly one quantum.\n" +
            "    fn delay_cycle_write(&mut self, _inputs: Chunk, _info: &BlockInfo) {\n" +
            "        panic!(\"Cycle delay write is unsupported for {:?}\", self.node_type())\n    }");
    }

    /// <summary>Routes delay payloads to the independently authored engine.</summary>
    /// <param name="text">The composed render-thread source.</param>
    /// <returns>The source with delay node construction.</returns>
    private static string TransformRenderThread(string text)
    {
        text = ReplaceOnce(text, "use crate::gain_node::GainNode;", "use crate::delay_node::DelayNode;\nuse crate::gain_node::GainNode;");
        return ReplaceOnce(
            text,
            "            AudioNodeInit::GainNode(options) => Box::new(GainNode::new(options, ch)),",
            "            AudioNodeInit::DelayNode(options) => {\n" +
            "                Box::new(DelayNode::new(options, ch, self.sample_rate))\n            },\n" +
            "            AudioNodeInit::GainNode(options) => Box::new(GainNode::new(options, ch)),");
    }

    /// <summary>Exposes the standard factory through the rooted DOM adapter.</summary>
    /// <param name="text">The composed DOM context source.</param>
    /// <returns>The source with delay factory support.</returns>
    private static string TransformDomContext(string text)
    {
        text = ReplaceOnce(text, "use crate::dom::audio::gainnode::GainNode;", "use crate::dom::audio::delaynode::DelayNode;\nuse crate::dom::audio::gainnode::GainNode;");
        text = ReplaceOnce(
            text,
            "use crate::dom::bindings::codegen::Bindings::GainNodeBinding::GainOptions;",
            "use crate::dom::bindings::codegen::Bindings::DelayNodeBinding::DelayOptions;\n" +
            "use crate::dom::bindings::codegen::Bindings::GainNodeBinding::GainOptions;");
        return ReplaceOnce(
            text,
            "    /// <https://webaudio.github.io/web-audio-api/#dom-baseaudiocontext-creategain>\n" +
            "    fn CreateGain(&self, cx: &mut JSContext) -> Fallible<DomRoot<GainNode>> {",
            "    /// <https://webaudio.github.io/web-audio-api/#dom-baseaudiocontext-createdelay>\n" +
            "    fn CreateDelay(&self, cx: &mut JSContext, max_delay_time: Finite<f64>) -> Fallible<DomRoot<DelayNode>> {\n" +
            "        let mut options = DelayOptions::empty();\n" +
            "        options.maxDelayTime = max_delay_time;\n" +
            "        DelayNode::new(cx, self.global().as_window(), self, &options)\n    }\n\n" +
            "    /// <https://webaudio.github.io/web-audio-api/#dom-baseaudiocontext-creategain>\n" +
            "    fn CreateGain(&self, cx: &mut JSContext) -> Fallible<DomRoot<GainNode>> {");
    }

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
