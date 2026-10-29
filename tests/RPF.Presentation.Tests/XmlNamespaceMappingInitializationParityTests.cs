// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks namespace-mapping initialization against the WPF source state machine.</summary>
/// <remarks>The expectations are source-derived; native WPF execution was not performed.</remarks>
public sealed class XmlNamespaceMappingInitializationParityTests
{
    /// <summary>The namespace URI used by the mappings.</summary>
    private const string NamespaceUri = "https://example.org/namespace";

    /// <summary>The initialized prefix.</summary>
    private const string PrefixValue = "prefix";

    /// <summary>An unequal prefix.</summary>
    private const string OtherPrefix = "other";

    /// <summary>Initialization guards take precedence over immutability and use the runtime type name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutsideInitializationRejectsEvenEqualValues()
    {
        var uri = new Uri(NamespaceUri);
        var mapping = new DerivedMapping(PrefixValue, uri);
        var samePrefix = CaptureFailure(() => mapping.Prefix = PrefixValue);
        var changedPrefix = CaptureFailure(() => mapping.Prefix = OtherPrefix);
        var sameUri = CaptureFailure(() => mapping.Uri = uri);
        var changedUri = CaptureFailure(() => mapping.Uri = null!);
        ((ISupportInitialize)mapping).EndInit();

        await Assert.That(samePrefix?.Message).IsEqualTo("The 'Prefix' property of the 'DerivedMapping' type can be set only during initialization.");
        await Assert.That(changedPrefix?.Message).IsEqualTo(samePrefix?.Message);
        await Assert.That(sameUri?.Message).IsEqualTo("The 'Uri' property of the 'DerivedMapping' type can be set only during initialization.");
        await Assert.That(changedUri?.Message).IsEqualTo(sameUri?.Message);
        await Assert.That(mapping.Prefix).IsEqualTo(PrefixValue);
        await Assert.That(mapping.Uri).IsSameReferenceAs(uri);
    }

    /// <summary>A failed EndInit leaves assignment enabled and validates prefix before URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedEndInitCanBeRepairedWithoutAnotherBegin()
    {
        var mapping = new DerivedMapping(null!, null!);
        var init = (ISupportInitialize)mapping;
        init.BeginInit();
        init.BeginInit();
        var missingPrefix = CaptureFailure(init.EndInit);
        mapping.Prefix = null!;
        mapping.Prefix = PrefixValue;
        var missingUri = CaptureFailure(init.EndInit);
        mapping.Uri = null!;
        var uri = new Uri(NamespaceUri);
        mapping.Uri = uri;
        init.EndInit();
        init.EndInit();
        var afterEnd = CaptureFailure(() => mapping.Prefix = PrefixValue);

        await Assert.That(missingPrefix?.Message).IsEqualTo("The 'Prefix' property of the 'DerivedMapping' type must be set during initialization.");
        await Assert.That(missingUri?.Message).IsEqualTo("The 'Uri' property of the 'DerivedMapping' type must be set during initialization.");
        await Assert.That(afterEnd).IsTypeOf<InvalidOperationException>();
        await Assert.That(mapping.Prefix).IsEqualTo(PrefixValue);
        await Assert.That(mapping.Uri).IsSameReferenceAs(uri);
    }

    /// <summary>Equal values may replace existing ones; different and null values are rejected without mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReinitializationAllowsValueEqualAssignmentsOnly()
    {
        var originalPrefix = new string(['p', 'r', 'e', 'f', 'i', 'x']);
        var equalPrefix = new string(['p', 'r', 'e', 'f', 'i', 'x']);
        var originalUri = new Uri(NamespaceUri);
        var equalUri = new Uri(NamespaceUri);
        var mapping = new DerivedMapping(originalPrefix, originalUri);
        var init = (ISupportInitialize)mapping;
        init.BeginInit();
        mapping.Prefix = equalPrefix;
        mapping.Uri = equalUri;
        var prefixChange = CaptureFailure(() => mapping.Prefix = OtherPrefix);
        var prefixNull = CaptureFailure(() => mapping.Prefix = null!);
        var uriChange = CaptureFailure(() => mapping.Uri = new("https://example.org/other"));
        var uriNull = CaptureFailure(() => mapping.Uri = null!);
        init.EndInit();

        await Assert.That(ReferenceEquals(originalPrefix, equalPrefix)).IsFalse();
        await Assert.That(ReferenceEquals(originalUri, equalUri)).IsFalse();
        await Assert.That(prefixChange?.Message).IsEqualTo("The 'Prefix' property of the 'DerivedMapping' type cannot be changed after it has been set.");
        await Assert.That(prefixNull?.Message).IsEqualTo(prefixChange?.Message);
        await Assert.That(uriChange?.Message).IsEqualTo("The 'Uri' property of the 'DerivedMapping' type cannot be changed after it has been set.");
        await Assert.That(uriNull?.Message).IsEqualTo(uriChange?.Message);
        await Assert.That(mapping.Prefix).IsSameReferenceAs(equalPrefix);
        await Assert.That(mapping.Uri).IsSameReferenceAs(equalUri);
    }

    /// <summary>Equality compares values and the WPF hash adds the two component hashes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityAndHashReflectCurrentValues()
    {
        var uri = new Uri(NamespaceUri);
        var first = new XmlNamespaceMapping(PrefixValue, uri);
        var equal = new XmlNamespaceMapping(new string(['p', 'r', 'e', 'f', 'i', 'x']), new Uri(NamespaceUri));
        var different = new XmlNamespaceMapping(OtherPrefix, uri);
        var empty = new XmlNamespaceMapping(null!, null!);
        var expectedHash = unchecked(PrefixValue.GetHashCode() + uri.GetHashCode());
        var initialHash = empty.GetHashCode();
        ((ISupportInitialize)empty).BeginInit();
        empty.Prefix = PrefixValue;
        var partialHash = empty.GetHashCode();
        empty.Uri = uri;
        ((ISupportInitialize)empty).EndInit();
        var equalsValue = first.Equals(equal);
        var equalsOtherType = first.Equals(new());
        var firstHash = first.GetHashCode();
        var equalHash = equal.GetHashCode();
        var operatorEqual = first == equal;
        var operatorDifferent = first != different;
        var completedEqual = empty == first;

        await Assert.That(operatorEqual).IsTrue();
        await Assert.That(equalsValue).IsTrue();
        await Assert.That(operatorDifferent).IsTrue();
        await Assert.That(equalsOtherType).IsFalse();
        await Assert.That(firstHash).IsEqualTo(expectedHash);
        await Assert.That(equalHash).IsEqualTo(expectedHash);
        await Assert.That(initialHash).IsEqualTo(0);
        await Assert.That(partialHash).IsEqualTo(PrefixValue.GetHashCode());
        await Assert.That(completedEqual).IsTrue();
    }

    /// <summary>Captures a synchronous initialization failure.</summary>
    /// <param name="action">The operation to perform.</param>
    /// <returns>The exception, or null on success.</returns>
    private static InvalidOperationException? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

    /// <summary>Exposes runtime-type-specific WPF initialization messages.</summary>
    /// <param name="prefix">The initial prefix.</param>
    /// <param name="uri">The initial URI.</param>
    private sealed class DerivedMapping(string prefix, Uri uri) : XmlNamespaceMapping(prefix, uri);
}
