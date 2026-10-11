// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <content>Provides managed access to the optional native navigation and resize operations.</content>
public sealed partial class ServoBrowserSession
{
    /// <summary>The native history flag for a back entry.</summary>
    private const uint BackHistoryFlag = 1;

    /// <summary>The native history flag for a forward entry.</summary>
    private const uint ForwardHistoryFlag = 2;

    /// <summary>Gets whether the engine currently has a back history entry.</summary>
    /// <exception cref="InvalidOperationException">The session is being pumped or the engine reports an invalid history flag value.</exception>
    public bool CanGoBack => (GetHistoryFlags() & BackHistoryFlag) != 0;

    /// <summary>Gets whether the engine currently has a forward history entry.</summary>
    /// <exception cref="InvalidOperationException">The session is being pumped or the engine reports an invalid history flag value.</exception>
    public bool CanGoForward => (GetHistoryFlags() & ForwardHistoryFlag) != 0;

    /// <summary>Gets the current absolute URI reported by the engine.</summary>
    /// <returns>The engine's current URI, or <see langword="null"/> when it has none.</returns>
    /// <exception cref="InvalidDataException">The native URL is too large, is not strict UTF-8, or is not an absolute URI.</exception>
    public Uri? CurrentUri
    {
        get
        {
            VerifyAvailable();
            var bytes = ReadCurrentUriBytes(_handle);
            return bytes is null ? null : DecodeCurrentUri(bytes);
        }
    }

    /// <summary>Releases all Servo runtimes owned by the current thread after every view closes.</summary>
    /// <remarks>The engine cannot be restarted after this final shutdown because its process-global options are initialized once.</remarks>
    /// <exception cref="InvalidOperationException">A live view prevents shutdown.</exception>
    public static void ShutdownCurrentThreadRuntime() => ThrowIfFailed(NativeMethods.ShutdownThread());

    /// <summary>Resizes the engine viewport with a device scale of one.</summary>
    /// <param name="width">The physical pixel width.</param>
    /// <param name="height">The physical pixel height.</param>
    public void Resize(int width, int height) => Resize(width, height, 1);

    /// <summary>Resizes the engine viewport in physical pixels.</summary>
    /// <param name="width">The viewport width, between 1 and 4096 pixels.</param>
    /// <param name="height">The viewport height, between 1 and 4096 pixels.</param>
    /// <param name="deviceScale">The finite, positive device scale factor.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension or device scale is invalid.</exception>
    /// <exception cref="InvalidOperationException">The session is being pumped or the native resize failed.</exception>
    public void Resize(int width, int height, double deviceScale)
    {
        VerifyAvailable();
        ValidateDimension(width, nameof(width));
        ValidateDimension(height, nameof(height));
        var nativeScale = (float)deviceScale;
        if (!double.IsFinite(deviceScale) || deviceScale <= 0 || !float.IsFinite(nativeScale) || nativeScale <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deviceScale), "The device scale must be finite and positive at native precision.");
        }

        ThrowIfFailed(NativeMethods.Resize(_handle, (uint)width, (uint)height, nativeScale));
    }

    /// <summary>Navigates to the previous engine history entry.</summary>
    /// <exception cref="InvalidOperationException">The session is being pumped or the engine cannot traverse backward.</exception>
    public void GoBack()
    {
        VerifyAvailable();
        ThrowIfFailed(NativeMethods.Traverse(_handle, -1));
        InvalidateScripts();
    }

    /// <summary>Navigates to the next engine history entry.</summary>
    /// <exception cref="InvalidOperationException">The session is being pumped or the engine cannot traverse forward.</exception>
    public void GoForward()
    {
        VerifyAvailable();
        ThrowIfFailed(NativeMethods.Traverse(_handle, 1));
        InvalidateScripts();
    }

    /// <summary>Reloads the current engine document using its parameterless reload operation.</summary>
    /// <exception cref="InvalidOperationException">The session is being pumped or the engine reload failed.</exception>
    public void Reload()
    {
        VerifyAvailable();
        ThrowIfFailed(NativeMethods.Reload(_handle));
        InvalidateScripts();
    }

    /// <summary>Copies the current engine URI bytes.</summary>
    /// <param name="handle">The owner-thread session handle.</param>
    /// <returns>The UTF-8 bytes, or null before an engine URI exists.</returns>
    private static unsafe byte[]? ReadCurrentUriBytes(ulong handle)
    {
        var result = NativeMethods.CurrentUrl(handle, null, 0, out var required);
        ThrowIfFailed(result);
        if (required == 0)
        {
            return null;
        }

        if (required > MaximumErrorBytes)
        {
            throw new InvalidDataException("The native current URL exceeds the allowed size.");
        }

        var bytes = new byte[(int)required];
        fixed (byte* pointer = bytes)
        {
            result = NativeMethods.CurrentUrl(handle, pointer, required, out var written);
            ThrowIfFailed(result);
            if (written != required)
            {
                throw new InvalidDataException("The native current URL changed while it was being copied.");
            }
        }

        return bytes;
    }

    /// <summary>Decodes an absolute engine URI using strict UTF-8.</summary>
    /// <param name="bytes">The copied URI bytes.</param>
    /// <returns>The absolute URI.</returns>
    private static Uri DecodeCurrentUri(byte[] bytes)
    {
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException("The native current URL is not valid UTF-8.", exception);
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri))
        {
            throw new InvalidDataException("The native current URL is not an absolute URI.");
        }

        return uri;
    }

    /// <summary>Reads and validates the engine's current history flags.</summary>
    /// <returns>The supported back and forward flags.</returns>
    private uint GetHistoryFlags()
    {
        VerifyAvailable();
        ThrowIfFailed(NativeMethods.HistoryFlags(_handle, out var flags));
        if (flags > (BackHistoryFlag | ForwardHistoryFlag))
        {
            throw new InvalidDataException("The native adapter returned unknown history flags.");
        }

        return flags;
    }
}
