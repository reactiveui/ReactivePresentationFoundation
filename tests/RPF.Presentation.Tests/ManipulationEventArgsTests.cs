// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the manipulation delta and the manipulation event data: their values, cancellation and completion rules, and handler invocation.</summary>
[NotInParallel]
public sealed class ManipulationEventArgsTests
{
    /// <summary>The translation X component used by the delta checks.</summary>
    private const double TranslationX = 1;

    /// <summary>The translation Y component used by the delta checks.</summary>
    private const double TranslationY = 2;

    /// <summary>The rotation used by the delta checks.</summary>
    private const double Rotation = 15;

    /// <summary>The scale X component used by the delta checks.</summary>
    private const double ScaleX = 3;

    /// <summary>The scale Y component used by the delta checks.</summary>
    private const double ScaleY = 4;

    /// <summary>The expansion X component used by the delta checks.</summary>
    private const double ExpansionX = 5;

    /// <summary>The expansion Y component used by the delta checks.</summary>
    private const double ExpansionY = 6;

    /// <summary>The origin X coordinate used by the event checks.</summary>
    private const double OriginX = 7;

    /// <summary>The origin Y coordinate used by the event checks.</summary>
    private const double OriginY = 8;

    /// <summary>The angular velocity used by the velocity checks.</summary>
    private const double AngularVelocity = 2;

    /// <summary>The expansion velocity Y component used by the velocity checks.</summary>
    private const double ExpansionVelocityY = 3;

    /// <summary>The delta exposes the four values it was created with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeltaExposesItsComponents()
    {
        var delta = NewDelta();
        var translation = new Vector(TranslationX, TranslationY);
        var scale = new Vector(ScaleX, ScaleY);
        var expansion = new Vector(ExpansionX, ExpansionY);
        await Assert.That(delta.Translation).IsEqualTo(translation);
        await Assert.That(delta.Rotation).IsEqualTo(Rotation);
        await Assert.That(delta.Scale).IsEqualTo(scale);
        await Assert.That(delta.Expansion).IsEqualTo(expansion);
    }

    /// <summary>Boundary feedback exposes the feedback and the manipulators it was raised with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundaryFeedbackExposesItsFeedback()
    {
        var feedback = NewDelta();
        var manipulators = new List<IManipulator>();
        var args = Create<ManipulationBoundaryFeedbackEventArgs>(Keyboard.PrimaryDevice, null, manipulators, feedback);
        await Assert.That(args.BoundaryFeedback).IsSameReferenceAs(feedback);
        await Assert.That(args.Manipulators).IsSameReferenceAs(manipulators);
    }

    /// <summary>A started manipulation can be cancelled once, and a completed one cannot be cancelled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartedManipulationCancelsOnceAndRejectsCancelAfterCompletion()
    {
        var origin = new Point(OriginX, OriginY);
        var cancelled = Create<ManipulationStartedEventArgs>(Keyboard.PrimaryDevice, null, origin, new List<IManipulator>());
        await Assert.That(cancelled.Cancel()).IsTrue();
        await Assert.That(cancelled.Cancel()).IsFalse();

        var completed = Create<ManipulationStartedEventArgs>(Keyboard.PrimaryDevice, null, origin, new List<IManipulator>());
        completed.Complete();
        await Assert.That(completed.Cancel()).IsFalse();
    }

    /// <summary>A completed manipulation cannot be cancelled and exposes its final state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletedManipulationCannotBeCancelled()
    {
        var velocities = new ManipulationVelocities(new Vector(TranslationX, 0), AngularVelocity, new Vector(0, ExpansionVelocityY));
        var origin = new Point(OriginX, OriginY);
        var args = Create<ManipulationCompletedEventArgs>(Keyboard.PrimaryDevice, null, origin, new List<IManipulator>(), NewDelta(), velocities, true);
        await Assert.That(args.Cancel()).IsFalse();
        await Assert.That(args.IsInertial).IsTrue();
        await Assert.That(args.ManipulationOrigin).IsEqualTo(origin);
        await Assert.That(args.FinalVelocities).IsSameReferenceAs(velocities);
    }

