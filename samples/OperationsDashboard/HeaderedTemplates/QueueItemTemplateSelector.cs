// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace HeaderedTemplateVisualSample;

/// <summary>Selects reusable queue-item views from ordinary data state.</summary>
public sealed class QueueItemTemplateSelector : System.Windows.Controls.DataTemplateSelector
{
    /// <summary>Gets or sets the critical-item template.</summary>
    public System.Windows.DataTemplate? CriticalTemplate { get; set; }

    /// <summary>Gets or sets the routine-item template.</summary>
    public System.Windows.DataTemplate? RoutineTemplate { get; set; }

    /// <summary>Gets or sets the completed-item template.</summary>
    public System.Windows.DataTemplate? CompletedTemplate { get; set; }

    /// <inheritdoc/>
    public override System.Windows.DataTemplate? SelectTemplate(object? item, System.Windows.DependencyObject container) => item switch
    {
        QueueItem { State: QueueState.Critical } => CriticalTemplate,
        QueueItem { State: QueueState.Routine } => RoutineTemplate,
        QueueItem { State: QueueState.Completed } => CompletedTemplate,
        _ => base.SelectTemplate(item, container),
    };
}
