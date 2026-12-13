// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Compiles independently authored public-API exports inside the external Servo C API crate.</summary>
internal sealed class ServoEngineExtension
{
    /// <summary>The repository native source directory.</summary>
    private const string NativeDirectory = "native";

    /// <summary>The independently authored Servo module directory.</summary>
    private const string ServoDirectory = "rpf-servo";

    /// <summary>The engine extension module filename.</summary>
    private const string EngineModule = "engine-extension.rs";

    /// <summary>The navigation extension module filename.</summary>
    private const string NavigationModule = "engine-navigation-extension.rs";

    /// <summary>The popup extension module filename.</summary>
    private const string PopupModule = "engine-popup-extension.rs";

    /// <summary>The dialog extension module filename.</summary>
    private const string DialogModule = "engine-dialog-extension.rs";

    /// <summary>The navigation web view module filename.</summary>
    private const string NavigationWebViewModule = "engine-navigation-webview.rs";

    /// <summary>The navigation constellation module filename.</summary>
    private const string NavigationConstellationModule = "engine-navigation-constellation.rs";

    /// <summary>The navigation body module filename.</summary>
    private const string NavigationBodyModule = "engine-navigation-body.rs";

    /// <summary>The pointer cancellation module filename.</summary>
    private const string PointerCancellationModule = "engine-pointer-cancellation.rs";

    /// <summary>The temporary changes in installation order.</summary>
    private readonly FilePatch[] _patches;

    /// <summary>Tracks whether cleanup has completed.</summary>
    private bool _restored;

    /// <summary>Initializes a new instance of the <see cref="ServoEngineExtension"/> class.</summary>
    /// <param name="root">The RPF repository root.</param>
    /// <param name="source">The verified clean external Servo checkout.</param>
    internal ServoEngineExtension(string root, string source)
    {
        var directory = Path.Combine(source, "ffi", "capi");
        var entryPoint = Path.Combine(directory, "lib.rs");
        var cargo = Path.Combine(directory, "Cargo.toml");
        var lockPath = Path.Combine(source, "Cargo.lock");
        var originalCargo = File.ReadAllBytes(cargo);
        var originalLock = File.ReadAllBytes(lockPath);
        var patchedCargo = System.Text.Encoding.UTF8.GetBytes(System.Text.Encoding.UTF8.GetString(originalCargo)
            .Replace("[dependencies]", "[dependencies]\nhttp = { workspace = true }\nserde_json = { workspace = true }", StringComparison.Ordinal));
        _patches =
        [
            .. CreateNavigationSourcePatches(root, source),
            .. CreateTextModulePatches(root, source),
            .. CreateModulePatches(root, source, ServoFrameNavigationExtension.Modules),
            .. CreateModulePatches(root, source, ServoAudioExtension.Modules),
            .. CreateModulePatches(root, source, ServoDelayExtension.Modules),
            .. CreateModulePatches(root, source, ServoDelayGraphExtension.Modules),
            .. CreateModulePatches(root, source, ServoWaveShaperExtension.Modules),
            .. CreateModulePatches(root, source, ServoWaveShaperDspExtension.Modules),
            .. CreateAudioSourcePatches(source),
            .. CreateWebGlPatches(root, source),
            new(
                Path.Combine(directory, "rpf_engine_extension.rs"),
                null,
                File.ReadAllBytes(Path.Combine(root, NativeDirectory, ServoDirectory, EngineModule))),
            new(
                Path.Combine(directory, "rpf_navigation_extension.rs"),
                null,
                File.ReadAllBytes(Path.Combine(root, NativeDirectory, ServoDirectory, NavigationModule))),
            new(
                Path.Combine(directory, "rpf_popup_extension.rs"),
                null,
                File.ReadAllBytes(Path.Combine(root, NativeDirectory, ServoDirectory, PopupModule))),
            CreateOwnedModule(root, source, "ffi/capi/rpf_dialog_extension.rs", DialogModule),
            new(cargo, originalCargo, patchedCargo),
            new(lockPath, originalLock, AddLockedNavigationDependencies(originalLock)),
            CreateEntryPointPatch(entryPoint),
        ];

        try
        {
            foreach (var patch in _patches)
            {
                patch.Apply();
            }
        }
        catch
        {
            Restore();
            throw;
        }
    }

