// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Owns one genuine application factory attempt admitted before any application is activated.</summary>
public sealed class ApplicationConstruction
{
    /// <summary>The dispatcher on which this empty-current construction attempt was admitted.</summary>
    private readonly System.Windows.Threading.Dispatcher _dispatcher;

    /// <summary>The first mandatory cleanup failure after an accepted result's activation failure.</summary>
    private Exception? _cleanupFailure;

    /// <summary>Whether this scope has entered its single admitted factory invocation.</summary>
    private bool _factoryStarted;

    /// <summary>The completed factory result accepted on the admitted dispatcher.</summary>
    private WpfApplication? _application;

    /// <summary>Initializes a new instance of the <see cref="ApplicationConstruction"/> class.</summary>
    /// <param name="dispatcher">The verified live construction dispatcher.</param>
    internal ApplicationConstruction(System.Windows.Threading.Dispatcher dispatcher) => _dispatcher = dispatcher;

    /// <summary>Gets only the completed factory result accepted on this attempt's admitted dispatcher.</summary>
    public WpfApplication? Application
    {
        get
        {
            _dispatcher.VerifyAccess();
            return _application;
        }
    }

    /// <summary>Gets the first cleanup failure while the original activation failure remains the thrown result.</summary>
    public Exception? CleanupFailure => _cleanupFailure;

    /// <summary>Runs the factory and activates its completed result, cleaning up only an accepted result if activation fails.</summary>
    /// <param name="create">The genuine application constructor or factory.</param>
    /// <returns>The completed and activated application owned by this attempt.</returns>
    public WpfApplication Create(Func<WpfApplication> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _dispatcher.VerifyAccess();
        if (_factoryStarted || _dispatcher.HasShutdownStarted || WpfApplication.CurrentOrNull is not null)
        {
            throw new InvalidOperationException("An application factory requires its unused construction scope, an empty application domain and a live owner dispatcher.");
        }

        _factoryStarted = true;
        try
        {
            var application = create();
            ValidateCompletedResult(application);

            try
            {
                PresentationRuntime.ActivateApplication(application);
            }
            catch
            {
                // Notification failure after publication owns this completed result; a lost CAS does not.
                if (ReferenceEquals(WpfApplication.CurrentOrNull, application))
                {
                    _application = application;
                }

                throw;
            }

            _application = application;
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
    }

    /// <summary>Rejects incomplete results, foreign owners and replacement of an existing current application.</summary>
    /// <param name="application">The completed factory result.</param>
    private void ValidateCompletedResult(WpfApplication application)
    {
        var current = WpfApplication.CurrentOrNull;
        if (application?.IsOwnedBy(_dispatcher) == true && (current is null || ReferenceEquals(current, application)))
        {
            return;
        }

        throw new InvalidOperationException("The application factory must return a completed application owned by its admitted dispatcher without replacing another current application.");
    }
}
