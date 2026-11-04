// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Tests the asynchronous page-root completion carrier and delegate.</summary>
public sealed class GetPageRootCompletedEventArgsTests
{
    /// <summary>Successful completion returns the original page and state, including null values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResultSuccessReturnsOriginalPage()
    {
        var page = new FixedPage();
        var state = new object();
        var completion = Create(page, null, false, state);
        var empty = Create(null, null, false, null);

        await Assert.That(completion.Result).IsSameReferenceAs(page);
        await Assert.That(completion.UserState).IsSameReferenceAs(state);
        await Assert.That(completion.Error).IsNull();
        await Assert.That(completion.Cancelled).IsFalse();
        await Assert.That(empty.Result).IsNull();
        await Assert.That(empty.UserState).IsNull();
    }

    /// <summary>Result applies the inherited error and cancellation rules on every read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResultFailureUsesAsyncCompletionRules()
    {
        const int readCount = 2;
        var error = new InvalidOperationException("Page load failed");
        foreach (var cancelled in new[] { false, true })
        {
            var completion = Create(null, error, cancelled, null);
            await Assert.That(completion.Error).IsSameReferenceAs(error);
            await Assert.That(completion.Cancelled).IsEqualTo(cancelled);
            for (var iteration = 0; iteration < readCount; iteration++)
            {
                var thrown = await Assert.That(() => _ = completion.Result).Throws<TargetInvocationException>();
                await Assert.That(thrown?.InnerException).IsSameReferenceAs(error);
            }
        }

        var canceled = Create(null, null, true, null);
        await Assert.That(canceled.Cancelled).IsTrue();
        await Assert.That(() => _ = canceled.Result).Throws<InvalidOperationException>();
    }

    /// <summary>The public carrier and typed delegate have the WPF API shape.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TypesExposeWpfContract()
    {
        var type = typeof(GetPageRootCompletedEventArgs);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(AsyncCompletedEventArgs));
        await Assert.That(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length).IsEqualTo(0);
        var constructors = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance);
        await Assert.That(constructors.Length).IsEqualTo(1);
        var constructor = constructors[0];
        await Assert.That(constructor.IsAssembly).IsTrue();
        await Assert.That(Array.ConvertAll(constructor.GetParameters(), static parameter => parameter.ParameterType))
            .IsEquivalentTo([typeof(FixedPage), typeof(Exception), typeof(bool), typeof(object)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        var property = type.GetProperty(nameof(GetPageRootCompletedEventArgs.Result))!;
        await Assert.That(property.PropertyType).IsEqualTo(typeof(FixedPage));
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.SetMethod).IsNull();

        var handler = typeof(GetPageRootCompletedEventHandler);
        var invoke = handler.GetMethod("Invoke")!;
        await Assert.That(handler.Assembly).IsSameReferenceAs(type.Assembly);
        await Assert.That(invoke.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(Array.ConvertAll(invoke.GetParameters(), static parameter => parameter.ParameterType))
            .IsEquivalentTo([typeof(object), type], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>The typed delegate passes the original sender and event arguments to its subscriber.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandlerInvokeTransportsArguments()
    {
        var sender = new object();
        var completion = Create(null, null, false, null);
        object? observedSender = null;
        GetPageRootCompletedEventArgs? observedCompletion = null;
        InvokeHandler(
            (actualSender, actualCompletion) =>
            {
                observedSender = actualSender;
                observedCompletion = actualCompletion;
            },
            sender,
            completion);

        await Assert.That(observedSender).IsSameReferenceAs(sender);
        await Assert.That(observedCompletion).IsSameReferenceAs(completion);
    }

    /// <summary>Invokes a page-root completion handler with the supplied arguments.</summary>
    /// <param name="handler">The handler to invoke.</param>
    /// <param name="sender">The event sender.</param>
    /// <param name="completion">The event arguments.</param>
    private static void InvokeHandler(GetPageRootCompletedEventHandler handler, object sender, GetPageRootCompletedEventArgs completion) =>
        handler(sender, completion);

    /// <summary>Creates an instance through its non-public constructor.</summary>
    /// <param name="page">The completed page.</param>
    /// <param name="error">The completion error.</param>
    /// <param name="cancelled">Whether the operation was cancelled.</param>
    /// <param name="state">The user state.</param>
    /// <returns>The completion arguments.</returns>
    private static GetPageRootCompletedEventArgs Create(FixedPage? page, Exception? error, bool cancelled, object? state) =>
        (GetPageRootCompletedEventArgs)(typeof(GetPageRootCompletedEventArgs)
            .GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(FixedPage), typeof(Exception), typeof(bool), typeof(object)], null)
            ?? throw new InvalidOperationException("The completion constructor was not found."))
            .Invoke([page, error, cancelled, state]);
}
