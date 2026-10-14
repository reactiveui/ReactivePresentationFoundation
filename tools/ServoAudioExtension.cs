// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Installs the authored compressor through guarded edits of pinned Servo interfaces.</summary>
internal static class ServoAudioExtension
{
    /// <summary>The common prefix identifying media engine source paths.</summary>
    private const string MediaPrefix = "components/media/";

    /// <summary>The media module registration path.</summary>
    private const string MediaModules = "components/media/audio/lib.rs";

    /// <summary>The media node contract path.</summary>
    private const string MediaNodes = "components/media/audio/audio_node.rs";

    /// <summary>The media parameter identity path.</summary>
    private const string MediaParameters = "components/media/audio/param.rs";

    /// <summary>The render node construction path.</summary>
    private const string RenderThread = "components/media/audio/render_thread.rs";

    /// <summary>The DOM audio module registration path.</summary>
    private const string DomModules = "components/script/dom/audio/mod.rs";

    /// <summary>The DOM factory implementation path.</summary>
    private const string DomContext = "components/script/dom/audio/baseaudiocontext.rs";

    /// <summary>The DOM channel constraints path.</summary>
    private const string DomNodes = "components/script/dom/audio/audionode.rs";

    /// <summary>The DOM automation constraints path.</summary>
    private const string DomParameters = "components/script/dom/audio/audioparam.rs";

    /// <summary>The public context factory declaration path.</summary>
    private const string ContextInterface = "components/script_bindings/webidls/BaseAudioContext.webidl";

    /// <summary>The binding context configuration path.</summary>
    private const string BindingConfiguration = "components/script_bindings/codegen/Bindings.conf";

    /// <summary>Gets owned modules paired with their external installation paths.</summary>
    internal static (string ExternalRelativePath, string RepositoryModuleName)[] Modules =>
    [
        ("components/media/audio/rpf_audio_compressor.rs", "engine-audio-compressor.rs"),
        ("components/script/dom/audio/rpf_dom_compressor.rs", "engine-dom-compressor.rs"),
        ("components/script_bindings/webidls/DynamicsCompressorNode.webidl", "engine-DynamicsCompressorNode.webidl"),
    ];

    /// <summary>Gets each source path requiring one composed reversible edit.</summary>
    internal static string[] TextPaths =>
    [
        MediaModules,
        MediaNodes,
        MediaParameters,
        RenderThread,
        DomModules,
        DomContext,
        DomNodes,
        DomParameters,
        ContextInterface,
        BindingConfiguration,
    ];

    /// <summary>Normalizes line endings and applies the edit for the supplied external path.</summary>
    /// <param name="relativePath">The external checkout path relative to its root.</param>
    /// <param name="text">The composed source snapshot.</param>
    /// <returns>The source snapshot with compressor integration applied.</returns>
    internal static string Transform(string relativePath, string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        relativePath = relativePath.Replace('\\', '/');
        return relativePath.StartsWith(MediaPrefix, StringComparison.Ordinal)
            ? TransformMedia(relativePath, text)
            : TransformDom(relativePath, text);
    }

    /// <summary>Applies the engine integration matching a media source path.</summary>
    /// <param name="relativePath">The normalized media source path.</param>
    /// <param name="text">The normalized source snapshot.</param>
    /// <returns>The transformed engine source.</returns>
    private static string TransformMedia(string relativePath, string text) => relativePath switch
        {
            MediaModules => ReplaceOnce(text, "pub mod gain_node;", "#[path = \"rpf_audio_compressor.rs\"]\npub mod dynamics_compressor_node;\npub mod gain_node;"),
            MediaNodes => TransformMediaNodes(text),
            MediaParameters => TransformMediaParameters(text),
            RenderThread => TransformRenderThread(text),
            _ => text,
        };

    /// <summary>Applies the DOM integration matching a script source path.</summary>
    /// <param name="relativePath">The normalized script source path.</param>
    /// <param name="text">The normalized source snapshot.</param>
    /// <returns>The transformed DOM source.</returns>
    private static string TransformDom(string relativePath, string text) => relativePath switch
        {
            DomModules => ReplaceOnce(text, "pub(crate) mod gainnode;", "#[path = \"rpf_dom_compressor.rs\"]\npub(crate) mod dynamicscompressornode;\npub(crate) mod gainnode;"),
            DomContext => TransformDomContext(text),
            DomNodes => TransformDomNodes(text),
            DomParameters => TransformDomParameters(text),
            ContextInterface => ReplaceOnce(text, "  // DynamicsCompressorNode createDynamicsCompressor();", "  [Throws] DynamicsCompressorNode createDynamicsCompressor();"),
            BindingConfiguration => ReplaceOnce(text, "['CreateBuffer', 'CreateGain',", "['CreateBuffer', 'CreateDynamicsCompressor', 'CreateGain',"),
            _ => text,
        };

    /// <summary>Adds the construction payload containing parameters and a shared meter.</summary>
    /// <param name="text">The media node source snapshot.</param>
    /// <returns>The extended node contract.</returns>
    private static string TransformMediaNodes(string text)
    {
        text = ReplaceOnce(text, "use crate::gain_node::GainNodeOptions;", "use crate::dynamics_compressor_node::DynamicsCompressorOptions;\nuse crate::gain_node::GainNodeOptions;");
        return ReplaceOnce(text, "    DynamicsCompressionNode,\n    GainNode(GainNodeOptions),", "    DynamicsCompressionNode(DynamicsCompressorOptions),\n    GainNode(GainNodeOptions),");
    }

