// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Provides observable application virtual hooks and actual retained rendering leaves.</summary>
public sealed partial class ContentControlMarkupTests
{
    /// <summary>The finite foreign-thread completion bound.</summary>
    private const int OwnerTimeoutSeconds = 10;

    /// <summary>The independent real layout extent.</summary>
    private static readonly Size Available = new(80, 60);

    /// <summary>Creates an actual stock content control.</summary>
    /// <param name="userControl">Whether to use the inherited UserControl interface.</param>
    /// <returns>The real owner.</returns>
    private static ContentControl CreateOwner(bool userControl) => userControl ? new UserControl { OverridesDefaultStyle = true } : new ContentControl { OverridesDefaultStyle = true };

    /// <summary>Creates ordinary derived controls sharing only an independent observation object.</summary>
    /// <param name="userControl">Whether to derive from UserControl.</param>
    /// <returns>The actual owner and its callback observations.</returns>
    private static (ContentControl Owner, HookLog Log) CreateTrackedOwner(bool userControl)
    {
        if (userControl)
        {
            var owner = new TrackedView { OverridesDefaultStyle = true };
            return (owner, owner.Log);
        }

        var content = new TrackedContent { OverridesDefaultStyle = true };
        return (content, content.Log);
    }

    /// <summary>Follows the renderer's node drawing and actual retained child traversal.</summary>
    /// <param name="visual">The current real retained visual.</param>
    /// <param name="drawing">The observation buffer for actual node commands.</param>
    private static void DrawRetainedTree(Visual visual, DrawingContext drawing)
    {
        visual.RenderDrawing(drawing);
        foreach (var child in visual.DrawingChildren)
        {
            DrawRetainedTree(child, drawing);
        }
    }

    /// <summary>Finds a real emitted rectangle command without assuming unrelated drawing scaffolding counts.</summary>
    /// <param name="drawing">The actual retained drawing output.</param>
    /// <returns>Whether the independently selected brush was drawn.</returns>
    private static bool HasPaint(DrawingRecorder drawing)
    {
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand rectangle && ReferenceEquals(rectangle.Brush, Brushes.Red))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Captures actual user-visible failures without replacing their type or identity.</summary>
    /// <param name="action">The real operation.</param>
    /// <returns>The original exception or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs null and whitespace paths that would otherwise enter permissive overrides before later local validation.</summary>
    /// <param name="markup">The actual interface on the creating thread's owner.</param>
    /// <returns>The physical worker identity and all three actual failures.</returns>
    private static ForeignCallResult ForeignCalls(IAddChild markup)
    {
        var child = Capture(() => markup.AddChild(null));
        var whitespace = Capture(() => markup.AddText(" "));
        var text = Capture(() => markup.AddText(null));
        return new(Environment.CurrentManagedThreadId, child, whitespace, text);
    }

    /// <summary>Completes actual calls on a separate physical thread and reaps it without replacing the first failure.</summary>
    /// <param name="markup">The owner-created interface tested by the foreign worker.</param>
    /// <returns>The three failures and the worker's actual thread identity.</returns>
    private static async Task<ForeignCallResult> RunForeignCalls(IAddChild markup)
    {
        var completion = new TaskCompletionSource<ForeignCallResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker = new Thread(() =>
        {
            try
            {
                completion.SetResult(ForeignCalls(markup));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        worker.Start();
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        ForeignCallResult result = default;
        try
        {
            result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(OwnerTimeoutSeconds));
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            if (!worker.Join(TimeSpan.FromSeconds(OwnerTimeoutSeconds)))
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(new TimeoutException("The foreign markup worker did not stop."));
            }
        }
        catch (Exception exception)
        {
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
        return result;
    }

    /// <summary>Retains all actual foreign-call observations without an inferred scheduler identity.</summary>
    /// <param name="ThreadId">The physical worker identity.</param>
    /// <param name="Child">The AddChild(null) error.</param>
    /// <param name="Whitespace">The AddText whitespace error.</param>
    /// <param name="NullText">The AddText(null) error.</param>
    private readonly record struct ForeignCallResult(int ThreadId, Exception? Child, Exception? Whitespace, Exception? NullText);

    /// <summary>Records actual factory callbacks beyond local closure analysis.</summary>
    private sealed class CallbackCount
    {
        /// <summary>Gets or sets the actual callback count.</summary>
        internal int Value { get; set; }
    }

    /// <summary>Records actual user virtual calls without changing framework dispatch.</summary>
    private sealed class HookLog
    {
        /// <summary>Gets actual entry and exit order.</summary>
        internal List<string> Events { get; } = new();

        /// <summary>Gets exact values passed to the child hook.</summary>
        internal List<object?> Values { get; } = new();
    }

    /// <summary>Overrides the genuine ContentControl protected virtual surface.</summary>
    private sealed class TrackedContent : ContentControl
    {
        /// <summary>Gets independent actual-call observations.</summary>
        internal HookLog Log { get; } = new();

        /// <inheritdoc/>
        protected override void AddChild(object value)
        {
            Log.Events.Add("child.before");
            Log.Values.Add(value);
            base.AddChild(value);
            Log.Events.Add("child.after");
        }

        /// <inheritdoc/>
        protected override void AddText(string text)
        {
            Log.Events.Add("text.before");
            base.AddText(text);
            Log.Events.Add("text.after");
        }
    }

    /// <summary>Overrides the same virtual surface inherited by a normal UserControl.</summary>
    private sealed class TrackedView : UserControl
    {
        /// <summary>Gets independent actual-call observations.</summary>
        internal HookLog Log { get; } = new();

        /// <inheritdoc/>
        protected override void AddChild(object value)
        {
            Log.Events.Add("child.before");
            Log.Values.Add(value);
            base.AddChild(value);
            Log.Events.Add("child.after");
        }

        /// <inheritdoc/>
        protected override void AddText(string text)
        {
            Log.Events.Add("text.before");
            base.AddText(text);
            Log.Events.Add("text.after");
        }
    }

    /// <summary>Draws real retained content without requiring a substitute text service.</summary>
    private sealed class PaintedLeaf : FrameworkElement
    {
        /// <summary>The independent requested leaf width.</summary>
        private const int DesiredWidth = 16;

        /// <summary>The independent requested leaf height.</summary>
        private const int DesiredHeight = 11;

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(DesiredWidth, DesiredHeight);

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawRectangle(Brushes.Red, null, new(default, RenderSize));
    }

    /// <summary>Publishes real binding-source changes used by markup replacement.</summary>
    private sealed class ContentSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the real property read by the binding engine.</summary>
        public object? Value
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }
    }
}
