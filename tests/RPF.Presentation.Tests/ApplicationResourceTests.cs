// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises real application resource replacement, foreign lookup and dynamic-resource callbacks.</summary>
[NotInParallel]
public sealed class ApplicationResourceTests
{
    /// <summary>The shared real application resource key.</summary>
    private const string WidthKey = "application-width";

    /// <summary>The alternate expression key populated before the callback starts.</summary>
    private const string OtherKey = "other-application-width";

    /// <summary>The bounded owner and foreign completion deadline.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The outer and nested publication count.</summary>
    private const int ExpectedNestedNotifications = 2;

    /// <summary>The effective double callback comparison tolerance.</summary>
    private const double ComparisonTolerance = 0.0001;

    /// <summary>The initial real resource value.</summary>
    private const double FirstWidth = 10;

    /// <summary>The intermediate real resource value.</summary>
    private const double SecondWidth = 20;

    /// <summary>The nested replacement value.</summary>
    private const double ThirdWidth = 30;

    /// <summary>Does not mark skipped replacement generations current when an effective-value callback replaces the scope again.</summary>
    /// <param name="foreignReplacement">Whether the actual callback waits for a foreign-thread replacement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EffectiveValueCallbackCannotLoseNewerReplacement(bool foreignReplacement)
    {
        var result = await OnOwner(() =>
        {
            var first = Scope(FirstWidth);
            var second = Scope(SecondWidth);
            var third = Scope(ThirdWidth);
            var application = new Application { Resources = first };
            PresentationRuntime.ActivateApplication(application);
            var element = new FrameworkElement();
            element.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
            var replaced = false;
            using var observation = element.ObserveValue(FrameworkElement.WidthProperty).Subscribe(new Observer<object?>(value =>
            {
                if (replaced || value is not double width || Math.Abs(width - SecondWidth) > ComparisonTolerance)
                {
                    return;
                }

                replaced = true;
                if (foreignReplacement)
                {
                    OnForeign(() => application.Resources = third);
                }
                else
                {
                    application.Resources = third;
                }
            }));
            application.Resources = second;
            var result = (replaced, LatestScope: ReferenceEquals(application.Resources, third),
                LatestLookup: application.FindResource(WidthKey), ReadWidth: element.Width);
            application.Shutdown();
            return result;
        });
        await Assert.That(result.replaced).IsTrue();
        await Assert.That(result.LatestScope).IsTrue();
        await Assert.That(result.LatestLookup).IsEqualTo(ThirdWidth);
        await Assert.That(result.ReadWidth).IsEqualTo(ThirdWidth);
    }

    /// <summary>Allows a real effective-value callback to replace one expression or introduce a second property expression.</summary>
    /// <param name="addExpression">Whether the callback adds another dictionary entry instead of changing the current key.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EffectiveValueCallbackCanChangeResourceExpressions(bool addExpression)
    {
        var result = await OnOwner(() =>
        {
            var first = Scope(FirstWidth);
            var second = Scope(SecondWidth);
            second[OtherKey] = ThirdWidth;
            var application = new Application { Resources = first };
            PresentationRuntime.ActivateApplication(application);
            var element = new FrameworkElement();
            element.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
            var changed = false;
            using var observation = element.ObserveValue(FrameworkElement.WidthProperty).Subscribe(new Observer<object?>(value =>
            {
                if (changed || value is not double width || Math.Abs(width - SecondWidth) > ComparisonTolerance)
                {
                    return;
                }

                changed = true;
                element.SetResourceReference(addExpression ? FrameworkElement.HeightProperty : FrameworkElement.WidthProperty, OtherKey);
            }));
            var failure = Capture(() => application.Resources = second);
            var result = (changed, failure, ActualWidth: element.Width, ActualHeight: element.Height);
            application.Shutdown();
            return result;
        });
        await Assert.That(result.changed).IsTrue();
        await Assert.That(result.failure).IsNull();
        await Assert.That(result.ActualWidth).IsEqualTo(addExpression ? SecondWidth : ThirdWidth);
        if (!addExpression)
        {
            return;
        }

        await Assert.That(result.ActualHeight).IsEqualTo(ThirdWidth);
    }