    /// <summary>Gives each compressor parameter a distinct graph endpoint.</summary>
    /// <param name="text">The parameter source snapshot.</param>
    /// <returns>The parameter contract with compressor identities.</returns>
    private static string TransformMediaParameters(string text) => ReplaceOnce(
        text,
        "pub enum ParamType {",
        "pub enum ParamType {\n    CompressorThreshold,\n    CompressorKnee,\n    CompressorRatio,\n    CompressorAttack,\n    CompressorRelease,");

    /// <summary>Routes compressor construction into the owned engine.</summary>
    /// <param name="text">The render-thread source snapshot.</param>
    /// <returns>The node factory with compressor support.</returns>
    private static string TransformRenderThread(string text)
    {
        text = ReplaceOnce(text, "use crate::gain_node::GainNode;", "use crate::dynamics_compressor_node::DynamicsCompressorNode;\nuse crate::gain_node::GainNode;");
        return ReplaceOnce(
            text,
            "            AudioNodeInit::GainNode(options) => Box::new(GainNode::new(options, ch)),",
            "            AudioNodeInit::DynamicsCompressionNode(options) => {\n" +
            "                Box::new(DynamicsCompressorNode::new(options, ch, self.sample_rate))\n            },\n" +
            "            AudioNodeInit::GainNode(options) => Box::new(GainNode::new(options, ch)),");
    }

    /// <summary>Connects the standard factory to the owned rooted DOM adapter.</summary>
    /// <param name="text">The context source snapshot.</param>
    /// <returns>The context with compressor factory support.</returns>
    private static string TransformDomContext(string text)
    {
        text = ReplaceOnce(text, "use crate::dom::audio::gainnode::GainNode;", "use crate::dom::audio::dynamicscompressornode::DynamicsCompressorNode;\nuse crate::dom::audio::gainnode::GainNode;");
        text = ReplaceOnce(
            text,
            "use crate::dom::bindings::codegen::Bindings::GainNodeBinding::GainOptions;",
            "use crate::dom::bindings::codegen::Bindings::DynamicsCompressorNodeBinding::DynamicsCompressorOptions;\n" +
            "use crate::dom::bindings::codegen::Bindings::GainNodeBinding::GainOptions;");
        return ReplaceOnce(
            text,
            "    /// <https://webaudio.github.io/web-audio-api/#dom-baseaudiocontext-creategain>\n" +
            "    fn CreateGain(&self, cx: &mut JSContext) -> Fallible<DomRoot<GainNode>> {",
            "    /// <https://webaudio.github.io/web-audio-api/#dom-baseaudiocontext-createdynamicscompressor>\n" +
            "    fn CreateDynamicsCompressor(&self, cx: &mut JSContext) -> Fallible<DomRoot<DynamicsCompressorNode>> {\n" +
            "        DynamicsCompressorNode::new(cx, self.global().as_window(), self, &DynamicsCompressorOptions::empty())\n    }\n\n" +
            "    /// <https://webaudio.github.io/web-audio-api/#dom-baseaudiocontext-creategain>\n" +
            "    fn CreateGain(&self, cx: &mut JSContext) -> Fallible<DomRoot<GainNode>> {");
    }

    /// <summary>Enforces the compressor channel limits on setters.</summary>
    /// <param name="text">The DOM node source snapshot.</param>
    /// <returns>The node implementation with compressor channel constraints.</returns>
    private static string TransformDomNodes(string text)
    {
        text = ReplaceOnce(
            text,
            "            EventTargetTypeId::AudioNode(AudioNodeTypeId::PannerNode) if value > 2 => {",
            "            EventTargetTypeId::AudioNode(AudioNodeTypeId::DynamicsCompressorNode) if value > 2 => {\n" +
            "                return Err(Error::NotSupported(None));\n            },\n" +
            "            EventTargetTypeId::AudioNode(AudioNodeTypeId::PannerNode) if value > 2 => {");
        return ReplaceOnce(
            text,
            "            EventTargetTypeId::AudioNode(AudioNodeTypeId::PannerNode)\n                if value == ChannelCountMode::Max =>",
            "            EventTargetTypeId::AudioNode(AudioNodeTypeId::DynamicsCompressorNode)\n" +
            "                if value == ChannelCountMode::Max =>\n            {\n" +
            "                return Err(Error::NotSupported(None));\n            },\n" +
            "            EventTargetTypeId::AudioNode(AudioNodeTypeId::PannerNode)\n                if value == ChannelCountMode::Max =>");
    }

    /// <summary>Rejects changes of compressor parameters to audio-rate automation.</summary>
    /// <param name="text">The DOM parameter source snapshot.</param>
    /// <returns>The parameter implementation with the required rate constraint.</returns>
    private static string TransformDomParameters(string text) => ReplaceOnce(
        text,
        "    fn SetAutomationRate(&self, automation_rate: AutomationRate) -> Fallible<()> {",
        "    fn SetAutomationRate(&self, automation_rate: AutomationRate) -> Fallible<()> {\n" +
        "        if automation_rate == AutomationRate::A_rate &&\n" +
        "            self.node_type == AudioNodeType::DynamicsCompressionNode\n        {\n" +
        "            return Err(Error::InvalidState(None));\n        }\n");

    /// <summary>Requires exactly one pinned source anchor before replacing it.</summary>
    /// <param name="text">The normalized source snapshot.</param>
    /// <param name="anchor">The exact expected source fragment.</param>
    /// <param name="replacement">The authored fragment replacing the anchor.</param>
    /// <returns>The transformed snapshot.</returns>
    /// <exception cref="InvalidDataException">The pinned anchor is absent or duplicated.</exception>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"Pinned Servo audio source anchor is missing or duplicated: {anchor}");
        }

        return text.Replace(anchor, replacement, StringComparison.Ordinal);
    }
}
