// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the canonical editable text event payload contract.</summary>
public sealed class TextChangedEventArgsTests
{
    /// <summary>The lower invalid undo action boundary.</summary>
    private const int InvalidUndoActionLowerBound = -1;

    /// <summary>The upper invalid undo action boundary.</summary>
    private const int InvalidUndoActionUpperBound = 6;

    /// <summary>The expected null identifier parameter name.</summary>
    private const string IdentifierParameterName = "id";

    /// <summary>The expected invalid action parameter name.</summary>
    private const string ActionParameterName = "action";

    /// <summary>The text used for the callback failure.</summary>
    private const string CallbackFailureMessage = "callback";

    /// <summary>The initial text assigned to the editable control.</summary>
    private const string InitialText = "abc";

    /// <summary>The replacement text assigned to the editable control.</summary>
    private const string ReplacementText = "x";

    /// <summary>The text appended to the rich text control.</summary>
    private const string RichTextContent = "text";

    /// <summary>The expected changed-item count.</summary>
    private const int ExpectedChangedItemCount = 1;

    /// <summary>The expected number of entries in an empty collection.</summary>
    private const int ExpectedEmptyCount = 0;

    /// <summary>The expected number of text change events.</summary>
    private const int ExpectedTextChangedEventCount = 2;

    /// <summary>The selection length before replacing the selected text.</summary>
    private const int SelectionLengthBeforeReplacement = 2;

    /// <summary>The expected text box width.</summary>
    private const double TextBoxWidth = 120;

    /// <summary>The expected selection start.</summary>
    private const int ExpectedSelectionStart = 1;

    /// <summary>The expected empty selection length.</summary>
    private const int ExpectedSelectionLength = 0;

    /// <summary>The expected default text-change value.</summary>
    private const int DefaultTextChangeValue = 0;

    /// <summary>The expected offset after internal mutation.</summary>
    private const int MutatedOffset = -1;

    /// <summary>The expected added length after internal mutation.</summary>
    private const int MutatedAddedLength = 2;

    /// <summary>The expected removed length after internal mutation.</summary>
    private const int MutatedRemovedLength = 3;

    /// <summary>Verifies every valid undo action and the shared empty collection.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ConstructorsRetainEveryValidActionAndSharedEmptyChanges()
    {
        foreach (var action in Enum.GetValues<UndoAction>())
        {
            var args = new TextChangedEventArgs(TextBoxBase.TextChangedEvent, action);
            await Assert.That(args.RoutedEvent).IsSameReferenceAs(TextBoxBase.TextChangedEvent);
            await Assert.That(args.UndoAction).IsEqualTo(action);
            await Assert.That(args.Changes).IsSameReferenceAs(ReadOnlyCollection<TextChange>.Empty);
            await Assert.That(args.Changes.Count).IsEqualTo(ExpectedEmptyCount);
        }
    }