    /// <summary>Uses the actual reference-compatible lookup methods from a foreign thread, including null and exception-valued keys.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignLookupPreservesAssignedScopeAndExactMissingKey()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            PresentationRuntime.ActivateApplication(application);
            var scope = Scope(FirstWidth);
            var key = new InvalidOperationException("The exception object is a resource key.");
            var diagnostic = new ResourceReferenceKeyNotFoundException("Unresolved key.", key);
            var foreignSucceeded = false;
            OnForeign(() =>
            {
                application.Resources = scope;
                var missing = Capture(() => _ = application.FindResource(key)) as ResourceReferenceKeyNotFoundException;
                foreignSucceeded = ReferenceEquals(application.Resources, scope) && Equals(application.FindResource(WidthKey), FirstWidth) &&
                    application.TryFindResource(key) is null && missing is not null && ReferenceEquals(missing.Key, key);
                application.Resources = null!;
                foreignSucceeded &= !ReferenceEquals(application.Resources, scope) && application.Resources.Count == 0;
            });
            var nullRejected = Capture(() => _ = application.TryFindResource(null!)) is ArgumentNullException &&
                Capture(() => _ = application.FindResource(null!)) is ArgumentNullException;
            application.Shutdown();
            return (foreignSucceeded, nullRejected, ExactConstructorKey: ReferenceEquals(diagnostic.Key, key),
                DefaultKeyAbsent: new ResourceReferenceKeyNotFoundException().Key is null);
        });
        await Assert.That(result.foreignSucceeded).IsTrue();
        await Assert.That(result.nullRejected).IsTrue();
        await Assert.That(result.ExactConstructorKey).IsTrue();
        await Assert.That(result.DefaultKeyAbsent).IsTrue();
    }

    /// <summary>Refreshes actual dynamic values through replacement, merged precedence, detached old scopes and explicit clearing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementAndMergedMutationRefreshActualDynamicValue()
    {
        var values = await OnOwner(static () =>
        {
            var previous = Scope(FirstWidth);
            var application = new Application { Resources = previous };
            PresentationRuntime.ActivateApplication(application);
            var element = new FrameworkElement();
            element.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
            var initial = element.Width;
            var replacement = new ResourceDictionary();
            replacement.MergedDictionaries.Add(Scope(FirstWidth));
            replacement.MergedDictionaries.Add(Scope(SecondWidth));
            application.Resources = replacement;
            var merged = element.Width;
            previous[WidthKey] = ThirdWidth;
            var detached = element.Width;
            ((ObservableCollection<ResourceDictionary>)replacement.MergedDictionaries).Move(1, 0);
            var moved = element.Width;
            replacement[WidthKey] = ThirdWidth;
            var local = element.Width;
            _ = replacement.Remove(WidthKey);
            var removed = element.Width;
            application.Resources = null!;
            var cleared = double.IsNaN(element.Width);
            application.Shutdown();
            return (initial, merged, detached, moved, local, removed, cleared);
        });
        await Assert.That(values.initial).IsEqualTo(FirstWidth);
        await Assert.That(values.merged).IsEqualTo(SecondWidth);
        await Assert.That(values.detached).IsEqualTo(SecondWidth);
        await Assert.That(values.moved).IsEqualTo(FirstWidth);
        await Assert.That(values.local).IsEqualTo(ThirdWidth);
        await Assert.That(values.removed).IsEqualTo(FirstWidth);
        await Assert.That(values.cleared).IsTrue();
    }

    /// <summary>Commits before callbacks, retains a nested replacement and propagates the exact first observer failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantObserverErrorPreservesCommittedReplacement()
    {
        var result = await OnOwner(static () =>
        {
            var first = Scope(FirstWidth);
            var second = Scope(SecondWidth);
            var third = Scope(ThirdWidth);
            var application = new Application { Resources = first };
            PresentationRuntime.ActivateApplication(application);
            var expected = new InvalidOperationException("The resource observer failed after nested publication.");
            var notifications = 0;
            EventHandler observer = (_, _) =>
            {
                notifications++;
                if (notifications != 1)
                {
                    return;
                }

                application.Resources = third;
                throw expected;
            };
            var result = WithObserver(observer, () =>
            {
                var actual = Capture(() => application.Resources = second);
                application.Resources = third;
                return (ExactError: ReferenceEquals(actual, expected), LatestScope: ReferenceEquals(application.Resources, third),
                    Value: application.FindResource(WidthKey), notifications);
            });
            application.Shutdown();
            return result;
        });
        await Assert.That(result.ExactError).IsTrue();
        await Assert.That(result.LatestScope).IsTrue();
        await Assert.That(result.Value).IsEqualTo(ThirdWidth);
        await Assert.That(result.notifications).IsEqualTo(ExpectedNestedNotifications);
    }

    /// <summary>Allows a real foreign lookup during a notification and preserves merged publication after a throwing property observer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NotificationsReleaseStorageLockAndKeepPublishedGeneration()
    {
        var result = await OnOwner(static () =>
        {
            var application = new Application();
            PresentationRuntime.ActivateApplication(application);
            var scope = new ResourceDictionary();
            var leaf = Scope(FirstWidth);
            var next = Scope(ThirdWidth);
            scope.MergedDictionaries.Add(leaf);
            application.Resources = scope;
            var element = new FrameworkElement();
            element.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
            var foreignRead = false;
            EventHandler observer = (_, _) => OnForeign(() => foreignRead = Equals(application.FindResource(WidthKey), SecondWidth));
            _ = WithObserver(observer, () =>
            {
                leaf[WidthKey] = SecondWidth;
                return true;
            });
            var expected = new InvalidOperationException("The merged collection property observer failed after publication.");
            PropertyChangedEventHandler propertyObserver = (_, _) => throw expected;
            var properties = (INotifyPropertyChanged)scope.MergedDictionaries;
            properties.PropertyChanged += propertyObserver;
            var failure = Capture(() => scope.MergedDictionaries.Add(next));
            properties.PropertyChanged -= propertyObserver;
            var result = (foreignRead, ExactError: ReferenceEquals(failure, expected),
                LatestLookup: application.FindResource(WidthKey), RefreshedValue: element.Width);
            application.Shutdown();
            return result;
        });
        await Assert.That(result.foreignRead).IsTrue();
        await Assert.That(result.ExactError).IsTrue();
        await Assert.That(result.LatestLookup).IsEqualTo(ThirdWidth);
        await Assert.That(result.RefreshedValue).IsEqualTo(ThirdWidth);
    }

    /// <summary>Returns an actual scope without allocating callbacks or substituting an application.</summary>
    /// <param name="width">The stored width.</param>
    /// <returns>The populated dictionary.</returns>
    private static ResourceDictionary Scope(double width) => new() { [WidthKey] = width };

    /// <summary>Captures the exact genuine public-operation failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original error or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Runs one real foreign caller and joins before inspecting its result.</summary>
    /// <param name="action">The public operation on that caller.</param>
    private static void OnForeign(Action action)
    {
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The genuine foreign resource operation did not finish.");
        }

        failure?.Throw();
    }

    /// <summary>Observes the actual internal resource event without changing resource or singleton state.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="observer">The genuine observer.</param>
    /// <param name="action">The operation.</param>
    /// <returns>The operation result.</returns>
    private static T WithObserver<T>(EventHandler observer, Func<T> action)
    {
        var notification = typeof(ResourceDictionary).GetEvent("Changed", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The resource notification event was not found.");
        var add = notification.GetAddMethod(true) ?? throw new InvalidOperationException("Resource observer admission was not found.");
        var remove = notification.GetRemoveMethod(true) ?? throw new InvalidOperationException("Resource observer removal was not found.");
        _ = add.Invoke(null, [observer]);
        try
        {
            return action();
        }
        finally
        {
            _ = remove.Invoke(null, [observer]);
        }
    }

    /// <summary>Emulates independent test application domains outside each genuine owner operation.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation on the creating owner.</param>
    /// <returns>The captured result.</returns>
    private static async Task<T> OnOwner<T>(Func<T> action)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application singleton field was not found.");
        var previous = current.GetValue(null);
        current.SetValue(null, null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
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
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(new TimeoutException("The application resource owner did not finish."));
        }

        failure?.Throw();
        return result!;
    }
}
