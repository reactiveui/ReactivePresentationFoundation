// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Opens local and network desktop media through the optional FFmpeg/audio Rust runtime.</summary>
/// <remarks>Register with MediaServices.Provider. No library or audio device is loaded by the constructor.</remarks>
public sealed class FFmpegMediaProvider : IMediaProvider, IAsyncDisposable
{
    /// <summary>The failure for sources the provider cannot open.</summary>
    private const string UnsupportedMessage = "The media provider supports absolute file, http and https URIs without credentials only.";

    /// <summary>Serializes source admission with provider disposal.</summary>
    private readonly MediaAdapterLock _gate = new();

    /// <summary>The lazily owned shared native-client actor.</summary>
    private readonly Lazy<FFmpegMediaActor> _actor = new(static () => new FFmpegMediaActor());

    /// <summary>Whether new sources must be rejected.</summary>
    private bool _disposed;

    /// <summary>Gets active native-client actor threads; no thread/library is created merely by reading this count.</summary>
    public int ActiveNativeClientThreads => _actor.IsValueCreated ? _actor.Value.ActiveThreads : 0;

    /// <summary>Cancels admitted sessions and awaits release of managed actor ownership.</summary>
    /// <remarks>Native decoder and audio workers retire asynchronously after their handles are invalidated.</remarks>
    /// <returns>Completion of managed actor/session cleanup.</returns>
    public ValueTask DisposeAsync()
    {
        FFmpegMediaActor? actor;
        lock (_gate)
        {
            _disposed = true;
            actor = _actor.IsValueCreated ? _actor.Value : null;
        }

        return actor?.DisposeAsync() ?? ValueTask.CompletedTask;
    }

    /// <inheritdoc/>
    public async ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        ValidateConfiguration(request);
        var path = ResolveSource(request.Source);
        FFmpegMediaSession session;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            session = new(_actor.Value, request, path, cancellationToken);
        }

        try
        {
            return await session.Start().ConfigureAwait(false);
        }
        catch
        {
            await session.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Validates immutable settings before actor admission.</summary>
    /// <param name="request">The requested finite source configuration.</param>
    private static void ValidateConfiguration(MediaOpenRequest request)
    {
        request.Budget.Validate();
        request.Mix.Validate();
        var valid = request.SourceGeneration != 0 && Enum.IsDefined(request.Transport) &&
            double.IsFinite(request.SpeedRatio) && request.SpeedRatio >= 0;
        if (valid)
        {
            return;
        }

        throw new ArgumentException("The media open configuration is invalid.", nameof(request));
    }

    /// <summary>Resolves the supported sources without disclosing credentials in failure diagnostics.</summary>
    /// <param name="source">The absolute source URI.</param>
    /// <returns>The absolute local file path, or the http or https address, copied by native opening.</returns>
    private static string ResolveSource(Uri source)
    {
        if (!source.IsAbsoluteUri || source.UserInfo.Length != 0)
        {
            throw new NotSupportedException(UnsupportedMessage);
        }

        return source.Scheme == Uri.UriSchemeHttp || source.Scheme == Uri.UriSchemeHttps ? source.AbsoluteUri : ResolveLocalPath(source);
    }

    /// <summary>Resolves a file URI to an absolute local path; UNC shares are accepted on Windows only.</summary>
    /// <param name="source">The absolute file URI.</param>
    /// <returns>The absolute local file path.</returns>
    private static string ResolveLocalPath(Uri source)
    {
        if (!source.IsFile || (source.Host.Length != 0 && !source.IsLoopback && !(OperatingSystem.IsWindows() && source.IsUnc)))
        {
            throw new NotSupportedException(UnsupportedMessage);
        }

        var path = source.LocalPath;
        if (path.Contains('\0', StringComparison.Ordinal) || !Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException("The media file path is not a valid absolute local path.", nameof(source));
        }

        return path;
    }
}
