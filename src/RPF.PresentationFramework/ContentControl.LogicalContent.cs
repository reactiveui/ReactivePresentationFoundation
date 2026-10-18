// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Reconciles certified content writes independently of presentation and public callback failures.</summary>
public partial class ContentControl
{
    /// <summary>Gets the actual adopted content rather than generated or copied presentation.</summary>
#nullable disable annotations
    protected internal override IEnumerator LogicalChildren
#nullable restore annotations
    {
        get
        {
            VerifyAccess();
            return _contentState?.ActualAdopted is { } content ? new ContentEnumerator(content) : null;
        }
    }

    /// <summary>Reserves cleanup and request authority before any public preparation callback.</summary>
    /// <param name="args">The attempted effective property transition.</param>
    /// <returns>The retained content scope, or null when no distinct content identity is involved.</returns>
    internal sealed override object? PreparePropertyPublication(DependencyPropertyChangedEventArgs args)
    {
        if (!ReferenceEquals(args.Property, ContentProperty))
        {
            return null;
        }

        var previous = ReadStoredEffectiveValue(ContentProperty, args.OldValue);
        if (ReferenceEquals(args.OldValue, args.NewValue) && ReferenceEquals(previous, args.NewValue))
        {
            return null;
        }

        var state = _contentState ??= new();
        var frame = ContentPublication.Rent();
        frame.Previous = state.Active;
        frame.OldContent = previous;
        frame.NewContent = args.NewValue;
        state.NextRequest = unchecked(state.NextRequest + 1);
        frame.Request = state.NextRequest;
        state.Active = frame;
        return frame;
    }

    /// <summary>Establishes authority in actual write order, after nested public preparation has completed.</summary>
    /// <param name="args">The pending effective content transition.</param>
    /// <param name="token">The exact prepared attempt.</param>
    internal sealed override void EnterPropertyCommit(DependencyPropertyChangedEventArgs args, object token)
    {
        var frame = (ContentPublication)token;
        var state = _contentState!;
        frame.OldContent = ReadStoredEffectiveValue(ContentProperty, frame.OldContent);
        frame.PreviousRequest = state.CurrentRequest;
        frame.CommitEntered = true;
        state.CurrentRequest = frame.Request;
    }

    /// <summary>Runs certified logical and visual continuations after public scope completion, then always clears the frame.</summary>
    /// <param name="args">The attempted effective property transition.</param>
    /// <param name="token">The exact internally prepared scope.</param>
    /// <param name="committed">Whether this invocation actually wrote effective storage.</param>
    internal sealed override void ReleasePropertyPublication(DependencyPropertyChangedEventArgs args, object token, bool committed)
    {
        var frame = (ContentPublication)token;
        var state = _contentState!;
        try
        {
            if (committed && !ReferenceEquals(frame.OldContent, frame.NewContent))
            {
                PublishCommittedContent(state, frame);
            }
            else if (!committed && frame.CommitEntered && state.CurrentRequest == frame.Request)
            {
                state.CurrentRequest = frame.PreviousRequest;
            }
        }
        finally
        {
            state.Active = frame.Previous;
            frame.Return();
        }
    }

    /// <summary>Adopts the committed content only for the active, current, once-only base invocation.</summary>
    /// <param name="oldContent">The effective content immediately before the certified raw write.</param>
    /// <param name="newContent">The new effective content.</param>
#nullable disable annotations
    protected virtual void OnContentChanged(object oldContent, object newContent)
#nullable restore annotations
    {
        VerifyAccess();
        var state = _contentState;
        if (state?.Active is not { HookActive: true, BaseClaimed: false } frame || state.CurrentRequest != frame.Request ||
            !ReferenceEquals(frame.OldContent, oldContent) || !ReferenceEquals(frame.NewContent, newContent))
        {
            return;
        }

        frame.BaseClaimed = true;
        if (!OwnsLogicalContent)
        {
            return;
        }

        ReconcileLogicalContent(state, frame);
    }

    /// <summary>Responds after the content template selector changes.</summary>
    /// <param name="oldContentTemplateSelector">The previous selector.</param>
    /// <param name="newContentTemplateSelector">The new selector.</param>
    protected virtual void OnContentTemplateSelectorChanged(
        DataTemplateSelector? oldContentTemplateSelector,
        DataTemplateSelector? newContentTemplateSelector)
    {
    }

    /// <summary>Gets a framework object's actual logical owner without invoking application equality.</summary>
    /// <param name="content">The retained content identity.</param>
    /// <returns>The current logical owner, or null for ordinary data.</returns>
    private static DependencyObject? ReadContentParent(object content) => content switch
    {
        FrameworkElement element => element.Parent,
        FrameworkContentElement element => element.Parent,
        _ => null,
    };

