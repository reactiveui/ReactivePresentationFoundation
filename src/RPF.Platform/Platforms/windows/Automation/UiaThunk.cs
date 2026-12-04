// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The common parts of the native methods of the provider interfaces.</summary>
/// <remarks>It finds the target, runs the call on the thread of the provider, writes the result and turns exceptions into an <c>HRESULT</c>, so no exception crosses the native boundary.</remarks>
internal static unsafe class UiaThunk
{
    /// <summary>Gets the <c>HRESULT</c> for a failure.</summary>
    /// <param name="error">The failure.</param>
    /// <returns>The <c>HRESULT</c> that UI Automation reports to the client.</returns>
    internal static int HResultOf(Exception error) => error switch
    {
        ElementNotAvailableException => UiaConstants.ElementNotAvailable,
        ElementNotEnabledException => UiaConstants.ElementNotEnabled,
        NotSupportedException => UiaConstants.NotSupported,
        InvalidOperationException => UiaConstants.InvalidOperation,
        ArgumentException => OleConstants.InvalidArgument,
        _ => UiaConstants.Failed,
    };

    /// <summary>Copies a string that native code passes by pointer.</summary>
    /// <param name="text">The characters, ending with a null character, or null.</param>
    /// <returns>The string; a null pointer gives an empty string.</returns>
    internal static string ReadString(char* text) => text is null ? string.Empty : new string(text);

    /// <summary>Runs a method without result on the thread of the provider.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="work">The work.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call<T>(nint self, Action<T> work)
        where T : class, IUiaTarget
    {
        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            _ = target.Bridge.Thread.Invoke((target, work), static state =>
            {
                state.work(state.target);
                return true;
            });
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }

    /// <summary>Runs a method with one argument and no result on the thread of the provider.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <typeparam name="TArgument">The type of the argument.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="work">The work.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call<T, TArgument>(nint self, TArgument argument, Action<T, TArgument> work)
        where T : class, IUiaTarget
    {
        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            _ = target.Bridge.Thread.Invoke((target, argument, work), static state =>
            {
                state.work(state.target, state.argument);
                return true;
            });
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }

    /// <summary>Reads a number on the thread of the provider.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <typeparam name="TValue">The type of the number.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the number.</param>
    /// <param name="read">Reads the number.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Get<T, TValue>(nint self, TValue* result, Func<T, TValue> read)
        where T : class, IUiaTarget
        where TValue : unmanaged
    {
        if (result is null)
        {
            return OleConstants.InvalidPointer;
        }

        *result = default;
        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            *result = target.Bridge.Thread.Invoke((target, read), static state => state.read(state.target));
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }

    /// <summary>Reads a number with one argument on the thread of the provider.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <typeparam name="TArgument">The type of the argument.</typeparam>
    /// <typeparam name="TValue">The type of the number.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="result">Receives the number.</param>
    /// <param name="read">Reads the number.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetWith<T, TArgument, TValue>(nint self, TArgument argument, TValue* result, Func<T, TArgument, TValue> read)
        where T : class, IUiaTarget
        where TValue : unmanaged
    {
        if (result is null)
        {
            return OleConstants.InvalidPointer;
        }

        *result = default;
        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            *result = target.Bridge.Thread.Invoke((target, argument, read), static state => state.read(state.target, state.argument));
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }

    /// <summary>Reads a flag on the thread of the provider.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives one for true and zero for false.</param>
    /// <param name="read">Reads the flag.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetBool<T>(nint self, int* result, Func<T, bool> read)
        where T : class, IUiaTarget
    {
        if (result is null)
        {
            return OleConstants.InvalidPointer;
        }

        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            *result = target.Bridge.Thread.Invoke((target, read), static state => state.read(state.target)) ? 1 : 0;
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }

    /// <summary>Reads a flag with one argument on the thread of the provider.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <typeparam name="TArgument">The type of the argument.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="result">Receives one for true and zero for false.</param>
    /// <param name="read">Reads the flag.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetBool<T, TArgument>(nint self, TArgument argument, int* result, Func<T, TArgument, bool> read)
        where T : class, IUiaTarget
    {
        if (result is null)
        {
            return OleConstants.InvalidPointer;
        }

        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            *result = target.Bridge.Thread.Invoke((target, argument, read), static state => state.read(state.target, state.argument)) ? 1 : 0;
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }

    /// <summary>Reads a string on the thread of the provider.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the <c>BSTR</c>, which the caller frees.</param>
    /// <param name="read">Reads the string.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetString<T>(nint self, nint* result, Func<T, string?> read)
        where T : class, IUiaTarget
    {
        if (result is null)
        {
            return OleConstants.InvalidPointer;
        }

        *result = 0;
        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            var text = target.Bridge.Thread.Invoke((target, read), static state => state.read(state.target));
            *result = text is null ? 0 : target.Bridge.Services.AllocateString(text);
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }

    /// <summary>Reads a provider on the thread of the provider and hands out its native interface.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the <c>IRawElementProviderSimple</c> pointer, which the caller releases.</param>
    /// <param name="read">Reads the provider.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetElement<T>(nint self, nint* result, Func<T, IRawElementProviderSimple?> read)
        where T : class, IUiaTarget
    {
        if (result is null)
        {
            return OleConstants.InvalidPointer;
        }

        *result = 0;
        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            var element = target.Bridge.Thread.Invoke((target, read), static state => state.read(state.target));
            *result = target.Bridge.Pointer(element, UiaElementVtables.SimpleIid);
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }

    /// <summary>Reads a provider with one argument on the thread of the provider and hands out its native interface.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <typeparam name="TArgument">The type of the argument.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="argument">The argument.</param>
    /// <param name="result">Receives the <c>IRawElementProviderSimple</c> pointer, which the caller releases.</param>
    /// <param name="read">Reads the provider.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetElement<T, TArgument>(nint self, TArgument argument, nint* result, Func<T, TArgument, IRawElementProviderSimple?> read)
        where T : class, IUiaTarget
    {
        if (result is null)
        {
            return OleConstants.InvalidPointer;
        }

        *result = 0;
        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            var element = target.Bridge.Thread.Invoke((target, argument, read), static state => state.read(state.target, state.argument));
            *result = target.Bridge.Pointer(element, UiaElementVtables.SimpleIid);
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }

    /// <summary>Reads an array of providers on the thread of the provider and hands out a <c>SAFEARRAY</c> of their native interfaces.</summary>
    /// <typeparam name="T">The type of the target.</typeparam>
    /// <param name="self">The interface pointer.</param>
    /// <param name="result">Receives the array, which the caller frees, or zero for no providers.</param>
    /// <param name="read">Reads the providers.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetElements<T>(nint self, nint* result, Func<T, IRawElementProviderSimple[]?> read)
        where T : class, IUiaTarget
    {
        if (result is null)
        {
            return OleConstants.InvalidPointer;
        }

        *result = 0;
        try
        {
            if (UiaComObject.Resolve<T>(self) is not { } target)
            {
                return OleConstants.InvalidPointer;
            }

            var elements = target.Bridge.Thread.Invoke((target, read), static state => state.read(state.target));
            *result = target.Bridge.ElementArray(elements);
            return OleConstants.Ok;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return HResultOf(error);
        }
    }
}
