// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the pinned WPF ResourceDictionary read-only and value sealing contract.</summary>
[NotInParallel]
public sealed class ResourceDictionaryReadOnlyTests
{
    /// <summary>The resource key used by the focused dictionary checks.</summary>
    private const string ResourceKey = "read-only-resource";

    /// <summary>The ordinary value stored in dictionaries.</summary>
    private const string ResourceValue = "value";

    /// <summary>The registered source used to observe a rejected source load.</summary>
    private const string SourceUri = "read-only-dictionary.xaml";

    /// <summary>IsReadOnly exposes a public getter and an assembly-internal setter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyPropertyHasPinnedAccessorVisibility()
    {
        var property = typeof(ResourceDictionary).GetProperty(nameof(ResourceDictionary.IsReadOnly));
        var getter = property?.GetMethod;
        var setter = property?.GetSetMethod(true);
        await Assert.That(property).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(getter?.IsPublic).IsTrue();
        await Assert.That(setter?.IsAssembly).IsTrue();
        await Assert.That(setter?.IsPublic).IsFalse();
        await Assert.That(setter?.IsFamily).IsFalse();
        await Assert.That(setter?.IsPrivate).IsFalse();
    }

    /// <summary>The internal setter updates the public state and can later clear it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InternalSetterChangesReportedState()
    {
        var dictionary = new ResourceDictionary();
        SetReadOnly(dictionary, true);
        var set = dictionary.IsReadOnly;
        SetReadOnly(dictionary, false);
        await Assert.That(set).IsTrue();
        await Assert.That(dictionary.IsReadOnly).IsFalse();
    }

    /// <summary>Every core mutator rejects a read-only dictionary before argument or existence checks.</summary>
    /// <param name="mutation">The core mutation to attempt.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("indexer")]
    [Arguments("add")]
    [Arguments("clear")]
    [Arguments("remove")]
    [Arguments("generic-pair-remove")]
    [Arguments("generic-indexer")]
    [Arguments("generic-add")]
    [Arguments("generic-clear")]
    [Arguments("generic-remove")]
    [Arguments("nongeneric-indexer")]
    [Arguments("nongeneric-add")]
    [Arguments("nongeneric-clear")]
    [Arguments("nongeneric-remove")]
    public async Task CoreMutatorsRejectReadOnlyState(string mutation)
    {
        var dictionary = new ResourceDictionary();
        SetReadOnly(dictionary, true);
        var failure = Capture(() => Mutate(dictionary, mutation));
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>The original local entry remains available after rejected writes and removals.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedCoreMutatorsKeepEntriesUnchanged()
    {
        var dictionary = new ResourceDictionary { [ResourceKey] = ResourceValue };
        SetReadOnly(dictionary, true);
        var replacement = Capture(() => dictionary[ResourceKey] = "replacement");
        var removal = Capture(() => dictionary.Remove(ResourceKey));
        var clear = Capture(dictionary.Clear);
        await Assert.That(replacement).IsTypeOf<InvalidOperationException>();
        await Assert.That(removal).IsTypeOf<InvalidOperationException>();
        await Assert.That(clear).IsTypeOf<InvalidOperationException>();
        await Assert.That(dictionary[ResourceKey]).IsEqualTo(ResourceValue);
    }

    /// <summary>Read-only mutation guards take precedence over empty, missing, duplicate, and null-key validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyGuardPrecedesMutationValidation()
    {
        var dictionary = new ResourceDictionary();
        SetReadOnly(dictionary, true);
        var emptyClear = Capture(dictionary.Clear);
        var missingRemove = Capture(() => dictionary.Remove(ResourceKey));
        var nullKeyAdd = Capture(() => dictionary.Add(null!, ResourceValue));
        var duplicateDictionary = new ResourceDictionary { [ResourceKey] = ResourceValue };
        SetReadOnly(duplicateDictionary, true);
        var duplicateAdd = Capture(() => duplicateDictionary.Add(ResourceKey, ResourceValue));
        await Assert.That(emptyClear).IsTypeOf<InvalidOperationException>();
        await Assert.That(missingRemove).IsTypeOf<InvalidOperationException>();
        await Assert.That(nullKeyAdd).IsTypeOf<InvalidOperationException>();
        await Assert.That(duplicateAdd).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Setting read-only seals existing brushes and styles, and clearing the flag does not thaw them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SettingReadOnlySealsCurrentFreezableAndStyleValues()
    {
        var brush = new SolidColorBrush(Colors.CornflowerBlue);
        var style = new Style(typeof(Button));
        var dictionary = new ResourceDictionary
        {
            [ResourceKey] = brush,
            ["read-only-style"] = style,
        };
        SetReadOnly(dictionary, true);
        var brushFrozen = brush.IsFrozen;
        var styleSealed = style.IsSealed;
        SetReadOnly(dictionary, false);
        await Assert.That(brushFrozen).IsTrue();
        await Assert.That(styleSealed).IsTrue();
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(style.IsSealed).IsTrue();
    }

    /// <summary>A value sealing failure leaves the dictionary read-only as the setter changes its flag first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedStyleSealingLeavesReadOnlyFlagSet()
    {
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, new object()));
        var dictionary = new ResourceDictionary { [ResourceKey] = style };
        var failure = Capture(() => SetReadOnly(dictionary, true));
        await Assert.That(failure).IsTypeOf<ArgumentException>();
        await Assert.That(dictionary.IsReadOnly).IsTrue();
    }