    /// <summary>Verifies canonical public construction and read-only payload signatures.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task PublicMembersHaveCanonicalSignatures()
    {
        var type = typeof(TextChangedEventArgs);
        await Assert.That(type.GetConstructor(Type.EmptyTypes)).IsNull();
        await Assert.That(type.GetConstructor([typeof(RoutedEvent), typeof(UndoAction)])).IsNotNull();
        await Assert.That(type.GetConstructor([typeof(RoutedEvent), typeof(UndoAction), typeof(ICollection<TextChange>)])).IsNotNull();
        var changes = type.GetProperty(nameof(TextChangedEventArgs.Changes))!;
        var action = type.GetProperty(nameof(TextChangedEventArgs.UndoAction))!;
        await Assert.That(changes.PropertyType).IsEqualTo(typeof(ICollection<TextChange>));
        await Assert.That(action.PropertyType).IsEqualTo(typeof(UndoAction));
        await Assert.That(changes.SetMethod).IsNull();
        await Assert.That(action.SetMethod).IsNull();
        var dispatch = type.GetMethod("InvokeEventHandler", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(dispatch.IsFamily).IsTrue();
        await Assert.That(dispatch.GetBaseDefinition().DeclaringType).IsEqualTo(typeof(RoutedEventArgs));
    }

    /// <summary>Verifies null validation precedes both invalid enum boundaries.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ConstructorsValidateIdBeforeAction()
    {
        foreach (var action in (UndoAction[])[(UndoAction)InvalidUndoActionLowerBound, (UndoAction)InvalidUndoActionUpperBound])
        {
            var nullFailure = await Assert.That(() => new TextChangedEventArgs(null!, action, null!)).Throws<ArgumentNullException>();
            await Assert.That(nullFailure!.ParamName).IsEqualTo(IdentifierParameterName);
            var enumFailure = await Assert.That(() => new TextChangedEventArgs(TextBoxBase.TextChangedEvent, action, null!)).Throws<InvalidEnumArgumentException>();
            await Assert.That(enumFailure!.ParamName).IsEqualTo(ActionParameterName);
        }

        await Assert.That(static () => new TextChangedEventArgs(null!, UndoAction.None)).Throws<ArgumentNullException>();
        await Assert.That(static () => new TextChangedEventArgs(TextBoxBase.TextChangedEvent, (UndoAction)InvalidUndoActionUpperBound)).Throws<InvalidEnumArgumentException>();
    }

    /// <summary>Verifies caller collection identity, subsequent mutation, and permitted null.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ChangesAreRetainedVerbatim()
    {
        var changes = new List<TextChange>();
        var args = new TextChangedEventArgs(TextBoxBase.TextChangedEvent, UndoAction.Merge, changes);
        changes.Add(CreateChange());
        await Assert.That(args.Changes).IsSameReferenceAs(changes);
        await Assert.That(args.Changes.Count).IsEqualTo(ExpectedChangedItemCount);
        var nullChanges = new TextChangedEventArgs(TextBoxBase.TextChangedEvent, UndoAction.None, null!);
        await Assert.That(nullChanges.Changes).IsNull();
    }

    /// <summary>Verifies the typed callback receives exactly the supplied target and event arguments.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task OverrideInvokesTypedHandlerAndPreservesFailures()
    {
        var args = new DispatchProbe();
        var target = new object();
        object? sender = null;
        TextChangedEventArgs? delivered = null;
        TextChangedEventHandler handler = (s, e) =>
        {
            sender = s;
            delivered = e;
        };
        args.Dispatch(handler, target);
        await Assert.That(sender).IsSameReferenceAs(target);
        await Assert.That(delivered).IsSameReferenceAs(args);
        await Assert.That(() => args.Dispatch((Action)(static () => { }), target)).Throws<InvalidCastException>();
        await Assert.That(() => args.Dispatch(null!, target)).Throws<NullReferenceException>();
        TextChangedEventHandler throwingHandler = static (_, _) => throw new InvalidOperationException(CallbackFailureMessage);
        var failure = await Assert.That(() => args.Dispatch(throwingHandler, target)).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo(CallbackFailureMessage);
    }

    /// <summary>Verifies canonical construction visibility and all three internal property setters.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TextChangeStartsAtZeroAndRetainsInternalMutations()
    {
        var change = CreateChange();
        await Assert.That(typeof(TextChange).GetConstructors().Length).IsEqualTo(ExpectedEmptyCount);
        await Assert.That(change.Offset).IsEqualTo(DefaultTextChangeValue);
        await Assert.That(change.AddedLength).IsEqualTo(DefaultTextChangeValue);
        await Assert.That(change.RemovedLength).IsEqualTo(DefaultTextChangeValue);
        int[] values = [MutatedOffset, MutatedAddedLength, MutatedRemovedLength];
        string[] names = [nameof(TextChange.Offset), nameof(TextChange.AddedLength), nameof(TextChange.RemovedLength)];
        for (var i = ExpectedEmptyCount; i < names.Length; i++)
        {
            var property = typeof(TextChange).GetProperty(names[i])!;
            await Assert.That(property.SetMethod!.IsAssembly).IsTrue();
            property.SetValue(change, values[i]);
        }

        await Assert.That(change.Offset).IsEqualTo(MutatedOffset);
        await Assert.That(change.AddedLength).IsEqualTo(MutatedAddedLength);
        await Assert.That(change.RemovedLength).IsEqualTo(MutatedRemovedLength);
    }

    /// <summary>Verifies actual text mutation dispatches the canonical payload and unrelated properties do not.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TextBoxPublishesAssignmentChangesAndResetsSelection()
    {
        var box = new TextBox();
        var events = new List<TextChangedEventArgs>();
        object? sender = null;
        box.TextChanged += (s, e) =>
        {
            sender = s;
            events.Add(e);
        };
        box.Width = TextBoxWidth;
        await Assert.That(events.Count).IsEqualTo(ExpectedEmptyCount);
        box.Text = InitialText;
        box.Select(ExpectedSelectionStart, SelectionLengthBeforeReplacement);
        box.Text = ReplacementText;
        await Assert.That(events.Count).IsEqualTo(ExpectedTextChangedEventCount);
        await Assert.That(sender).IsSameReferenceAs(box);
        await Assert.That(box.SelectionStart).IsEqualTo(ExpectedEmptyCount);
        await Assert.That(box.SelectionLength).IsEqualTo(ExpectedSelectionLength);
        var addedLengths = new List<int>();
        var removedLengths = new List<int>();
        foreach (var args in events)
        {
            await Assert.That(args.RoutedEvent).IsSameReferenceAs(TextBoxBase.TextChangedEvent);
            await Assert.That(args.Source).IsSameReferenceAs(box);
            await Assert.That(args.UndoAction).IsEqualTo(UndoAction.Clear);
            await Assert.That(args.Changes.Count).IsEqualTo(ExpectedChangedItemCount);
            foreach (var change in args.Changes)
            {
                await Assert.That(change.Offset).IsEqualTo(ExpectedEmptyCount);
                addedLengths.Add(change.AddedLength);
                removedLengths.Add(change.RemovedLength);
            }
        }

        await Assert.That(addedLengths[0]).IsEqualTo(InitialText.Length);
        await Assert.That(removedLengths[0]).IsEqualTo(ExpectedEmptyCount);
        await Assert.That(addedLengths[1]).IsEqualTo(ReplacementText.Length);
        await Assert.That(removedLengths[1]).IsEqualTo(InitialText.Length);
    }

    /// <summary>Verifies the rich text event uses the canonical argument constructor.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RichTextBoxPublishesCreatedContentChanges()
    {
        var box = new RichTextBox();
        TextChangedEventArgs? observed = null;
        box.TextChanged += (_, args) => observed = args;
        box.AppendText(RichTextContent);
        await Assert.That(observed).IsNotNull();
        await Assert.That(observed!.RoutedEvent).IsSameReferenceAs(TextBoxBase.TextChangedEvent);
        await Assert.That(observed.UndoAction).IsEqualTo(UndoAction.Create);
        await Assert.That(observed.Changes.Count).IsGreaterThan(ExpectedEmptyCount);
        var addedLength = 0;
        foreach (var change in observed.Changes)
        {
            addedLength += change.AddedLength;
        }

        await Assert.That(addedLength).IsGreaterThanOrEqualTo(RichTextContent.Length);
    }

    /// <summary>Creates the internal payload type without expanding production friend access.</summary>
    /// <returns>A new change.</returns>
    private static TextChange CreateChange() => (TextChange)Activator.CreateInstance(typeof(TextChange), nonPublic: true)!;

    /// <summary>Exposes the canonical protected dispatch contract.</summary>
    private sealed class DispatchProbe : TextChangedEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="DispatchProbe"/> class.</summary>
        internal DispatchProbe()
            : base(TextBoxBase.TextChangedEvent, UndoAction.None)
        {
        }

        /// <summary>Invokes the protected dispatch override.</summary>
        /// <param name="handler">The delegate.</param>
        /// <param name="target">The sender.</param>
        internal void Dispatch(Delegate handler, object target) => InvokeEventHandler(handler, target);
    }
}
