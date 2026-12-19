// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Media.Imaging;

/// <summary>Provides composed bitmap frame storage.</summary>
public abstract partial class BitmapFrame
{
    /// <summary>Retains pixels and associated frame objects independently of the Freezable ownership graph.</summary>
    private sealed class SourceBitmapFrame : BitmapFrame
    {
        /// <summary>Serializes refreshes of the renderer's pixel snapshot.</summary>
        private readonly MediaFrameLock _snapshotLock = new();

        /// <summary>The live pixel source, assigned during construction or cloning.</summary>
        private BitmapSource _source = null!;

        /// <summary>Shares owner-thread pixel updates with readers on other threads.</summary>
        private SourcePixelState _pixels = null!;

        /// <summary>The optional thumbnail, retained by identity.</summary>
        private BitmapSource? _thumbnail;

        /// <summary>The shared lazy thumbnail for decoded-frame clones.</summary>
        private FrameThumbnailState? _thumbnailState;

        /// <summary>The optional metadata associated with this frame.</summary>
        private BitmapMetadata? _metadata;

        /// <summary>The optional color profile collection, retained by identity.</summary>
        private ReadOnlyCollection<ColorContext>? _colorContexts;

        /// <summary>The owning decoder for a decoded frame.</summary>
        private BitmapDecoder? _decoder;

        /// <summary>The index of the frame within its decoder.</summary>
        private int _frameIndex;

        /// <summary>Initializes a new instance of the <see cref="SourceBitmapFrame"/> class for cloning.</summary>
        internal SourceBitmapFrame()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="SourceBitmapFrame"/> class.</summary>
        /// <param name="source">The live bitmap source.</param>
        /// <param name="thumbnail">The optional thumbnail.</param>
        /// <param name="metadata">The optional metadata.</param>
        /// <param name="colorContexts">The optional color profiles.</param>
        /// <param name="decoder">The optional owning decoder.</param>
        /// <param name="frameIndex">The frame index in decoded order.</param>
        internal SourceBitmapFrame(BitmapSource source, BitmapSource? thumbnail, BitmapMetadata? metadata, ReadOnlyCollection<ColorContext>? colorContexts, BitmapDecoder? decoder, int frameIndex = 0)
        {
            _source = source;
            _thumbnail = thumbnail;
            _metadata = metadata;
            _colorContexts = colorContexts;
            _decoder = decoder;
            _frameIndex = frameIndex;
            InitializeFrom(source);
            IsColorCorrected = source is BitmapFrame { IsColorCorrected: true };
            _pixels = SourcePixelState.Create(source);
            _thumbnailState = decoder is null ? null : new(decoder, frameIndex, _pixels.Snapshot);
        }

        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST2429", Justification = "WPF source-created frame BaseUri setters discard the assigned value.")]
        public override Uri? BaseUri
        {
            get
            {
                ReadPreamble();
                return null;
            }

            set => WritePreamble();
        }

        /// <inheritdoc/>
        public override ReadOnlyCollection<ColorContext>? ColorContexts
        {
            get
            {
                ReadPreamble();
                return _colorContexts;
            }
        }

        /// <inheritdoc/>
        public override BitmapDecoder? Decoder
        {
            get
            {
                ReadPreamble();
                return _decoder;
            }
        }

        /// <inheritdoc/>
        public override BitmapSource? Thumbnail
        {
            get
            {
                ReadPreamble();
                return IsThumbnailUnavailable() ? null : _thumbnailState?.GetThumbnail() ?? _thumbnail;
            }
        }

        /// <inheritdoc/>
        public override ImageMetadata? Metadata
        {
            get
            {
                ReadPreamble();
                return _metadata;
            }
        }

        /// <inheritdoc/>
        public override bool IsDownloading
        {
            get
            {
                ReadPreamble();
                return _decoder?.IsDownloading == true;
            }
        }

        /// <inheritdoc/>
        public override void CopyPixels(Int32Rect sourceRect, Array pixels, int stride, int offset)
        {
            ReadPreamble();
            _decoder?.VerifyNetworkPixelAccess();
            ReadPixelSource().CopyPixels(sourceRect, pixels, stride, offset);
        }

        /// <inheritdoc/>
        public override void CopyPixels(Array pixels, int stride, int offset)
        {
            ReadPreamble();
            _decoder?.VerifyNetworkPixelAccess();
            ReadPixelSource().CopyPixels(pixels, stride, offset);
        }

