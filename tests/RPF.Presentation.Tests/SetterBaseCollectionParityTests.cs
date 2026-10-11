// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF setter collection metadata, validation and sealing behavior.</summary>
public sealed class SetterBaseCollectionParityTests
{
    /// <summary>The maximum wait for a sequential foreign-thread mutation.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>A valid style-setter value.</summary>
    private const double WidthValue = 42;

    /// <summary>The WPF invariant sealed-collection diagnostic.</summary>
    private const string SealedMessage = "After a 'SetterBaseCollection' is in use (sealed), it cannot be modified.";

    /// <summary>The WPF validation helper's setter parameter name.</summary>
    private const string SetterParameterName = "setterBase";

    /// <summary>WPF exposes a getter-only property and preserves the protected override parameter names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IsSealedAndMutationOverrideMetadataMatchWpf()
    {
        const int parameterCount = 2;
        var type = typeof(SetterBaseCollection);
        var property = type.GetProperty(
            nameof(SetterBaseCollection.IsSealed),
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        var insert = type.GetMethod("InsertItem", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        var replace = type.GetMethod("SetItem", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        var initial = new SetterBaseCollection().IsSealed;

        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(Collection<SetterBase>));
        await Assert.That(property).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.GetSetMethod(true)).IsNull();
        await Assert.That(initial).IsFalse();
        await Assert.That(insert).IsNotNull();
        await Assert.That(replace).IsNotNull();
        foreach (var method in new[] { insert!, replace! })
        {
            var parameters = method.GetParameters();
            await Assert.That(method.IsFamily).IsTrue();
            await Assert.That(method.IsVirtual).IsTrue();
            await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
            await Assert.That(parameters.Length).IsEqualTo(parameterCount);
            await Assert.That(parameters[0].Name).IsEqualTo("index");
            await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(int));
            await Assert.That(parameters[1].Name).IsEqualTo("item");
            await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(SetterBase));
        }
    }

    /// <summary>Null validation preserves the WPF helper parameter and leaves existing contents intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableNullInsertAndReplacementPreserveContents()
    {
        var setter = new Setter();
        SetterBaseCollection collection = [setter];
        var add = CaptureFailure(() => collection.Add(null!));
        var insert = CaptureFailure(() => collection.Insert(0, null!));
        var replace = CaptureFailure(() => collection[0] = null!);
        var invalidIndex = CaptureFailure(() => collection.Insert(-1, null!));
        var count = collection.Count;
        var retained = collection[0];

        await Assert.That(add).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)add!).ParamName).IsEqualTo(SetterParameterName);
        await Assert.That(insert).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)insert!).ParamName).IsEqualTo(SetterParameterName);
        await Assert.That(replace).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)replace!).ParamName).IsEqualTo(SetterParameterName);
        await Assert.That(invalidIndex).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(retained).IsSameReferenceAs(setter);
    }

    /// <summary>A successfully sealed collection rejects valid-index mutations before null validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuccessfulSealRejectsMutationsAndPreservesIndexValidation()
    {
        var style = new Style(typeof(FrameworkElement));
        var setter = new Setter(FrameworkElement.WidthProperty, WidthValue);
        var collection = style.Setters;
        collection.Add(setter);
        style.Seal();
        var sealedState = collection.IsSealed;
        var addNull = CaptureFailure(() => collection.Add(null!));
        var insertNull = CaptureFailure(() => collection.Insert(0, null!));
        var replaceNull = CaptureFailure(() => collection[0] = null!);
        var remove = CaptureFailure(() => collection.RemoveAt(0));
        var clear = CaptureFailure(collection.Clear);
        var invalidInsert = CaptureFailure(() => collection.Insert(-1, null!));
        var invalidReplace = CaptureFailure(() => collection[-1] = null!);
        var invalidRemove = CaptureFailure(() => collection.RemoveAt(-1));
        var missingRemove = collection.Remove(new Setter());
        var count = collection.Count;
        var retained = collection[0];

        await Assert.That(sealedState).IsTrue();
        foreach (var error in new[] { addNull, insertNull, replaceNull, remove, clear })
        {
            await Assert.That(error).IsTypeOf<InvalidOperationException>();
            await Assert.That(error!.Message).IsEqualTo(SealedMessage);
        }

        await Assert.That(invalidInsert).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(invalidReplace).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(invalidRemove).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(missingRemove).IsFalse();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(retained).IsSameReferenceAs(setter);
    }

    /// <summary>A captured mutable Style.Setters collection supports sequential foreign-thread operations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturedMutableStyleCollectionCanBeEditedOnAnotherThread()
    {
        var style = new Style(typeof(FrameworkElement));
        var collection = style.Setters;
        var first = new Setter();
        var second = new Setter();
        var worker = RunOnWorker(() =>
        {
            collection.Add(first);
            collection.Insert(0, second);
            collection[0] = first;
            collection.RemoveAt(0);
            collection.Clear();
        });
        var count = collection.Count;
        var collectionSealed = collection.IsSealed;
        var styleSealed = style.IsSealed;

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(count).IsEqualTo(0);
        await Assert.That(collectionSealed).IsFalse();
        await Assert.That(styleSealed).IsFalse();
    }

    /// <summary>Foreign mutation of a captured fully or partially sealed collection reports the collection guard.</summary>
    /// <param name="partial">Whether an invalid child leaves the style unsealed and collection sealed.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignMutationHonorsSealedCollectionAfterSuccessOrFailure(bool partial)
    {
        var style = new Style(typeof(FrameworkElement));
        var collection = style.Setters;
        collection.Add(partial ? new Setter() : new Setter(FrameworkElement.WidthProperty, WidthValue));
        var sealFailure = CaptureFailure(style.Seal);
        var styleSealed = style.IsSealed;
        var collectionSealed = collection.IsSealed;
        var worker = RunOnWorker(collection.Clear);
        var count = collection.Count;

        if (partial)
        {
            await Assert.That(sealFailure).IsTypeOf<ArgumentException>();
            await Assert.That(styleSealed).IsFalse();
        }
        else
        {
            await Assert.That(sealFailure).IsNull();
            await Assert.That(styleSealed).IsTrue();
        }

        await Assert.That(collectionSealed).IsTrue();
        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(worker.Failure!.Message).IsEqualTo(SealedMessage);
        await Assert.That(count).IsEqualTo(1);
    }

    /// <summary>Captures the synchronous operation failure, if any.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The exception or null.</returns>
    private static Exception? CaptureFailure(Action action)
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

    /// <summary>Runs a sequential worker operation without simultaneous owner-thread access.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>Whether the worker finished and its captured failure.</returns>
    private static (bool Joined, Exception? Failure) RunOnWorker(Action action)
    {
        Exception? failure = null;
        var worker = new Thread(() => failure = CaptureFailure(action)) { IsBackground = true };
        worker.Start();
        return (worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds)), failure);
    }
}
