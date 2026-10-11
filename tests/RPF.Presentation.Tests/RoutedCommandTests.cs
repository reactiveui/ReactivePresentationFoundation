// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies command routes, binding eligibility and command-source targets.</summary>
[NotInParallel]
public sealed class RoutedCommandTests
{
    /// <summary>The repeated command parameter used by routing checks.</summary>
    private const string Payload = "payload";

    /// <summary>The repeated name used by command identity checks.</summary>
    private const string RunCommandName = "Run";

    /// <summary>The repeated first command name used by duplicate gesture checks.</summary>
    private const string FirstCommandName = "First";

    /// <summary>The repeated last command name used by duplicate gesture checks.</summary>
    private const string LastCommandName = "Last";

    /// <summary>The command name used by fallback gesture checks.</summary>
    private const string FallbackCommandName = "Fallback";

    /// <summary>The expected first callback label for duplicate gesture checks.</summary>
    private const string FirstCall = "first";

    /// <summary>The expected last callback label for duplicate gesture checks.</summary>
    private const string LastCall = "last";

    /// <summary>The width and height used for command source hit testing.</summary>
    private const int CommandSourceSize = 40;

    /// <summary>The maximum duration of the isolated dispatcher scenario.</summary>
    private const int DispatcherScenarioTimeoutSeconds = 10;

    /// <summary>Queries tunnel from the root and then bubble from the explicit target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanExecuteExplicitTargetPreviewsThenBubbles()
    {
        var child = new Button();
        var parent = new StackPanel();
        _ = parent.Children.Add(child);
        var command = new RoutedCommand(RunCommandName, typeof(RoutedCommandTests));
        var calls = new List<string>();
        object? source = null;
        CommandManager.AddPreviewCanExecuteHandler(parent, (_, e) => calls.Add("parent-preview"));
        CommandManager.AddPreviewCanExecuteHandler(child, (_, e) => calls.Add("child-preview"));
        CommandManager.AddCanExecuteHandler(child, (_, e) => calls.Add("child-query"));
        CommandManager.AddCanExecuteHandler(parent, (_, e) =>
        {
            calls.Add("parent-query");
            e.CanExecute = ReferenceEquals(e.Command, command) && Equals(e.Parameter, Payload);
            source = e.OriginalSource;
        });

        var allowed = command.CanExecute(Payload, child);

        await Assert.That(allowed).IsTrue();
        await Assert.That(string.Join(',', calls)).IsEqualTo("parent-preview,child-preview,child-query,parent-query");
        await Assert.That(ReferenceEquals(source, child)).IsTrue();
    }

    /// <summary>A handled preview suppresses the bubbling query while handled-event observers still run.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanExecuteHandledPreviewSuppressesBubble()
    {
        var target = new UIElement();
        var parent = new StackPanel();
        _ = parent.Children.Add(target);
        var command = new RoutedCommand();
        var bubbleCalls = 0;
        var observed = false;
        CommandManager.AddPreviewCanExecuteHandler(parent, static (_, e) => e.Handled = true);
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
    public async Task ExecuteAncestorBindingUsesTargetAndParameter()
    {
        var target = new UIElement();
        var parent = new StackPanel();
        _ = parent.Children.Add(target);
        var command = new RoutedCommand();
        var count = 0;
        object? source = null;
        object? parameter = null;
        object? sender = null;
        _ = parent.CommandBindings.Add(new(command, (owner, e) =>
        {
            count++;
            sender = owner;
            source = e.OriginalSource;
            parameter = e.Parameter;
        }));

        var allowed = command.CanExecute(Payload, target);
        command.Execute(Payload, target);

        await Assert.That(allowed).IsTrue();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(sender, parent)).IsTrue();
        await Assert.That(ReferenceEquals(source, target)).IsTrue();
        await Assert.That(parameter).IsEqualTo(Payload);
    }