        /// <inheritdoc/>
        public override void CopyPixels(Int32Rect sourceRect, IntPtr buffer, int bufferSize, int stride)
        {
            ReadPreamble();
            _decoder?.VerifyNetworkPixelAccess();
            ReadPixelSource().CopyPixels(sourceRect, buffer, bufferSize, stride);
        }

        /// <inheritdoc/>
        public override InPlaceBitmapMetadataWriter? CreateInPlaceBitmapMetadataWriter()
        {
            ReadPreamble();
            return _decoder?.CreateInPlaceWriter(_frameIndex);
        }

        /// <summary>Replaces pending pixels on the owning dispatcher before notifying observers.</summary>
        /// <param name="source">The completed immutable pixels.</param>
        /// <param name="decoder">The completed container decoder.</param>
        internal void SetDownloadedSource(BitmapSource source, BitmapDecoder decoder)
        {
            lock (_snapshotLock)
            {
                if (!IsFrozen)
                {
                    WritePreamble();
                }

                _source = source;
                _pixels = SourcePixelState.Create(source);
                _metadata = source.Metadata as BitmapMetadata;
                _colorContexts = source is BitmapFrame completed ? completed.ColorContexts : _colorContexts;
                _decoder = decoder;
                _thumbnailState = new(decoder, 0, _pixels.Snapshot);
                if (IsFrozen)
                {
                    SetDeferredSnapshot(source);
                }
                else
                {
                    ReplaceClonedSnapshot(source);
                }
            }
        }

        /// <inheritdoc/>
        internal override void EnsureImageCreated()
        {
            lock (_snapshotLock)
            {
                // Renderers and encoded-byte readers use BitmapSource's backing snapshot.
                // Refresh it without acquiring ownership or freezing the retained source.
                SetDeferredSnapshot(ReadPixelSourceLocked());
            }
        }

        /// <inheritdoc/>
        internal override byte[]? GetStoredPixels(PixelFormat format)
        {
            ReadPreamble();
            _decoder?.VerifyNetworkPixelAccess();
            return ReadPixelSource().GetStoredPixels(format);
        }

        /// <inheritdoc/>
        internal override bool CanSerializeImage() => _decoder?.CanSerializeToString == true;

        /// <inheritdoc/>
        internal override string FormatImage() => _decoder?.ToString() ?? base.FormatImage();

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new SourceBitmapFrame();

        /// <inheritdoc/>
        protected override void CloneCore(Freezable sourceFreezable)
        {
            ((SourceBitmapFrame)sourceFreezable)._decoder?.VerifyAccess();
            base.CloneCore(sourceFreezable);
            CopyFrame((SourceBitmapFrame)sourceFreezable);
        }

        /// <inheritdoc/>
        protected override void CloneCurrentValueCore(Freezable sourceFreezable)
        {
            ((SourceBitmapFrame)sourceFreezable)._decoder?.VerifyAccess();
            base.CloneCurrentValueCore(sourceFreezable);
            CopyFrame((SourceBitmapFrame)sourceFreezable);
        }

        /// <inheritdoc/>
        protected override void GetAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetAsFrozenCore(sourceFreezable);
            CopyFrame((SourceBitmapFrame)sourceFreezable);
        }