    /// <summary>Advances visual production independently of logical request identity.</summary>
    /// <returns>The new presentation revision.</returns>
    private ulong AdvanceContentPresentation()
    {
        var state = _contentState ??= new();
        state.PresentationVersion = unchecked(state.PresentationVersion + 1);
        return state.PresentationVersion;
    }

    /// <summary>Invokes the real hook and independently progresses the still-current presentation.</summary>
    /// <param name="state">The owner's lazy content state.</param>
    /// <param name="frame">The certified effective-write scope.</param>
    private void PublishCommittedContent(ContentState state, ContentPublication frame)
    {
        var current = state.CurrentRequest == frame.Request;
        var version = current ? AdvanceContentPresentation() : ContentPresentationVersion;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        frame.HookActive = true;
        try
        {
            OnContentChanged(frame.OldContent!, frame.NewContent!);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            frame.HookActive = false;
        }

        if (current && state.CurrentRequest == frame.Request && version == ContentPresentationVersion)
        {
            frame.ProjectionActive = true;
            try
            {
                RefreshContentVisual(version);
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

    /// <summary>Validates before retiring actual membership, and never overwrites a newer nested winner.</summary>
    /// <param name="state">The authoritative content membership.</param>
    /// <param name="frame">The current base-hook invocation.</param>
    private void ReconcileLogicalContent(ContentState state, ContentPublication frame)
    {
        var next = ReferenceEquals(frame.NewContent, DisconnectedItem) ? null : frame.NewContent;
        if (ReferenceEquals(state.ActualAdopted, next))
        {
            return;
        }

        ValidateLogicalContent(next);

        var previous = state.ActualAdopted;
        state.ActualAdopted = null;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            RemoveLogicalChild(previous);
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (state.CurrentRequest == frame.Request)
        {
            state.ActualAdopted = next;
            try
            {
                AddLogicalChild(next);
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            if (state.CurrentRequest == frame.Request && next is FrameworkElement or FrameworkContentElement &&
                !ReferenceEquals(ReadContentParent(next), this))
            {
                state.ActualAdopted = null;
            }
        }

        failure?.Throw();
    }

    /// <summary>Rejects foreign logical ownership and cycles before retiring any actual membership.</summary>
    /// <param name="content">The proposed actual logical member, or null.</param>
    private void ValidateLogicalContent(object? content)
    {
        if (content is null)
        {
            return;
        }

        (content as DependencyObject)?.VerifyAccess();
        if (ReadContentParent(content) is { } parent && !ReferenceEquals(parent, this))
        {
            throw new InvalidOperationException("The logical content already has a parent.");
        }

        Visual.ValidateParentContextAttachment(this, content);
    }

    /// <summary>Retains state only for controls that have actually used content or templates.</summary>
    private sealed class ContentState
    {
        /// <summary>Gets or sets the visual factory revision.</summary>
        internal ulong PresentationVersion { get; set; }

        /// <summary>Gets or sets the monotonic request reservation counter.</summary>
        internal ulong NextRequest { get; set; }

        /// <summary>Gets or sets authority, restored only for an unsuperseded failed prewrite attempt.</summary>
        internal ulong CurrentRequest { get; set; }

        /// <summary>Gets or sets actual membership independently of effective and generated content.</summary>
        internal object? ActualAdopted { get; set; }

        /// <summary>Gets or sets the current synchronous publication frame.</summary>
        internal ContentPublication? Active { get; set; }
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

        /// <summary>Gets or sets prior content, refreshed from raw effective storage at commit entry.</summary>
        internal object? OldContent { get; set; }

        /// <summary>Gets or sets the actual new effective content.</summary>
        internal object? NewContent { get; set; }

        /// <summary>Gets or sets whether the real virtual callback is currently running.</summary>
        internal bool HookActive { get; set; }

        /// <summary>Gets or sets whether its default base path has already been claimed.</summary>
        internal bool BaseClaimed { get; set; }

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
            BaseClaimed = false;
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

    /// <summary>Enumerates one captured actual logical identity without retaining its owner.</summary>
    /// <param name="content">The adopted content.</param>
    private sealed class ContentEnumerator(object content) : IEnumerator
    {
        /// <summary>Stores the single-item enumeration position.</summary>
        private int _position = -1;

        /// <summary>Gets the captured member only while positioned on it.</summary>
        public object Current => _position == 0 ? content : throw new InvalidOperationException();

        /// <summary>Advances once to the captured logical member.</summary>
        /// <returns>Whether the member is current.</returns>
        public bool MoveNext()
        {
            if (_position < 0)
            {
                _position = 0;
                return true;
            }

            _position = 1;
            return false;
        }

        /// <summary>Returns to the state before the captured member.</summary>
        public void Reset() => _position = -1;
    }
}
