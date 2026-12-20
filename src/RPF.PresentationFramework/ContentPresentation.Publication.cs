// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Fences content writes: each write is a request whose authority survives only until a newer write commits.</content>
internal sealed partial class ContentPresentation
{
    /// <summary>Reserves cleanup and request authority before any public preparation callback.</summary>
    /// <param name="args">The attempted effective property transition.</param>
    /// <returns>The retained content scope, or null when no distinct content identity is involved.</returns>
    internal object? PreparePublication(DependencyPropertyChangedEventArgs args)
    {
        if (!ReferenceEquals(args.Property, ContentControl.ContentProperty))
        {
            return null;
        }

        var previous = _element.ReadStoredEffectiveValue(ContentControl.ContentProperty, args.OldValue);
        if (ReferenceEquals(args.OldValue, args.NewValue) && ReferenceEquals(previous, args.NewValue))
        {
            return null;
        }

        var frame = ContentPublication.Rent();
        frame.Previous = _active;
        frame.OldContent = args.OldValue;
        frame.NewContent = args.NewValue;
        _nextRequest = unchecked(_nextRequest + 1);
        frame.Request = _nextRequest;
        _active = frame;
        return frame;
    }

    /// <summary>Establishes authority in actual write order, after nested public preparation has completed.</summary>
    /// <param name="token">The exact prepared attempt.</param>
    internal void EnterCommit(object token)
    {
        var frame = (ContentPublication)token;
        frame.PreviousRequest = _currentRequest;
        frame.CommitEntered = true;
        _currentRequest = frame.Request;
    }

    /// <summary>Invokes content and visual continuations after public scope completion, then clears the frame.</summary>
    /// <param name="args">The attempted effective property transition.</param>
    /// <param name="token">The exact internally prepared scope.</param>
    /// <param name="committed">Whether this invocation actually wrote effective storage.</param>
    internal void ReleasePublication(DependencyPropertyChangedEventArgs args, object token, bool committed)
    {
        var frame = (ContentPublication)token;
        try
        {
            if (committed && !ReferenceEquals(args.OldValue, args.NewValue))
            {
                PublishCommittedContent(frame);
            }
            else if (!committed && frame.CommitEntered && _currentRequest == frame.Request)
            {
                _currentRequest = frame.PreviousRequest;
            }
        }
        finally
        {
            _active = frame.Previous;
            frame.Return();
        }
    }

    /// <summary>Invokes the real hook and independently progresses the still-current presentation.</summary>
    /// <param name="frame">The certified effective-write scope.</param>
    private void PublishCommittedContent(ContentPublication frame)
    {
        var current = _currentRequest == frame.Request;
        var version = current ? AdvancePresentation() : PresentationVersion;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        frame.HookActive = true;
        try
        {
            _control?.PublishContentChanged(frame.OldContent, frame.NewContent);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            frame.HookActive = false;
        }

        if (current && _currentRequest == frame.Request && version == PresentationVersion)
        {
            frame.ProjectionActive = true;
            try
            {
                RefreshHost(version);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                frame.ProjectionActive = false;
            }
        }

        failure?.Throw();
    }

    /// <summary>Pools only cleared publication frames and bounds retained nested depth per thread.</summary>
    private sealed class ContentPublication
    {
        /// <summary>Bounds retained frames without bounding legitimate synchronous nesting.</summary>
        private const int PoolCapacity = 8;

        /// <summary>Stores only cleared reusable scopes on the current physical thread.</summary>
        [ThreadStatic]
        private static ContentPublication? _pool;

        /// <summary>Stores the number of cleared pooled frames.</summary>
        [ThreadStatic]
        private static int _poolCount;

        /// <summary>Gets or sets the enclosing active frame, or the cleared pool link.</summary>
        internal ContentPublication? Previous { get; set; }

        /// <summary>Gets or sets the preceding request authority.</summary>
        internal ulong PreviousRequest { get; set; }

        /// <summary>Gets or sets this attempt's unique reservation.</summary>
        internal ulong Request { get; set; }

        /// <summary>Gets or sets the metadata callback old content captured during preparation.</summary>
        internal object? OldContent { get; set; }

        /// <summary>Gets or sets the actual new effective content.</summary>
        internal object? NewContent { get; set; }

        /// <summary>Gets or sets whether the real virtual callback is currently running.</summary>
        internal bool HookActive { get; set; }

        /// <summary>Gets or sets whether the attempt entered the actual raw-write boundary.</summary>
        internal bool CommitEntered { get; set; }

        /// <summary>Gets or sets whether the certified projection continuation is currently running.</summary>
        internal bool ProjectionActive { get; set; }

        /// <summary>Rents an empty scope before any public callback can throw.</summary>
        /// <returns>A fresh or fully cleared frame.</returns>
        internal static ContentPublication Rent()
        {
            if (_pool is not { } frame)
            {
                return new();
            }

            _pool = frame.Previous;
            _poolCount--;
            frame.Previous = null;
            return frame;
        }

        /// <summary>Clears every application reference before retaining a bounded reusable frame.</summary>
        internal void Return()
        {
            Previous = null;
            PreviousRequest = 0;
            Request = 0;
            OldContent = null;
            NewContent = null;
            HookActive = false;
            CommitEntered = false;
            ProjectionActive = false;
            if (_poolCount >= PoolCapacity)
            {
                return;
            }

            Previous = _pool;
            _pool = this;
            _poolCount++;
        }
    }
}
