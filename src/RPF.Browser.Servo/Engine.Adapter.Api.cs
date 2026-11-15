// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Browser.Servo.Engine;

/// <summary>Implements the independently authored Servo C ABI bridge.</summary>
internal static partial class Adapter
{
    /// <summary>Indicates that a native engine export is missing.</summary>
    private const int MissingExport = -3;

    /// <summary>Retains the pinned public function table for one canonical engine path.</summary>
    internal sealed class Api
    {
        /// <summary>Initializes a new instance of the <see cref="Api"/> class.</summary>
        /// <param name="library">The loaded library to validate.</param>
        private Api(nint library)
        {
            DialogEnable = Optional(library, "rpf_servo_engine_dialog_enable");
            DialogNext = Optional(library, "rpf_servo_engine_dialog_next");
            DialogRespond = Optional(library, "rpf_servo_engine_dialog_respond");
            PopupEnable = Optional(library, "rpf_servo_engine_popup_enable");
            PopupTake = Optional(library, "rpf_servo_engine_popup_take");
            PopupPending = Optional(library, "rpf_servo_engine_popup_pending");
            IsClosed = Optional(library, "rpf_servo_engine_is_closed");
            ExternalKeyboard = Optional(library, "rpf_servo_engine_external_keyboard");
            TextCommit = Optional(library, "rpf_servo_engine_commit_text");
            ClearText = Optional(library, "rpf_servo_engine_clear_text");
            NavigationCreate = Optional(library, "rpf_servo_engine_navigation_create");
            NavigationNext = Optional(library, "rpf_servo_engine_navigation_next");
            NavigationRespond = Optional(library, "rpf_servo_engine_navigation_respond");
            NavigationEnable = Optional(library, "rpf_servo_engine_navigation_enable");
            LoadHeaders = Optional(library, "rpf_servo_engine_load_headers");
            LoadRequest = Optional(library, "rpf_servo_engine_load_request");
            LoadTargetNavigation = Optional(library, "rpf_servo_engine_load_target_navigation");
            ReloadNoCache = Optional(library, "rpf_servo_engine_reload_no_cache");
            ReloadNavigation = Optional(library, "rpf_servo_engine_reload_navigation");
            Focus = Optional(library, "rpf_servo_engine_focus");
            Pointer = Optional(library, "rpf_servo_engine_pointer");
            Wheel = Optional(library, "rpf_servo_engine_wheel");
            PointerWithModifiers = Optional(library, "rpf_servo_engine_pointer_with_modifiers");
            WheelWithModifiers = Optional(library, "rpf_servo_engine_wheel_with_modifiers");
            Keyboard = Optional(library, "rpf_servo_engine_keyboard");
            Composition = Optional(library, "rpf_servo_engine_composition");
            Evaluate = Optional(library, "rpf_servo_engine_evaluate");
            Resize = Optional(library, "rpf_servo_engine_resize");
            HistoryFlags = Optional(library, "rpf_servo_engine_history_flags");
            Traverse = Optional(library, "rpf_servo_engine_traverse");
            Reload = Optional(library, "rpf_servo_engine_reload");
            CurrentUrl = Optional(library, "rpf_servo_engine_current_url");
            BuilderCreate = Required(library, "servo_builder_create");
            BuilderSetPreferences = Required(library, "servo_builder_set_preferences");
            BuilderBuild = Required(library, "servo_builder_build");
            BuilderFree = Required(library, "servo_builder_free");
            PreferencesCreate = Required(library, "servo_preferences_create");
            PreferencesFree = Required(library, "servo_preferences_free");
            PreferencesSetBool = Required(library, "servo_preferences_set_bool");
            ServoFree = Required(library, "servo_free");
            Spin = Required(library, "servo_spin_event_loop");
            ContextCreate = Required(library, "servo_rendering_context_create_software");
            ContextFree = Required(library, "servo_rendering_context_free");
            ViewBuilderCreate = Required(library, "servo_webview_builder_create");
            ViewBuilderDelegate = Required(library, "servo_webview_builder_set_delegate");
            ViewBuilderBuild = Required(library, "servo_webview_builder_build");
            ViewBuilderFree = Required(library, "servo_webview_builder_free");
            ViewFree = Required(library, "servo_webview_free");
            SetupLogging = Required(library, "servo_setup_logging");
            Load = Required(library, "servo_webview_load");
            Paint = Required(library, "servo_webview_paint");
            CaptureLive = Required(library, "rpf_servo_engine_capture_live");
        }

