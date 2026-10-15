// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Owns one genuine application factory attempt admitted before any application is constructed.</summary>
public sealed class ApplicationConstruction
{
    /// <summary>Identifies only the factory currently executing on this actual owner thread.</summary>
    [ThreadStatic]
    private static ApplicationConstruction? _executing;

    /// <summary>The dispatcher on which this empty-current construction attempt was admitted.</summary>
    private readonly System.Windows.Threading.Dispatcher _dispatcher;

    /// <summary>The first mandatory cleanup failure after this factory's construction or activation failure.</summary>
    private Exception? _cleanupFailure;

    /// <summary>Whether this scope has entered its single admitted factory invocation.</summary>
    private bool _factoryStarted;

    /// <summary>The singleton whose successful base constructor ran inside this factory on its admitted dispatcher.</summary>
    private WpfApplication? _application;

    /// <summary>Initializes a new instance of the <see cref="ApplicationConstruction"/> class.</summary>
    /// <param name="dispatcher">The verified live construction dispatcher.</param>
    internal ApplicationConstruction(System.Windows.Threading.Dispatcher dispatcher) => _dispatcher = dispatcher;

    /// <summary>Gets only the application actually constructed inside this attempt, including a failed derived constructor.</summary>
    public WpfApplication? Application
    {
        get
        {
            _dispatcher.VerifyAccess();
            return _application;
        }
    }

    /// <summary>Gets the first cleanup failure while the original factory or activation failure remains the thrown result.</summary>
    public Exception? CleanupFailure => _cleanupFailure;

    /// <summary>Gets whether a factory is already executing on the current actual thread.</summary>
    internal static bool IsFactoryExecuting => _executing is not null;

    /// <summary>Runs the factory and activates its completed result, cleaning up its exact constructed instance on failure.</summary>
    /// <param name="create">The genuine application constructor or factory.</param>
    /// <returns>The completed and activated application owned by this attempt.</returns>
    public WpfApplication Create(Func<WpfApplication> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _dispatcher.VerifyAccess();
        if (_factoryStarted || IsFactoryExecuting || _dispatcher.HasShutdownStarted || WpfApplication.CurrentOrNull is not null)
        {
            throw new InvalidOperationException("An application factory requires its unused construction scope, an empty application domain and a live owner dispatcher.");
        }

        _factoryStarted = true;
        _executing = this;
        try
        {
            var application = create();
            ValidateCompletedResult(application);

            PresentationRuntime.ActivateApplication(application);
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
            _executing = null;
        }
    }

    /// <summary>Captures a successful base construction only for the currently executing owner-bound factory.</summary>
    /// <param name="application">The actual singleton just published by its base constructor.</param>
    internal static void CaptureConstructedApplication(WpfApplication application)
    {
        if (_executing is not { } construction || !application.IsOwnedBy(construction._dispatcher))
        {
            return;
        }

        construction._application = application;
    }

    /// <summary>Rejects incomplete results, foreign owners and replacement of an existing current application.</summary>
    /// <param name="application">The completed factory result.</param>
    private void ValidateCompletedResult(WpfApplication application)
    {
        var current = WpfApplication.CurrentOrNull;
        if (application?.IsOwnedBy(_dispatcher) == true && ReferenceEquals(_application, application) && ReferenceEquals(current, application))
        {
            return;
        }

        throw new InvalidOperationException("The application factory must return a completed application owned by its admitted dispatcher without replacing another current application.");
    }
}
