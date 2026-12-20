// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Data;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Hosts logical inline content and projects its plain text for layout.</summary>
public partial class TextBlock
{
    /// <summary>Bounds content callbacks that continuously mutate their own text.</summary>
    private const int InlineProjectionPassLimit = 32;

    /// <summary>The lazily created collection of actual logical children.</summary>
    private InlineCollection? _inlines;

    /// <summary>Records whether collection operations have exposed complex content.</summary>
    private bool _hasComplexInlineContent;

    /// <summary>Defers projection while Text replaces the inline graph.</summary>
    private int _inlineSynchronizationDepth;

    /// <summary>Prevents recursive source-to-text projection.</summary>
    private bool _projectingInlineText;

    /// <summary>Remembers content changed during a text projection.</summary>
    private bool _inlineProjectionPending;

    /// <summary>Records that actual measurement activated textual content notifications.</summary>
    private bool _inlineTextProjectionActive;

    /// <summary>Identifies the exact text currently being published from inline content.</summary>
    private string? _inlineTextPublication;

    /// <summary>Invalidates an older Text replacement after a reentrant replacement.</summary>
    private ulong _inlineTextRevision;

    /// <summary>Tracks nested simple-text appends until their property notifications finish.</summary>
    private SimpleTextAppend? _simpleTextAppend;

    /// <summary>Initializes a new instance of the <see cref="TextBlock"/> class.</summary>
    public TextBlock()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextBlock"/> class with one inline.</summary>
    /// <param name="inline">The first logical inline child.</param>
    public TextBlock(Inline inline)
    {
        ArgumentNullException.ThrowIfNull(inline);
        Inlines.Add(inline);
    }

    /// <summary>Gets the logically owned inline content.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public InlineCollection Inlines
    {
        get
        {
            VerifyAccess();
            if (_inlines is not null)
            {
                return _inlines.CreateView(this);
            }

            var text = Text;
            if (text is not null)
            {
                text = (string?)GetInitializedEffectiveValue(TextProperty);
            }

            text ??= string.Empty;
            _inlines = new(this);

            // The implicit run now owns the text and its effects, so a kept layout formatted from the text of the block is not reused.
            _inlineLayoutRevision++;
            _inlineSynchronizationDepth++;
            try
            {
                if (text.Length != 0)
                {
                    _inlines.AddSimpleItem(new Run(text));
                }
            }
            finally
            {
                _inlineSynchronizationDepth--;
                _inlineProjectionPending = false;
            }

            return _inlines.CreateView(this);
        }
    }

    /// <summary>Gets a value indicating whether the content holds inline elements other than plain text.</summary>
    internal bool HasComplexContent => _hasComplexInlineContent;

    /// <summary>Gets or sets the logical owner of a composed access-text renderer.</summary>
    internal AccessText? AccessTextOwner { get; set; }

    /// <inheritdoc/>
    void Markup.IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (_simpleTextAppend is not null && !_hasComplexInlineContent && _inlines is not null)
        {
            ReplaceInlineText(Text);
        }

        EnsureComplexInlineContent();
        var inlines = Inlines;
        if (value is Inline inline)
        {
            inlines.Add(inline);
            return;
        }

        if (value is UIElement element)
        {
            inlines.Add(new InlineUIContainer(element));
            return;
        }