    /// <summary>Gets the first-party native modules installed by this patch pipeline.</summary>
    internal static string[] RepositoryModules =>
    [
        EngineModule, NavigationModule, PopupModule, DialogModule,
        NavigationWebViewModule, NavigationConstellationModule, NavigationBodyModule, PointerCancellationModule, ServoWebGlPatch.PatchFile,
        .. GetRepositoryModuleNames(ServoTextInputExtension.Modules),
        .. GetRepositoryModuleNames(ServoFrameNavigationExtension.Modules),
        .. GetRepositoryModuleNames(ServoAudioExtension.Modules),
        .. GetRepositoryModuleNames(ServoDelayExtension.Modules),
        .. GetRepositoryModuleNames(ServoDelayGraphExtension.Modules),
        .. GetRepositoryModuleNames(ServoWaveShaperExtension.Modules),
        .. GetRepositoryModuleNames(ServoWaveShaperDspExtension.Modules),
    ];

    /// <summary>Restores only unchanged owned patches after verifying the entire applied set.</summary>
    internal void Restore()
    {
        if (_restored)
        {
            return;
        }

        foreach (var patch in _patches)
        {
            patch.Verify();
        }

        for (var index = _patches.Length - 1; index >= 0; --index)
        {
            _patches[index].Restore();
        }

        _restored = true;
    }

