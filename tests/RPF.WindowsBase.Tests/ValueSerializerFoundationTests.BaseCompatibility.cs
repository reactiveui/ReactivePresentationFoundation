// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises unsupported base paths consumed by actual derived serializers.</summary>
public sealed partial class ValueSerializerFoundationTests
{
    /// <summary>Protected helpers return the canonical unsupported errors for null values.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ProtectedHelperTypesAndMessages()
    {
        var probe = new BaseProbe();
        var from = probe.FromError(null);
        var to = probe.ToError(null, typeof(string));
        await Assert.That(from.GetType() == typeof(NotSupportedException)).IsTrue();
        await Assert.That(from.Message == "'BaseProbe' ValueSerializer cannot convert from '(null)'.").IsTrue();
        await Assert.That(to.GetType() == typeof(NotSupportedException)).IsTrue();
        await Assert.That(to.Message == "'BaseProbe' ValueSerializer cannot convert '(null)' to 'System.String'.").IsTrue();
    }

    /// <summary>Direct base conversion uses actual subclass and input type diagnostics.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task BaseConversionMessagesUseActualSubclass()
    {
        var probe = new BaseProbe();
        var from = Capture(() => probe.ConvertFromString(value: "text", context: null));
        var to = Capture(() => probe.ConvertToString(value: new(), context: null));
        await Assert.That(from is NotSupportedException && from.Message == "'BaseProbe' ValueSerializer cannot convert from 'System.String'.").IsTrue();
        await Assert.That(to is NotSupportedException && to.Message == "'BaseProbe' ValueSerializer cannot convert 'System.Object' to 'System.String'.").IsTrue();
    }

    /// <summary>Null destination rejects both null and nonnull inputs with the canonical name.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ProtectedToHelperRejectsNullDestination()
    {
        var probe = new BaseProbe();
        foreach (var value in new object?[] { null, new object() })
        {
            var failure = Capture(() => probe.ToError(value, type: null));
            await Assert.That(failure is ArgumentNullException { ParamName: "destinationType" }).IsTrue();
        }
    }

    /// <summary>Unsupported paths preserve poison context and input callback authority.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task BasePathsAvoidApplicationCallbacks()
    {
        var probe = new BaseProbe();
        var context = new ForbiddenBaseContext();
        var value = new ThrowingDiagnosticValue();
        await Assert.That(!probe.CanConvertFromString(value: null, context: context)).IsTrue();
        await Assert.That(!probe.CanConvertToString(value: value, context: context)).IsTrue();
        using var references = probe.TypeReferences(value: value, context: context).GetEnumerator();
        await Assert.That(!references.MoveNext()).IsTrue();
        await Assert.That(Capture(() => probe.ConvertFromString(value: null, context: context)) is NotSupportedException).IsTrue();
        await Assert.That(Capture(() => probe.ConvertToString(value: value, context: context)) is NotSupportedException).IsTrue();
        await Assert.That(probe.FromError(value) is NotSupportedException && probe.ToError(value, typeof(string)) is NotSupportedException).IsTrue();
        await Assert.That(context.Calls == 0 && value.Calls == 0).IsTrue().Because("Unsupported diagnostics must not execute user callbacks.");
    }

    /// <summary>A real derived serializer may throw the exact protected-helper error it receives.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task DerivedConsumerPreservesHelperExceptionIdentity()
    {
        var serializer = new HelperErrorConsumer();
        var from = Capture(() => serializer.ConvertFromString(value: "text", context: null));
        await Assert.That(ReferenceEquals(from, serializer.PublishedError)).IsTrue();
        await Assert.That(from is NotSupportedException && from.Message == "'HelperErrorConsumer' ValueSerializer cannot convert from 'System.String'.").IsTrue();
        var value = new ThrowingDiagnosticValue();
        var to = Capture(() => serializer.ConvertToString(value: value, context: null));
        await Assert.That(ReferenceEquals(to, serializer.PublishedError) && to is NotSupportedException).IsTrue();
        await Assert.That(value.Calls == 0).IsTrue();
    }

    /// <summary>Generic and nested type diagnostics use full names rather than display names.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task HelperFormattingUsesGenericAndNestedFullNames()
    {
        var probe = new BaseProbe();
        var value = new List<int>();
        var from = probe.FromError(value);
        var to = probe.ToError(value, typeof(string));
        await Assert.That(from.Message == $"'BaseProbe' ValueSerializer cannot convert from '{typeof(List<int>).FullName}'.").IsTrue();
        await Assert.That(to.Message == $"'BaseProbe' ValueSerializer cannot convert '{typeof(List<int>).FullName}' to 'System.String'.").IsTrue();
        foreach (var destination in new[] { typeof(Dictionary<string, List<int>>), typeof(HelperErrorConsumer) })
        {
            var error = probe.ToError(null, destination);
            await Assert.That(error is NotSupportedException && error.Message == $"'BaseProbe' ValueSerializer cannot convert '(null)' to '{destination.FullName}'.").IsTrue();
        }
    }

