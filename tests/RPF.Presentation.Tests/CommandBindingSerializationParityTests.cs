// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF command and input binding serialization decisions.</summary>
[NotInParallel]
public sealed class CommandBindingSerializationParityTests
{
    /// <summary>Bounds the sequential foreign-thread probe.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>Both element types declare the public nonvirtual, editor-hidden WPF methods.</summary>
    /// <param name="content">Whether to inspect the content-element owner.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeclaredMethodsHaveWpfSignatures(bool content)
    {
        var type = content ? typeof(ContentElement) : typeof(UIElement);
        var input = type.GetMethod("ShouldSerializeInputBindings", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var command = type.GetMethod("ShouldSerializeCommandBindings", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(input).IsNotNull();
        await Assert.That(command).IsNotNull();
        foreach (var method in new[] { input!, command! })
        {
            var attribute = method.GetCustomAttribute<EditorBrowsableAttribute>(false);
            await Assert.That(method.DeclaringType).IsEqualTo(type);
            await Assert.That(method.IsPublic).IsTrue();
            await Assert.That(method.IsStatic).IsFalse();
            await Assert.That(method.IsVirtual).IsFalse();
            await Assert.That(method.ReturnType).IsEqualTo(typeof(bool));
            await Assert.That(method.GetParameters()).IsEmpty();
            await Assert.That(attribute).IsNotNull();
            await Assert.That(attribute!.State).IsEqualTo(EditorBrowsableState.Never);
        }
    }

    /// <summary>Queries avoid allocating collections and independently reflect additions and clears.</summary>
    /// <param name="content">Whether to use a content element.</param>
    /// <param name="derived">Whether to use a derived element.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task SerializationTracksExistingCollectionsWithoutAllocation(bool content, bool derived)
    {
        var element = CreateElement(content, derived);
        var inputField = GetField(content, "_inputBindings");
        var commandField = GetField(content, "_commandBindings");
        var initialInput = ShouldSerializeInput(element);
        var initialCommand = ShouldSerializeCommand(element);
        var inputBeforeGetter = inputField.GetValue(element);
        var commandBeforeGetter = commandField.GetValue(element);
        var inputBindings = GetInputBindings(element);
        var commandBindings = GetCommandBindings(element);
        var emptyInput = ShouldSerializeInput(element);
        var emptyCommand = ShouldSerializeCommand(element);
        RoutedCommand inputCommand = new();
        KeyBinding inputBinding = new(inputCommand, Key.S, ModifierKeys.Control);
        _ = inputBindings.Add(inputBinding);
        var inputOnly = ShouldSerializeInput(element);
        var commandWhileInput = ShouldSerializeCommand(element);
        _ = commandBindings.Add(new());
        var bothInput = ShouldSerializeInput(element);
        var bothCommand = ShouldSerializeCommand(element);
        inputBindings.Clear();
        var inputAfterClear = ShouldSerializeInput(element);
        var commandAfterInputClear = ShouldSerializeCommand(element);
        commandBindings.Clear();
        var commandAfterClear = ShouldSerializeCommand(element);

        await Assert.That(initialInput).IsFalse();
        await Assert.That(initialCommand).IsFalse();
        await Assert.That(inputBeforeGetter).IsNull();
        await Assert.That(commandBeforeGetter).IsNull();
        await Assert.That(emptyInput).IsFalse();
        await Assert.That(emptyCommand).IsFalse();
        await Assert.That(inputOnly).IsTrue();
        await Assert.That(commandWhileInput).IsFalse();
        await Assert.That(bothInput).IsTrue();
        await Assert.That(bothCommand).IsTrue();
        await Assert.That(inputAfterClear).IsFalse();
        await Assert.That(commandAfterInputClear).IsTrue();
        await Assert.That(commandAfterClear).IsFalse();
    }

    /// <summary>Sequential foreign reads inspect stable existing state without allocating collections.</summary>
    /// <param name="content">Whether to use content elements.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignThreadCanQueryExistingOrAbsentCollections(bool content)
    {
        var fresh = CreateElement(content, false);
        var populated = CreateElement(content, false);
        RoutedCommand inputCommand = new();
        KeyBinding inputBinding = new(inputCommand, Key.S, ModifierKeys.Control);
        _ = GetInputBindings(populated).Add(inputBinding);
        _ = GetCommandBindings(populated).Add(new());
        var inputField = GetField(content, "_inputBindings");
        var commandField = GetField(content, "_commandBindings");
        var freshInput = true;
        var freshCommand = true;
        var populatedInput = false;
        var populatedCommand = false;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                freshInput = ShouldSerializeInput(fresh);
                freshCommand = ShouldSerializeCommand(fresh);
                populatedInput = ShouldSerializeInput(populated);
                populatedCommand = ShouldSerializeCommand(populated);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds));
        var freshInputField = inputField.GetValue(fresh);
        var freshCommandField = commandField.GetValue(fresh);

        await Assert.That(joined).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(freshInput).IsFalse();
        await Assert.That(freshCommand).IsFalse();
        await Assert.That(populatedInput).IsTrue();
        await Assert.That(populatedCommand).IsTrue();
        await Assert.That(freshInputField).IsNull();
        await Assert.That(freshCommandField).IsNull();
    }