    /// <summary>Adds existing locked HTTP and JSON package edges to the Servo C API package.</summary>
    /// <param name="original">The pinned lock file bytes.</param>
    /// <returns>The lock file with the required existing dependency edges.</returns>
    private static byte[] AddLockedNavigationDependencies(byte[] original)
    {
        var text = System.Text.Encoding.UTF8.GetString(original);
        const string Package = "name = \"servo-capi\"";
        var start = text.IndexOf(Package, StringComparison.Ordinal);
        if (start < 0 || text.IndexOf(Package, start + Package.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException("The pinned lock file must contain exactly one servo-capi package.");
        }

        var end = text.IndexOf("[[package]]", start, StringComparison.Ordinal);
        if (end < 0)
        {
            end = text.Length;
        }

        var package = text[start..end];
        const string Edge = " \"dpi\",";
        var edge = package.IndexOf(Edge, StringComparison.Ordinal);
        if (edge < 0 || package.Contains(" \"http\"", StringComparison.Ordinal) || package.Contains(" \"serde_json\"", StringComparison.Ordinal))
        {
            throw new InvalidDataException("The pinned servo-capi lock dependencies changed unexpectedly.");
        }

        var insertion = start + edge + Edge.Length;
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        return System.Text.Encoding.UTF8.GetBytes(text.Insert(insertion, $"{newline} \"http\",{newline} \"serde_json\","));
    }

    /// <summary>Declares independently authored C API modules.</summary>
    /// <param name="entryPoint">The pinned C API entry point.</param>
    /// <returns>The reversible declaration patch.</returns>
    private static FilePatch CreateEntryPointPatch(string entryPoint)
    {
        var original = File.ReadAllBytes(entryPoint);
        ReadOnlySpan<byte> declarations = """

            #[path = "rpf_engine_extension.rs"]
            mod rpf_engine_extension;
            #[path = "rpf_navigation_extension.rs"]
            mod rpf_navigation_extension;
            #[path = "rpf_popup_extension.rs"]
            mod rpf_popup_extension;
            #[path = "rpf_dialog_extension.rs"]
            mod rpf_dialog_extension;
            #[path = "rpf_engine_text_input.rs"]
            mod rpf_engine_text_input;

            """u8;
        var patched = new byte[checked(original.Length + declarations.Length)];
        original.CopyTo(patched, 0);
        declarations.CopyTo(patched.AsSpan(original.Length));
        return new(entryPoint, original, patched);
    }

    /// <summary>Creates exact first-party navigation hooks against the pinned external source.</summary>
    /// <param name="root">The RPF repository root.</param>
    /// <param name="source">The verified Servo checkout.</param>
    /// <returns>The owned modules and source edits in installation order.</returns>
    private static FilePatch[] CreateNavigationSourcePatches(string root, string source) =>
    [
        CreateOwnedModule(root, source, "components/servo/rpf_navigation_webview.rs", NavigationWebViewModule),
        CreateOwnedModule(root, source, "components/constellation/rpf_navigation_constellation.rs", NavigationConstellationModule),
        CreateOwnedModule(root, source, "components/shared/net/rpf_navigation_body.rs", NavigationBodyModule),
        CreateTextPatch(
            source,
            "components/shared/net/request.rs",
            [],
            "\n#[path = \"rpf_navigation_body.rs\"]\npub mod rpf_navigation_body;\n"),
        CreateOwnedModule(root, source, "components/script/dom/document/rpf_pointer_cancel.rs", PointerCancellationModule),
        CreateTextPatch(
            source,
            "components/servo/webview.rs",
            [],
            "\n#[path = \"rpf_navigation_webview.rs\"]\nmod rpf_navigation_webview;\n"),
        CreateNavigationMessagePatch(source),
        CreateTextPatch(
            source,
            "components/constellation/constellation.rs",
            [("            EmbedderToConstellationMessage::LoadUrl(webview_id, url_request) => {", """
                          EmbedderToConstellationMessage::RpfLoadUrl(view, load, reload) => {
                              self.rpf_load_navigation(view, load, reload);
                          },
                          EmbedderToConstellationMessage::RpfReloadNavigation(view, no_cache) => {
                              self.rpf_reload_navigation(view, no_cache);
                          },
                          EmbedderToConstellationMessage::LoadUrl(webview_id, url_request) => {
              """),
                ("            ScriptToConstellationMessage::SetFinalUrl(final_url) => {", """
                          ScriptToConstellationMessage::RpfNavigationDropAuthorization => {
                              if let Some(pipeline) = self.pipelines.get_mut(&source_pipeline_id) {
                                  pipeline.load_data.headers.remove("authorization");
                              }
                          },
                          ScriptToConstellationMessage::RpfNavigationBecameGet => {
                              if let Some(pipeline) = self.pipelines.get_mut(&source_pipeline_id) {
                                  pipeline.load_data.method = Default::default();
                                  pipeline.load_data.data = None;
                                  pipeline.load_data.rpf_navigation_body = None;
                                  for name in ["content-encoding", "content-language", "content-location", "content-type"] {
                                      pipeline.load_data.headers.remove(name);
                                  }
                              }
                          },
                          ScriptToConstellationMessage::SetFinalUrl(final_url) => {
              """)],
            "\n#[path = \"rpf_navigation_constellation.rs\"]\nmod rpf_navigation_constellation;\n"),
        .. CreateNavigationPayloadPatches(source),
        CreateTextPatch(source, "components/shared/embedder/input_events.rs", []),
        CreateTextPatch(source, "components/constellation/constellation_webview.rs", []),
        CreateTextPatch(source, "components/paint/webview_renderer.rs", []),
        CreateTextPatch(source, "components/script/dom/document/document_event_handler.rs", []),
        CreateTextPatch(source, "components/script/dom/document/focus.rs", []),
        CreateTextPatch(source, "components/script/dom/window/windowproxy.rs", []),
        .. CreateFrameHookPatches(source),
        CreateNavigationTracingPatch(source),
    ];

    /// <summary>Transforms native embedder and framing hooks through the composed patch pipeline.</summary>
    /// <param name="source">The pinned native checkout.</param>
    /// <returns>The reversible frame hook patches.</returns>
    private static FilePatch[] CreateFrameHookPatches(string source) =>
    [
        CreateTextPatch(source, "components/shared/embedder/lib.rs", []),
        CreateTextPatch(source, "components/servo/servo.rs", []),
        CreateTextPatch(source, "components/servo/webview_delegate.rs", []),
        CreateTextPatch(source, "components/script/dom/html/embedded_content/htmliframeelement.rs", []),
    ];

    /// <summary>Registers native load and refresh messages.</summary>
    /// <param name="source">The verified Servo checkout.</param>
    /// <returns>The reversible navigation message patch.</returns>
    private static FilePatch CreateNavigationMessagePatch(string source) => CreateTextPatch(
        source,
        "components/shared/constellation/lib.rs",
        [("    LoadUrl(WebViewId, UrlRequest),", "    LoadUrl(WebViewId, UrlRequest),\n" +
            "    /// RPF-owned native navigation payload.\n    RpfLoadUrl(WebViewId, LoadData, bool),\n" +
            "    /// RPF-owned reload retaining the current native request.\n    RpfReloadNavigation(WebViewId, bool),")]);

    /// <summary>Registers the independently authored navigation messages for tracing.</summary>
    /// <param name="source">The verified Servo checkout.</param>
    /// <returns>The reversible tracing patch.</returns>
    private static FilePatch CreateNavigationTracingPatch(string source) =>
        CreateTextPatch(
            source,
            "components/constellation/tracing.rs",
            [("                Self::AllowNavigationResponse(..) => target!(\"AllowNavigationResponse\"),", """
                              Self::AllowNavigationResponse(..) => target!("AllowNavigationResponse"),
                              Self::RpfLoadUrl(..) => target!("RpfLoadUrl"),
                              Self::RpfReloadNavigation(..) => target!("RpfReloadNavigation"),
              """),
                ("                Self::SetFinalUrl(..) => target!(\"SetFinalUrl\"),", "                Self::RpfNavigationBecameGet => target!(\"RpfNavigationBecameGet\"),\n" +
                    "                Self::RpfNavigationDropAuthorization => target!(\"RpfNavigationDropAuthorization\"),\n" +
                    "                Self::SetFinalUrl(..) => target!(\"SetFinalUrl\"),")]);

    /// <summary>Connects native load payloads to the real document fetch.</summary>
    /// <param name="source">The verified Servo checkout.</param>
    /// <returns>The reversible payload source patches.</returns>
    private static FilePatch[] CreateNavigationPayloadPatches(string source) =>
    [
        CreateTextPatch(
            source,
            "components/shared/constellation/from_script_message.rs",
            [
                ("    pub data: Option<RequestBody>,", "    pub data: Option<RequestBody>,\n" +
                    "    /// RPF-owned bytes independent of the consumable request-body channel.\n" +
                    "    #[serde(default, serialize_with = \"net_traits::request::rpf_navigation_body::serialize_bytes\", " +
                    "deserialize_with = \"net_traits::request::rpf_navigation_body::deserialize_bytes\")]\n" +
                    "    pub rpf_navigation_body: Option<std::sync::Arc<Vec<u8>>>,\n" +
                    "    /// RPF-owned native navigation cache policy.\n    pub rpf_cache_mode: net_traits::request::CacheMode,"),
                ("            data: None,", "            data: None,\n            rpf_navigation_body: None,\n            rpf_cache_mode: net_traits::request::CacheMode::Default,"),
                ("    SetFinalUrl(ServoUrl),", "    /// RPF-owned notification that a native POST redirect became GET.\n    RpfNavigationBecameGet,\n" +
                    "    /// RPF-owned sanitation of retained cross-origin redirect credentials.\n    RpfNavigationDropAuthorization,\n    SetFinalUrl(ServoUrl),"),
            ]),
        CreateNavigationRedirectPatch(source),
        CreateTextPatch(
            source,
            "components/script/navigation.rs",
            [("        .body(self.load_data.data.clone())", "        .body(self.load_data.data.clone())\n        .cache_mode(self.load_data.rpf_cache_mode)")]),
    ];

    /// <summary>Retains effective redirect methods and sanitized headers for later refresh.</summary>
    /// <param name="source">The verified Servo checkout.</param>
    /// <returns>The reversible script redirect patch.</returns>
    private static FilePatch CreateNavigationRedirectPatch(string source) => CreateTextPatch(
        source,
        "components/script/event_loop/script_thread.rs",
        [("        let mut request_builder = incomplete_load.request_builder();", """
                      if metadata.location_url.as_ref().is_some_and(|location|
                          location.as_ref().is_ok_and(|url| url.origin() != metadata.final_url.origin()))
                      {
                          incomplete_load.load_data.headers.remove("authorization");
                          let _ = self.senders.pipeline_to_constellation_sender.send((
                              incomplete_load.webview_id(),
                              id,
                              ScriptToConstellationMessage::RpfNavigationDropAuthorization,
                          ));
                      }
                      if incomplete_load.load_data.rpf_navigation_body.is_some() &&
                          incomplete_load.load_data.method == http::Method::POST &&
                          matches!(metadata.status.try_code().map(|code| code.as_u16()), Some(301 | 302 | 303))
                      {
                          incomplete_load.load_data.method = http::Method::GET;
                          incomplete_load.load_data.data = None;
                          incomplete_load.load_data.rpf_navigation_body = None;
                          for name in ["content-encoding", "content-language", "content-location", "content-type"] {
                              incomplete_load.load_data.headers.remove(name);
                          }
                          let _ = self.senders.pipeline_to_constellation_sender.send((
                              incomplete_load.webview_id(),
                              id,
                              ScriptToConstellationMessage::RpfNavigationBecameGet,
                          ));
                      }
                      let mut request_builder = incomplete_load.request_builder();
          """)]);

    /// <summary>Creates the independently authored correlated text modules.</summary>
    /// <param name="root">The RPF repository root.</param>
    /// <param name="source">The verified Servo checkout.</param>
    /// <returns>The owned module patches.</returns>
    private static FilePatch[] CreateTextModulePatches(string root, string source) =>
        CreateModulePatches(root, source, ServoTextInputExtension.Modules);

    /// <summary>Creates guarded audio integration changes as one reversible patch set.</summary>
    /// <param name="source">The verified external source root.</param>
    /// <returns>The composed audio source patches.</returns>
    private static FilePatch[] CreateAudioSourcePatches(string source)
    {
        var paths = new HashSet<string>(ServoAudioExtension.TextPaths, StringComparer.Ordinal);
        paths.UnionWith(ServoDelayExtension.TextPaths);
        paths.UnionWith(ServoDelayGraphExtension.TextPaths);
        paths.UnionWith(ServoWaveShaperExtension.TextPaths);
        paths.UnionWith(ServoWaveShaperDspExtension.TextPaths);
        var patches = new FilePatch[paths.Count];
        var index = 0;
        foreach (var path in paths)
        {
            patches[index] = CreateTextPatch(source, path, []);
            ++index;
        }

        return patches;
    }

    /// <summary>Gets the repository filenames for a set of independently authored modules.</summary>
    /// <param name="modules">The owned module destinations and filenames.</param>
    /// <returns>The repository module filenames in their original order.</returns>
    private static string[] GetRepositoryModuleNames((string ExternalRelativePath, string RepositoryModuleName)[] modules)
    {
        var names = new string[modules.Length];
        for (var index = 0; index < modules.Length; ++index)
        {
            names[index] = modules[index].RepositoryModuleName;
        }

        return names;
    }

    /// <summary>Creates reversible patches for a set of independently authored modules.</summary>
    /// <param name="root">The RPF repository root.</param>
    /// <param name="source">The verified Servo checkout.</param>
    /// <param name="modules">The owned module destinations and filenames.</param>
    /// <returns>The new module patches.</returns>
    private static FilePatch[] CreateModulePatches(string root, string source, (string ExternalRelativePath, string RepositoryModuleName)[] modules)
    {
        var patches = new FilePatch[modules.Length];
        for (var index = 0; index < modules.Length; ++index)
        {
            patches[index] = CreateOwnedModule(root, source, modules[index].ExternalRelativePath, modules[index].RepositoryModuleName);
        }

        return patches;
    }

    /// <summary>Creates a new owned Rust module without importing external implementation.</summary>
    /// <param name="root">The RPF repository root.</param>
    /// <param name="source">The verified Servo checkout.</param>
    /// <param name="destination">The checkout-relative module destination.</param>
    /// <param name="name">The independently authored module filename.</param>
    /// <returns>The new module patch.</returns>
    private static FilePatch CreateOwnedModule(string root, string source, string destination, string name) =>
        new(Path.Combine(source, destination), null, File.ReadAllBytes(Path.Combine(root, NativeDirectory, ServoDirectory, name)));

    /// <summary>Applies the reviewed WebGL framebuffer diff to the pinned checkout.</summary>
    /// <param name="root">The RPF repository root.</param>
    /// <param name="source">The verified external checkout.</param>
    /// <returns>The reversible source patches.</returns>
    private static FilePatch[] CreateWebGlPatches(string root, string source)
    {
        var sections = ServoWebGlPatch.Split(File.ReadAllText(Path.Combine(root, NativeDirectory, ServoDirectory, ServoWebGlPatch.PatchFile)));
        var patches = new FilePatch[sections.Count];
        for (var i = 0; i < patches.Length; i++)
        {
            var path = Path.Combine(source, sections[i].Path);
            var original = File.ReadAllBytes(path);
            var text = ServoWebGlPatch.Apply(sections[i].Path, System.Text.Encoding.UTF8.GetString(original), sections[i].Lines);
            patches[i] = new(path, original, System.Text.Encoding.UTF8.GetBytes(text));
        }

        return patches;
    }

    /// <summary>Creates guarded exact source substitutions and an optional module declaration.</summary>
    /// <param name="source">The verified external checkout.</param>
    /// <param name="relativePath">The checkout-relative source file.</param>
    /// <param name="edits">The unique source anchors and first-party replacements.</param>
    /// <param name="append">The optional first-party declaration.</param>
    /// <returns>The reversible source patch.</returns>
    private static FilePatch CreateTextPatch(string source, string relativePath, (string Anchor, string Replacement)[] edits, string? append = null)
    {
        var path = Path.Combine(source, relativePath);
        var original = File.ReadAllBytes(path);
        var text = System.Text.Encoding.UTF8.GetString(original);
        foreach (var edit in edits)
        {
            var index = text.IndexOf(edit.Anchor, StringComparison.Ordinal);
            if (index < 0 || text.IndexOf(edit.Anchor, index + edit.Anchor.Length, StringComparison.Ordinal) >= 0)
            {
                throw new InvalidDataException($"Pinned Servo source anchor is missing or duplicated in {path}: {edit.Anchor}");
            }

            text = text.Replace(edit.Anchor, edit.Replacement, StringComparison.Ordinal);
        }

        text = $"{text}{append}";
        text = ServoPointerCancellationExtension.Transform(relativePath, text);
        text = ServoTextInputExtension.Transform(relativePath, text);
        text = ServoPointerModifiersExtension.Transform(relativePath, text);
        text = ServoFrameNavigationExtension.Transform(relativePath, text);
        text = ServoFrameNameExtension.Transform(relativePath, text);
        text = ServoAudioExtension.Transform(relativePath, text);
        text = ServoDelayExtension.Transform(relativePath, text);
        text = ServoDelayGraphExtension.Transform(relativePath, text);
        text = ServoWaveShaperExtension.Transform(relativePath, text);
        text = ServoWaveShaperDspExtension.Transform(relativePath, text);
        text = ServoWebGlPatch.TransformBindings(relativePath, text);
        return new(path, original, System.Text.Encoding.UTF8.GetBytes(text));
    }

    /// <summary>Tracks one temporary file change without overwriting concurrent external edits.</summary>
    /// <param name="path">The exact external file path.</param>
    /// <param name="original">The original bytes, or null for a newly owned file.</param>
    /// <param name="expected">The temporary bytes compiled by the engine build.</param>
    private sealed class FilePatch(string path, byte[]? original, byte[] expected)
    {
        /// <summary>Whether this patch installed its expected bytes.</summary>
        private bool _applied;

        /// <summary>Installs the patch only against the observed original file state.</summary>
        internal void Apply()
        {
            if (original is null)
            {
                using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                _applied = true;
                stream.Write(expected);
                return;
            }

            if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(original))
            {
                throw new InvalidOperationException($"External Servo file changed before patch installation: {path}");
            }

            _applied = true;
            File.WriteAllBytes(path, expected);
        }

        /// <summary>Checks that every applied byte remains owned by this build.</summary>
        internal void Verify()
        {
            if (!_applied)
            {
                return;
            }

            if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(expected))
            {
                return;
            }

            throw new InvalidOperationException($"External Servo file changed during the build and is preserved: {path}");
        }

        /// <summary>Reverts a previously verified patch.</summary>
        internal void Restore()
        {
            if (!_applied)
            {
                return;
            }

            Verify();
            if (original is null)
            {
                File.Delete(path);
            }
            else
            {
                File.WriteAllBytes(path, original);
            }

            _applied = false;
        }
    }
}