    /// <summary>Destination formatting calls FullName once and preserves original callback errors.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task HelperDestinationCallbackAndNullValidationAuthority()
    {
        var probe = new BaseProbe();
        var destination = new DiagnosticDestinationType();
        var error = probe.ToError(new(), destination);
        await Assert.That(error is NotSupportedException && error.Message == "'BaseProbe' ValueSerializer cannot convert 'System.Object' to 'own-full-name'.").IsTrue();
        await Assert.That(destination.FullNameReads == 1 && destination.NameReads == 0 && destination.TextCalls == 0).IsTrue();
        var original = new InvalidOperationException("destination-full-name");
        var throwingDestination = new DiagnosticDestinationType(() => throw original);
        await Assert.That(ReferenceEquals(Capture(() => probe.ToError(null, throwingDestination)), original)).IsTrue();
        await Assert.That(throwingDestination.FullNameReads == 1 && throwingDestination.NameReads == 0 && throwingDestination.TextCalls == 0).IsTrue();
        var input = new ThrowingDiagnosticValue();
        await Assert.That(Capture(() => probe.ToError(input, type: null)) is ArgumentNullException { ParamName: "destinationType" }).IsTrue();
        await Assert.That(input.Calls == 0).IsTrue();
    }

    /// <summary>Consumes protected errors in public serializer override paths.</summary>
    public sealed class HelperErrorConsumer : ValueSerializer
    {
        /// <summary>Gets the actual exception selected by the last override.</summary>
        public Exception? PublishedError { get; private set; }

        /// <inheritdoc/>
        public override object ConvertFromString(string? value, IValueSerializerContext? context)
        {
            var error = GetConvertFromException(value: value);
            PublishedError = error;
            throw error;
        }

        /// <inheritdoc/>
        public override string ConvertToString(object? value, IValueSerializerContext? context)
        {
            var error = GetConvertToException(value: value, destinationType: typeof(string));
            PublishedError = error;
            throw error;
        }
    }

    /// <summary>Distinguishes the public virtual formatting members on an actual Type.</summary>
    /// <param name="beforeFullName">An optional actual callback before FullName returns.</param>
    private sealed class DiagnosticDestinationType(Action? beforeFullName = null) : TypeDelegator(typeof(int))
    {
        /// <summary>Gets actual FullName reads.</summary>
        public int FullNameReads { get; private set; }

        /// <summary>Gets actual Name reads.</summary>
        public int NameReads { get; private set; }

        /// <summary>Gets actual ToString calls.</summary>
        public int TextCalls { get; private set; }

        /// <inheritdoc/>
        public override string? FullName
        {
            get
            {
                FullNameReads++;
                beforeFullName?.Invoke();
                return "own-full-name";
            }
        }

        /// <inheritdoc/>
        public override string Name
        {
            get
            {
                NameReads++;
                return "own-name";
            }
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            TextCalls++;
            return "own-to-string";
        }
    }

    /// <summary>Records and fails any arbitrary formatting during error construction.</summary>
    private sealed class ThrowingDiagnosticValue
    {
        /// <summary>Gets actual formatting calls.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        [SuppressMessage("Style", "SST1485:ToString should not throw", Justification = "Detects forbidden formatting callbacks on unsupported conversion paths.")]
        public override string ToString()
        {
            Calls++;
            throw new InvalidOperationException("forbidden-value-format");
        }
    }

    /// <summary>Records and fails any context callback on an unsupported base path.</summary>
    private sealed class ForbiddenBaseContext : IValueSerializerContext
    {
        /// <summary>Gets actual callback calls.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public IContainer? Container => Fail<IContainer?>();

        /// <inheritdoc/>
        public object? Instance => Fail<object?>();

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => Fail<PropertyDescriptor?>();

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => Fail<object?>();

        /// <inheritdoc/>
        public bool OnComponentChanging() => Fail<bool>();

        /// <inheritdoc/>
        public void OnComponentChanged() => Fail<object?>();

        /// <inheritdoc/>
        public ValueSerializer GetValueSerializerFor(Type type) => Fail<ValueSerializer>();

        /// <inheritdoc/>
        public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) => Fail<ValueSerializer>();

        /// <summary>Captures an actual accidental callback before throwing.</summary>
        /// <typeparam name="T">The required callback result type.</typeparam>
        /// <returns>No result because callbacks are prohibited by the test.</returns>
        private T Fail<T>()
        {
            Calls++;
            throw new InvalidOperationException("forbidden-base-context");
        }
    }
}