    /// <summary>Rejected additions still seal their proposed resource before the read-only guard throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedAdditionSealsProposedFreezableValue()
    {
        var dictionary = new ResourceDictionary();
        SetReadOnly(dictionary, true);
        var brush = new SolidColorBrush(Colors.CornflowerBlue);
        var failure = Capture(() => dictionary.Add(ResourceKey, brush));
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(dictionary.ContainsKey(ResourceKey)).IsFalse();
    }

    /// <summary>Nonfreezable resources remain mutable when dictionary entries become read-only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SettingReadOnlyLeavesNonfreezableValuesUnfrozen()
    {
        var resource = new NonfreezingResource();
        var dictionary = new ResourceDictionary { [ResourceKey] = resource };
        SetReadOnly(dictionary, true);

        await Assert.That(dictionary.IsReadOnly).IsTrue();
        await Assert.That(resource.IsFrozen).IsFalse();
        await Assert.That(dictionary[ResourceKey]).IsSameReferenceAs(resource);
    }

    /// <summary>Repeated merged occurrences repeat seal attempts as WPF's traversal does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyPropagationRevisitsSharedMergedChildren()
    {
        const int expectedAttempts = 2;
        var resource = new NonfreezingResource();
        var shared = new ResourceDictionary { [ResourceKey] = resource };
        var first = new ResourceDictionary();
        var second = new ResourceDictionary();
        first.MergedDictionaries.Add(shared);
        second.MergedDictionaries.Add(shared);
        var dictionary = new ResourceDictionary();
        dictionary.MergedDictionaries.Add(first);
        dictionary.MergedDictionaries.Add(second);

        SetReadOnly(dictionary, true);

        await Assert.That(resource.FreezeAttempts).IsEqualTo(expectedAttempts);
        await Assert.That(shared.IsReadOnly).IsTrue();
    }

    /// <summary>Sealing follows merged occurrences added by an earlier child's callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyPropagationIncludesChildrenAddedDuringTraversal()
    {
        var dictionary = new ResourceDictionary();
        var later = new ResourceDictionary();
        var resource = new NonfreezingResource
        {
            FreezeAction = () => dictionary.MergedDictionaries.Add(later)
        };
        dictionary.MergedDictionaries.Add(new() { [ResourceKey] = resource });

        SetReadOnly(dictionary, true);

        await Assert.That(later.IsReadOnly).IsTrue();
    }