    /// <summary>A delta manipulation records boundary feedback and starts inertia, and cancellation is refused after completion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeltaManipulationRecordsItsStateAndRefusesCancelAfterCompletion()
    {
        var delta = NewDelta();
        var origin = new Point(OriginX, OriginY);
        var args = Create<ManipulationDeltaEventArgs>(Keyboard.PrimaryDevice, null, origin, new List<IManipulator>(), delta, delta, null);
        args.ReportBoundaryFeedback(delta);
        args.StartInertia();
        args.Complete();
        await Assert.That(args.Cancel()).IsFalse();
        await Assert.That(args.DeltaManipulation).IsSameReferenceAs(delta);
        await Assert.That(args.CumulativeManipulation).IsSameReferenceAs(delta);
        await Assert.That(ReadInternal(args, "IsInertiaStarted") is true).IsTrue();
        await Assert.That(ReadInternal(args, "ReportedBoundaryFeedback")).IsSameReferenceAs(delta);
    }

    /// <summary>Starting data defaults to all manipulation modes and single-touch on, as in WPF, and its properties are settable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartingDataDefaultsAndSetters()
    {
        var args = Create<ManipulationStartingEventArgs>(Keyboard.PrimaryDevice, null, new List<IManipulator>());
        await Assert.That(args.Mode).IsEqualTo(ManipulationModes.All);
        await Assert.That(args.IsSingleTouchEnabled).IsTrue();

        args.Mode = ManipulationModes.Rotate;
        args.IsSingleTouchEnabled = false;
        await Assert.That(args.Mode).IsEqualTo(ManipulationModes.Rotate);
        await Assert.That(args.IsSingleTouchEnabled).IsFalse();
        await Assert.That(args.Cancel()).IsTrue();
        await Assert.That(args.Cancel()).IsFalse();
    }

    /// <summary>Inertia data starts with default behaviours, which can be replaced, and cancels once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InertiaStartingDataHasDefaultBehavioursThatCanBeReplaced()
    {
        var velocities = new ManipulationVelocities(default, 0, default);
        var origin = new Point(OriginX, OriginY);
        var args = Create<ManipulationInertiaStartingEventArgs>(Keyboard.PrimaryDevice, null, origin, new List<IManipulator>(), velocities);
        await Assert.That(args.ExpansionBehavior).IsNotNull();
        await Assert.That(args.RotationBehavior).IsNotNull();
        await Assert.That(args.TranslationBehavior).IsNotNull();
        await Assert.That(args.InitialVelocities).IsSameReferenceAs(velocities);

        var behaviour = new InertiaRotationBehavior();
        args.RotationBehavior = behaviour;
        await Assert.That(args.RotationBehavior).IsSameReferenceAs(behaviour);
        await Assert.That(args.Cancel()).IsTrue();
        await Assert.That(args.Cancel()).IsFalse();
    }

    /// <summary>Invoking the handler of a started manipulation passes the event data to a handler of the matching type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvokingAStartedHandlerPassesTheEventData()
    {
        var args = Create<ManipulationStartedEventArgs>(Keyboard.PrimaryDevice, null, new Point(OriginX, OriginY), new List<IManipulator>());
        var received = new List<ManipulationStartedEventArgs>();
        EventHandler<ManipulationStartedEventArgs> handler = (_, e) => received.Add(e);
        var method = typeof(ManipulationStartedEventArgs).GetMethod("InvokeEventHandler", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("InvokeEventHandler was not found.");
        _ = method.Invoke(args, [handler, this]);

        await Assert.That(received.Count).IsEqualTo(1);
        await Assert.That(received[0]).IsSameReferenceAs(args);
    }

    /// <summary>Creates a delta with fixed values.</summary>
    /// <returns>The delta.</returns>
    private static ManipulationDelta NewDelta() =>
        new(new Vector(TranslationX, TranslationY), Rotation, new Vector(ScaleX, ScaleY), new Vector(ExpansionX, ExpansionY));

    /// <summary>Reads an internal property of an object through reflection.</summary>
    /// <param name="target">The object to read.</param>
    /// <param name="name">The internal property name.</param>
    /// <returns>The property value.</returns>
    private static object? ReadInternal(object target, string name) =>
        target.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(target);

    /// <summary>Creates an internal event data instance through its constructor.</summary>
    /// <typeparam name="T">The event data type.</typeparam>
    /// <param name="args">The constructor arguments.</param>
    /// <returns>The new event data.</returns>
    private static T Create<T>(params object?[] args)
        where T : class =>
        Activator.CreateInstance(typeof(T), BindingFlags.NonPublic | BindingFlags.Instance, null, args, null) as T
        ?? throw new InvalidOperationException($"The {typeof(T).Name} could not be created.");
}
