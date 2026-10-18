// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies command routes, binding eligibility and command-source targets.</summary>
[NotInParallel]
public sealed class RoutedCommandTests
{
    /// <summary>Queries tunnel from the root and then bubble from the explicit target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanExecute_ExplicitTarget_PreviewsThenBubbles()
    {
        var child = new Button();
        var parent = new StackPanel();
        parent.Children.Add(child);
        var command = new RoutedCommand("Run", typeof(RoutedCommandTests));
        var calls = new List<string>();
        object? source = null;
        CommandManager.AddPreviewCanExecuteHandler(parent, (_, e) => calls.Add("parent-preview"));
        CommandManager.AddPreviewCanExecuteHandler(child, (_, e) => calls.Add("child-preview"));
        CommandManager.AddCanExecuteHandler(child, (_, e) => calls.Add("child-query"));
        CommandManager.AddCanExecuteHandler(parent, (_, e) =>
        {
            calls.Add("parent-query");
            e.CanExecute = ReferenceEquals(e.Command, command) && Equals(e.Parameter, "payload");
            source = e.OriginalSource;
        });

        var allowed = command.CanExecute("payload", child);

        await Assert.That(allowed).IsTrue();
        await Assert.That(string.Join(',', calls)).IsEqualTo("parent-preview,child-preview,child-query,parent-query");
        await Assert.That(ReferenceEquals(source, child)).IsTrue();
    }

    /// <summary>A handled preview suppresses the bubbling query while handled-event observers still run.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanExecute_HandledPreview_SuppressesBubble()
    {
        var target = new UIElement();
        var parent = new StackPanel();
        parent.Children.Add(target);
        var command = new RoutedCommand();
        var bubbleCalls = 0;
        var observed = false;
        CommandManager.AddPreviewCanExecuteHandler(parent, (_, e) => e.Handled = true);
        CommandManager.AddCanExecuteHandler(target, (_, e) => bubbleCalls++);
        target.AddHandler(CommandManager.PreviewCanExecuteEvent, new CanExecuteRoutedEventHandler((_, e) => observed = e.Handled), true);

        var allowed = command.CanExecute(null, target);

        await Assert.That(allowed).IsFalse();
        await Assert.That(bubbleCalls).IsEqualTo(0);
        await Assert.That(observed).IsTrue();
    }