        throw new ArgumentException($"'{value.GetType().Name}' type element is not valid at this position as a child of type '{GetType().Name}'.");
    }

    /// <inheritdoc/>
    void Markup.IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (TryAppendSimpleText(text))
        {
            return;
        }

        Inlines.Add(text);
    }

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            VerifyAccess();
            if (AccessTextOwner is not null)
            {
                return Array.Empty<object>().GetEnumerator();
            }

            return _hasComplexInlineContent ? Inlines.GetEnumerator() : new object[] { Text }.GetEnumerator();
        }
    }

    /// <summary>Switches permanently to the externally observable inline content model.</summary>
    internal void EnsureComplexInlineContent()
    {
        if (_hasComplexInlineContent)
        {
            return;
        }

        _hasComplexInlineContent = true;
        _inlineTextRevision++;
        if (!_inlineTextProjectionActive)
        {
            return;
        }

        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <summary>Appends text through the simple content property when no collection has been observed.</summary>
    /// <param name="text">The appended text.</param>
    /// <returns>Whether simple content accepted the append.</returns>
    internal bool TryAppendSimpleText(string text)
    {
        if (AccessTextOwner is not null)
        {
            return false;
        }

        if (_hasComplexInlineContent)
        {
            return false;
        }

        var value = Text + text;
        var previous = _simpleTextAppend;
        _simpleTextAppend = new SimpleTextAppend(value, _inlineTextRevision);
        try
        {
            Text = value;
        }
        finally
        {
            _simpleTextAppend = previous;
        }

        return true;
    }

    /// <summary>Accepts committed collection, run and formatting changes through actual ownership.</summary>
    /// <param name="textChanged">Whether content rather than only formatting changed.</param>
    internal void OnInlineContentChanged(bool textChanged)
    {
        VerifyAccess();
        ExistingTextContainer?.Invalidate();
        _inlineLayoutRevision++;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        InvokeInlineNotification(() => SynchronizeInlineVisuals(), ref failure);
        InvokeInlineNotification(InvalidateMeasure, ref failure);
        InvokeInlineNotification(static () => Input.Mouse.PrimaryDevice.ContentTreeChanged(), ref failure);
        InvokeInlineNotification(InvalidateVisual, ref failure);
        InvokeInlineNotification(() => RequestInlineTextProjection(textChanged), ref failure);
        if (textChanged && AccessTextOwner is { } accessText)
        {
            InvokeInlineNotification(accessText.OnTextContentChanged, ref failure);
        }

        if (textChanged)
        {
            InvokeInlineNotification(RaiseTextContentChanged, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Flattens current logical text without exposing formatting tags.</summary>
    /// <param name="inlines">The current collection.</param>
    /// <param name="text">The projection buffer.</param>
    private static void AppendInlineText(InlineCollection inlines, StringBuilder text)
    {
        foreach (var inline in inlines.SnapshotItems())
        {
            AppendInlineText(inline, text);
        }
    }

    /// <summary>Appends one inline's physical text, including a pending nested split shell.</summary>
    /// <param name="inline">The physical inline.</param>
    /// <param name="text">The projection buffer.</param>
    private static void AppendInlineText(Inline inline, StringBuilder text)
    {
        if (inline is Span span)
        {
            AppendInlineText(span.Inlines, text);
            return;
        }

        _ = text.Append(inline switch
        {
            Run run => run.PhysicalText,
            LineBreak => Environment.NewLine,
            InlineUIContainer { Child: not null } => " ",
            _ => string.Empty,
        });
        if (inline is not Run { EditingSplitChild: { } child })
        {
            return;
        }

        AppendInlineText(child, text);
    }

    /// <summary>Publishes committed text changes after visual and layout notifications have finished.</summary>
    /// <param name="textChanged">Whether the plain text projection changed.</param>
    private void RequestInlineTextProjection(bool textChanged)
    {
        if (!textChanged || !_inlineTextProjectionActive || AccessTextOwner is not null)
        {
            return;
        }

        _inlineProjectionPending = true;
        if (_inlineSynchronizationDepth != 0 || _projectingInlineText)
        {
            return;
        }

        ProjectInlineText();
    }

    /// <summary>Coerces null and applies explicit same-text assignments to complex content.</summary>
    /// <param name="value">The requested text value.</param>
    /// <returns>The nonnull text.</returns>
    private string CoerceText(object? value)
    {
        var text = value as string ?? string.Empty;
        if (_inlineTextPublication is null && _inlines is not null && text == Text)
        {
            ReplaceInlineText(text);
        }

        return text;
    }

    /// <summary>Applies an accepted text change unless reentry already superseded its inline state.</summary>
    /// <param name="text">The accepted text value.</param>
    private void OnTextChanged(string text)
    {
        if (_projectingInlineText || text != Text || (_simpleTextAppend is { } append && append.Text == text && append.Revision != _inlineTextRevision))
        {
            return;
        }

        if (_inlines is null)
        {
            RaiseTextContentChanged();
            return;
        }

        ReplaceInlineText(text);
    }

    /// <summary>Replaces complex content after an accepted external Text change.</summary>
    /// <param name="text">The new effective text.</param>
    private void ReplaceInlineText(string text)
    {
        if (_inlines is null || text == _inlineTextPublication)
        {
            return;
        }

        var revision = ++_inlineTextRevision;
        _inlineSynchronizationDepth++;
        try
        {
            if (_hasComplexInlineContent)
            {
                _inlines.Clear();
            }
            else
            {
                _inlines.ClearSimpleItems();
            }

            if (revision == _inlineTextRevision && (_hasComplexInlineContent ? !string.IsNullOrWhiteSpace(text) : text.Length != 0))
            {
                if (_hasComplexInlineContent)
                {
                    _inlines.Add(new Run(text));
                }
                else
                {
                    _inlines.AddSimpleItem(new Run(text));
                }
            }
        }
        finally
        {
            _inlineSynchronizationDepth--;
            if (_inlineSynchronizationDepth == 0)
            {
                _inlineProjectionPending = false;
            }
        }
    }

    /// <summary>Publishes plain text while retaining the current inline graph.</summary>
    private void ProjectInlineText()
    {
        _projectingInlineText = true;
        try
        {
            for (var pass = 0; pass < InlineProjectionPassLimit; pass++)
            {
                _inlineProjectionPending = false;
                var text = new StringBuilder();
                AppendInlineText(_inlines!, text);
                if (_inlineProjectionPending)
                {
                    continue;
                }

                _inlineTextPublication = text.ToString();
                var unchanged = Text == _inlineTextPublication;
                _ = ReadValueSource(TextProperty, out var source);
                var binding = unchanged && source.IsExpression ? BindingOperations.GetBindingExpressionBase(this, TextProperty) as BindingExpression : null;
                SetValue(TextProperty, _inlineTextPublication);
                if (unchanged && Text == _inlineTextPublication)
                {
                    PublishUnchangedInlineText(_inlineTextPublication, source.IsExpression, binding);
                }

                if (!_inlineProjectionPending)
                {
                    return;
                }
            }

            throw new InvalidOperationException("The inline content continuously changed during text projection.");
        }
        finally
        {
            _inlineTextPublication = null;
            _projectingInlineText = false;
        }
    }

    /// <summary>Publishes an unchanged physical edit to its current value owner.</summary>
    /// <param name="text">The committed inline projection.</param>
    /// <param name="wasExpression">Whether an expression supplied the old value.</param>
    /// <param name="binding">The original supported binding, if any.</param>
    private void PublishUnchangedInlineText(string text, bool wasExpression, BindingExpression? binding)
    {
        if (wasExpression)
        {
            if (binding is not null && HasLocalExpression(TextProperty) &&
                ReferenceEquals(binding, BindingOperations.GetBindingExpressionBase(this, TextProperty)))
            {
                binding.AcceptPhysicalTargetMutation(text);
                var current = Text;
                if (current != text && HasLocalExpression(TextProperty) &&
                    ReferenceEquals(binding, BindingOperations.GetBindingExpressionBase(this, TextProperty)))
                {
                    binding.PublishEqualPhysicalTargetNotification(() => PublishPhysicalInlineText(current));
                }
            }

            return;
        }

        PublishPhysicalInlineText(text);
    }

    /// <summary>Publishes a text-container change through the dependency property pipeline.</summary>
    /// <param name="text">The current physical projection.</param>
    private void PublishPhysicalInlineText(string text)
    {
        var previous = CaptureDeferredCurrentValue(TextProperty);
        var observerPrevious = CapturePhysicalObserverPrevious(TextProperty, previous, () => text);
        PublishPhysicalCurrentValueWithHistory(TextProperty, previous, text, () => text, TextProperty.GetMetadata(typeof(TextBlock)).CoerceValueCallback!, observerPrevious, publishEqualValues: true);
    }

    /// <summary>Captures the inline revision owned by an active simple-text append.</summary>
    /// <param name="Text">The value being appended.</param>
    /// <param name="Revision">The inline revision before publication.</param>
    private readonly record struct SimpleTextAppend(string Text, ulong Revision);
}
