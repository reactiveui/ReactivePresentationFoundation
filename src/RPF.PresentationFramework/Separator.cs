// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Separator.cs.
namespace System.Windows.Controls;

/// <summary>Displays a horizontal dividing line.</summary>
public class Separator : Control
{
    /// <summary>Initializes the default style key and disables separators by default.</summary>
    static Separator()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Separator), new FrameworkPropertyMetadata(typeof(Separator)));
        IsEnabledProperty.OverrideMetadata(typeof(Separator), new FrameworkPropertyMetadata(false));
    }

    /// <summary>Disables a container that is a separator and gives it the full width of its host.</summary>
    /// <param name="container">The container.</param>
    internal static void PrepareContainer(Control? container)
    {
        if (container is null)
        {
            return;
        }

        container.IsEnabled = false;
        container.HorizontalContentAlignment = HorizontalAlignment.Stretch;
    }

    /// <summary>Creates the automation peer for this separator.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.SeparatorAutomationPeer(this);
}
