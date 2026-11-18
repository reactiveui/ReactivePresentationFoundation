// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Media.Animation;

namespace RPF.Presentation.Tests;

/// <summary>Checks that an animation of objects, which has no value type of its own, animates a property of any type, as <c>AnimationStorage.IsAnimationValid</c> of WPF does.</summary>
[NotInParallel]
public sealed class ObjectAnimationTargetTypeTests
{
    /// <summary>The width of the hosted element.</summary>
    private const double ElementSize = 20;

    /// <summary>The seconds that the animation lasts.</summary>
    private const int Seconds = 10;

    /// <summary>The name that the storyboard finds its target by.</summary>
    private const string TargetName = "target";

    /// <summary>The milliseconds a scenario lets pass before it reads an animated value.</summary>
    private const int TickMilliseconds = 100;

    /// <summary>A frame by frame animation of objects is accepted for the visibility of an element, which is of an enumeration type.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ObjectAnimationAnimatesAnEnumerationProperty()
    {
        var element = new Border { Width = ElementSize, Height = ElementSize };
        var animation = new ObjectAnimationUsingKeyFrames { Duration = new(TimeSpan.FromSeconds(Seconds)) };
        _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame(Visibility.Hidden, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        element.BeginAnimation(UIElement.VisibilityProperty, animation);
        var animated = element.HasAnimatedProperties;
        element.BeginAnimation(UIElement.VisibilityProperty, null);
        await Assert.That(animated).IsTrue();
        await Assert.That(element.HasAnimatedProperties).IsFalse();
    }

    /// <summary>A storyboard whose frames hold objects sets the visibility of a named element and stops setting it when it is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StoryboardOfObjectsSetsTheVisibilityOfANamedElement()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var target = new Border { Width = ElementSize, Height = ElementSize };
            var host = new Grid();
            NameScope.SetNameScope(host, new NameScope());
            _ = host.Children.Add(target);
            host.RegisterName(TargetName, target);
            var window = new Window { Content = host };
            window.Show();
            var animation = new ObjectAnimationUsingKeyFrames { Duration = new(TimeSpan.FromSeconds(Seconds)) };
            _ = animation.KeyFrames.Add(new DiscreteObjectKeyFrame(Visibility.Collapsed, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            Storyboard.SetTargetName(animation, TargetName);
            Storyboard.SetTargetProperty(animation, new(UIElement.VisibilityProperty));
            var storyboard = new Storyboard();
            storyboard.Children.Add(animation);
            storyboard.Begin(host, true);
            Tick();
            var running = target.Visibility;
            storyboard.Remove(host);
            Tick();
            var removed = target.Visibility;
            window.Close();
            return (running, removed);
        });
        await Assert.That(result.running).IsEqualTo(Visibility.Collapsed);
        await Assert.That(result.removed).IsEqualTo(Visibility.Visible);
    }

    /// <summary>An animation of numbers still cannot animate a property of another type.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NumberAnimationStillRejectsAnotherPropertyType()
    {
        var element = new Border();
        var animation = new DoubleAnimation(0, 1, new Duration(TimeSpan.FromSeconds(Seconds)));
        await Assert.That(() => element.BeginAnimation(UIElement.VisibilityProperty, animation)).Throws<ArgumentException>();
    }

    /// <summary>Lets the dispatcher of the thread deliver the clock ticks of the time that has passed.</summary>
    private static void Tick()
    {
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Pump();
        Thread.Sleep(TickMilliseconds);
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Pump();
    }
}
#endif