    /// <summary>A rejected resource receives the definition scope before the read-only guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedAdditionStillOffersInheritanceContext()
    {
        string[] context = [ResourceValue];
        var owner = new Border { DataContext = context };
        var resource = new CollectionViewSource();
        _ = BindingOperations.SetBinding(resource, CollectionViewSource.SourceProperty, new Binding());
        SetReadOnly(owner.Resources, true);

        var failure = Capture(() => owner.Resources.Add(ResourceKey, resource));

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(resource.Source).IsSameReferenceAs(context);
        await Assert.That(owner.Resources.ContainsKey(ResourceKey)).IsFalse();
    }

    /// <summary>A valid source assignment records its URI before the read-only merged-clear failure and skips loading.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlySourceAssignmentRecordsUriWithoutCallingFactory()
    {
        var source = new Uri(SourceUri, UriKind.Relative);
        var factoryCalls = 0;
        ResourceDictionary.RegisterSource(source, () =>
        {
            factoryCalls++;
            return new ResourceDictionary();
        });
        var dictionary = new ResourceDictionary();
        SetReadOnly(dictionary, true);
        var failure = Capture(() => dictionary.Source = source);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(dictionary.Source).IsEqualTo(source);
        await Assert.That(factoryCalls).IsEqualTo(0);
    }

    /// <summary>An empty relative source is validated before read-only state is consulted.</summary>
    /// <param name="readOnly">Whether the dictionary rejects entry mutations.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptySourceFailsValidationBeforeReadOnlyState(bool readOnly)
    {
        var dictionary = new ResourceDictionary();
        SetReadOnly(dictionary, readOnly);
        var failure = Capture(() => dictionary.Source = new(string.Empty, UriKind.Relative));
        await Assert.That(failure).IsTypeOf<ArgumentException>();
    }

    /// <summary>A null source is validated before read-only state rather than clearing the dictionary.</summary>
    /// <param name="readOnly">Whether the dictionary rejects entry mutations.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullSourceFailsValidationBeforeReadOnlyState(bool readOnly)
    {
        var dictionary = new ResourceDictionary();
        SetReadOnly(dictionary, readOnly);
        var failure = Capture(() => dictionary.Source = null);
        await Assert.That(failure).IsTypeOf<ArgumentException>();
    }

    /// <summary>Current merged children inherit either parent transition while later children remain writable.</summary>
    /// <param name="readOnly">The state propagated to children already merged at transition time.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CurrentMergedDictionariesFollowParentTransition(bool readOnly)
    {
        const int expectedChildren = 2;
        var existingChild = new ResourceDictionary();
        var dictionary = new ResourceDictionary();
        dictionary.MergedDictionaries.Add(existingChild);
        SetReadOnly(existingChild, !readOnly);
        SetReadOnly(dictionary, readOnly);
        var existingState = existingChild.IsReadOnly;
        var laterChild = new ResourceDictionary();
        dictionary.MergedDictionaries.Add(laterChild);
        await Assert.That(existingState).IsEqualTo(readOnly);
        await Assert.That(laterChild.IsReadOnly).IsFalse();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(expectedChildren);
    }

    /// <summary>Changing the merged collection remains available while its owner is read-only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MergedCollectionRemainsMutableWhileOwnerIsReadOnly()
    {
        var child = new ResourceDictionary();
        var dictionary = new ResourceDictionary();
        SetReadOnly(dictionary, true);
        dictionary.MergedDictionaries.Add(child);
        var childRemainsWritable = !child.IsReadOnly;
        _ = dictionary.MergedDictionaries.Remove(child);
        await Assert.That(childRemainsWritable).IsTrue();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(0);
    }

    /// <summary>Invokes the internal setter and rethrows its original failure without reflection wrapping.</summary>
    /// <param name="dictionary">The dictionary to update.</param>
    /// <param name="readOnly">The requested read-only state.</param>
    private static void SetReadOnly(ResourceDictionary dictionary, bool readOnly)
    {
        var setter = typeof(ResourceDictionary).GetProperty(nameof(ResourceDictionary.IsReadOnly))?.GetSetMethod(true)
            ?? throw new MissingMethodException(typeof(ResourceDictionary).FullName, "set_IsReadOnly");
        try
        {
            _ = setter.Invoke(dictionary, [readOnly]);
        }
        catch (TargetInvocationException error) when (error.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(error.InnerException).Throw();
        }
    }

