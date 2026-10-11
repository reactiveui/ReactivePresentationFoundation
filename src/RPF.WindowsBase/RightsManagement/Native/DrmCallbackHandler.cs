// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/CallbackHandler.cs.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>Receives the status callbacks of one asynchronous AD RMS operation and lets the calling thread wait for its end.</summary>
internal sealed class DrmCallbackHandler : IDisposable
{
    /// <summary>Signals the end of the current operation to the waiting thread.</summary>
    private readonly AutoResetEvent _resetEvent = new(false);

    /// <summary>The text that the service attached to the end of the operation, such as the issued certificate.</summary>
    private string? _callbackData;

    /// <summary>The result code that the service reported at the end of the operation.</summary>
    private int _hr;

    /// <summary>The exception raised while reading the end of the operation, rethrown on the waiting thread.</summary>
    private Exception? _exception;

    /// <summary>Gets the address of the callback to hand to the client library. The client passes back the context from <see cref="CreateContext"/>.</summary>
    internal static unsafe delegate* unmanaged[Stdcall]<uint, int, nint, nint, int> CallbackPointer => &Callback;

    /// <summary>Gets the text that the service attached to the end of the last operation.</summary>
    internal string? CallbackData => _callbackData;

    /// <summary>Releases the wait event and unblocks a waiting thread.</summary>
    public void Dispose()
    {
        _ = _resetEvent.Set();
        _resetEvent.Dispose();
    }

    /// <summary>Creates the context value that identifies a handler in the callbacks of an operation.</summary>
    /// <param name="handler">The handler that receives the callbacks.</param>
    /// <returns>A weak handle value to pass as the context. Free it with <see cref="FreeContext"/> after the operation ended.</returns>
    internal static nint CreateContext(DrmCallbackHandler handler) => GCHandle.ToIntPtr(GCHandle.Alloc(handler));

    /// <summary>Releases a context created by <see cref="CreateContext"/>.</summary>
    /// <param name="context">The context value.</param>
    internal static void FreeContext(nint context)
    {
        if (context != IntPtr.Zero)
        {
            GCHandle.FromIntPtr(context).Free();
        }
    }

    /// <summary>Blocks until the operation ended, then throws the failure that it reported.</summary>
    /// <exception cref="RightsManagementException">The operation failed.</exception>
    internal void WaitForCompletion()
    {
        _ = _resetEvent.WaitOne();
        if (_exception is not null)
        {
            throw _exception;
        }

        DrmErrors.ThrowOnErrorCode(_hr);
    }

    /// <summary>Handles one status message from the client library, on a thread that the library owns.</summary>
    /// <param name="status">The kind of operation that reports.</param>
    /// <param name="hr">The result code, or <c>S_DRM_COMPLETED</c> at the end of a successful operation.</param>
    /// <param name="parameter">A pointer to a UTF-16 string with the result, or zero.</param>
    /// <param name="context">The context that the operation was started with.</param>
    /// <returns>Zero, which tells the library to go on.</returns>
    internal int OnStatus(uint status, int hr, nint parameter, nint context)
    {
        _ = status;
        _ = context;
        if (hr != DrmConstants.CompletedStatus && hr >= 0)
        {
            return 0;
        }

        _exception = null;
        try
        {
            _hr = hr;
            if (parameter != IntPtr.Zero)
            {
                _callbackData = Marshal.PtrToStringUni(parameter);
            }
        }
        catch (Exception exception)
        {
            // The library owns this thread, so the failure is kept and rethrown by WaitForCompletion on the calling thread.
            _exception = exception;
        }
        finally
        {
            _ = _resetEvent.Set();
        }

        return 0;
    }

    /// <summary>The function that the client library calls. It routes the message to the handler named by the context.</summary>
    /// <param name="status">The kind of operation that reports.</param>
    /// <param name="hr">The result code.</param>
    /// <param name="parameter">A pointer to a UTF-16 string, or zero.</param>
    /// <param name="context">The context that the operation was started with.</param>
    /// <returns>Zero.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Callback(uint status, int hr, nint parameter, nint context) =>
        context != IntPtr.Zero && GCHandle.FromIntPtr(context).Target is DrmCallbackHandler handler ? handler.OnStatus(status, hr, parameter, context) : 0;
}
