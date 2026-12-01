// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Stores a run of text sharing formatting.</summary>
[Markup.ContentProperty(nameof(Text))]
[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
public partial class Run : Inline
{
    /// <summary>Identifies the text.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(Run),
        new FrameworkPropertyMetadata(
            string.Empty,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            static (owner, args) => ((Run)owner).AcceptPhysicalTextChange(args),
            static (_, value) => value ?? string.Empty));

    /// <summary>Retains the exact physical command associated with each property publication scope.</summary>
    private PhysicalTextChange? _physicalTextChange;

    /// <summary>Owns the physical continuation while nested property assignments publish independently.</summary>
    private TextEdit? _physicalMutation;

    /// <summary>Tracks publication of a text-range edit already sent to its inline host.</summary>
    private bool _publishingTextRange;

    /// <summary>Initializes a new instance of the <see cref = "Run"/> class.</summary>
    public Run()
    {
    }

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="Run"/> class.</summary>
    /// <param name="text">The text value, or null for an empty run.</param>
    public Run(string text)
        : this(text, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Run"/> class at a document position.</summary>
    /// <param name="text">The text value, or null for an empty run.</param>
    /// <param name="insertionPosition">The insertion position, or null for detached content.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2403", Justification = "The WPF constructor inserts at the requested document position before assigning text content.")]
    public Run(string text, TextPointer insertionPosition)
#nullable restore annotations
    {
        var document = insertionPosition?.Document;
        document?.BeginChange();
        try
        {
            if (insertionPosition is not null)
            {
                insertionPosition.Document.InsertInline(insertionPosition, this);
            }

            if (text is not null)
            {
                ReplaceTextRange(0, 0, text);
            }
        }
        finally
        {
            document?.EndChange();
        }
    }

    /// <summary>Gets or sets the run text.</summary>
#nullable disable annotations
    public string Text
#nullable restore annotations
    {
        get => (string?)GetValue(TextProperty) ?? string.Empty;
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => EditingSplitChild is { } child ? [child] : [];

    /// <summary>Gets whether a physical text command already published its content change.</summary>
    internal bool HasPendingPhysicalTextEdit => _publishingTextRange;

    /// <summary>Changes an exact text interval while retaining live pointer gravity.</summary>
    /// <param name="offset">The first changed character.</param>
    /// <param name="removed">The removed count.</param>
    /// <param name="inserted">The inserted text.</param>
    /// <param name="publishRunBeforeHost">Whether a hosted deletion publishes the run before its host.</param>
    /// <param name="preserveActivePublication">Whether a nested hosted range edit retains the active run publication.</param>
    /// <param name="publishPhysicalChanges">Whether a distinct physical setter step publishes even when accepted property values are equal.</param>
    internal void ReplaceTextRange(int offset, int removed, string inserted, bool publishRunBeforeHost = false, bool preserveActivePublication = false, bool publishPhysicalChanges = false)
    {
        if (TryReplaceAccessTextMnemonic(offset, removed, inserted))
        {
            return;
        }

        if (removed == 0 && inserted.Length == 0)
        {
            return;
        }

        var physicalText = PhysicalText;
        var replacement = physicalText.Remove(offset, removed).Insert(offset, inserted);
        var previous = CaptureDeferredCurrentValue(TextProperty);
        var observerPrevious = CapturePhysicalObserverPrevious(TextProperty, previous, GetPhysicalTextContent);
        var mutation = _physicalMutation;
        var document = RootDocument;
        var deferredHost = GetDeferredTextRangeHost(publishRunBeforeHost);
        var publishHostAfterRun = deferredHost is not null;
        _physicalMutation = new(offset, removed, inserted.Length);
        var beforeMutation = document?.CachedSymbolSnapshot;
        document?.BeginMutation();
        try
        {
            PreparePhysicalTextRangeEdit(document, physicalText, _physicalMutation.Value, beforeMutation);

            _physicalText = replacement;
            UpdateAccessTextOuterEdit(offset, removed, inserted.Length);
            if (publishHostAfterRun)
            {
                deferredHost!.Invalidate();
            }
            else
            {
                NotifyChanged();
            }

            PublishTextRangeChange(
                previous,
                replacement,
                observerPrevious,
                preserveActivePublication,
                IsDistinctPhysicalReplacement(publishPhysicalChanges, physicalText, replacement));

            if (publishHostAfterRun)
            {
                deferredHost!.TextBlock!.OnInlineContentChanged(textChanged: true);
            }
        }
        finally
        {
            _physicalMutation = mutation;
            document?.EndMutation();
        }
    }

    /// <inheritdoc/>
    internal override object? CaptureContentChange(DependencyPropertyChangedEventArgs args)
    {
        if (args.Property != TextProperty)
        {
            return null;
        }

        var document = RootDocument;
        var transaction = BeginPropertyNotificationTransaction(TextProperty);
        document?.BeginChange();
        var change = new PhysicalTextChange(_physicalTextChange, args.NewValue as string ?? string.Empty, document, transaction);
        _physicalTextChange = change;
        return change;
    }

    /// <inheritdoc/>
    internal override void ReleaseContentChange(object? state)
    {
        if (state is not PhysicalTextChange change)
        {
            return;
        }

        _physicalTextChange = change.Previous;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            change.Notifications.Dispose();
        }
        catch (Exception exception)
        {
            failure = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            change.Document?.EndChange();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }

    /// <summary>Prepares the owning text container for a physical range edit.</summary>
    /// <param name="document">The document captured for the mutation, if attached.</param>
    /// <param name="physicalText">The physical text before the edit.</param>
    /// <param name="edit">The physical edit to prepare.</param>
    /// <param name="beforeMutation">The cached topology from before editing.</param>
    private void PreparePhysicalTextRangeEdit(FlowDocument? document, string physicalText, TextEdit edit, TextSymbolSnapshot? beforeMutation)
    {
        if (document is not null)
        {
            document.PrepareRunEdit(this, physicalText, edit.Offset, edit.Removed, edit.Inserted, beforeMutation);
            return;
        }

        FindExistingDetachedTextContainer()?.PrepareRunEdit(this, physicalText, edit.Offset, edit.Removed, edit.Inserted);
    }

    /// <summary>Checks whether an isolated setter step changed the owned characters.</summary>
    /// <param name="requested">Whether the caller publishes genuine physical steps independently.</param>
    /// <param name="previous">The physical text before the step.</param>
    /// <param name="replacement">The physical text after the step.</param>
    /// <returns>Whether trusted base coercion accepts a distinct physical mutation despite equal property values.</returns>
    private bool IsDistinctPhysicalReplacement(bool requested, string previous, string replacement)
        => requested && !string.Equals(previous, replacement, StringComparison.Ordinal) &&
            ReferenceEquals(TextProperty.GetMetadata(GetType()).CoerceValueCallback, TextProperty.GetMetadata(typeof(Run)).CoerceValueCallback);

    /// <summary>Finds an existing inline host whose deletion notification must follow its run.</summary>
    /// <param name="publishRunBeforeHost">Whether the caller requested hosted deletion ordering.</param>
    /// <returns>The hosted container, or null for ordinary publication.</returns>
    private TextContainer? GetDeferredTextRangeHost(bool publishRunBeforeHost)
    {
        if (!publishRunBeforeHost)
        {
            return null;
        }

        var container = FindExistingDetachedTextContainer();
        return container?.TextBlock is null ? null : container;
    }

    /// <summary>Publishes physical text while suppressing a duplicate hosted content notification.</summary>
    /// <param name="previous">The accepted property value before editing.</param>
    /// <param name="replacement">The newly owned physical text.</param>
    /// <param name="observerPrevious">The previous typed observer value.</param>
    /// <param name="preserveActivePublication">Whether a nested hosted range edit retains the active run publication.</param>
    /// <param name="publishEqualValues">Whether a distinct physical setter mutation publishes equal accepted property values.</param>
    private void PublishTextRangeChange(DeferredCurrentValueSnapshot previous, string replacement, object? observerPrevious, bool preserveActivePublication, bool publishEqualValues = false)
    {
        if (_isInitializingEditingShell || (preserveActivePublication && _publishingTextRange))
        {
            return;
        }

        var publishing = _publishingTextRange;
        _publishingTextRange = true;
        try
        {
            PublishPhysicalCurrentValueWithHistory(
                TextProperty,
                previous,
                replacement,
                GetPhysicalTextContent,
                TextProperty.GetMetadata(typeof(Run)).CoerceValueCallback!,
                observerPrevious,
                publishEqualValues);
        }
        finally
        {
            _publishingTextRange = publishing;
        }
    }

    /// <summary>Changes physical ownership after the effective value commits and before derived metadata callbacks.</summary>
    /// <param name="args">The committed text publication.</param>
    private void AcceptPhysicalTextChange(DependencyPropertyChangedEventArgs args)
    {
        if (_physicalMutation is not null || _physicalTextChange is not { } change)
        {
            return;
        }

        if (IsDetachedInlineRecovery())
        {
            DiscardPendingPropertyNotificationTransaction(TextProperty);
            throw new InvalidCastException();
        }

        if (TrySetAccessTextMnemonic(change.Text))
        {
            return;
        }

        var removedMnemonicPointers = InvalidateAccessTextMnemonic();
        _physicalMutation = new(0, _physicalText.Length, change.Text.Length);
        try
        {
            ApplyWholePhysicalText(change.Text);
        }
        finally
        {
            _physicalMutation = null;
            foreach (var pointer in removedMnemonicPointers)
            {
                pointer.CompleteAccessTextRunRemoval();
            }
        }
    }

    /// <summary>Checks the inline-only ancestry that can participate in interrupted host insertion.</summary>
    /// <returns>Whether the physical inline root is detached while its insertion publication is active.</returns>
    private bool IsDetachedInlineRecovery()
    {
        Inline root = this;
        while (root.PhysicalParent is Inline parent)
        {
            root = parent;
        }

        return root.PhysicalParent is null && root.IsPublishingContainerInsertion;
    }

    /// <summary>Applies the physical continuation belonging to the actual accepted source or modifier.</summary>
    /// <param name="text">The accepted physical replacement.</param>
    private void ApplyWholePhysicalText(string text)
    {
        var current = HasPhysicalValueModifier(TextProperty);
        var liveCurrent = HasCurrentValueModifier(TextProperty);
        var expression = HasLocalExpression(TextProperty) && !current;
        var retained = EditingSplitChild is not null;
        var publish = !expression && ((!current && HasLocalValue(TextProperty)) || retained);
        RemovePhysicalChild();
        if (publish)
        {
            PublishWholePhysicalText(text);
            return;
        }

        RootDocument?.PrepareRunEdit(this, _physicalText, 0, _physicalText.Length, text.Length);
        if (RootDocument is null)
        {
            FindExistingDetachedTextContainer()?.PrepareRunEdit(this, _physicalText, 0, _physicalText.Length, text.Length);
        }

        _physicalText = text;
        NotifyChanged();
        if (!liveCurrent)
        {
            return;
        }

        InstallDeferredCurrentValueRequest(TextProperty, GetPhysicalTextContent);
        NotifyChanged();
    }

    /// <summary>Publishes the actual removal and insertion belonging to an ordinary local replacement.</summary>
    /// <param name="text">The accepted replacement.</param>
    private void PublishWholePhysicalText(string text)
    {
        if (_physicalText.Length != 0)
        {
            ReplacePhysicalTextWithPublication(string.Empty);
        }

        if (text.Length == 0)
        {
            return;
        }

        ReplacePhysicalTextWithPublication(text);
    }

    /// <summary>Extracts a retained physical child before changing its surviving prefix.</summary>
    private void RemovePhysicalChild()
    {
        if (EditingSplitChild is not { } child)
        {
            return;
        }

        RootDocument?.PrepareRunChildRemoval(this, child);
        EditingSplitChild = null;
        var change = child.SetContainerParentWithoutNotification(null);
        child.PublishParentChange(change);
    }

    /// <summary>Publishes one completed physical removal or insertion as a fresh accepted current request.</summary>
    /// <param name="text">The characters owned after this physical step.</param>
    private void ReplacePhysicalTextWithPublication(string text)
    {
        try
        {
            // Document observers read committed text and geometry from the completed replacement.
            using var notifications = RootDocument is null ? SuspendPropertyNotificationTransaction(TextProperty) : null;
            ReplaceTextRange(0, _physicalText.Length, text, publishRunBeforeHost: text.Length == 0, publishPhysicalChanges: true);
        }
        catch
        {
            DiscardPendingPropertyNotificationTransaction(TextProperty);
            throw;
        }
    }

    /// <summary>Describes an exact character interval change.</summary>
    /// <param name="Offset">The start.</param>
    /// <param name="Removed">The removed count.</param>
    /// <param name="Inserted">The inserted count.</param>
    private readonly record struct TextEdit(int Offset, int Removed, int Inserted);

    /// <summary>Composes physical text commands with the existing property publication lifetime.</summary>
    /// <param name="Previous">The surrounding text publication.</param>
    /// <param name="Text">The accepted replacement before observers can reenter.</param>
    /// <param name="Document">The original document whose change batch owns the operation.</param>
    /// <param name="Notifications">The composed typed notification lifetime.</param>
    private sealed record PhysicalTextChange(PhysicalTextChange? Previous, string Text, FlowDocument? Document, IDisposable Notifications);
}
