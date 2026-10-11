// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF style and template trigger collection mutation behavior.</summary>
public sealed class TriggerCollectionMutationParityTests
{
    /// <summary>A valid trigger condition value.</summary>
    private const double TriggerValue = 42;

    /// <summary>The WPF sealed collection diagnostic.</summary>
    private const string SealedMessage = "After a 'TriggerCollection' is in use (sealed), it cannot be modified.";

    /// <summary>The WPF null validation parameter name.</summary>
    private const string TriggerParameter = "triggerBase";

    /// <summary>The WPF collection has no public constructor and is marked unreadable for localization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorAndLocalizationMetadataMatchWpf()
    {
        var type = typeof(TriggerCollection);
        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        var defaultConstructor = type.GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            Type.EmptyTypes,
            modifiers: null);
        var localizability = type.GetCustomAttribute<LocalizabilityAttribute>();

        await Assert.That(constructors).IsEmpty();
        await Assert.That(defaultConstructor).IsNotNull();
        await Assert.That(defaultConstructor!.IsAssembly).IsTrue();
        await Assert.That(localizability).IsNotNull();
        await Assert.That(localizability!.Category).IsEqualTo(LocalizationCategory.None);
        await Assert.That(localizability.Readability).IsEqualTo(Readability.Unreadable);
    }

    /// <summary>WPF's public collection is nullable-oblivious, so no nullable context may be emitted for it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeEmitsNoNullableContextLikeWpf()
    {
        var type = typeof(TriggerCollection);

        await Assert.That(HasAttribute(type, typeof(NullableContextAttribute))).IsFalse();
        await Assert.That(HasAttribute(type, typeof(NullableAttribute))).IsFalse();
    }

    /// <summary>Mutable null edits report the WPF helper parameter after public index checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableNullEditsPreserveContentsAndValidationOrder()
    {
        var style = new Style(typeof(FrameworkElement));
        var collection = style.Triggers;
        var trigger = new Trigger();
        collection.Add(trigger);
        var add = CaptureFailure(() => collection.Add(null!));
        var insert = CaptureFailure(() => collection.Insert(0, null!));
        var replace = CaptureFailure(() => collection[0] = null!);
        var invalidIndex = CaptureFailure(() => collection.Insert(-1, null!));
        var count = collection.Count;
        var retained = collection[0];

        await Assert.That(add).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)add!).ParamName).IsEqualTo(TriggerParameter);
        await Assert.That(insert).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)insert!).ParamName).IsEqualTo(TriggerParameter);
        await Assert.That(replace).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)replace!).ParamName).IsEqualTo(TriggerParameter);
        await Assert.That(invalidIndex).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(retained).IsSameReferenceAs(trigger);
    }

    /// <summary>Sealing rejects actual edits while absent removal remains a no-op.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealedStyleCollectionUsesWpfGuardAndNoOpRemoval()
    {
        var style = new Style(typeof(FrameworkElement));
        var collection = style.Triggers;
        var trigger = ValidTrigger();
        collection.Add(trigger);
        style.Seal();
        var sealedState = collection.IsSealed;
        var add = CaptureFailure(() => collection.Add(null!));
        var insert = CaptureFailure(() => collection.Insert(0, null!));
        var replace = CaptureFailure(() => collection[0] = null!);
        var remove = CaptureFailure(() => collection.RemoveAt(0));
        var clear = CaptureFailure(collection.Clear);
        var invalidInsert = CaptureFailure(() => collection.Insert(-1, null!));
        var invalidReplace = CaptureFailure(() => collection[-1] = null!);
        var invalidRemove = CaptureFailure(() => collection.RemoveAt(-1));
        var missingRemoved = collection.Remove(new Trigger());
        var count = collection.Count;
        var retained = collection[0];

        await Assert.That(sealedState).IsTrue();
        foreach (var failure in new[] { add, insert, replace, remove, clear })
        {
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(failure!.Message).IsEqualTo(SealedMessage);
        }

        await Assert.That(invalidInsert).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(invalidReplace).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(invalidRemove).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(missingRemoved).IsFalse();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(retained).IsSameReferenceAs(trigger);
    }

    /// <summary>A captured mutable style collection permits sequential edits on another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturedMutableStyleCollectionAllowsForeignThreadEdits()
    {
        var style = new Style(typeof(FrameworkElement));
        var collection = style.Triggers;
        var first = new Trigger();
        var second = new Trigger();
        var failure = RunOnWorker(() =>
        {
            collection.Add(first);
            collection.Insert(0, second);
            collection[0] = first;
            collection.RemoveAt(0);
            collection.Clear();
        });
        var count = collection.Count;
        var styleSealed = style.IsSealed;
        var collectionSealed = collection.IsSealed;

        await Assert.That(failure).IsNull();
        await Assert.That(count).IsEqualTo(0);
        await Assert.That(styleSealed).IsFalse();
        await Assert.That(collectionSealed).IsFalse();
    }

    /// <summary>A failed style seal leaves its trigger collection sealed on foreign-thread edits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedStyleSealRetainsCollectionGuardOnAnotherThread()
    {
        var trigger = ValidTrigger();
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, TriggerValue, "templatePart"));
        var style = new Style(typeof(FrameworkElement));
        var collection = style.Triggers;
        collection.Add(trigger);
        var sealFailure = CaptureFailure(style.Seal);
        var styleSealed = style.IsSealed;
        var collectionSealed = collection.IsSealed;
        var mutationFailure = RunOnWorker(collection.Clear);

        await Assert.That(sealFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(styleSealed).IsFalse();
        await Assert.That(collectionSealed).IsTrue();
        await Assert.That(mutationFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(mutationFailure!.Message).IsEqualTo(SealedMessage);
    }

    /// <summary>A sealed control template applies the same mutation guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateSealingUsesTheSameGuard()
    {
        var template = new ControlTemplate(typeof(Control));
        var collection = template.Triggers;
        collection.Add(ValidTrigger());
        template.Seal();
        var sealedState = collection.IsSealed;
        var failure = RunOnWorker(collection.Clear);

        await Assert.That(sealedState).IsTrue();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo(SealedMessage);
    }

    /// <summary>Creates a valid condition for a style or template.</summary>
    /// <returns>The trigger.</returns>
    private static Trigger ValidTrigger() => new() { Property = FrameworkElement.HeightProperty, Value = TriggerValue };

    /// <summary>Checks whether a type declares an attribute without allocating a LINQ enumerator.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <param name="attributeType">The attribute type to find.</param>
    /// <returns>Whether the attribute is present.</returns>
    private static bool HasAttribute(Type type, Type attributeType)
    {
        foreach (var attribute in type.CustomAttributes)
        {
            if (attribute.AttributeType == attributeType)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Captures a synchronous failure on the current thread.</summary>
    /// <param name="action">The operation under test.</param>
    /// <returns>The failure or null.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Executes an operation sequentially on a foreign thread.</summary>
    /// <param name="action">The operation under test.</param>
    /// <returns>The worker failure or null.</returns>
    private static Exception? RunOnWorker(Action action)
    {
        Exception? failure = null;
        var worker = new Thread(() => failure = CaptureFailure(action));
        worker.Start();
        worker.Join();
        return failure;
    }
}
