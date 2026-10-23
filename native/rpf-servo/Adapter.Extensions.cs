// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RPF.Servo.Native;

/// <summary>Implements the native Servo adapter state.</summary>
internal static unsafe partial class Adapter
{
    /// <summary>Stores the ExtensionInvalidArgument value.</summary>
    private const int ExtensionInvalidArgument = -1;

    /// <summary>Stores the ExtensionBufferTooSmall value.</summary>
    private const int ExtensionBufferTooSmall = -7;

    /// <summary>Stores the InputModifierMask value.</summary>
    private const uint InputModifierMask = 15;

    /// <summary>Stores the HeaderBufferLimit value.</summary>
    private const nuint HeaderBufferLimit = 1024 * 1024;

    /// <summary>Stores the MaximumScriptRequests value.</summary>
    private const int MaximumScriptRequests = 64;

    /// <summary>Stores the ScriptRequestLimitStatus value.</summary>
    private const int ScriptRequestLimitStatus = -10;

    /// <summary>Stores the ScriptMaximumStatus value.</summary>
    private const int ScriptMaximumStatus = 3;

    /// <summary>Stores the ScriptMaximumKind value.</summary>
    private const uint ScriptMaximumKind = 4;

    /// <summary>Executes the SetFocus operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "focused">The focused argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_set_focus", CallConvs = [typeof(CallConvCdecl)])]
    private static int SetFocus(ulong handle, uint focused) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            if (focused > 1)
            {
                throw Fail(ExtensionInvalidArgument, "Invalid focus state");
            }

            var call = (delegate* unmanaged[Cdecl]<nint, uint, int>)Extension(s.Api.Focus, "rpf_servo_engine_focus");
            if (focused == 0 && s.Api.ClearText != 0)
            {
                EngineStatus(((delegate* unmanaged[Cdecl]<nint, int>)s.Api.ClearText)(s.View), "clear text input");
            }

