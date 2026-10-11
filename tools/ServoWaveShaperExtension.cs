// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Registers the authored WaveShaper DOM adapter against pinned Servo interfaces.</summary>
internal static class ServoWaveShaperExtension
{
    /// <summary>The DOM audio module registration path.</summary>
    private const string DomModules = "components/script/dom/audio/mod.rs";

    /// <summary>The DOM context factory implementation path.</summary>
    private const string DomContext = "components/script/dom/audio/baseaudiocontext.rs";

    /// <summary>The public context factory declaration path.</summary>
    private const string ContextInterface = "components/script_bindings/webidls/BaseAudioContext.webidl";

    /// <summary>The binding context configuration path.</summary>
    private const string BindingConfiguration = "components/script_bindings/codegen/Bindings.conf";

    /// <summary>Gets the independently authored modules and their installation paths.</summary>
    internal static (string ExternalRelativePath, string RepositoryModuleName)[] Modules =>
    [
        ("components/script/dom/audio/rpf_dom_waveshaper.rs", "engine-dom-waveshaper.rs"),
        ("components/script_bindings/webidls/WaveShaperNode.webidl", "engine-WaveShaperNode.webidl"),
    ];

    /// <summary>Gets source paths requiring composed reversible edits.</summary>
    internal static string[] TextPaths =>
    [
        DomModules,
        DomContext,
        ContextInterface,
        BindingConfiguration,
    ];

    /// <summary>Applies one guarded integration edit to the composed source snapshot.</summary>
    /// <param name="relativePath">The path relative to the pinned external checkout.</param>
    /// <param name="text">The source after preceding extension transforms.</param>
    /// <returns>The source with WaveShaper registration applied.</returns>
    internal static string Transform(string relativePath, string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        return relativePath.Replace('\\', '/') switch
        {
            DomModules => ReplaceOnce(
                text,
                "pub(crate) mod gainnode;",
                "pub(crate) mod gainnode;\n#[path = \"rpf_dom_waveshaper.rs\"]\npub(crate) mod waveshapernode;"),
            DomContext => TransformContext(text),
            ContextInterface => ReplaceOnce(
                text,
                "  // WaveShaperNode createWaveShaper();",
                "  [Throws] WaveShaperNode createWaveShaper();"),
            BindingConfiguration => TransformBindings(text),
            _ => text,
        };
    }

    /// <summary>Connects context creation to the rooted DOM adapter.</summary>
    /// <param name="text">The composed context implementation.</param>
    /// <returns>The context with the standard WaveShaper factory.</returns>
    private static string TransformContext(string text)
    {
        text = ReplaceOnce(
            text,
            "use crate::dom::audio::gainnode::GainNode;",
            "use crate::dom::audio::gainnode::GainNode;\nuse crate::dom::audio::waveshapernode::WaveShaperNode;");
        text = ReplaceOnce(
            text,
            "use crate::dom::bindings::codegen::Bindings::GainNodeBinding::GainOptions;",
            "use crate::dom::bindings::codegen::Bindings::GainNodeBinding::GainOptions;\n" +
            "use crate::dom::bindings::codegen::Bindings::WaveShaperNodeBinding::WaveShaperOptions;");
        return ReplaceOnce(
            text,
            "    /// <https://webaudio.github.io/web-audio-api/#dom-baseaudiocontext-creategain>\n" +
            "    fn CreateGain(&self, cx: &mut JSContext) -> Fallible<DomRoot<GainNode>> {",
            "    /// <https://webaudio.github.io/web-audio-api/#dom-baseaudiocontext-createwaveshaper>\n" +
            "    fn CreateWaveShaper(&self, cx: &mut JSContext) -> Fallible<DomRoot<WaveShaperNode>> {\n" +
            "        WaveShaperNode::new(cx, self.global().as_window(), self, &WaveShaperOptions::empty())\n" +
            "    }\n\n" +
            "    /// <https://webaudio.github.io/web-audio-api/#dom-baseaudiocontext-creategain>\n" +
            "    fn CreateGain(&self, cx: &mut JSContext) -> Fallible<DomRoot<GainNode>> {");
    }

    /// <summary>Provides JS contexts for the factory and curve copy allocation.</summary>
    /// <param name="text">The composed binding configuration.</param>
    /// <returns>The bindings with context requirements for WaveShaper operations.</returns>
    private static string TransformBindings(string text)
    {
        text = ReplaceOnce(
            text,
            "'BaseAudioContext': {\n    'cx': ['CreateBuffer',",
            "'BaseAudioContext': {\n    'cx': ['CreateBuffer', 'CreateWaveShaper',");
        return ReplaceOnce(
            text,
            "'WindowClient': {",
            "'WaveShaperNode': {\n    'cx': ['SetCurve'],\n},\n\n'WindowClient': {");
    }

    /// <summary>Requires exactly one pinned source anchor before replacing it.</summary>
    /// <param name="text">The normalized source snapshot.</param>
    /// <param name="anchor">The expected source fragment.</param>
    /// <param name="replacement">The authored replacement fragment.</param>
    /// <returns>The transformed source snapshot.</returns>
    /// <exception cref="InvalidDataException">The pinned anchor is absent or duplicated.</exception>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"Pinned Servo WaveShaper source anchor is missing or duplicated: {anchor}");
        }

        return text.Replace(anchor, replacement, StringComparison.Ordinal);
    }
}
