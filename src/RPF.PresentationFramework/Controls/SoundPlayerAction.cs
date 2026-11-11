// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Controls;

/// <summary>Plays a sound in response to a trigger.</summary>
/// <remarks>
/// PresentationFramework cannot reach an audio device on every supported platform, so this action records <see cref="Source"/>
/// and accepts triggers but produces no sound. Use <see cref="MediaElement"/> where audible playback is required.
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2300", Justification = "The canonical WPF contract exposes only a public non-virtual Dispose.")]
public class SoundPlayerAction : TriggerAction, IDisposable
{
    /// <summary>Identifies the <see cref="Source"/> dependency property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(Uri),
        typeof(SoundPlayerAction),
        new FrameworkPropertyMetadata(defaultValue: null));

    /// <summary>Gets or sets the location of the sound to play.</summary>
    public Uri Source
    {
        get => (Uri)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Releases the resources used by the action.</summary>
    public void Dispose() => GC.SuppressFinalize(this);

    /// <inheritdoc/>
    internal sealed override void Invoke(FrameworkElement frameworkElement)
    {
    }
}