    /// <summary>Constructs an owner or subclass without exposing collection state.</summary>
    /// <param name="content">Whether to use the content hierarchy.</param>
    /// <param name="derived">Whether to use a subclass.</param>
    /// <returns>The selected element.</returns>
    private static object CreateElement(bool content, bool derived) => (content, derived) switch
    {
        (true, true) => new DerivedContentElement(),
        (true, false) => new ContentElement(),
        (false, true) => new DerivedUIElement(),
        _ => new UIElement(),
    };

    /// <summary>Finds the lazy collection field on its declaring element type.</summary>
    /// <param name="content">Whether to inspect ContentElement.</param>
    /// <param name="name">The backing field name.</param>
    /// <returns>The requested field.</returns>
    private static FieldInfo GetField(bool content, string name) =>
        (content ? typeof(ContentElement) : typeof(UIElement)).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("The binding collection field is missing.");

    /// <summary>Queries whether input bindings should be serialized.</summary>
    /// <param name="element">The visual or content element.</param>
    /// <returns>The input-binding serialization decision.</returns>
    private static bool ShouldSerializeInput(object element) => element is UIElement visual
        ? visual.ShouldSerializeInputBindings()
        : ((ContentElement)element).ShouldSerializeInputBindings();

    /// <summary>Queries whether command bindings should be serialized.</summary>
    /// <param name="element">The visual or content element.</param>
    /// <returns>The command-binding serialization decision.</returns>
    private static bool ShouldSerializeCommand(object element) => element is UIElement visual
        ? visual.ShouldSerializeCommandBindings()
        : ((ContentElement)element).ShouldSerializeCommandBindings();

    /// <summary>Gets the input collection on the owner thread.</summary>
    /// <param name="element">The visual or content element.</param>
    /// <returns>The input bindings.</returns>
    private static InputBindingCollection GetInputBindings(object element) => element is UIElement visual
        ? visual.InputBindings
        : ((ContentElement)element).InputBindings;

    /// <summary>Gets the command collection on the owner thread.</summary>
    /// <param name="element">The visual or content element.</param>
    /// <returns>The command bindings.</returns>
    private static CommandBindingCollection GetCommandBindings(object element) => element is UIElement visual
        ? visual.CommandBindings
        : ((ContentElement)element).CommandBindings;

    /// <summary>Tests inherited methods on a derived visual element.</summary>
    private sealed class DerivedUIElement : UIElement;

    /// <summary>Tests inherited methods on a derived content element.</summary>
    private sealed class DerivedContentElement : ContentElement;
}
