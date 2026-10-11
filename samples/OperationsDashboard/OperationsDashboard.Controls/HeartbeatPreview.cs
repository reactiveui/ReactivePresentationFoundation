// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media.Animation;

namespace OperationsDashboard.Controls;

/// <summary>Owns an opt-in, repeating opacity storyboard and restores the target on stop.</summary>
internal sealed class HeartbeatPreview
{
    /// <summary>The dim end of the heartbeat.</summary>
    private const double MinimumOpacity = 0.3;

    /// <summary>The duration of one forward pass.</summary>
    private const int ForwardMilliseconds = 800;

    /// <summary>The containing namescope and clock owner.</summary>
    private readonly FrameworkElement _owner;

    /// <summary>Initializes a new instance of the <see cref="HeartbeatPreview"/> class.</summary>
    /// <param name="owner">The containing control.</param>
    /// <param name="targetName">The registered name of the visible heartbeat marker.</param>
    internal HeartbeatPreview(FrameworkElement owner, string targetName)
    {
        _owner = owner;
        var pulse = new DoubleAnimation
        {
            From = MinimumOpacity,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(ForwardMilliseconds),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
        };
        Storyboard.SetTargetName(pulse, targetName);
        Storyboard.SetTargetProperty(pulse, new("Opacity"));
        Animation.Children.Add(pulse);
    }

    /// <summary>Gets the controllable storyboard for deterministic playback inspection.</summary>
    internal Storyboard Animation { get; } = new();

    /// <summary>Gets a value indicating whether preview playback was requested.</summary>
    internal bool IsRunning { get; private set; }

    /// <summary>Starts playback without replacing an already-running preview.</summary>
    internal void Start()
    {
        if (IsRunning)
        {
            return;
        }

        Animation.Begin(_owner, true);
        IsRunning = true;
    }

    /// <summary>Removes the clocks and restores the marker's base opacity.</summary>
    internal void Stop()
    {
        Animation.Remove(_owner);
        IsRunning = false;
    }
}
