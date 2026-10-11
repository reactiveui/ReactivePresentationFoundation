// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks WPF's sealed metadata override validation and publication order.</summary>
public sealed class SealedMetadataOverrideParityTests
{
    /// <summary>The original metadata default.</summary>
    private const int OriginalDefault = 11;

    /// <summary>The default supplied by a fresh successful override.</summary>
    private const int ReplacementDefault = 17;

    /// <summary>Writable and keyed read-only overrides reject sealed metadata without consuming the target slot.</summary>
    /// <param name="readOnly">Whether the property is read-only.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SealedMetadataIsRejectedBeforeTypeAndKeyValidation(bool readOnly)
    {
        var metadata = new PropertyMetadata(OriginalDefault);
        var name = $"{nameof(SealedMetadataIsRejectedBeforeTypeAndKeyValidation)}_{readOnly}";
        DependencyPropertyKey? key = readOnly ? DependencyProperty.RegisterReadOnly(name, typeof(int), typeof(Owner), metadata) : null;
        var property = key?.DependencyProperty ?? DependencyProperty.Register(name, typeof(int), typeof(Owner), metadata);
        var original = property.GetMetadata(typeof(Child));
        var rejected = CaptureInvariant(() => Override(property, typeof(Child), metadata, key));
        var invalidTarget = CaptureInvariant(() => Override(property, typeof(object), metadata, key));
        var freshInvalidTarget = CaptureInvariant(() => Override(property, typeof(object), new(ReplacementDefault), key));
        var missingType = Capture(() => Override(property, null!, metadata, key));
        var missingBoth = Capture(() => Override(property, null!, null!, key));
        var missingMetadata = Capture(() => Override(property, typeof(Child), null!, key));
        var readOnlyWithoutKey = readOnly ? CaptureInvariant(() => property.OverrideMetadata(typeof(Child), metadata)) : null;
        var missingKey = readOnly ? CaptureInvariant(() => property.OverrideMetadata(typeof(Child), metadata, null!)) : null;
        var changeSealedDefault = Capture(() => metadata.DefaultValue = ReplacementDefault);
        var defaultAfterFailure = metadata.DefaultValue;
        var afterFailure = property.GetMetadata(typeof(Child));
        var fresh = new PropertyMetadata(ReplacementDefault);
        Override(property, typeof(Child), fresh, key);
        var replacement = property.GetMetadata(typeof(Child));
        var ownerMetadata = property.GetMetadata(typeof(Owner));
        var childValue = new Child().GetValue(property);

        await Assert.That(rejected).IsTypeOf<ArgumentException>();
        await Assert.That(invalidTarget).IsTypeOf<ArgumentException>();
        await Assert.That(freshInvalidTarget).IsTypeOf<ArgumentException>();
        await Assert.That(rejected!.Message).IsEqualTo("Metadata is already associated with a type and property. A new one must be created.");
        await Assert.That(invalidTarget!.Message).IsEqualTo(rejected!.Message);
        await Assert.That(freshInvalidTarget!.Message).IsNotEqualTo(rejected.Message);
        await Assert.That(missingType).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)missingType!).ParamName).IsEqualTo("forType");
        await Assert.That(missingBoth).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)missingBoth!).ParamName).IsEqualTo("forType");
        await Assert.That(missingMetadata).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)missingMetadata!).ParamName).IsEqualTo("typeMetadata");
        if (readOnly)
        {
            await Assert.That(readOnlyWithoutKey).IsTypeOf<ArgumentException>();
            await Assert.That(missingKey).IsTypeOf<ArgumentException>();
            await Assert.That(readOnlyWithoutKey!.Message).IsEqualTo(rejected.Message);
            await Assert.That(missingKey!.Message).IsEqualTo(rejected.Message);
        }

        await Assert.That(changeSealedDefault).IsTypeOf<InvalidOperationException>();
        await Assert.That(defaultAfterFailure).IsEqualTo(OriginalDefault);
        await Assert.That(afterFailure).IsSameReferenceAs(original);
        await Assert.That(replacement).IsSameReferenceAs(fresh);
        await Assert.That(replacement.DefaultValue).IsEqualTo(ReplacementDefault);
        await Assert.That(ownerMetadata).IsSameReferenceAs(metadata);
        await Assert.That(childValue).IsEqualTo(ReplacementDefault);
    }

    /// <summary>Calls the correct writable or keyed read-only metadata overload.</summary>
    /// <param name="property">The registered dependency property.</param>
    /// <param name="type">The override target.</param>
    /// <param name="metadata">The candidate metadata.</param>
    /// <param name="key">The read-only key, if any.</param>
    private static void Override(DependencyProperty property, Type type, PropertyMetadata metadata, DependencyPropertyKey? key)
    {
        if (key is null)
        {
            property.OverrideMetadata(type, metadata);
            return;
        }

        property.OverrideMetadata(type, metadata, key);
    }

    /// <summary>Captures invariant-resource text without relying on the caller's UI culture.</summary>
    /// <param name="action">The metadata operation.</param>
    /// <returns>The thrown exception, or null if it succeeds.</returns>
    private static Exception? CaptureInvariant(Action action)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            return Capture(action);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>Captures one synchronous validation failure for later TUnit assertions.</summary>
    /// <param name="action">The metadata operation.</param>
    /// <returns>The thrown exception, or null if it succeeds.</returns>
    private static Exception? Capture(Action action)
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

    /// <summary>The original metadata owner.</summary>
    private class Owner : DependencyObject;

    /// <summary>The candidate derived metadata target.</summary>
    private sealed class Child : Owner;
}