        /// <summary>Gets the pinned rpf_servo_engine_dialog_enable function address.</summary>
        internal nint DialogEnable { get; }

        /// <summary>Gets the pinned rpf_servo_engine_dialog_next function address.</summary>
        internal nint DialogNext { get; }

        /// <summary>Gets the pinned rpf_servo_engine_dialog_respond function address.</summary>
        internal nint DialogRespond { get; }

        /// <summary>Gets the pinned rpf_servo_engine_popup_enable function address.</summary>
        internal nint PopupEnable { get; }

        /// <summary>Gets the pinned rpf_servo_engine_popup_take function address.</summary>
        internal nint PopupTake { get; }

        /// <summary>Gets the pinned rpf_servo_engine_popup_pending function address.</summary>
        internal nint PopupPending { get; }

        /// <summary>Gets the pinned rpf_servo_engine_is_closed function address.</summary>
        internal nint IsClosed { get; }

        /// <summary>Gets the pinned rpf_servo_engine_external_keyboard function address.</summary>
        internal nint ExternalKeyboard { get; }

        /// <summary>Gets the pinned rpf_servo_engine_commit_text function address.</summary>
        internal nint TextCommit { get; }

        /// <summary>Gets the pinned rpf_servo_engine_clear_text function address.</summary>
        internal nint ClearText { get; }

        /// <summary>Gets the pinned rpf_servo_engine_navigation_create function address.</summary>
        internal nint NavigationCreate { get; }

        /// <summary>Gets the pinned rpf_servo_engine_navigation_next function address.</summary>
        internal nint NavigationNext { get; }

        /// <summary>Gets the pinned rpf_servo_engine_navigation_respond function address.</summary>
        internal nint NavigationRespond { get; }

        /// <summary>Gets the pinned rpf_servo_engine_navigation_enable function address.</summary>
        internal nint NavigationEnable { get; }

        /// <summary>Gets the pinned rpf_servo_engine_load_headers function address.</summary>
        internal nint LoadHeaders { get; }

        /// <summary>Gets the pinned rpf_servo_engine_load_request function address.</summary>
        internal nint LoadRequest { get; }

        /// <summary>Gets the pinned rpf_servo_engine_load_target_navigation function address.</summary>
        internal nint LoadTargetNavigation { get; }

        /// <summary>Gets the pinned rpf_servo_engine_reload_no_cache function address.</summary>
        internal nint ReloadNoCache { get; }

        /// <summary>Gets the pinned rpf_servo_engine_reload_navigation function address.</summary>
        internal nint ReloadNavigation { get; }

        /// <summary>Gets the pinned rpf_servo_engine_focus function address.</summary>
        internal nint Focus { get; }

        /// <summary>Gets the pinned rpf_servo_engine_pointer function address.</summary>
        internal nint Pointer { get; }

        /// <summary>Gets the pinned rpf_servo_engine_wheel function address.</summary>
        internal nint Wheel { get; }

        /// <summary>Gets the pinned rpf_servo_engine_pointer_with_modifiers function address.</summary>
        internal nint PointerWithModifiers { get; }

        /// <summary>Gets the pinned rpf_servo_engine_wheel_with_modifiers function address.</summary>
        internal nint WheelWithModifiers { get; }

        /// <summary>Gets the pinned rpf_servo_engine_keyboard function address.</summary>
        internal nint Keyboard { get; }

        /// <summary>Gets the pinned rpf_servo_engine_composition function address.</summary>
        internal nint Composition { get; }

        /// <summary>Gets the pinned rpf_servo_engine_evaluate function address.</summary>
        internal nint Evaluate { get; }

        /// <summary>Gets the pinned rpf_servo_engine_resize function address.</summary>
        internal nint Resize { get; }

        /// <summary>Gets the pinned rpf_servo_engine_history_flags function address.</summary>
        internal nint HistoryFlags { get; }

        /// <summary>Gets the pinned rpf_servo_engine_traverse function address.</summary>
        internal nint Traverse { get; }

        /// <summary>Gets the pinned rpf_servo_engine_reload function address.</summary>
        internal nint Reload { get; }

