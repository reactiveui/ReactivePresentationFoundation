// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>Completes smoke readiness after telemetry reaches the dashboard model.</summary>
internal sealed class DashboardProbeReadiness : IDisposable
{
    /// <summary>The model observed on its application dispatcher.</summary>
    private readonly DashboardViewModel _model;

    /// <summary>The action that queues the remaining smoke checks.</summary>
    private readonly Action _ready;

    /// <summary>Whether readiness has completed or been cancelled.</summary>
    private bool _completed;

    /// <summary>Initializes a new instance of the <see cref="DashboardProbeReadiness"/> class.</summary>
    /// <param name="model">The dashboard model.</param>
    /// <param name="ready">The callback for live readiness.</param>
    internal DashboardProbeReadiness(DashboardViewModel model, Action ready)
    {
        _model = model;
        _ready = ready;
        _model.PropertyChanged += Observe;
        Complete();
    }

    /// <summary>Stops observing the model.</summary>
    public void Dispose()
    {
        _completed = true;
        _model.PropertyChanged -= Observe;
    }

    /// <summary>Observes the notification emitted after a complete frame application.</summary>
    /// <param name="sender">The observed model.</param>
    /// <param name="args">The changed property.</param>
    private void Observe(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(DashboardViewModel.AppliedFrames))
        {
            return;
        }

        Complete();
    }

    /// <summary>Completes readiness once.</summary>
    private void Complete()
    {
        if (_completed || _model.LastSequence <= 0)
        {
            return;
        }

        Dispose();
        _ready();
    }
}
