// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares delayed bitmap creation with WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BitmapImageDelayContractTests
{
    /// <summary>A two-pixel red BMP.</summary>
    private const string Bmp = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";

    /// <summary>Local files are not opened until a bitmap property needs pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingLocalFileCanAppearBeforeFirstPixelAccess()
    {
        const int ExpectedWidth = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        string path = Path.Combine(Path.GetTempPath(), $"rpf-delayed-{Guid.NewGuid():N}.bmp");
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new(path);
        image.CreateOptions = BitmapCreateOptions.DelayCreation;
        image.EndInit();
        bool isDownloading = image.IsDownloading;
        bool canFreeze = image.CanFreeze;
        try
        {
            WriteBitmap(path);
            int width = image.PixelWidth;
            await Assert.That(isDownloading).IsFalse();
            await Assert.That(canFreeze).IsTrue();
            await Assert.That(width).IsEqualTo(ExpectedWidth);
        }
        finally
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // WPF may retain an image stream until finalization.
            }
        }
    }

    /// <summary>A stream is not read until a bitmap property needs its pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamIsReadOnFirstPixelAccess()
    {
        const int ExpectedWidth = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new TrackedStream(Convert.FromBase64String(Bmp));
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.CreateOptions = BitmapCreateOptions.DelayCreation;
        image.EndInit();
        int initialReads = stream.ReadCount;
        bool isDownloading = image.IsDownloading;
        int width = image.PixelWidth;
        int finalReads = stream.ReadCount;
        await Assert.That(initialReads).IsEqualTo(0);
        await Assert.That(isDownloading).IsFalse();
        await Assert.That(width).IsEqualTo(ExpectedWidth);
        await Assert.That(finalReads > 0).IsTrue();
    }

    /// <summary>Freezing a delayed source does not force a stream read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenStreamRemainsDelayedUntilPixelAccess()
    {
        const int ExpectedWidth = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var stream = new TrackedStream(Convert.FromBase64String(Bmp));
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.CreateOptions = BitmapCreateOptions.DelayCreation;
        image.EndInit();
        image.Freeze();
        int readsAfterFreeze = stream.ReadCount;
        int width = image.PixelWidth;
        int finalReads = stream.ReadCount;
        await Assert.That(readsAfterFreeze).IsEqualTo(0);
        await Assert.That(image.IsFrozen).IsTrue();
        await Assert.That(width).IsEqualTo(ExpectedWidth);
        await Assert.That(finalReads > 0).IsTrue();
    }

    /// <summary>A frozen delayed file can be materialized on another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenLocalImageLoadsOnAnotherThread()
    {
        const int ExpectedWidth = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        string path = Path.Combine(Path.GetTempPath(), $"rpf-delayed-thread-{Guid.NewGuid():N}.bmp");
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new(path);
        image.CreateOptions = BitmapCreateOptions.DelayCreation;
        image.EndInit();
        image.Freeze();
        try
        {
            await File.WriteAllBytesAsync(path, Convert.FromBase64String(Bmp));
            var completion = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try
                {
                    completion.SetResult(image.PixelWidth);
                }
                catch (Exception exception)
                {
                    completion.SetException(exception);
                }
            });
#if WPF_ORACLE
            thread.SetApartmentState(ApartmentState.STA);