    /// <summary>Runs one named mutation path while retaining its dispatch shape.</summary>
    /// <param name="dictionary">The read-only dictionary.</param>
    /// <param name="mutation">The mutation path selected by the test.</param>
    private static void Mutate(ResourceDictionary dictionary, string mutation)
    {
        if (mutation.StartsWith("generic-", StringComparison.Ordinal))
        {
            MutateGeneric(dictionary, mutation);
            return;
        }

        if (mutation.StartsWith("nongeneric-", StringComparison.Ordinal))
        {
            MutateNonGeneric(dictionary, mutation);
            return;
        }

        MutateDirect(dictionary, mutation);
    }

    /// <summary>Runs one public local-entry mutation path.</summary>
    /// <param name="dictionary">The read-only dictionary.</param>
    /// <param name="mutation">The public mutation path selected by the test.</param>
    private static void MutateDirect(ResourceDictionary dictionary, string mutation)
    {
        if (mutation == "indexer")
        {
            dictionary[ResourceKey] = ResourceValue;
            return;
        }

        if (mutation == "add")
        {
            dictionary.Add(ResourceKey, ResourceValue);
            return;
        }

        if (mutation == "clear")
        {
            dictionary.Clear();
            return;
        }

        if (mutation == "remove")
        {
            dictionary.Remove(ResourceKey);
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(mutation));
    }

    /// <summary>Runs one generic dictionary interface mutation path.</summary>
    /// <param name="dictionary">The read-only dictionary.</param>
    /// <param name="mutation">The generic mutation path selected by the test.</param>
    private static void MutateGeneric(ResourceDictionary dictionary, string mutation)
    {
        var generic = (IDictionary<object, object>)dictionary;
        if (mutation == "generic-indexer")
        {
            generic[ResourceKey] = ResourceValue;
            return;
        }

        if (mutation == "generic-add")
        {
            generic.Add(ResourceKey, ResourceValue);
            return;
        }

        if (mutation == "generic-clear")
        {
            generic.Clear();
            return;
        }

        if (mutation == "generic-remove")
        {
            _ = generic.Remove(ResourceKey);
            return;
        }

        if (mutation == "generic-pair-remove")
        {
            _ = ((ICollection<KeyValuePair<object, object>>)generic).Remove(new(ResourceKey, ResourceValue));
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(mutation));
    }

    /// <summary>Runs one non-generic dictionary interface mutation path.</summary>
    /// <param name="dictionary">The read-only dictionary.</param>
    /// <param name="mutation">The non-generic mutation path selected by the test.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859", Justification = "Verifies WPF's nongeneric IDictionary dispatch contract.")]
    private static void MutateNonGeneric(ResourceDictionary dictionary, string mutation)
    {
        var nongeneric = (IDictionary)dictionary;
        if (mutation == "nongeneric-indexer")
        {
            nongeneric[ResourceKey] = ResourceValue;
            return;
        }

        if (mutation == "nongeneric-add")
        {
            nongeneric.Add(ResourceKey, ResourceValue);
            return;
        }

        if (mutation == "nongeneric-clear")
        {
            nongeneric.Clear();
            return;
        }

        if (mutation == "nongeneric-remove")
        {
            nongeneric.Remove(ResourceKey);
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(mutation));
    }

    /// <summary>Returns the exception thrown by a synchronous operation, if any.</summary>
    /// <param name="action">The operation to invoke.</param>
    /// <returns>The thrown exception or null after success.</returns>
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

    /// <summary>Provides a resource that deliberately cannot freeze.</summary>
    private sealed class NonfreezingResource : Freezable
    {
        /// <summary>Gets the number of feasibility checks requested by resource sealing.</summary>
        internal int FreezeAttempts { get; private set; }

        /// <summary>Gets or sets a one-time callback invoked during the feasibility check.</summary>
        internal Action? FreezeAction { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new NonfreezingResource();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (!isChecking)
            {
                return false;
            }

            FreezeAttempts++;
            var action = FreezeAction;
            FreezeAction = null;
            action?.Invoke();
            return false;
        }
    }
}
