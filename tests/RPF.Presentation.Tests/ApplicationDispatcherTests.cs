// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies Application's genuine DispatcherObject ancestry and single owner authority.</summary>
[NotInParallel]
public sealed class ApplicationDispatcherTests
{
    /// <summary>The bounded real-owner completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The page key whose rejected foreign registration must leave owner state untouched.</summary>
    private const string ForeignPage = "Foreign.xaml";

    /// <summary>Uses the inherited owner inside the genuine derived constructor, with no second Application dispatcher field.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedConstructionUsesInheritedDispatcherAuthority()
    {
        var result = await OnOwner(static () =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var application = new OwnerObservingApplication();
            DispatcherObject owner = application;
            var initiallyNoMainWindow = application.MainWindow is null;
            application.MainWindow = new();
            application.MainWindow = null!;
            var clearedMainWindow = application.MainWindow is null;
            owner.VerifyAccess();
            var ownsInheritedDispatcher = ReferenceEquals(owner.Dispatcher, dispatcher);
            var oneAuthority = CountDispatcherFields(typeof(Application)) == 1;
            var noRedundantField = CountDeclaredDispatcherFields(typeof(Application)) == 0;
            var result = (application.CurrentUnavailableInConstructor, application.OwnerAccessibleInConstructor,
                application.ConstructorDispatcher, dispatcher, ownsInheritedDispatcher, oneAuthority, noRedundantField,
                initiallyNoMainWindow, clearedMainWindow, OwnerCheck: owner.CheckAccess());
            application.Shutdown();
            return result;
        });
        await Assert.That(result.CurrentUnavailableInConstructor).IsTrue();
        await Assert.That(result.OwnerAccessibleInConstructor).IsTrue();
        await Assert.That(result.ConstructorDispatcher).IsSameReferenceAs(result.dispatcher);
        await Assert.That(result.ownsInheritedDispatcher).IsTrue();
        await Assert.That(result.oneAuthority).IsTrue();
        await Assert.That(result.noRedundantField).IsTrue();
        await Assert.That(result.initiallyNoMainWindow).IsTrue();
        await Assert.That(result.clearedMainWindow).IsTrue();
        await Assert.That(result.OwnerCheck).IsTrue();
    }

    /// <summary>Allows safe identity reads while inherited checks and owner-bound property operations reject a real foreign thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignOperationsKeepActualOwnerAndApplicationState()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var window = new Window();
            var replacement = new Window();
            application.MainWindow = window;
            application.StartupUri = new("Original.xaml", UriKind.Relative);
            PresentationRuntime.ActivateApplication(application);
            var owner = application.Dispatcher;
            var observations = new ForeignObservations();
            var foreign = new Thread(() => ObserveForeign(application, replacement, owner, observations)) { IsBackground = true };
            foreign.Start();
            if (!foreign.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
            {
                throw new TimeoutException("The foreign application observer did not finish.");
            }

            var unchanged = ReferenceEquals(application.MainWindow, window) && application.StartupUri?.OriginalString == "Original.xaml" &&
                application.ShutdownMode == ShutdownMode.OnExplicitShutdown && application.Windows.Count == 0;

            // A rejected foreign registration must not reserve this key in the owner's actual dictionary.
            application.RegisterPage(ForeignPage, static () => new Window());
            application.Shutdown();
            return (observations, unchanged, OwnerStillAccessible: application.CheckAccess());
        });
        await Assert.That(result.observations.Failure).IsNull();
        await Assert.That(result.observations.CurrentUnchanged).IsTrue();
        await Assert.That(result.observations.DispatcherUnchanged).IsTrue();
        await Assert.That(result.observations.AccessDenied).IsTrue();
        await Assert.That(result.observations.AllOwnerOperationsRejected).IsTrue();
        await Assert.That(result.observations.NoForeignDispatcherCreated).IsTrue();
        await Assert.That(result.unchanged).IsTrue();
        await Assert.That(result.OwnerStillAccessible).IsTrue();
    }

    /// <summary>Observes genuine foreign public operations without creating a caller dispatcher or fabricated application.</summary>
    /// <param name="application">The actual owner-created singleton.</param>
    /// <param name="replacement">An existing owner-created candidate window.</param>
    /// <param name="owner">The exact inherited dispatcher.</param>
    /// <param name="observations">The foreign thread's exclusive receipt.</param>
    private static void ObserveForeign(Application application, Window replacement, Dispatcher owner, ForeignObservations observations)
    {
        try
        {
            var currentDispatcher = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("The dispatcher observation field was not found.");
            var initiallyAbsent = currentDispatcher.GetValue(null) is null;
            observations.CurrentUnchanged = ReferenceEquals(Application.Current, application);
            observations.DispatcherUnchanged = ReferenceEquals(application.Dispatcher, owner);
            observations.AccessDenied = !application.CheckAccess();
            observations.AllOwnerOperationsRejected = RejectsForeignOperations(application, replacement);
            observations.NoForeignDispatcherCreated = initiallyAbsent && currentDispatcher.GetValue(null) is null;
        }
        catch (Exception error)
        {
            observations.Failure = error;
        }
    }

    /// <summary>Checks each real owner-bound public operation on the foreign caller.</summary>
    /// <param name="application">The actual owner-created singleton.</param>
    /// <param name="replacement">An existing owner-created candidate window.</param>
    /// <returns>Whether every operation rejected without changing owner state.</returns>
    private static bool RejectsForeignOperations(Application application, Window replacement)
    {
        Action[] operations =
        [
            application.VerifyAccess,
            () => _ = application.MainWindow,
            () => application.MainWindow = replacement,
            () => _ = application.StartupUri,
            () => application.StartupUri = new(ForeignPage, UriKind.Relative),
            () => _ = application.ShutdownMode,
            () => application.ShutdownMode = ShutdownMode.OnLastWindowClose,
            () => _ = application.Windows,
            () => application.RegisterPage(ForeignPage, static () => new Window()),
            application.Shutdown,
            () => PresentationRuntime.ActivateApplication(application),
        ];
        var allRejected = true;
        foreach (var operation in operations)
        {
            allRejected &= Rejects(operation);
        }

        return allRejected;
    }

    /// <summary>Counts real dispatcher reference storage across the actual ancestry without constructing substitute objects.</summary>
    /// <param name="type">The actual application type.</param>
    /// <returns>The declared instance dispatcher-field count across its ancestry.</returns>
    private static int CountDispatcherFields(Type type)
    {
        var count = 0;
        for (Type? current = type; current is not null; current = current.BaseType)
        {
            count += CountDeclaredDispatcherFields(current);
        }

        return count;
    }

    /// <summary>Counts the declared owner references on one actual class.</summary>
    /// <param name="type">The actual class to inspect.</param>
    /// <returns>The declared dispatcher reference count.</returns>
    private static int CountDeclaredDispatcherFields(Type type)
    {
        var count = 0;
        foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            if (field.FieldType == typeof(Dispatcher))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Observes a real owner-access rejection.</summary>
    /// <param name="operation">The actual public operation.</param>
    /// <returns>Whether the required InvalidOperationException was thrown.</returns>
    private static bool Rejects(Action operation)
    {
        try
        {
            operation();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Isolates independent test domains and runs each scenario on its actual creating thread.</summary>
    /// <typeparam name="T">The immutable result type.</typeparam>
    /// <param name="action">The genuine operation scenario.</param>
    /// <returns>The result after the owner finishes.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application singleton field was not found.");
        var previous = current.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        current.SetValue(null, null);
        var owner = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        T? result = default;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        catch (Exception error)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
        }

        if (owner.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            current.SetValue(null, previous);
        }
        else
        {
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(new TimeoutException("The application owner did not finish."));
        }

        failure?.Throw();
        return result!;
    }

    /// <summary>Observes the inherited actual owner from inside an ordinary derived application constructor.</summary>
    private sealed class OwnerObservingApplication : Application
    {
        /// <summary>Initializes a new instance of the <see cref="OwnerObservingApplication"/> class.</summary>
        public OwnerObservingApplication()
        {
            DispatcherObject owner = this;
            ConstructorDispatcher = owner.Dispatcher;
            OwnerAccessibleInConstructor = owner.CheckAccess();
            owner.VerifyAccess();
            CurrentUnavailableInConstructor = Rejects(static () => _ = Current);
        }

        /// <summary>Gets the actual inherited owner observed before the derived constructor completed.</summary>
        public Dispatcher ConstructorDispatcher { get; }

        /// <summary>Gets whether inherited access checks accepted the constructing owner.</summary>
        public bool OwnerAccessibleInConstructor { get; }

        /// <summary>Gets whether Current remained unavailable during derived construction.</summary>
        public bool CurrentUnavailableInConstructor { get; }
    }

    /// <summary>Receives exclusive observations from one real foreign thread.</summary>
    private sealed class ForeignObservations
    {
        /// <summary>Gets or sets whether static Current remained the owner-created singleton.</summary>
        public bool CurrentUnchanged { get; set; }

        /// <summary>Gets or sets whether Dispatcher returned the original owner.</summary>
        public bool DispatcherUnchanged { get; set; }

        /// <summary>Gets or sets whether CheckAccess denied the real foreign thread.</summary>
        public bool AccessDenied { get; set; }

        /// <summary>Gets or sets whether every owner-bound public operation rejected.</summary>
        public bool AllOwnerOperationsRejected { get; set; }

        /// <summary>Gets or sets whether checking access avoided creating a foreign dispatcher.</summary>
        public bool NoForeignDispatcherCreated { get; set; }

        /// <summary>Gets or sets the actual unexpected foreign exception, if any.</summary>
        public Exception? Failure { get; set; }
    }
}