    /// <summary>Execution handlers run only when their own binding permits the command.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExecuteDeniedBindingDoesNotExecute()
    {
        var target = new UIElement();
        var command = new RoutedCommand();
        var count = 0;
        _ = target.CommandBindings.Add(new(command, (_, e) => count++, static (_, e) => e.CanExecute = false));

        var allowed = command.CanExecute(null, target);
        command.Execute(null, target);

        await Assert.That(allowed).IsFalse();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>A preview execution binding can claim the command before bubbling execution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExecutePreviewBindingClaimsExecution()
    {
        var target = new UIElement();
        var parent = new StackPanel();
        _ = parent.Children.Add(target);
        var command = new RoutedCommand();
        var calls = new List<string>();
        var binding = new CommandBinding(command, (_, e) => calls.Add("bubble"));
        binding.PreviewExecuted += (_, e) => calls.Add("preview");
        _ = parent.CommandBindings.Add(binding);
        CommandManager.AddExecutedHandler(target, (_, e) => calls.Add("target-bubble"));

        command.Execute(null, target);

        await Assert.That(string.Join(',', calls)).IsEqualTo("preview");
    }

    /// <summary>Command identity and an explicit target determine which route can execute.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanExecuteUnrelatedCommandAndTargetAreIgnored()
    {
        var bound = new UIElement();
        var unbound = new UIElement();
        var command = new RoutedCommand(RunCommandName, typeof(RoutedCommandTests));
        var different = new RoutedCommand(RunCommandName, typeof(RoutedCommandTests));
        _ = bound.CommandBindings.Add(new(command, static (_, _) => { }));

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
    public async Task ExecuteICommandUsesKeyboardFocus()
    {
        var target = new TextBox();
        var command = new RoutedCommand();
        var count = 0;
        _ = target.CommandBindings.Add(new(command, (_, e) => count++));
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
    public async Task ExecuteContentElementUsesItsBindings()
    {
        var target = new ContentElement();
        var command = new RoutedCommand();
        var count = 0;
        _ = target.CommandBindings.Add(new(command, (_, e) => count++));

        var allowed = command.CanExecute(null, target);
        command.Execute(null, target);

        await Assert.That(allowed).IsTrue();
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Instance bindings take precedence over registrations on the element class.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExecuteInstanceAndClassBindingsPrefersInstance()
    {
        var command = new RoutedCommand();
        var calls = new List<string>();
        CommandManager.RegisterClassCommandBinding(typeof(UIElement), new(command, (_, e) => calls.Add("class")));
        var instance = new UIElement();
        _ = instance.CommandBindings.Add(new(command, (_, e) => calls.Add("instance")));
        command.Execute(null, instance);
        command.Execute(null, new UIElement());

        await Assert.That(string.Join(',', calls)).IsEqualTo("instance,class");
    }

    /// <summary>Button and menu eligibility and activation follow their explicit command target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommandSourcesExplicitTargetControlsEligibilityAndExecution()
    {
        var allowedTarget = new UIElement();
        var deniedTarget = new UIElement();
        var command = new RoutedCommand();
        var calls = new List<string>();
        _ = allowedTarget.CommandBindings.Add(new(command, (_, e) => calls.Add((string)e.Parameter!)));
        var button = new Button { CommandTarget = deniedTarget, CommandParameter = "button", Command = command };
        var menu = new MenuItem { CommandTarget = deniedTarget, CommandParameter = "menu", Command = command };
        var denied = !button.IsEnabled && !menu.IsEnabled;
        button.CommandTarget = allowedTarget;
        menu.CommandTarget = allowedTarget;
        var allowed = button.IsEnabled && menu.IsEnabled;
        try
        {
            button.Arrange(new(0, 0, CommandSourceSize, CommandSourceSize));
            button.DispatchPointerPressed(new(1, 1));
            button.DispatchPointerReleased(new(1, 1));
            menu.Arrange(new(0, 0, CommandSourceSize, CommandSourceSize));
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
    public async Task InvalidateRequerySuggestedUpdatesCommandSources()
    {
        var completion = new TaskCompletionSource<(bool Initial, bool Refreshed, int RefreshQueries)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var target = new UIElement();
                var allowed = false;
                var queries = 0;
                var command = new RoutedCommand();
                _ = target.CommandBindings.Add(new(command, static (_, _) => { }, (_, e) =>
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
                var result = (initial, button.IsEnabled, queries - before);
                button.Command = null;
                completion.SetResult(result);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();

        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(DispatcherScenarioTimeoutSeconds));
        await Assert.That(result.Initial).IsFalse();
        await Assert.That(result.Refreshed).IsTrue();
        await Assert.That(result.RefreshQueries).IsEqualTo(1);
    }

    /// <summary>Removing command manager helpers removes the exact typed event registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemoveExecutedHandlerDetachesTypedHandler()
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
    public async Task RoutedUICommandMetadataAndGesturesPreserveIdentity()
    {
        var gestures = new InputGestureCollection();
        var command = new RoutedUICommand("Run job", "Run", typeof(RoutedCommandTests), gestures);
        command.Text = "Run again";

        await Assert.That(command.Name).IsEqualTo("Run");
        await Assert.That(command.Text).IsEqualTo("Run again");
        await Assert.That(command.OwnerType).IsEqualTo(typeof(RoutedCommandTests));
        await Assert.That(ReferenceEquals(command.InputGestures, gestures)).IsTrue();
        await Assert.That(() => command.Text = null!).Throws<ArgumentNullException>();
        await Assert.That(static () => new RoutedCommand(string.Empty, typeof(RoutedCommandTests))).Throws<ArgumentException>();
    }

    /// <summary>An ancestor KeyBinding defaults its command target to the route element that owns the binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyBindingAncestorInputBindingExecutesRoutedCommand()
    {
        var target = new TextBox();
        var parent = new StackPanel();
        _ = parent.Children.Add(target);
        var command = new RoutedCommand("Save", typeof(RoutedCommandTests));
        object? source = null;
        object? parameter = null;
        _ = parent.InputBindings.Add(new KeyBinding(command, Key.S, ModifierKeys.Control) { CommandParameter = "shortcut" });
        _ = parent.CommandBindings.Add(new(command, (_, e) =>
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
    public async Task KeyBindingContinueRoutingAllowsAncestorFallback()
    {
        var target = new TextBox();
        var parent = new StackPanel();
        _ = parent.Children.Add(target);
        var denied = new RoutedCommand("Denied", typeof(RoutedCommandTests));
        var fallback = new RoutedCommand(FallbackCommandName, typeof(RoutedCommandTests));
        var calls = 0;
        _ = target.InputBindings.Add(new KeyBinding(denied, Key.K, ModifierKeys.Control));
        _ = target.CommandBindings.Add(new(denied, static (_, _) => { }, static (_, e) => e.ContinueRouting = true));
        _ = parent.InputBindings.Add(new KeyBinding(fallback, Key.K, ModifierKeys.Control));
        _ = parent.CommandBindings.Add(new(fallback, (_, e) => calls++));
        var key = new KeyEventArgs(Key.K, ModifierKeys.Control) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>NotACommand suppresses a local shortcut without handling the input or querying the sentinel.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NotACommandSuppressesLocalShortcutAndAllowsAncestor()
    {
        var target = new TextBox();
        var parent = new StackPanel();
        _ = parent.Children.Add(target);
        var local = new RoutedCommand("Local", typeof(RoutedCommandTests));
        var ancestor = new RoutedCommand("Ancestor", typeof(RoutedCommandTests));
        var localCalls = 0;
        var ancestorCalls = 0;
        var sentinelQueries = 0;
        _ = target.InputBindings.Add(new KeyBinding(local, Key.F10, ModifierKeys.None));
        _ = target.InputBindings.Add(new KeyBinding(ApplicationCommands.NotACommand, Key.F10, ModifierKeys.None));
        _ = target.CommandBindings.Add(new(local, (_, _) => localCalls++));
        _ = target.CommandBindings.Add(new(ApplicationCommands.NotACommand, static (_, _) => { }, (_, args) =>
        {
            sentinelQueries++;
            args.CanExecute = true;
        }));
        _ = parent.InputBindings.Add(new KeyBinding(ancestor, Key.F10, ModifierKeys.None));
        _ = parent.CommandBindings.Add(new(ancestor, (_, _) => ancestorCalls++));
        var key = new KeyEventArgs(Key.F10) { RoutedEvent = UIElement.KeyDownEvent };
        target.RaiseEvent(key);
        await Assert.That(localCalls).IsEqualTo(0);
        await Assert.That(sentinelQueries).IsEqualTo(0);
        await Assert.That(ancestorCalls).IsEqualTo(1);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>An isolated NotACommand binding leaves its matching key unhandled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NotACommandLeavesKeyUnhandled()
    {
        var target = new UIElement();
        _ = target.InputBindings.Add(new KeyBinding(ApplicationCommands.NotACommand, Key.F10, ModifierKeys.None));
        var key = new KeyEventArgs(Key.F10) { RoutedEvent = UIElement.KeyDownEvent };
        target.RaiseEvent(key);
        await Assert.That(key.Handled).IsFalse();
    }

    /// <summary>The most recently declared instance shortcut wins when gestures are duplicated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyBindingDuplicateInstanceGesturesPrefersLastRegistration()
    {
        var target = new UIElement();
        var first = new RoutedCommand(FirstCommandName, typeof(RoutedCommandTests));
        var last = new RoutedCommand(LastCommandName, typeof(RoutedCommandTests));
        var calls = new List<string>();
        _ = target.InputBindings.Add(new KeyBinding(first, Key.F9, ModifierKeys.None));
        _ = target.InputBindings.Add(new KeyBinding(last, Key.F9, ModifierKeys.None));
        _ = target.CommandBindings.Add(new(first, (_, _) => calls.Add(FirstCall)));
        _ = target.CommandBindings.Add(new(last, (_, _) => calls.Add(LastCall)));
        var key = new KeyEventArgs(Key.F9) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(string.Join(',', calls)).IsEqualTo(LastCall);
    }

    /// <summary>The most recently declared class shortcut wins within the derived registration group.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyBindingDuplicateClassGesturesPrefersLastRegistration()
    {
        var first = new RoutedCommand(FirstCommandName, typeof(RoutedCommandTests));
        var last = new RoutedCommand(LastCommandName, typeof(RoutedCommandTests));
        CommandManager.RegisterClassInputBinding(typeof(DuplicateClassInputTarget), new KeyBinding(first, Key.F10, ModifierKeys.None));
        CommandManager.RegisterClassInputBinding(typeof(DuplicateClassInputTarget), new KeyBinding(last, Key.F10, ModifierKeys.None));
        var target = new DuplicateClassInputTarget();
        var calls = new List<string>();
        _ = target.CommandBindings.Add(new(first, (_, _) => calls.Add(FirstCall)));
        _ = target.CommandBindings.Add(new(last, (_, _) => calls.Add(LastCall)));
        var key = new KeyEventArgs(Key.F10) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(string.Join(',', calls)).IsEqualTo(LastCall);
    }

    /// <summary>Default command gestures are discovered through the matching route binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RoutedCommandDefaultGestureExecutesMatchingBinding()
    {
        var gestures = new InputGestureCollection { new KeyGesture(Key.F5) };
        var command = new RoutedCommand("Refresh", typeof(RoutedCommandTests), gestures);
        var target = new UIElement();
        var calls = 0;
        _ = target.CommandBindings.Add(new(command, (_, e) => calls++));
        var key = new KeyEventArgs(Key.F5) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>KeyGesture validates combinations and KeyBinding synchronizes its WPF projections.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyGestureValidationAndProjectionMatchShortcutContract()
    {
        var command = new RoutedCommand();
        var binding = new KeyBinding { Command = command, Key = Key.S, Modifiers = ModifierKeys.Control };
        var gesture = (KeyGesture)binding.Gesture!;
        var clone = (KeyBinding)binding.Clone();

        await Assert.That(gesture.Key).IsEqualTo(Key.S);
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Control);
        await Assert.That(gesture.GetDisplayStringForCulture(CultureInfo.InvariantCulture)).IsEqualTo("Ctrl+S");
        await Assert.That(clone.Key).IsEqualTo(Key.S);
        await Assert.That(clone.Modifiers).IsEqualTo(ModifierKeys.Control);
        await Assert.That(static () => new KeyGesture(Key.S)).Throws<NotSupportedException>();
        await Assert.That(static () => new KeyGesture(Key.A, ModifierKeys.Shift)).Throws<NotSupportedException>();
        await Assert.That(static () => new KeyGesture(Key.LeftCtrl, ModifierKeys.Control)).Throws<NotSupportedException>();
        await Assert.That(new KeyGesture(Key.None).Key).IsEqualTo(Key.None);
        await Assert.That(new KeyGesture(Key.Escape).Key).IsEqualTo(Key.Escape);
        await Assert.That(new KeyGesture(Key.Delete).Key).IsEqualTo(Key.Delete);
        await Assert.That(new KeyGesture(Key.Enter).Key).IsEqualTo(Key.Enter);
    }

    /// <summary>Property changes retain a gesture even when its key is None.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyBindingProjectsIncompleteGesture()
    {
        var binding = new KeyBinding();
        await Assert.That(binding.Gesture).IsNull();
        binding.Modifiers = ModifierKeys.Control;
        var modifiersOnly = (KeyGesture)binding.Gesture!;
        await Assert.That(modifiersOnly.Key).IsEqualTo(Key.None);
        await Assert.That(modifiersOnly.Modifiers).IsEqualTo(ModifierKeys.Control);
        binding.Key = Key.A;
        binding.Modifiers = ModifierKeys.None;
        var unmodified = (KeyGesture)binding.Gesture!;
        await Assert.That(unmodified.Key).IsEqualTo(Key.A);
        await Assert.That(unmodified.Modifiers).IsEqualTo(ModifierKeys.None);
        binding.Key = Key.None;
        await Assert.That(((KeyGesture)binding.Gesture!).Key).IsEqualTo(Key.None);
    }

    /// <summary>Input bindings can clear an assigned command while retaining their gesture.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyBindingCommandCanBeCleared()
    {
        var binding = new KeyBinding { Command = ApplicationCommands.Copy, Key = Key.F9 };
        binding.Command = null!;
        await Assert.That(binding.Command).IsNull();
        await Assert.That(binding.ReadLocalValue(InputBinding.CommandProperty)).IsNull();
        await Assert.That(((KeyGesture)binding.Gesture!).Key).IsEqualTo(Key.F9);
    }

    /// <summary>Unassigned input bindings do not evaluate their gestures or hide a valid earlier shortcut.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnassignedInputBindingSkipsGestureAndAllowsFallback()
    {
        var target = new UIElement();
        var command = new RoutedCommand();
        var calls = 0;
        var gesture = new CountingGesture();
        var unassigned = new InputBinding(command, gesture) { Command = null! };
        _ = target.InputBindings.Add(new KeyBinding(command, Key.F9, ModifierKeys.None));
        _ = target.InputBindings.Add(unassigned);
        _ = target.CommandBindings.Add(new(command, (_, _) => calls++));
        var key = new KeyEventArgs(Key.F9) { RoutedEvent = UIElement.KeyDownEvent };
        target.RaiseEvent(key);
        await Assert.That(gesture.Calls).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>A gesture that clears its command stops its own group before command gestures are searched.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearingCommandDuringMatchSkipsRemainingLocalBindings()
    {
        var target = new UIElement();
        var earlier = new RoutedCommand();
        var fallback = new RoutedCommand(FallbackCommandName, typeof(RoutedCommandTests), new InputGestureCollection { new KeyGesture(Key.F9) });
        var earlierCalls = 0;
        var fallbackCalls = 0;
        var gesture = new ClearingGesture();
        var clearing = new InputBinding(earlier, gesture);
        gesture.Binding = clearing;
        _ = target.InputBindings.Add(new KeyBinding(earlier, Key.F9, ModifierKeys.None));
        _ = target.InputBindings.Add(clearing);
        _ = target.CommandBindings.Add(new(earlier, (_, _) => earlierCalls++));
        _ = target.CommandBindings.Add(new(fallback, (_, _) => fallbackCalls++));
        var key = new KeyEventArgs(Key.F9) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(earlierCalls).IsEqualTo(0);
        await Assert.That(fallbackCalls).IsEqualTo(1);
        await Assert.That(clearing.Command).IsNull();
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>The command gesture retains the target and parameter of a matching binding that clears its command.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearedBindingCarriesTargetAndParameterToCommandGesture()
    {
        var routeTarget = new UIElement();
        var commandTarget = new UIElement();
        var fallback = new RoutedCommand(FallbackCommandName, typeof(RoutedCommandTests), new InputGestureCollection { new KeyGesture(Key.F9) });
        var gesture = new ClearingGesture();
        var clearing = new InputBinding(new RoutedCommand(), gesture) { CommandTarget = commandTarget, CommandParameter = Payload };
        gesture.Binding = clearing;
        _ = routeTarget.InputBindings.Add(clearing);
        _ = routeTarget.CommandBindings.Add(new(fallback, static (_, _) => { }));
        object? observedParameter = null;
        object? observedSource = null;
        _ = commandTarget.CommandBindings.Add(new(fallback, (_, args) =>
        {
            observedParameter = args.Parameter;
            observedSource = args.OriginalSource;
        }));
        var key = new KeyEventArgs(Key.F9) { RoutedEvent = UIElement.KeyDownEvent };

        routeTarget.RaiseEvent(key);

        await Assert.That(observedParameter).IsEqualTo(Payload);
        await Assert.That(observedSource).IsSameReferenceAs(commandTarget);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>A gesture can replace a later-to-be-examined entry during matching.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GestureMatchObservesReplacedInputBinding()
    {
        var target = new UIElement();
        var earlier = new RoutedCommand();
        var replacement = new RoutedCommand();
        var earlierCalls = 0;
        var replacementCalls = 0;
        var gesture = new ReplacingGesture(target.InputBindings, new KeyBinding(replacement, Key.F9, ModifierKeys.None));
        _ = target.InputBindings.Add(new KeyBinding(earlier, Key.F9, ModifierKeys.None));
        _ = target.InputBindings.Add(new(earlier, gesture));
        _ = target.CommandBindings.Add(new(earlier, (_, _) => earlierCalls++));
        _ = target.CommandBindings.Add(new(replacement, (_, _) => replacementCalls++));
        var key = new KeyEventArgs(Key.F9) { RoutedEvent = UIElement.KeyDownEvent };

        target.RaiseEvent(key);

        await Assert.That(earlierCalls).IsEqualTo(0);
        await Assert.That(replacementCalls).IsEqualTo(1);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>Class-level input registrations become immutable just as they do in WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisterClassInputBindingFreezesRegisteredBinding()
    {
        var command = new RoutedCommand();
        var binding = new KeyBinding(command, Key.F12, ModifierKeys.Control);

        var target = new ClassInputTarget();
        CommandManager.RegisterClassInputBinding(target.GetType(), binding);

        await Assert.That(binding.IsFrozen).IsTrue();
        await Assert.That(() => binding.Modifiers = ModifierKeys.Shift).Throws<InvalidOperationException>();
    }

    /// <summary>The command event args and input binding expose the same public construction and clone surface as WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicApiCommandEventArgsAndInputBindingMatchWpfSurface()
    {
        const BindingFlags publicInstance = BindingFlags.Public | BindingFlags.Instance;
        const BindingFlags declaredPublicInstance = publicInstance | BindingFlags.DeclaredOnly;

        await Assert.That(typeof(CanExecuteRoutedEventArgs).GetConstructors(publicInstance)).IsEmpty();
        await Assert.That(typeof(ExecutedRoutedEventArgs).GetConstructors(publicInstance)).IsEmpty();
        await Assert.That(typeof(InputBinding).GetMethod(nameof(Freezable.Clone), declaredPublicInstance)).IsNull();
        await Assert.That(typeof(InputBinding).GetMethod(nameof(Freezable.CloneCurrentValue), declaredPublicInstance)).IsNull();
    }

    /// <summary>Provides an isolated class-registration target for immutable binding verification.</summary>
    private sealed class ClassInputTarget : UIElement;

    /// <summary>Provides an isolated class-registration target for duplicate gesture precedence.</summary>
    private sealed class DuplicateClassInputTarget : UIElement;

    /// <summary>Records whether an unassigned input binding evaluates its gesture.</summary>
    private sealed class CountingGesture : InputGesture
    {
        /// <summary>Gets the number of match attempts.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
        {
            Calls++;
            return false;
        }
    }

    /// <summary>Clears its binding while reporting a match.</summary>
    private sealed class ClearingGesture : InputGesture
    {
        /// <summary>Gets or sets the binding to clear.</summary>
        public InputBinding Binding { get; set; } = null!;

        /// <inheritdoc/>
        public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
        {
            Binding.Command = null!;
            return true;
        }
    }

    /// <summary>Replaces an earlier binding during matching without matching itself.</summary>
    /// <param name="bindings">The live binding collection.</param>
    /// <param name="replacement">The replacement binding.</param>
    private sealed class ReplacingGesture(InputBindingCollection bindings, InputBinding replacement) : InputGesture
    {
        /// <inheritdoc/>
        public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
        {
            bindings[0] = replacement;
            return false;
        }
    }
}
