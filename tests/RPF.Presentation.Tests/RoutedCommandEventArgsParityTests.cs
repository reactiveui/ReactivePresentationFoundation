// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks routed command argument behavior against the WPF source and public metadata.</summary>
public sealed class RoutedCommandEventArgsParityTests
{
    /// <summary>The WPF command payload property name.</summary>
    private const string CommandPropertyName = "Command";

    /// <summary>The WPF parameter payload property name.</summary>
    private const string ParameterPropertyName = "Parameter";

    /// <summary>The internal constructor rejects a null command and preserves the parameter identity.</summary>
    /// <param name="type">The event argument type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(CanExecuteRoutedEventArgs))]
    [Arguments(typeof(ExecutedRoutedEventArgs))]
    public async Task ConstructorValidatesCommandAndPreservesPayload(Type type)
    {
        var constructor = GetConstructor(type);
        var failure = CaptureInvocation(() => constructor.Invoke([null, null]));
        var command = new RoutedCommand();
        var parameter = new object();
        var args = constructor.Invoke([command, parameter]);
        var nullParameter = constructor.Invoke([command, null]);

        await Assert.That(failure).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)failure!).ParamName).IsEqualTo("command");
        await Assert.That(type.GetProperty(CommandPropertyName)!.GetValue(args)).IsSameReferenceAs(command);
        await Assert.That(type.GetProperty(ParameterPropertyName)!.GetValue(args)).IsSameReferenceAs(parameter);
        await Assert.That(type.GetProperty(ParameterPropertyName)!.GetValue(nullParameter)).IsNull();
    }

    /// <summary>Dispatch converts the target to a DependencyObject before invoking the typed handler.</summary>
    /// <param name="type">The event argument type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(CanExecuteRoutedEventArgs))]
    [Arguments(typeof(ExecutedRoutedEventArgs))]
    public async Task DispatchUsesDependencyObjectTargetAndTypedHandler(Type type)
    {
        const int expectedCalls = 3;
        var args = GetConstructor(type).Invoke([new RoutedCommand(), null]);
        var dispatch = GetDispatch(type);
        object? sender = null;
        object? delivered = null;
        var calls = 0;
        Delegate handler = type == typeof(CanExecuteRoutedEventArgs)
            ? new CanExecuteRoutedEventHandler((value, eventArgs) =>
            {
                sender = value;
                delivered = eventArgs;
                calls++;
            })
            : new ExecutedRoutedEventHandler((value, eventArgs) =>
            {
                sender = value;
                delivered = eventArgs;
                calls++;
            });
        var target = new DependencyObject();

        _ = dispatch.Invoke(args, [handler, target]);
        var firstSender = sender;
        var firstArgs = delivered;
        _ = dispatch.Invoke(args, [handler, new object()]);
        var secondSender = sender;
        _ = dispatch.Invoke(args, [handler, null]);
        var nullSender = sender;
        var wrongHandler = CaptureInvocation(() => dispatch.Invoke(args, [(Action)(static () => { }), target]));
        var missingHandler = CaptureInvocation(() => dispatch.Invoke(args, [null, target]));

        await Assert.That(calls).IsEqualTo(expectedCalls);
        await Assert.That(firstSender).IsSameReferenceAs(target);
        await Assert.That(firstArgs).IsSameReferenceAs(args);
        await Assert.That(secondSender).IsNull();
        await Assert.That(nullSender).IsNull();
        await Assert.That(wrongHandler).IsTypeOf<InvalidCastException>();
        await Assert.That(missingHandler).IsTypeOf<NullReferenceException>();
    }

    /// <summary>Public payload and protected handler metadata follow WPF's explicit accessors.</summary>
    /// <param name="type">The event argument type.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(typeof(CanExecuteRoutedEventArgs))]
    [Arguments(typeof(ExecutedRoutedEventArgs))]
    public async Task PublicAndProtectedMetadataMatchesWpf(Type type)
    {
        var dispatch = GetDispatch(type);
        var parameters = dispatch.GetParameters();
        var nullability = new NullabilityInfoContext();
        await Assert.That(type.GetConstructors()).IsEmpty();
        await Assert.That(dispatch.IsFamily).IsTrue();
        await Assert.That(parameters[0].Name).IsEqualTo("genericHandler");
        await Assert.That(parameters[1].Name).IsEqualTo("target");
        await Assert.That(nullability.Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(parameters[1]).ReadState).IsEqualTo(NullabilityState.Unknown);

        var propertyNames = type == typeof(CanExecuteRoutedEventArgs)
            ? new[] { CommandPropertyName, ParameterPropertyName, "CanExecute", "ContinueRouting" }
            : new[] { CommandPropertyName, ParameterPropertyName };
        foreach (var name in propertyNames)
        {
            var property = type.GetProperty(name)!;
            await Assert.That(property.GetMethod!.IsDefined(typeof(CompilerGeneratedAttribute), false)).IsFalse();
            if (property.SetMethod is not null)
            {
                await Assert.That(property.SetMethod.IsDefined(typeof(CompilerGeneratedAttribute), false)).IsFalse();
            }
        }

        await Assert.That(nullability.Create(type.GetProperty(CommandPropertyName)!).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(type.GetProperty(ParameterPropertyName)!).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Eligibility flags are initially false and remain independently writable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EligibilityFlagsAreIndependent()
    {
        var args = (CanExecuteRoutedEventArgs)GetConstructor(typeof(CanExecuteRoutedEventArgs)).Invoke([new RoutedCommand(), null]);
        await Assert.That(args.CanExecute).IsFalse();
        await Assert.That(args.ContinueRouting).IsFalse();
        args.CanExecute = true;
        await Assert.That(args.ContinueRouting).IsFalse();
        args.ContinueRouting = true;
        args.CanExecute = false;
        await Assert.That(args.ContinueRouting).IsTrue();
        await Assert.That(args.CanExecute).IsFalse();
    }

    /// <summary>Real routed commands deliver the same target and payload through both event types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoutedCommandDeliversTypedEventsToTarget()
    {
        var target = new UIElement();
        var command = new RoutedCommand();
        var parameter = new object();
        object? querySender = null;
        object? executeSender = null;
        CanExecuteRoutedEventArgs? query = null;
        ExecutedRoutedEventArgs? execution = null;
        CommandManager.AddCanExecuteHandler(target, (sender, args) =>
        {
            querySender = sender;
            query = args;
            args.CanExecute = true;
        });
        CommandManager.AddExecutedHandler(target, (sender, args) =>
        {
            executeSender = sender;
            execution = args;
        });

        var canExecute = command.CanExecute(parameter, target);
        command.Execute(parameter, target);

        await Assert.That(canExecute).IsTrue();
        await Assert.That(querySender).IsSameReferenceAs(target);
        await Assert.That(executeSender).IsSameReferenceAs(target);
        await Assert.That(query!.Command).IsSameReferenceAs(command);
        await Assert.That(query.Parameter).IsSameReferenceAs(parameter);
        await Assert.That(execution!.Command).IsSameReferenceAs(command);
        await Assert.That(execution.Parameter).IsSameReferenceAs(parameter);
    }

    /// <summary>Gets the nonpublic WPF constructor.</summary>
    /// <param name="type">The argument type.</param>
    /// <returns>The constructor.</returns>
    private static ConstructorInfo GetConstructor(Type type) => type.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(ICommand), typeof(object)], null)!;

    /// <summary>Gets the protected typed dispatch hook.</summary>
    /// <param name="type">The argument type.</param>
    /// <returns>The declared override.</returns>
    private static MethodInfo GetDispatch(Type type) => type.GetMethod("InvokeEventHandler", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;

    /// <summary>Extracts the exception produced by an invoked reflection operation.</summary>
    /// <param name="action">The reflective operation.</param>
    /// <returns>The original exception, or null if the operation succeeds.</returns>
    private static Exception? CaptureInvocation(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (TargetInvocationException exception)
        {
            return exception.InnerException;
        }
    }
}