    /// <summary>An execution-only binding supplies default eligibility and executes once at an ancestor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Execute_AncestorBinding_UsesTargetAndParameter()
    {
        var target = new UIElement();
        var parent = new StackPanel();
        parent.Children.Add(target);
        var command = new RoutedCommand();
        var count = 0;
        object? source = null;
        object? parameter = null;
        object? sender = null;
        parent.CommandBindings.Add(new(command, (owner, e) =>
        {
            count++;
            sender = owner;
            source = e.OriginalSource;
            parameter = e.Parameter;
        }));

        var allowed = command.CanExecute("payload", target);
        command.Execute("payload", target);

        await Assert.That(allowed).IsTrue();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(sender, parent)).IsTrue();
        await Assert.That(ReferenceEquals(source, target)).IsTrue();
        await Assert.That(parameter).IsEqualTo("payload");
    }

    /// <summary>Execution handlers run only when their own binding permits the command.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Execute_DeniedBinding_DoesNotExecute()
    {
        var target = new UIElement();
        var command = new RoutedCommand();
        var count = 0;
        target.CommandBindings.Add(new(command, (_, e) => count++, (_, e) => e.CanExecute = false));

        var allowed = command.CanExecute(null, target);
        command.Execute(null, target);

        await Assert.That(allowed).IsFalse();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>A preview execution binding can claim the command before bubbling execution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Execute_PreviewBinding_ClaimsExecution()
    {
        var target = new UIElement();
        var parent = new StackPanel();
        parent.Children.Add(target);
        var command = new RoutedCommand();
        var calls = new List<string>();
        var binding = new CommandBinding(command, (_, e) => calls.Add("bubble"));
        binding.PreviewExecuted += (_, e) => calls.Add("preview");
        parent.CommandBindings.Add(binding);
        CommandManager.AddExecutedHandler(target, (_, e) => calls.Add("target-bubble"));

        command.Execute(null, target);

        await Assert.That(string.Join(',', calls)).IsEqualTo("preview");
    }

    /// <summary>Command identity and an explicit target determine which route can execute.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanExecute_UnrelatedCommandAndTarget_AreIgnored()
    {
        var bound = new UIElement();
        var unbound = new UIElement();
        var command = new RoutedCommand("Run", typeof(RoutedCommandTests));
        var different = new RoutedCommand("Run", typeof(RoutedCommandTests));
        bound.CommandBindings.Add(new(command, static (_, _) => { }));

        var matching = command.CanExecute(null, bound);
        var wrongTarget = command.CanExecute(null, unbound);
        var wrongCommand = different.CanExecute(null, bound);

        await Assert.That(matching).IsTrue();
        await Assert.That(wrongTarget).IsFalse();
        await Assert.That(wrongCommand).IsFalse();
    }

    /// <summary>The ICommand contract resolves its route from the current keyboard focus.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Execute_ICommand_UsesKeyboardFocus()
    {
        var target = new TextBox();
        var command = new RoutedCommand();
        var count = 0;
        target.CommandBindings.Add(new(command, (_, e) => count++));
        bool allowed;
        bool focused;
        try
        {
            focused = target.Focus();
            allowed = ((ICommand)command).CanExecute(null);
            ((ICommand)command).Execute(null);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(focused).IsTrue();
        await Assert.That(allowed).IsTrue();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(command.CanExecute(null, null)).IsFalse();
    }

    /// <summary>Bindings on nonvisual content participate in routed command execution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Execute_ContentElement_UsesItsBindings()
    {
        var target = new ContentElement();
        var command = new RoutedCommand();
        var count = 0;
        target.CommandBindings.Add(new(command, (_, e) => count++));

        var allowed = command.CanExecute(null, target);
        command.Execute(null, target);

        await Assert.That(allowed).IsTrue();
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Instance bindings take precedence over registrations on the element class.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Execute_InstanceAndClassBindings_PrefersInstance()
    {
        var command = new RoutedCommand();
        var calls = new List<string>();
        CommandManager.RegisterClassCommandBinding(typeof(UIElement), new(command, (_, e) => calls.Add("class")));
        var instance = new UIElement();
        instance.CommandBindings.Add(new(command, (_, e) => calls.Add("instance")));
        command.Execute(null, instance);
        command.Execute(null, new UIElement());

        await Assert.That(string.Join(',', calls)).IsEqualTo("instance,class");
    }

    /// <summary>Button and menu eligibility and activation follow their explicit command target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommandSources_ExplicitTarget_ControlsEligibilityAndExecution()
    {
        var allowedTarget = new UIElement();
        var deniedTarget = new UIElement();
        var command = new RoutedCommand();
        var calls = new List<string>();
        allowedTarget.CommandBindings.Add(new(command, (_, e) => calls.Add((string)e.Parameter!)));
        var button = new Button { CommandTarget = deniedTarget, CommandParameter = "button", Command = command };
        var menu = new MenuItem { CommandTarget = deniedTarget, CommandParameter = "menu", Command = command };
        var denied = !button.IsEnabled && !menu.IsEnabled;
        button.CommandTarget = allowedTarget;
        menu.CommandTarget = allowedTarget;
        var allowed = button.IsEnabled && menu.IsEnabled;
        try
        {
            button.Arrange(new(0, 0, 40, 40));
            button.DispatchPointerPressed(new(1, 1));
            button.DispatchPointerReleased(new(1, 1));
            menu.Arrange(new(0, 0, 40, 40));
            menu.DispatchPointerPressed(new(1, 1));
            menu.DispatchPointerReleased(new(1, 1));
        }
        finally
        {
            button.Command = null;
            menu.Command = null;
            _ = Keyboard.Focus(null);
        }

        await Assert.That(denied).IsTrue();
        await Assert.That(allowed).IsTrue();
        await Assert.That(string.Join(',', calls)).IsEqualTo("button,menu");
    }

    /// <summary>Explicit invalidation coalesces and refreshes attached command sources on their dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidateRequerySuggested_UpdatesCommandSources()
    {
        var target = new UIElement();
        var allowed = false;
        var queries = 0;
        var command = new RoutedCommand();
        target.CommandBindings.Add(new(command, static (_, _) => { }, (_, e) =>
        {
            queries++;
            e.CanExecute = allowed;
        }));
        var button = new Button { CommandTarget = target, Command = command };
        var initial = button.IsEnabled;
        var before = queries;
        allowed = true;
        CommandManager.InvalidateRequerySuggested();
        CommandManager.InvalidateRequerySuggested();
        button.Dispatcher.Pump();
        var refreshed = button.IsEnabled;
        var refreshQueries = queries - before;
        button.Command = null;

        await Assert.That(initial).IsFalse();
        await Assert.That(refreshed).IsTrue();
        await Assert.That(refreshQueries).IsEqualTo(1);
    }

    /// <summary>Removing command manager helpers removes the exact typed event registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemoveExecutedHandler_DetachesTypedHandler()
    {
        var target = new UIElement();
        var count = 0;
        var command = new RoutedCommand();
        ExecutedRoutedEventHandler handler = (_, e) => count++;
        CommandManager.AddExecutedHandler(target, handler);
        command.Execute(null, target);
        CommandManager.RemoveExecutedHandler(target, handler);
        command.Execute(null, target);

        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Command metadata and mutable display text preserve the constructor-supplied gesture collection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RoutedUICommand_MetadataAndGestures_PreserveIdentity()
    {
        var gestures = new InputGestureCollection();
        var command = new RoutedUICommand("Run job", "Run", typeof(RoutedCommandTests), gestures);
        command.Text = "Run again";

        await Assert.That(command.Name).IsEqualTo("Run");
        await Assert.That(command.Text).IsEqualTo("Run again");
        await Assert.That(command.OwnerType).IsEqualTo(typeof(RoutedCommandTests));
        await Assert.That(ReferenceEquals(command.InputGestures, gestures)).IsTrue();
        await Assert.That(() => command.Text = null!).Throws<ArgumentNullException>();
        await Assert.That(() => new RoutedCommand("", typeof(RoutedCommandTests))).Throws<ArgumentException>();
    }

    /// <summary>An ancestor KeyBinding defaults its command target to the route element that owns the binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyBinding_AncestorInputBinding_ExecutesRoutedCommand()
    {
        var target = new TextBox();
        var parent = new StackPanel();
        parent.Children.Add(target);
        var command = new RoutedCommand("Save", typeof(RoutedCommandTests));
        object? source = null;
        object? parameter = null;
        parent.InputBindings.Add(new KeyBinding(command, Key.S, ModifierKeys.Control) { CommandParameter = "shortcut" });
        parent.CommandBindings.Add(new(command, (_, e) =>
        {
            source = e.OriginalSource;
            parameter = e.Parameter;
        }));
        var key = new KeyEventArgs(Key.S, ModifierKeys.Control) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(ReferenceEquals(source, parent)).IsTrue();
        await Assert.That(parameter).IsEqualTo("shortcut");
    }

    /// <summary>A disabled binding can explicitly continue key routing to a matching ancestor binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyBinding_ContinueRouting_AllowsAncestorFallback()
    {
        var target = new TextBox();
        var parent = new StackPanel();
        parent.Children.Add(target);
        var denied = new RoutedCommand("Denied", typeof(RoutedCommandTests));
        var fallback = new RoutedCommand("Fallback", typeof(RoutedCommandTests));
        var calls = 0;
        target.InputBindings.Add(new KeyBinding(denied, Key.K, ModifierKeys.Control));
        target.CommandBindings.Add(new(denied, static (_, _) => { }, (_, e) => e.ContinueRouting = true));
        parent.InputBindings.Add(new KeyBinding(fallback, Key.K, ModifierKeys.Control));
        parent.CommandBindings.Add(new(fallback, (_, e) => calls++));
        var key = new KeyEventArgs(Key.K, ModifierKeys.Control) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>The most recently declared instance shortcut wins when gestures are duplicated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyBinding_DuplicateInstanceGestures_PrefersLastRegistration()
    {
        var target = new UIElement();
        var first = new RoutedCommand("First", typeof(RoutedCommandTests));
        var last = new RoutedCommand("Last", typeof(RoutedCommandTests));
        var calls = new List<string>();
        target.InputBindings.Add(new KeyBinding(first, Key.F9, ModifierKeys.None));
        target.InputBindings.Add(new KeyBinding(last, Key.F9, ModifierKeys.None));
        target.CommandBindings.Add(new(first, (_, _) => calls.Add("first")));
        target.CommandBindings.Add(new(last, (_, _) => calls.Add("last")));
        var key = new KeyEventArgs(Key.F9) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(string.Join(',', calls)).IsEqualTo("last");
    }

    /// <summary>The most recently declared class shortcut wins within the derived registration group.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyBinding_DuplicateClassGestures_PrefersLastRegistration()
    {
        var first = new RoutedCommand("First", typeof(RoutedCommandTests));
        var last = new RoutedCommand("Last", typeof(RoutedCommandTests));
        CommandManager.RegisterClassInputBinding(typeof(DuplicateClassInputTarget), new KeyBinding(first, Key.F10, ModifierKeys.None));
        CommandManager.RegisterClassInputBinding(typeof(DuplicateClassInputTarget), new KeyBinding(last, Key.F10, ModifierKeys.None));
        var target = new DuplicateClassInputTarget();
        var calls = new List<string>();
        target.CommandBindings.Add(new(first, (_, _) => calls.Add("first")));
        target.CommandBindings.Add(new(last, (_, _) => calls.Add("last")));
        var key = new KeyEventArgs(Key.F10) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(string.Join(',', calls)).IsEqualTo("last");
    }

    /// <summary>Default command gestures are discovered through the matching route binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RoutedCommand_DefaultGesture_ExecutesMatchingBinding()
    {
        var gestures = new InputGestureCollection { new KeyGesture(Key.F5) };
        var command = new RoutedCommand("Refresh", typeof(RoutedCommandTests), gestures);
        var target = new UIElement();
        var calls = 0;
        target.CommandBindings.Add(new(command, (_, e) => calls++));
        var key = new KeyEventArgs(Key.F5) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>KeyGesture validates combinations and KeyBinding synchronizes its WPF projections.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyGesture_ValidationAndProjection_MatchShortcutContract()
    {
        var command = new RoutedCommand();
        var binding = new KeyBinding { Command = command, Key = Key.S, Modifiers = ModifierKeys.Control };
        var gesture = (KeyGesture)binding.Gesture!;
        var clone = (KeyBinding)binding.Clone();

        await Assert.That(gesture.Key).IsEqualTo(Key.S);
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Control);
        await Assert.That(gesture.GetDisplayStringForCulture(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo("Ctrl+S");
        await Assert.That(clone.Key).IsEqualTo(Key.S);
        await Assert.That(clone.Modifiers).IsEqualTo(ModifierKeys.Control);
        await Assert.That(() => new KeyGesture(Key.S)).Throws<NotSupportedException>();
        await Assert.That(() => new KeyGesture(Key.A, ModifierKeys.Shift)).Throws<NotSupportedException>();
        await Assert.That(() => new KeyGesture(Key.LeftCtrl, ModifierKeys.Control)).Throws<NotSupportedException>();
        await Assert.That(new KeyGesture(Key.None).Key).IsEqualTo(Key.None);
        await Assert.That(new KeyGesture(Key.Escape).Key).IsEqualTo(Key.Escape);
        await Assert.That(new KeyGesture(Key.Delete).Key).IsEqualTo(Key.Delete);
        await Assert.That(new KeyGesture(Key.Enter).Key).IsEqualTo(Key.Enter);
    }

    /// <summary>Class-level input registrations become immutable just as they do in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisterClassInputBinding_FreezesRegisteredBinding()
    {
        var command = new RoutedCommand();
        var binding = new KeyBinding(command, Key.F12, ModifierKeys.Control);

        CommandManager.RegisterClassInputBinding(typeof(ClassInputTarget), binding);

        await Assert.That(binding.IsFrozen).IsTrue();
        await Assert.That(() => binding.Modifiers = ModifierKeys.Shift).Throws<InvalidOperationException>();
    }

    /// <summary>The command event args and input binding expose the same public construction and clone surface as WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicApi_CommandEventArgsAndInputBinding_MatchWpfSurface()
    {
        const System.Reflection.BindingFlags publicInstance = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
        const System.Reflection.BindingFlags declaredPublicInstance = publicInstance | System.Reflection.BindingFlags.DeclaredOnly;

        await Assert.That(typeof(CanExecuteRoutedEventArgs).GetConstructors(publicInstance)).IsEmpty();
        await Assert.That(typeof(ExecutedRoutedEventArgs).GetConstructors(publicInstance)).IsEmpty();
        await Assert.That(typeof(InputBinding).GetMethod(nameof(Freezable.Clone), declaredPublicInstance)).IsNull();
        await Assert.That(typeof(InputBinding).GetMethod(nameof(Freezable.CloneCurrentValue), declaredPublicInstance)).IsNull();
    }

    /// <summary>Provides an isolated class-registration target for immutable binding verification.</summary>
    private sealed class ClassInputTarget : UIElement;

    /// <summary>Provides an isolated class-registration target for duplicate gesture precedence.</summary>
    private sealed class DuplicateClassInputTarget : UIElement;
}
