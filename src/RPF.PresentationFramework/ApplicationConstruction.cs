// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Owns one genuine application factory attempt admitted before any application exists.</summary>
public sealed class ApplicationConstruction
{
    /// <summary>The dispatcher on which this empty-current construction attempt was admitted.</summary>
    private readonly System.Windows.Threading.Dispatcher _dispatcher;

    /// <summary>The first mandatory window-cleanup failure after a factory failure.</summary>
    private Exception? _cleanupFailure;

    /// <summary>Whether this scope has entered its single admitted factory invocation.</summary>
    private bool _factoryStarted;

    /// <summary>Whether publication may still belong to the synchronous factory attempt.</summary>
    private bool _factoryActive;

    /// <summary>The exact application recovered while the admitted factory was active.</summary>
    private System.Windows.Application? _application;

    /// <summary>Initializes a new instance of the <see cref="ApplicationConstruction"/> class.</summary>
    /// <param name="dispatcher">The verified live construction dispatcher.</param>
    internal ApplicationConstruction(System.Windows.Threading.Dispatcher dispatcher) => _dispatcher = dispatcher;

    /// <summary>Gets only the genuine application published during this attempt on its admitted dispatcher.</summary>
    /// <remarks>Foreign-dispatcher applications and applications published after this factory attempt ends are never returned as owned.</remarks>
    public System.Windows.Application? Application
    {
        get
        {
            _dispatcher.VerifyAccess();
            if (!_factoryActive || _application is not null)
            {
                return _application;
            }

            var current = System.Windows.Application.CurrentOrNull;
            if (current?.IsOwnedBy(_dispatcher) == true)
            {
                _application = current;
            }

            return _application;
        }
    }

    /// <summary>Gets the first cleanup failure while the original factory failure remains the thrown result.</summary>
    public Exception? CleanupFailure => _cleanupFailure;

    /// <summary>Runs the actual factory and closes its owned newly published windows if construction fails.</summary>
    /// <param name="create">The genuine application constructor or factory.</param>
    /// <returns>The application's actual current instance owned by this attempt.</returns>
    public System.Windows.Application Create(Func<System.Windows.Application> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _dispatcher.VerifyAccess();
        if (_factoryStarted || _dispatcher.HasShutdownStarted || System.Windows.Application.CurrentOrNull is not null)
        {
            throw new InvalidOperationException("An application factory requires its unused construction scope, an empty application domain and a live owner dispatcher.");
        }

        _factoryStarted = true;
        _factoryActive = true;
        try
        {
            var application = create();
            if (application is null || !ReferenceEquals(application, Application))
            {
                throw new InvalidOperationException("The application factory must return the newly published application owned by its admitted dispatcher.");
            }

            return application;
        }
        catch
        {
            try
            {
                Application?.Shutdown();
            }
            catch (Exception cleanupError)
            {
                _cleanupFailure ??= cleanupError;
            }

            throw;
        }
        finally
        {
            _factoryActive = false;
        }
    }
}
