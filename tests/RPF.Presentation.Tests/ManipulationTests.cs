// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Input.Manipulations;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the static manipulation API: the exceptions of an element without an active manipulation and the settings of an active one.</summary>
[NotInParallel]
public sealed class ManipulationTests
{
    /// <summary>The pivot center x coordinate the checks use.</summary>
    private const double PivotX = 1;

    /// <summary>The pivot center y coordinate the checks use.</summary>
    private const double PivotY = 2;

    /// <summary>The pivot radius the checks use.</summary>
    private const double PivotRadius = 3;

    /// <summary>The position of the manipulator the checks use.</summary>
    private const double Position = 10;

    /// <summary>An element without a manipulation has no mode, container or pivot, and no manipulation is active.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementHasNoManipulationSettingsByDefault()
    {
        var element = new Border();
        await Assert.That(Manipulation.GetManipulationMode(element)).IsEqualTo(ManipulationModes.None);
        await Assert.That(Manipulation.GetManipulationContainer(element)).IsNull();
        await Assert.That(Manipulation.GetManipulationPivot(element)).IsNull();
        await Assert.That(Manipulation.IsManipulationActive(element)).IsFalse();
    }

    /// <summary>Changing the mode, container or pivot, adding parameters and completing throw when no manipulation is active, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingSettingsWithoutAnActiveManipulationThrows()
    {
        var element = new Border();
        await Assert.That(() => Manipulation.SetManipulationMode(element, ManipulationModes.Translate)).Throws<InvalidOperationException>();
        await Assert.That(() => Manipulation.SetManipulationContainer(element, element)).Throws<InvalidOperationException>();
        await Assert.That(() => Manipulation.SetManipulationPivot(element, null)).Throws<InvalidOperationException>();
        await Assert.That(() => Manipulation.SetManipulationParameter(element, new ManipulationPivot2D { X = 1, Y = 1, Radius = 1 })).Throws<InvalidOperationException>();
        await Assert.That(() => Manipulation.CompleteManipulation(element)).Throws<InvalidOperationException>();
        await Assert.That(() => Manipulation.RemoveManipulator(element, ManipulationHarness.Manipulator(1, 0, 0))).Throws<InvalidOperationException>();
        await Assert.That(() => Manipulation.StartInertia(element)).ThrowsNothing();
    }

    /// <summary>An element that does not enable manipulation cannot get a manipulator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddingAManipulatorNeedsAnElementThatEnablesManipulation()
    {
        var element = new Border();
        await Assert.That(() => Manipulation.AddManipulator(element, ManipulationHarness.Manipulator(1, 0, 0))).Throws<InvalidOperationException>();
    }

    /// <summary>The members reject a null element, and the members that take a manipulator or parameter reject null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullElementsAndManipulatorsAreRejected()
    {
        var element = new Border { IsManipulationEnabled = true };
        await Assert.That(static () => Manipulation.AddManipulator(null!, ManipulationHarness.Manipulator(1, 0, 0))).Throws<ArgumentNullException>();
        await Assert.That(() => Manipulation.AddManipulator(element, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => Manipulation.RemoveManipulator(element, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => Manipulation.SetManipulationParameter(element, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Manipulation.CompleteManipulation(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Manipulation.StartInertia(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Manipulation.GetManipulationMode(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Manipulation.GetManipulationContainer(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Manipulation.GetManipulationPivot(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => Manipulation.IsManipulationActive(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Adding a manipulator alone does not start a manipulation: it starts at the first frame, when the starting event is raised.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AManipulationStartsAtTheFirstFrame()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            var manipulator = ManipulationHarness.Manipulator(1, Position, Position);
            Manipulation.AddManipulator(host.Element, manipulator);
            var activeBefore = Manipulation.IsManipulationActive(host.Element);
            var logBefore = host.Joined();
            host.Frames(1);
            var activeAfter = Manipulation.IsManipulationActive(host.Element);
            Manipulation.RemoveManipulator(host.Element, manipulator);
            return (activeBefore, logBefore, activeAfter, First: host.Log[0]);
        });
        await Assert.That(result.activeBefore).IsFalse();
        await Assert.That(result.logBefore).IsEqualTo(string.Empty);
        await Assert.That(result.activeAfter).IsTrue();
        await Assert.That(result.First).IsEqualTo("starting");
    }

    /// <summary>The mode, container and pivot of an active manipulation can be changed and read, and a null pivot is accepted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModeContainerAndPivotOfAnActiveManipulationCanBeChanged()
    {
        var result = await ManipulationHarness.Run(static host =>
        {
            var container = new Border();
            var pivot = new ManipulationPivot(new Point(PivotX, PivotY), PivotRadius);
            var manipulator = ManipulationHarness.Manipulator(1, Position, Position);
            Manipulation.AddManipulator(host.Element, manipulator);
            host.Frames(1);
            var defaultMode = Manipulation.GetManipulationMode(host.Element);
            var defaultContainer = ReferenceEquals(Manipulation.GetManipulationContainer(host.Element), host.Element);
            Manipulation.SetManipulationMode(host.Element, ManipulationModes.Translate | ManipulationModes.Rotate);
            Manipulation.SetManipulationContainer(host.Element, container);
            Manipulation.SetManipulationPivot(host.Element, pivot);
            var mode = Manipulation.GetManipulationMode(host.Element);
            var sameContainer = ReferenceEquals(Manipulation.GetManipulationContainer(host.Element), container);
            var samePivot = ReferenceEquals(Manipulation.GetManipulationPivot(host.Element), pivot);
            Manipulation.SetManipulationPivot(host.Element, null);
            var pivotAfterClear = Manipulation.GetManipulationPivot(host.Element);
            Manipulation.SetManipulationParameter(host.Element, new ManipulationPivot2D { X = 1, Y = 1, Radius = 1 });
            Manipulation.RemoveManipulator(host.Element, manipulator);
            return (defaultMode, defaultContainer, mode, sameContainer, samePivot, pivotAfterClear);
        });
        await Assert.That(result.defaultMode).IsEqualTo(ManipulationModes.All);
        await Assert.That(result.defaultContainer).IsTrue();
        await Assert.That(result.mode).IsEqualTo(ManipulationModes.Translate | ManipulationModes.Rotate);
        await Assert.That(result.sameContainer).IsTrue();
        await Assert.That(result.samePivot).IsTrue();
        await Assert.That(result.pivotAfterClear).IsNull();
    }
}
