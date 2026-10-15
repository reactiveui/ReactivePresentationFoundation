// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies genuine base construction, singleton publication and deferred activation.</summary>
[NotInParallel]
public sealed class ApplicationTests
{
    /// <summary>The bounded real owner completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Publishes the actual derived object before its body, returns null when absent and rejects duplicate construction.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ConstructorPublishesCurrentBeforeDerivedBody()
    {
        var result = await OnOwner(static () =>
        {
            var absent = Application.Current is null;
            var application = new ConstructedApplication();
            var beforeActivation = ReferenceEquals(Application.Current, application);
            var duplicateRejected = Rejects(static () => _ = new Application());
            PresentationRuntime.ActivateApplication(application);
            PresentationRuntime.ActivateApplication(application);
            return (absent, application.SawOwnCurrent, application.ConstructionCompleted, beforeActivation,
                duplicateRejected, SameCurrent: ReferenceEquals(Application.Current, application));
        });
        await Assert.That(result.absent).IsTrue();
        await Assert.That(result.SawOwnCurrent).IsTrue();
        await Assert.That(result.ConstructionCompleted).IsTrue();
        await Assert.That(result.beforeActivation).IsTrue();
        await Assert.That(result.duplicateRejected).IsTrue();
        await Assert.That(result.SameCurrent).IsTrue();
        await Assert.That(static () => PresentationRuntime.ActivateApplication(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Does not invoke resource callbacks from the base constructor and fences reentrant activation before notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceActivationNotifiesOnceWithReentry()
    {
        var result = await OnOwner(static () =>
        {
            var changes = 0;
            var completedAtNotification = false;
            EventHandler handler = (_, _) =>
            {
                changes++;
                var application = (ConstructedApplication)Application.Current;
                completedAtNotification = application.ConstructionCompleted;
                PresentationRuntime.ActivateApplication(application);
            };
            return WithResourceObserver(handler, () =>
            {
                var application = new ConstructedApplication();
                var quietConstructor = changes == 0;
                PresentationRuntime.ActivateApplication(application);
                PresentationRuntime.ActivateApplication(application);
                return (quietConstructor, completedAtNotification, changes);
            });
        });
        await Assert.That(result.quietConstructor).IsTrue();
        await Assert.That(result.completedAtNotification).IsTrue();
        await Assert.That(result.changes).IsEqualTo(1);
    }

    /// <summary>Retains the exact activation failure, owns its real instance and avoids repeating a failed callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedResourceActivationKeepsOwnedSingletonAndFirstFailure()
    {
        var result = await OnOwner(static () =>
        {
            var original = new InvalidOperationException("actual activation observer failure");
            var changes = 0;
            EventHandler handler = (_, _) =>
            {
                changes++;
                throw original;
            };
            return WithResourceObserver(handler, () =>
            {
                var construction = PresentationRuntime.BeginApplicationConstruction();
                Exception? observed = null;
                try
                {
                    _ = construction.Create(static () => new ConstructedApplication());
                }
                catch (InvalidOperationException error)
                {
                    observed = error;
                }

                var owned = construction.Application ?? throw new InvalidOperationException("The factory's actual constructed singleton was lost.");
                PresentationRuntime.ActivateApplication(owned);
                return (SameFailure: ReferenceEquals(observed, original), SameCurrent: ReferenceEquals(Application.Current, owned),
                    Completed: ((ConstructedApplication)owned).ConstructionCompleted, changes, construction.CleanupFailure,
                    DuplicateRejected: Rejects(static () => _ = new Application()));
            });
        });
        await Assert.That(result.SameFailure).IsTrue();
        await Assert.That(result.SameCurrent).IsTrue();
        await Assert.That(result.Completed).IsTrue();
        await Assert.That(result.changes).IsEqualTo(1);
        await Assert.That(result.CleanupFailure).IsNull();
        await Assert.That(result.DuplicateRejected).IsTrue();
    }

    /// <summary>Temporarily observes the actual internal resource-notification event, without fabricating application state.</summary>
    /// <typeparam name="T">The immutable scenario result.</typeparam>
    /// <param name="handler">The fault or reentry observer.</param>
    /// <param name="action">The genuine public-operation scenario.</param>
    /// <returns>The scenario observations.</returns>
    private static T WithResourceObserver<T>(EventHandler handler, Func<T> action)
    {
        var notification = typeof(ResourceDictionary).GetEvent("Changed", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The resource notification event was not found.");
        var add = notification.GetAddMethod(true) ?? throw new InvalidOperationException("Resource observer admission was not found.");
        var remove = notification.GetRemoveMethod(true) ?? throw new InvalidOperationException("Resource observer removal was not found.");
        _ = add.Invoke(null, [handler]);
        try
        {
            return action();
        }
        finally
        {
            _ = remove.Invoke(null, [handler]);
        }
    }

    /// <summary>Isolates independent test domains and executes each genuine scenario on its own real owner thread.</summary>
    /// <typeparam name="T">The immutable result type.</typeparam>
    /// <param name="action">The public-operation scenario.</param>
    /// <returns>The observations after the actual owner has finished.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var currentField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application singleton field was not found.");
        var previous = currentField.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        currentField.SetValue(null, null);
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
            currentField.SetValue(null, previous);
        }
        else
        {
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(new TimeoutException("The application owner did not finish its scenario."));
        }

        failure?.Throw();
        return result!;
    }

    /// <summary>Observes real duplicate-construction rejection.</summary>
    /// <param name="action">The public operation.</param>
    /// <returns>Whether the expected rejection occurred.</returns>
    private static bool Rejects(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Records actual Current identity and completion from inside the derived constructor body.</summary>
    private sealed class ConstructedApplication : Application
    {
        /// <summary>Initializes a new instance of the <see cref="ConstructedApplication"/> class.</summary>
        public ConstructedApplication()
        {
            SawOwnCurrent = ReferenceEquals(Current, this);
            ConstructionCompleted = true;
        }

        /// <summary>Gets whether the base constructor had already published this real object.</summary>
        public bool SawOwnCurrent { get; }

        /// <summary>Gets whether the derived constructor reached its final statement.</summary>
        public bool ConstructionCompleted { get; }
    }
}
