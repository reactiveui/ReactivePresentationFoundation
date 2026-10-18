// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the canonical editable text event payload contract.</summary>
public sealed class TextChangedEventArgsTests
{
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
            await Assert.That(args.Changes.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies canonical public construction and read-only payload signatures.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task PublicMembersHaveCanonicalSignatures()
    {
        var type = typeof(TextChangedEventArgs);
        await Assert.That(type.GetConstructor(Type.EmptyTypes)).IsNull();
        await Assert.That(type.GetConstructor(new[] { typeof(RoutedEvent), typeof(UndoAction) })).IsNotNull();
        await Assert.That(type.GetConstructor(new[] { typeof(RoutedEvent), typeof(UndoAction), typeof(ICollection<TextChange>) })).IsNotNull();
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
        foreach (var action in new[] { (UndoAction)(-1), (UndoAction)6 })
        {
            var nullFailure = await Assert.That(() => new TextChangedEventArgs(null!, action, null!)).Throws<ArgumentNullException>();
            await Assert.That(nullFailure!.ParamName).IsEqualTo("id");
            var enumFailure = await Assert.That(() => new TextChangedEventArgs(TextBoxBase.TextChangedEvent, action, null!)).Throws<InvalidEnumArgumentException>();
            await Assert.That(enumFailure!.ParamName).IsEqualTo("action");
        }

        await Assert.That(() => new TextChangedEventArgs(null!, UndoAction.None)).Throws<ArgumentNullException>();
        await Assert.That(() => new TextChangedEventArgs(TextBoxBase.TextChangedEvent, (UndoAction)6)).Throws<InvalidEnumArgumentException>();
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
        await Assert.That(args.Changes.Count).IsEqualTo(1);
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
        TextChangedEventHandler handler = (s, e) => { sender = s; delivered = e; };
        args.Dispatch(handler, target);
        await Assert.That(sender).IsSameReferenceAs(target);
        await Assert.That(delivered).IsSameReferenceAs(args);
        await Assert.That(() => args.Dispatch((Action)(() => { }), target)).Throws<InvalidCastException>();
        await Assert.That(() => args.Dispatch(null!, target)).Throws<NullReferenceException>();
        TextChangedEventHandler throwingHandler = (_, _) => throw new InvalidOperationException("callback");
        var failure = await Assert.That(() => args.Dispatch(throwingHandler, target)).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("callback");
    }

    /// <summary>Verifies canonical construction visibility and all three internal property setters.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TextChangeStartsAtZeroAndRetainsInternalMutations()
    {
        var change = CreateChange();
        await Assert.That(typeof(TextChange).GetConstructors().Length).IsEqualTo(0);
        await Assert.That(change.Offset).IsEqualTo(0);
        await Assert.That(change.AddedLength).IsEqualTo(0);
        await Assert.That(change.RemovedLength).IsEqualTo(0);
        var values = new[] { -1, 2, 3 };
        var names = new[] { nameof(TextChange.Offset), nameof(TextChange.AddedLength), nameof(TextChange.RemovedLength) };
        for (var i = 0; i < names.Length; i++)
        {
            var property = typeof(TextChange).GetProperty(names[i])!;
            await Assert.That(property.SetMethod!.IsAssembly).IsTrue();
            property.SetValue(change, values[i]);
        }

        await Assert.That(change.Offset).IsEqualTo(-1);
        await Assert.That(change.AddedLength).IsEqualTo(2);
        await Assert.That(change.RemovedLength).IsEqualTo(3);
    }

    /// <summary>Verifies actual text mutation dispatches the canonical payload and unrelated properties do not.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TextBoxPublishesNoneAndEmptyUntilContentAuthorityExists()
    {
        var box = new TextBox();
        var events = new List<TextChangedEventArgs>();
        object? sender = null;
        box.TextChanged += (s, e) => { sender = s; events.Add(e); };
        box.Width = 120;
        await Assert.That(events.Count).IsEqualTo(0);
        box.Text = "abc";
        box.Select(1, 2);
        box.Text = "x";
        await Assert.That(events.Count).IsEqualTo(2);
        await Assert.That(sender).IsSameReferenceAs(box);
        await Assert.That(box.SelectionStart).IsEqualTo(1);
        await Assert.That(box.SelectionLength).IsEqualTo(0);
        foreach (var args in events)
        {
            await Assert.That(args.RoutedEvent).IsSameReferenceAs(TextBoxBase.TextChangedEvent);
            await Assert.That(args.Source).IsSameReferenceAs(box);
            await Assert.That(args.UndoAction).IsEqualTo(UndoAction.None);
            await Assert.That(args.Changes).IsSameReferenceAs(ReadOnlyCollection<TextChange>.Empty);
        }
    }

    /// <summary>Verifies the rich text event uses the canonical argument constructor.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RichTextBoxPublishesNoneAndEmptyChanges()
    {
        var box = new RichTextBox();
        TextChangedEventArgs? observed = null;
        box.TextChanged += (_, args) => observed = args;
        box.AppendText("text");
        await Assert.That(observed).IsNotNull();
        await Assert.That(observed!.RoutedEvent).IsSameReferenceAs(TextBoxBase.TextChangedEvent);
        await Assert.That(observed.UndoAction).IsEqualTo(UndoAction.None);
        await Assert.That(observed.Changes).IsSameReferenceAs(ReadOnlyCollection<TextChange>.Empty);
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