        /// <inheritdoc/>
        protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetCurrentValueAsFrozenCore(sourceFreezable);
            CopyFrame((SourceBitmapFrame)sourceFreezable);
        }

        /// <summary>Copies retained identities and independently clones metadata for source-created frames.</summary>
        /// <param name="source">The source frame.</param>
        private void CopyFrame(SourceBitmapFrame source)
        {
            _source = source._source;
            _pixels = source._pixels;
            _thumbnail = source._thumbnail;
            _thumbnailState = source._thumbnailState;
            _colorContexts = source._colorContexts;
            _decoder = source._decoder;
            _frameIndex = source._frameIndex;
            IsColorCorrected = source.IsColorCorrected;
            _metadata = _decoder is null ? source._metadata?.Clone() : source._metadata;
            if (_decoder is not LateBoundBitmapDecoder { IsDownloading: true } pending)
            {
                return;
            }

            pending.AddDownloadingFrame(this);
        }

        /// <summary>Uses live pixels on their owner thread and a published snapshot elsewhere.</summary>
        /// <returns>A bitmap accessible to the current thread.</returns>
        private BitmapSource ReadPixelSource()
        {
            lock (_snapshotLock)
            {
                return ReadPixelSourceLocked();
            }
        }

        /// <summary>Returns the source while the snapshot lock is held.</summary>
        /// <returns>A bitmap accessible to the current thread.</returns>
        private BitmapSource ReadPixelSourceLocked() => _source.CheckAccess() ? _source : _pixels.Snapshot;

        /// <summary>Checks whether a late-bound frame has no completed decoder yet.</summary>
        /// <returns>Whether its thumbnail is unavailable.</returns>
        private bool IsThumbnailUnavailable() => _decoder is LateBoundBitmapDecoder late && (late.IsDownloading || late.Decoder is null);

        /// <summary>Shares a frozen decoded thumbnail across clones without retaining host state twice.</summary>
        /// <param name="decoder">The decoder that owns the encoded container.</param>
        /// <param name="frameIndex">The frame index in decoded order.</param>
        /// <param name="frame">The frozen pixel snapshot supplied to the host.</param>
        private sealed class FrameThumbnailState(BitmapDecoder decoder, int frameIndex, BitmapSource frame)
        {
            /// <summary>Serializes thumbnail initialization across frozen readers.</summary>
            private readonly MediaFrameLock _gate = new();

            /// <summary>Whether initialization has completed.</summary>
            private bool _initialized;

            /// <summary>The cached thumbnail, if present.</summary>
            private BitmapSource? _thumbnail;

            /// <summary>Gets the cached thumbnail, creating it at most once.</summary>
            /// <returns>The frozen thumbnail, or null.</returns>
            internal BitmapSource? GetThumbnail()
            {
                lock (_gate)
                {
                    if (!_initialized)
                    {
                        _thumbnail = decoder.DecodeFrameThumbnail(frameIndex, frame);
                        _initialized = true;
                    }

                    return _thumbnail;
                }
            }
        }

        /// <summary>Publishes independent frozen snapshots without freezing the retained bitmap.</summary>
        private sealed class SourcePixelState
        {
            /// <summary>The latest completely captured snapshot.</summary>
            private volatile CachedBitmap _snapshot;

            /// <summary>Initializes a new instance of the <see cref="SourcePixelState"/> class.</summary>
            /// <param name="source">The bitmap accessible to the construction thread.</param>
            private SourcePixelState(BitmapSource source)
            {
                _snapshot = Capture(source);
            }

            /// <summary>Gets a frozen snapshot that is safe to read from any thread.</summary>
            internal CachedBitmap Snapshot => _snapshot;

            /// <summary>Captures the initial pixels and attaches notifications after construction.</summary>
            /// <param name="source">The bitmap accessible to the construction thread.</param>
            /// <returns>The shared pixel state.</returns>
            internal static SourcePixelState Create(BitmapSource source)
            {
                SourcePixelState result = new(source);
                if (source.IsFrozen)
                {
                    return result;
                }

                new WeakPixelObserver(result).Subscribe(source);
                return result;
            }

            /// <summary>Captures changes while the source's owner thread can read them.</summary>
            /// <param name="source">The changed source.</param>
            internal void Refresh(BitmapSource source) => _snapshot = Capture(source);

            /// <summary>Copies backing pixels into a cache with no retained dispatcher-bound source.</summary>
            /// <param name="source">The bitmap to capture.</param>
            /// <returns>The frozen independently owned snapshot.</returns>
            private static CachedBitmap Capture(BitmapSource source)
            {
                var snapshot = CachedBitmap.FromRawSnapshot(source);
                snapshot.Freeze();
                return snapshot;
            }
        }

        /// <summary>Forwards source notifications without retaining frames or their shared pixel state.</summary>
        /// <param name="target">The shared state to update while it remains in use.</param>
        private sealed class WeakPixelObserver(SourcePixelState target)
        {
            /// <summary>Allows all frames and their snapshots to be collected independently of the source.</summary>
            private readonly WeakReference<SourcePixelState> _target = new(target);

            /// <summary>Subscribes on the bitmap's owner thread.</summary>
            /// <param name="source">The unfrozen source.</param>
            internal void Subscribe(BitmapSource source) => source.Changed += OnChanged;

            /// <summary>Refreshes a live target or removes an obsolete subscription.</summary>
            /// <param name="sender">The changed bitmap.</param>
            /// <param name="args">The change notification.</param>
            private void OnChanged(object? sender, EventArgs args)
            {
                if (sender is not BitmapSource source)
                {
                    return;
                }

                if (_target.TryGetTarget(out var target))
                {
                    target.Refresh(source);
                }
                else if (!source.IsFrozen)
                {
                    source.Changed -= OnChanged;
                }
            }
        }
    }
}
