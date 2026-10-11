// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/VisualStateManager.cs.
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>Identifies what an animation animates, so the animations of two storyboards can be matched.</summary>
internal readonly struct VisualStateTimelineToken : IEquatable<VisualStateTimelineToken>
{
    /// <summary>The target object of the animation, or null.</summary>
    private readonly DependencyObject? _target;

    /// <summary>The target name of the animation, or null.</summary>
    private readonly string? _targetName;

    /// <summary>The target property path of the animation, or null.</summary>
    private readonly PropertyPath? _targetProperty;

    /// <summary>Initializes a new instance of the <see cref="VisualStateTimelineToken"/> struct.</summary>
    /// <param name="timeline">The animation.</param>
    internal VisualStateTimelineToken(Timeline timeline)
    {
        _target = Storyboard.GetTarget(timeline);
        _targetName = Storyboard.GetTargetName(timeline);
        _targetProperty = Storyboard.GetTargetProperty(timeline);
    }

    /// <inheritdoc/>
    public bool Equals(VisualStateTimelineToken other) => TargetsEqual(other) && PropertiesEqual(other);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is VisualStateTimelineToken other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        // Paths are not canonicalized: "Opacity" and "(0)" with a parameter hash differently, as in WPF.
        var targetHash = _target?.GetHashCode() ?? 0;
        var targetNameHash = _targetName?.GetHashCode(StringComparison.Ordinal) ?? 0;
        var targetPropertyHash = _targetProperty?.Path?.GetHashCode(StringComparison.Ordinal) ?? 0;
        return (_targetName is not null ? targetNameHash : targetHash) ^ targetPropertyHash;
    }

    /// <summary>Checks whether two tokens animate the same object.</summary>
    /// <param name="other">The other token.</param>
    /// <returns>Whether the targets are the same.</returns>
    private bool TargetsEqual(VisualStateTimelineToken other)
    {
        if (_targetName is not null)
        {
            return string.Equals(other._targetName, _targetName, StringComparison.Ordinal);
        }

        return _target is not null ? ReferenceEquals(other._target, _target) : other._target is null && other._targetName is null;
    }

    /// <summary>Checks whether two tokens animate the same property path.</summary>
    /// <param name="other">The other token.</param>
    /// <returns>Whether the paths and their parameters are the same.</returns>
    private bool PropertiesEqual(VisualStateTimelineToken other)
    {
        if (_targetProperty is null || other._targetProperty is null)
        {
            return ReferenceEquals(_targetProperty, other._targetProperty);
        }

        if (!string.Equals(other._targetProperty.Path, _targetProperty.Path, StringComparison.Ordinal) ||
            other._targetProperty.PathParameters.Count != _targetProperty.PathParameters.Count)
        {
            return false;
        }

        for (var index = 0; index < _targetProperty.PathParameters.Count; index++)
        {
            if (!Equals(other._targetProperty.PathParameters[index], _targetProperty.PathParameters[index]))
            {
                return false;
            }
        }

        return true;
    }
}