            var result = call(s.View, focused);
            EngineStatus(result, "focus");
            return 0;
        });
    });

    /// <summary>Executes the Pointer operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "action">The action argument.</param>
    /// <param name = "button">The button argument.</param>
    /// <param name = "x">The x argument.</param>
    /// <param name = "y">The y argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_pointer", CallConvs = [typeof(CallConvCdecl)])]
    private static int Pointer(
        ulong handle,
        uint action,
        int button,
        double x,
        double y) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<nint, uint, int, double, double, int>)Extension(s.Api.Pointer, "rpf_servo_engine_pointer");
            var result = call(
                s.View,
                action,
                button,
                x,
                y);
            EngineStatus(result, "pointer");
            return 0;
        });
    });

    /// <summary>Executes the Wheel operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "x">The x argument.</param>
    /// <param name = "y">The y argument.</param>
    /// <param name = "dx">The dx argument.</param>
    /// <param name = "dy">The dy argument.</param>
    /// <param name = "mode">The mode argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_wheel", CallConvs = [typeof(CallConvCdecl)])]
    private static int Wheel(
        ulong handle,
        double x,
        double y,
        double dx,
        double dy,
        uint mode) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<nint, double, double, double, double, uint, int>)Extension(s.Api.Wheel, "rpf_servo_engine_wheel");
            var result = call(
                s.View,
                x,
                y,
                dx,
                dy,
                mode);
            EngineStatus(result, "wheel");
            return 0;
        });
    });

    /// <summary>Executes the Keyboard operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "packet">The packet argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_keyboard", CallConvs = [typeof(CallConvCdecl)])]
    private static int Keyboard(ulong handle, void* packet) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            if (packet is null)
            {
                throw Fail(ExtensionInvalidArgument, "Missing keyboard packet");
            }

            var call = (delegate* unmanaged[Cdecl]<nint, void*, int>)Extension(s.Api.Keyboard, "rpf_servo_engine_keyboard");
            var result = call(s.View, packet);
            EngineStatus(result, "keyboard");
            return 0;
        });
    });

    /// <summary>Executes the Composition operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "state">The state argument.</param>
    /// <param name = "text">The text argument.</param>
    /// <param name = "length">The length argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_composition", CallConvs = [typeof(CallConvCdecl)])]
    private static int Composition(
        ulong handle,
        uint state,
        byte* text,
        nuint length) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<nint, uint, byte*, nuint, int>)Extension(s.Api.Composition, "rpf_servo_engine_composition");
            var result = call(
                s.View,
                state,
                text,
                length);
            EngineStatus(result, "composition");
            return 0;
        });
    });

    /// <summary>Executes the PointerWithModifiers operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "action">The action argument.</param>
    /// <param name = "button">The button argument.</param>
    /// <param name = "x">The x argument.</param>
    /// <param name = "y">The y argument.</param>
    /// <param name = "modifiers">The modifiers argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_pointer_with_modifiers", CallConvs = [typeof(CallConvCdecl)])]
    private static int PointerWithModifiers(
        ulong handle,
        uint action,
        int button,
        double x,
        double y,
        uint modifiers) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            if ((modifiers & ~InputModifierMask) != 0)
            {
                throw Fail(ExtensionInvalidArgument, "Invalid pointer modifiers");
            }

            var call = (delegate* unmanaged[Cdecl]<nint, uint, int, double, double, uint, int>)Extension(s.Api.PointerWithModifiers, "rpf_servo_engine_pointer_with_modifiers");
            var result = call(
                s.View,
                action,
                button,
                x,
                y,
                modifiers);
            EngineStatus(result, "pointer");
            return 0;
        });
    });

    /// <summary>Executes the WheelWithModifiers operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "x">The x argument.</param>
    /// <param name = "y">The y argument.</param>
    /// <param name = "dx">The dx argument.</param>
    /// <param name = "dy">The dy argument.</param>
    /// <param name = "mode">The mode argument.</param>
    /// <param name = "modifiers">The modifiers argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_wheel_with_modifiers", CallConvs = [typeof(CallConvCdecl)])]
    private static int WheelWithModifiers(
        ulong handle,
        double x,
        double y,
        double dx,
        double dy,
        uint mode,
        uint modifiers) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            if ((modifiers & ~InputModifierMask) != 0)
            {
                throw Fail(ExtensionInvalidArgument, "Invalid wheel modifiers");
            }

            var call = (delegate* unmanaged[Cdecl]<nint, double, double, double, double, uint, uint, int>)Extension(s.Api.WheelWithModifiers, "rpf_servo_engine_wheel_with_modifiers");
            var result = call(
                s.View,
                x,
                y,
                dx,
                dy,
                mode,
                modifiers);
            EngineStatus(result, "wheel");
            return 0;
        });
    });

    /// <summary>Executes the ExternalKeyboard operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "packet">The packet argument.</param>
    /// <param name = "stroke">The stroke argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_external_keyboard", CallConvs = [typeof(CallConvCdecl)])]
    private static int ExternalKeyboard(ulong handle, void* packet, ulong stroke) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<nint, void*, ulong, int>)Extension(s.Api.ExternalKeyboard, "rpf_servo_engine_external_keyboard");
            var result = call(s.View, packet, stroke);
            EngineStatus(result, "external keyboard");
            return 0;
        });
    });

    /// <summary>Executes the CommitText operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "stroke">The stroke argument.</param>
    /// <param name = "text">The text argument.</param>
    /// <param name = "length">The length argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_commit_text", CallConvs = [typeof(CallConvCdecl)])]
    private static int CommitText(
        ulong handle,
        ulong stroke,
        byte* text,
        nuint length) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<nint, ulong, byte*, nuint, int>)Extension(s.Api.TextCommit, "rpf_servo_engine_commit_text");
            var result = call(
                s.View,
                stroke,
                text,
                length);
            EngineStatus(result, "committed text");
            return 0;
        });
    });

    /// <summary>Executes the ClearText operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_clear_text", CallConvs = [typeof(CallConvCdecl)])]
    private static int ClearText(ulong handle) => Boundary(() =>
    {
        return WithSession(
            handle,
            static s =>
        {
            var call = (delegate* unmanaged[Cdecl]<nint, int>)Extension(s.Api.ClearText, "rpf_servo_engine_clear_text");
            var result = call(s.View);
            EngineStatus(result, "clear text");
            return 0;
        });
    });

    /// <summary>Executes the DialogEnable operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "enabled">The enabled argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_dialog_enable", CallConvs = [typeof(CallConvCdecl)])]
    private static int DialogEnable(ulong handle, uint enabled) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            if (enabled > 1)
            {
                throw Fail(ExtensionInvalidArgument, "Invalid dialog policy");
            }

            var call = (delegate* unmanaged[Cdecl]<ulong, uint, int>)Extension(s.Api.DialogEnable, "rpf_servo_engine_dialog_enable");
            _ = Extension(s.Api.DialogNext, "rpf_servo_engine_dialog_next");
            _ = Extension(s.Api.DialogRespond, "rpf_servo_engine_dialog_respond");
            var result = call(handle, enabled);
            EngineStatus(result, "dialog policy");
            return 0;
        });
    });

    /// <summary>Executes the DialogNext operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "request">The request argument.</param>
    /// <param name = "buffer">The buffer argument.</param>
    /// <param name = "capacity">The capacity argument.</param>
    /// <param name = "required">The required argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_dialog_next", CallConvs = [typeof(CallConvCdecl)])]
    private static int DialogNext(
        ulong handle,
        ulong* request,
        byte* buffer,
        nuint capacity,
        nuint* required) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<ulong, ulong*, byte*, nuint, nuint*, int>)Extension(s.Api.DialogNext, "rpf_servo_engine_dialog_next");
            var result = call(
                handle,
                request,
                buffer,
                capacity,
                required);
            if (result == ExtensionBufferTooSmall)
            {
                return ExtensionBufferTooSmall;
            }

            EngineStatus(result, "read dialog");
            return result;
        });
    });

    /// <summary>Executes the DialogRespond operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "request">The request argument.</param>
    /// <param name = "accepted">The accepted argument.</param>
    /// <param name = "text">The text argument.</param>
    /// <param name = "length">The length argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_dialog_respond", CallConvs = [typeof(CallConvCdecl)])]
    private static int DialogRespond(
        ulong handle,
        ulong request,
        uint accepted,
        byte* text,
        nuint length) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<ulong, ulong, uint, byte*, nuint, int>)Extension(s.Api.DialogRespond, "rpf_servo_engine_dialog_respond");
            var result = call(
                handle,
                request,
                accepted,
                text,
                length);
            EngineStatus(result, "respond dialog");
            return 0;
        });
    });

    /// <summary>Executes the NavigationNext operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "kind">The kind argument.</param>
    /// <param name = "id">The id argument.</param>
    /// <param name = "buffer">The buffer argument.</param>
    /// <param name = "capacity">The capacity argument.</param>
    /// <param name = "required">The required argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_navigation_next", CallConvs = [typeof(CallConvCdecl)])]
    private static int NavigationNext(
        ulong handle,
        uint* kind,
        ulong* id,
        byte* buffer,
        nuint capacity,
        nuint* required) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<ulong, uint*, ulong*, byte*, nuint, nuint*, int>)Extension(s.Api.NavigationNext, "rpf_servo_engine_navigation_next");
            var result = call(
                handle,
                kind,
                id,
                buffer,
                capacity,
                required);
            EngineStatus(result, "navigation event");
            return 0;
        });
    });

    /// <summary>Executes the NavigationRespond operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "id">The id argument.</param>
    /// <param name = "allow">The allow argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_navigation_respond", CallConvs = [typeof(CallConvCdecl)])]
    private static int NavigationRespond(ulong handle, ulong id, uint allow) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<ulong, ulong, uint, int>)Extension(s.Api.NavigationRespond, "rpf_servo_engine_navigation_respond");
            var result = call(handle, id, allow);
            EngineStatus(result, "navigation response");
            return 0;
        });
    });

    /// <summary>Executes the NavigationEnable operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_navigation_enable", CallConvs = [typeof(CallConvCdecl)])]
    private static int NavigationEnable(ulong handle) => Boundary(() =>
    {
        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<ulong, int>)Extension(s.Api.NavigationEnable, "rpf_servo_engine_navigation_enable");
            var result = call(handle);
            EngineStatus(result, "navigation policy enable");
            return 0;
        });
    });

    /// <summary>Executes the PopupEnable operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <param name = "enabled">The enabled argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_popup_enable", CallConvs = [typeof(CallConvCdecl)])]
    private static int PopupEnable(ulong handle, uint enabled) => Boundary(() =>
    {
        if (enabled > 1)
        {
            throw Fail(ExtensionInvalidArgument, "Invalid popup policy");
        }

        return WithSession(
            handle,
            s =>
        {
            var call = (delegate* unmanaged[Cdecl]<ulong, uint, int>)Extension(s.Api.PopupEnable, "rpf_servo_engine_popup_enable");
            _ = Extension(s.Api.PopupTake, "rpf_servo_engine_popup_take");
            _ = Extension(s.Api.IsClosed, "rpf_servo_engine_is_closed");
            var result = call(handle, enabled);
            EngineStatus(result, "popup policy");
            return 0;
        });
    });

    /// <summary>Executes the IsClosed operation.</summary>
    /// <param name = "handle">The handle argument.</param>
    /// <returns>The native operation status.</returns>
    [UnmanagedCallersOnly(EntryPoint = "rpf_servo_is_closed", CallConvs = [typeof(CallConvCdecl)])]
    private static int IsClosed(ulong handle) => Boundary(() => WithSessionAny(
        handle,
        static s =>
    {
        _ = Extension(s.Api.IsClosed, "rpf_servo_engine_is_closed");
        return RefreshClosed(s) ? 1 : 0;
    }));
}