        /// <summary>Gets the pinned rpf_servo_engine_current_url function address.</summary>
        internal nint CurrentUrl { get; }

        /// <summary>Gets the pinned servo_builder_create function address.</summary>
        internal nint BuilderCreate { get; }

        /// <summary>Gets the pinned servo_builder_set_preferences function address.</summary>
        internal nint BuilderSetPreferences { get; }

        /// <summary>Gets the pinned servo_builder_build function address.</summary>
        internal nint BuilderBuild { get; }

        /// <summary>Gets the pinned servo_builder_free function address.</summary>
        internal nint BuilderFree { get; }

        /// <summary>Gets the pinned servo_preferences_create function address.</summary>
        internal nint PreferencesCreate { get; }

        /// <summary>Gets the pinned servo_preferences_free function address.</summary>
        internal nint PreferencesFree { get; }

        /// <summary>Gets the pinned servo_preferences_set_bool function address.</summary>
        internal nint PreferencesSetBool { get; }

        /// <summary>Gets the pinned servo_free function address.</summary>
        internal nint ServoFree { get; }

        /// <summary>Gets the pinned servo_spin_event_loop function address.</summary>
        internal nint Spin { get; }

        /// <summary>Gets the pinned servo_rendering_context_create_software function address.</summary>
        internal nint ContextCreate { get; }

        /// <summary>Gets the pinned servo_rendering_context_free function address.</summary>
        internal nint ContextFree { get; }

        /// <summary>Gets the pinned servo_webview_builder_create function address.</summary>
        internal nint ViewBuilderCreate { get; }

        /// <summary>Gets the pinned servo_webview_builder_set_delegate function address.</summary>
        internal nint ViewBuilderDelegate { get; }

        /// <summary>Gets the pinned servo_webview_builder_build function address.</summary>
        internal nint ViewBuilderBuild { get; }

        /// <summary>Gets the pinned servo_webview_builder_free function address.</summary>
        internal nint ViewBuilderFree { get; }

        /// <summary>Gets the pinned servo_webview_free function address.</summary>
        internal nint ViewFree { get; }

        /// <summary>Gets the pinned servo_setup_logging function address.</summary>
        internal nint SetupLogging { get; }

        /// <summary>Gets the pinned servo_webview_load function address.</summary>
        internal nint Load { get; }

        /// <summary>Gets the pinned servo_webview_paint function address.</summary>
        internal nint Paint { get; }

        /// <summary>Gets the pinned rpf_servo_engine_capture_live function address.</summary>
        internal nint CaptureLive { get; }

        /// <summary>Loads and pins a complete validated public engine function table.</summary>
        /// <param name="path">The absolute native engine path.</param>
        /// <returns>The process-resident engine API.</returns>
        internal static Api LoadEngine(string path)
        {
            path = CanonicalEnginePath(path);

            lock (RegistryLock)
            {
                if (Engines.TryGetValue(path, out var cached))
                {
                    return cached;
                }

                if (!NativeLibrary.TryLoad(path, out var library))
                {
                    throw Fail(EnginePathFailure, OperatingSystem.IsWindows() ? "Cannot load Servo engine: LoadLibraryExW failed" : "Cannot load Servo engine: dlopen failed");
                }

                try
                {
                    var api = new Api(library);
                    Engines.Add(path, api);
                    return api;
                }
                catch
                {
                    NativeLibrary.Free(library);
                    throw;
                }
            }
        }

        /// <summary>Resolves an upstream export required by the pinned public ABI.</summary>
        /// <param name="library">The engine module.</param>
        /// <param name="name">The export name.</param>
        /// <returns>The native function address.</returns>
        private static nint Required(nint library, string name)
        {
            if (!NativeLibrary.TryGetExport(library, name, out var address))
            {
                throw Fail(MissingExport, $"Missing Servo export {name} : {(OperatingSystem.IsWindows() ? "GetProcAddress failed" : "dlsym failed")}");
            }

            return address;
        }

        /// <summary>Resolves an optional engine extension without requiring its presence.</summary>
        /// <param name="library">The engine module.</param>
        /// <param name="name">The export name.</param>
        /// <returns>The function address, or zero when unavailable.</returns>
        private static nint Optional(nint library, string name) => NativeLibrary.TryGetExport(library, name, out var address) ? address : 0;
    }
}
