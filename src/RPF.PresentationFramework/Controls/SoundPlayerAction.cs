// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/SoundPlayerAction.cs.
using System.Windows.Media;
using MS.Internal.Utility;

namespace System.Windows.Controls;

/// <summary>Plays a sound in response to a trigger.</summary>
/// <remarks>
/// The sound is played by a <see cref="MediaPlayer"/>, so it is played by the media provider registered with
/// <see cref="RPF.Media.MediaServices"/>, which opens the file, pack and HTTP locations it supports. With no provider registered nothing is played.
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2300", Justification = "The canonical WPF contract exposes only a public non-virtual Dispose.")]
public class SoundPlayerAction : TriggerAction, IDisposable
{
    /// <summary>Identifies the <see cref="Source"/> dependency property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(Uri),
        typeof(SoundPlayerAction),
        new FrameworkPropertyMetadata(defaultValue: null, OnSourceChanged));

    /// <summary>Stores the player that holds the sound, or null without a source.</summary>
    private MediaPlayer? _player;

    /// <summary>Gets or sets the location of the sound to play.</summary>
    public Uri Source
    {
        get => (Uri)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Stops the sound and releases the player.</summary>
    public void Dispose()
    {
        ReleasePlayer();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    internal sealed override void Invoke(FrameworkElement frameworkElement) => Play();

    /// <inheritdoc/>
    internal sealed override void InvokeForContent(FrameworkContentElement contentElement) => Play();

    /// <summary>Loads the new sound when the source changes.</summary>
    /// <param name="d">The action.</param>
    /// <param name="e">The change.</param>
    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((SoundPlayerAction)d).Load((Uri?)e.NewValue);

    /// <summary>Plays the sound from its beginning.</summary>
    private void Play()
    {
        if (_player is not { } player)
        {
            return;
        }

        // A sound that is played again starts from its beginning, and a request made while the sound is still opening is kept by the player.
        player.Stop();
        player.Play();
    }

    /// <summary>Stops the sound that is held and loads another.</summary>
    /// <param name="source">The location of the new sound; null for none. A relative location is resolved against the base of the application.</param>
    private void Load(Uri? source)
    {
        ReleasePlayer();
        if (source is null)
        {
            return;
        }

        var player = new MediaPlayer();
        _player = player;
        player.Open(BindUriHelper.GetResolvedUri(null, source));
    }

    /// <summary>Stops the sound and closes the player.</summary>
    private void ReleasePlayer()
    {
        var player = _player;
        _player = null;
        if (player is null)
        {
            return;
        }

        player.Stop();
        player.Close();
    }
}