#endif
            thread.Start();
            int width = await completion.Task;
            await Assert.That(width).IsEqualTo(ExpectedWidth);
            await Assert.That(image.IsFrozen).IsTrue();
        }
        finally
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // WPF may retain an image stream until finalization.
            }
        }
    }

    /// <summary>A failed file read remains delayed and can be retried.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedLocalCreationCanBeRetried()
    {
        const int ExpectedWidth = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        string path = Path.Combine(Path.GetTempPath(), $"rpf-delayed-retry-{Guid.NewGuid():N}.bmp");
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new(path);
        image.CreateOptions = BitmapCreateOptions.DelayCreation;
        image.EndInit();
        try
        {
            Exception? failure = null;
            try
            {
                _ = image.PixelWidth;
            }
            catch (FileNotFoundException exception)
            {
                failure = exception;
            }

            WriteBitmap(path);
            int width = image.PixelWidth;
            await Assert.That(failure).IsTypeOf<FileNotFoundException>();
            await Assert.That(width).IsEqualTo(ExpectedWidth);
        }
        finally
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // WPF may retain an image stream until finalization.
            }
        }
    }

    /// <summary>HTTP download starts only after bitmap access and completes without a Changed event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HttpStartsOnPixelAccessAndCompletesWithoutChanged()
    {
        const int ExpectedWidth = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var server = new DelayedImageServer();
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = server.Uri;
        image.CreateOptions = BitmapCreateOptions.DelayCreation;
        image.EndInit();
        bool beforeAccess = image.IsDownloading;
        PumpForRequestObservation();
        int requestsBeforeAccess = server.RequestCount;
        int placeholderWidth = image.PixelWidth;
        bool afterAccess = image.IsDownloading;
        bool changed = false;
        bool changedAtCompletion = false;
        bool completed = false;
        Exception? error = null;
        var frame = new DispatcherFrame();
        image.Changed += (_, _) => changed = true;
        image.DownloadCompleted += (_, _) =>
        {
            changedAtCompletion = changed;
            completed = true;
            frame.Continue = false;
        };
        image.DownloadFailed += (_, args) =>
        {
            error = args.ErrorException;
            frame.Continue = false;
        };
        server.Release();
        PumpUntilCompleted(frame);
        bool afterCompletion = image.IsDownloading;
        int finalWidth = image.PixelWidth;
        await Assert.That(beforeAccess).IsFalse();
        await Assert.That(requestsBeforeAccess).IsEqualTo(0);
        await Assert.That(placeholderWidth).IsEqualTo(1);
        await Assert.That(afterAccess).IsTrue();
        await Assert.That(completed).IsTrue();
        await Assert.That(error).IsNull();
        await Assert.That(changedAtCompletion).IsFalse();
        await Assert.That(afterCompletion).IsFalse();
        await Assert.That(finalWidth).IsEqualTo(ExpectedWidth);
    }

    /// <summary>A frozen delayed HTTP bitmap starts downloading on first pixel access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenHttpStartsOnPixelAccess()
    {
        const int ExpectedWidth = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var server = new DelayedImageServer();
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = server.Uri;
        image.CreateOptions = BitmapCreateOptions.DelayCreation;
        image.EndInit();
        var frame = new DispatcherFrame();
        bool completed = false;
        Exception? error = null;
        image.DownloadCompleted += (_, _) =>
        {
            completed = true;
            frame.Continue = false;
        };
        image.DownloadFailed += (_, args) =>
        {
            error = args.ErrorException;
            frame.Continue = false;
        };
        image.Freeze();
        bool beforeAccess = image.IsDownloading;
        PumpForRequestObservation();
        int requestsBeforeAccess = server.RequestCount;
        int placeholderWidth = image.PixelWidth;
        bool afterAccess = image.IsDownloading;
        server.Release();
        PumpUntilCompleted(frame);
        bool afterCompletion = image.IsDownloading;
        int width = image.PixelWidth;
        await Assert.That(image.IsFrozen).IsTrue();
        await Assert.That(beforeAccess).IsFalse();
        await Assert.That(requestsBeforeAccess).IsEqualTo(0);
        await Assert.That(placeholderWidth).IsEqualTo(1);
        await Assert.That(afterAccess).IsTrue();
        await Assert.That(completed).IsTrue();
        await Assert.That(error).IsNull();
        await Assert.That(afterCompletion).IsFalse();
        await Assert.That(width).IsEqualTo(ExpectedWidth);
    }

    /// <summary>A frozen bitmap with a pending download rejects cloning from another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenPendingHttpCloneFromAnotherThreadIsRejected()
    {
        const int ExpectedWidth = 2;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        await using var server = new DelayedImageServer();
        var source = new BitmapImage();
        source.BeginInit();
        source.UriSource = server.Uri;
        source.CreateOptions = BitmapCreateOptions.DelayCreation;
        source.EndInit();
        int sourceOwner = Environment.CurrentManagedThreadId;
        int eventThread = 0;
        bool completed = false;
        var doneFrame = new DispatcherFrame();
        source.DownloadCompleted += (_, _) =>
        {
            eventThread = Environment.CurrentManagedThreadId;
            completed = true;
            doneFrame.Continue = false;
        };
        source.Freeze();
        int sourcePlaceholder = source.PixelWidth;
        var attempt = new CloneAttempt(source);
        attempt.Start();
        attempt.Wait();
        server.Release();
        PumpUntilCompleted(doneFrame);
        int sourceWidth = source.PixelWidth;
        await Assert.That(attempt.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(sourcePlaceholder).IsEqualTo(1);
        await Assert.That(completed).IsTrue();
        await Assert.That(eventThread).IsEqualTo(sourceOwner);
        await Assert.That(sourceWidth).IsEqualTo(ExpectedWidth);
    }

    /// <summary>Creates a bitmap without changing the caller's dispatcher thread.</summary>
    /// <param name="path">The output path.</param>
    private static void WriteBitmap(string path) => File.WriteAllBytes(path, Convert.FromBase64String(Bmp));

    /// <summary>Pumps briefly to let an incorrectly eager request reach the listener.</summary>
    private static void PumpForRequestObservation()
    {
        const int ObservationMilliseconds = 250;
        var frame = new DispatcherFrame();
        var dispatcher = Dispatcher.CurrentDispatcher;
        _ = Task.Run(async () =>
        {
            await Task.Delay(ObservationMilliseconds);
            _ = dispatcher.BeginInvoke(() => frame.Continue = false);
        });
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Pumps until completion, bounded by a timeout.</summary>
    /// <param name="frame">The frame stopped by a bitmap notification.</param>
    private static void PumpUntilCompleted(DispatcherFrame frame)
    {
        const int TimeoutSeconds = 10;
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var cancellation = new CancellationTokenSource();
        CancellationToken token = cancellation.Token;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(TimeoutSeconds), token);
                _ = dispatcher.BeginInvoke(() => frame.Continue = false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
        });
        Dispatcher.PushFrame(frame);
        cancellation.Cancel();
    }

    /// <summary>Attempts to clone a frozen pending bitmap on another thread.</summary>
    private sealed class CloneAttempt
    {
        /// <summary>The source bitmap.</summary>
        private readonly BitmapImage _source;

        /// <summary>The source owner dispatcher.</summary>
        private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

        /// <summary>The frame used to wait for the attempt.</summary>
        private readonly DispatcherFrame _frame = new();

        /// <summary>Initializes a new instance of the <see cref="CloneAttempt"/> class.</summary>
        /// <param name="source">The bitmap to clone.</param>
        internal CloneAttempt(BitmapImage source) => _source = source;

        /// <summary>Gets the exception thrown on the worker thread.</summary>
        internal Exception? Error { get; private set; }

        /// <summary>Starts the worker thread.</summary>
        internal void Start()
        {
            var thread = new Thread(Run);
#if WPF_ORACLE
            thread.SetApartmentState(ApartmentState.STA);
#endif
            thread.Start();
        }

        /// <summary>Waits for the worker result.</summary>
        internal void Wait() => PumpUntilCompleted(_frame);

        /// <summary>Attempts to clone and reports the result to the owner dispatcher.</summary>
        private void Run()
        {
            try
            {
                _ = _source.Clone();
            }
            catch (Exception exception)
            {
                Error = exception;
            }
            finally
            {
                _ = _dispatcher.BeginInvoke(() => _frame.Continue = false);
            }
        }
    }

    /// <summary>A stream that records reads without exposing its underlying buffer.</summary>
    /// <param name="bytes">The image data.</param>
    private sealed class TrackedStream(byte[] bytes) : Stream
    {
        /// <summary>The underlying stream.</summary>
        private readonly MemoryStream _inner = new(bytes);

        /// <inheritdoc/>
        public override bool CanRead => _inner.CanRead;

        /// <inheritdoc/>
        public override bool CanSeek => _inner.CanSeek;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override long Length => _inner.Length;

        /// <inheritdoc/>
        public override long Position { get => _inner.Position; set => _inner.Position = value; }

        /// <summary>Gets the number of read operations.</summary>
        internal int ReadCount { get; private set; }

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            ReadCount++;
            return _inner.Read(buffer, offset, count);
        }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);

        /// <inheritdoc/>
        public override void Flush() => _inner.Flush();

        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>A local HTTP server that waits until its response is released.</summary>
    private sealed class DelayedImageServer : IAsyncDisposable
    {
        /// <summary>The listener.</summary>
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        /// <summary>The lifetime cancellation.</summary>
        private readonly CancellationTokenSource _cancellation = new(TimeSpan.FromSeconds(20));

        /// <summary>Controls the response timing.</summary>
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The server task.</summary>
        private readonly Task _task;

        /// <summary>The number of requests received.</summary>
        private int _requestCount;

        /// <summary>Initializes a new instance of the <see cref="DelayedImageServer"/> class.</summary>
        internal DelayedImageServer()
        {
            _listener.Start();
            _task = Task.Run(ServeAsync);
        }

        /// <summary>Gets the image URI.</summary>
        internal Uri Uri => new($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/image");

        /// <summary>Gets the number of requests received.</summary>
        internal int RequestCount => Volatile.Read(ref _requestCount);

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            await _cancellation.CancelAsync();
            _listener.Stop();
            try
            {
                await _task;
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
            {
            }
            catch (SocketException) when (_cancellation.IsCancellationRequested)
            {
            }
            finally
            {
                ((IDisposable)_listener).Dispose();
                _cancellation.Dispose();
            }
        }

        /// <summary>Allows the response to be sent.</summary>
        internal void Release() => _release.TrySetResult();

        /// <summary>Accepts one bitmap request and returns its bytes.</summary>
        /// <returns>The server task.</returns>
        private async Task ServeAsync()
        {
            const int BufferSize = 1024;
            using var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, false, BufferSize, leaveOpen: true);
            while (!string.IsNullOrEmpty(await reader.ReadLineAsync(_cancellation.Token)))
            {
                // Consume the request headers.
            }

            _ = Interlocked.Increment(ref _requestCount);
            await _release.Task.WaitAsync(_cancellation.Token);
            byte[] body = Convert.FromBase64String(Bmp);
            byte[] headers = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(headers, _cancellation.Token);
            await stream.WriteAsync(body, _cancellation.Token);
        }
    }
}
