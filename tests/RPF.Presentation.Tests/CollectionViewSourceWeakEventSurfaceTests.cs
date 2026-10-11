// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks the weak-event and culture-conversion compatibility surface of <see cref="CollectionViewSource"/>.</summary>
public sealed class CollectionViewSourceWeakEventSurfaceTests
{
    /// <summary>The culture tag used to verify conversion.</summary>
    private const string FrenchCanadianLanguageTag = "fr-CA";

    /// <summary>Reflection visibility for the protected compatibility hook.</summary>
    private const BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>The source implements the weak-event listener contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceImplementsWeakEventListener()
    {
        await Assert.That(typeof(IWeakEventListener).IsAssignableFrom(typeof(CollectionViewSource))).IsTrue();
    }

    /// <summary>The explicit interface method forwards its arguments and result to the override.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InterfaceDispatchForwardsArgumentsAndResult()
    {
        var managerType = typeof(CollectionViewSourceWeakEventSurfaceTests);
        var sender = new object();
        var args = new PropertyChangedEventArgs(nameof(CollectionViewSource.Culture));
        var source = new TrackingSource { Result = true };
        var listener = (IWeakEventListener)source;

        var handled = listener.ReceiveWeakEvent(managerType, sender, args);

        await Assert.That(handled).IsTrue();
        await Assert.That(source.ManagerType).IsEqualTo(managerType);
        await Assert.That(source.Sender).IsSameReferenceAs(sender);
        await Assert.That((object?)source.EventArgs).IsSameReferenceAs(args);
    }

    /// <summary>The forwarded false result is preserved.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InterfaceDispatchPreservesFalseResult()
    {
        var source = new TrackingSource { Result = false };
        var handled = ((IWeakEventListener)source).ReceiveWeakEvent(typeof(object), null!, EventArgs.Empty);

        await Assert.That(handled).IsFalse();
        await Assert.That(source.Calls).IsEqualTo(1);
    }

    /// <summary>The base hook returns false even when every input is null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BaseHookReturnsFalseForNullInputs()
    {
        var source = new BaseHookSource();

        var handled = ((IWeakEventListener)source).ReceiveWeakEvent(null!, null!, null!);

        await Assert.That(handled).IsFalse();
        await Assert.That(source.InvokeBase(null!, null!, null!)).IsFalse();
    }

    /// <summary>The compatibility hook remains a protected virtual method.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HookIsProtectedAndVirtual()
    {
        var hook = typeof(CollectionViewSource).GetMethod("ReceiveWeakEvent", NonPublicInstance)!;

        await Assert.That(hook.Attributes & MethodAttributes.MemberAccessMask).IsEqualTo(MethodAttributes.Family);
        await Assert.That(hook.IsVirtual).IsTrue();
    }

    /// <summary>Culture metadata uses the IETF converter and converts language tags.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CultureUsesIetfLanguageTagConverter()
    {
        var cultureProperty = typeof(CollectionViewSource).GetProperty(nameof(CollectionViewSource.Culture))!;
        var descriptor = TypeDescriptor.GetProperties(typeof(CollectionViewSource))[nameof(CollectionViewSource.Culture)];
        var converter = descriptor!.Converter;
        var converted = converter.ConvertFrom(null, CultureInfo.InvariantCulture, FrenchCanadianLanguageTag);

        await Assert.That(cultureProperty.GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName)
            .IsEqualTo(typeof(CultureInfoIetfLanguageTagConverter).AssemblyQualifiedName);
        await Assert.That(cultureProperty.GetCustomAttribute<DefaultValueAttribute>()).IsNull();
        await Assert.That(converter).IsTypeOf<CultureInfoIetfLanguageTagConverter>();
        await Assert.That(((CultureInfo)converted!).Name).IsEqualTo(FrenchCanadianLanguageTag);
    }

    /// <summary>Records invocations and returns a configured weak-event result.</summary>
    private sealed class TrackingSource : CollectionViewSource
    {
        /// <summary>Gets or sets the result returned by the hook.</summary>
        internal bool Result { get; set; }

        /// <summary>Gets the number of hook calls.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the last manager type.</summary>
        internal Type? ManagerType { get; private set; }

        /// <summary>Gets the last sender.</summary>
        internal object? Sender { get; private set; }

        /// <summary>Gets the last event arguments.</summary>
        internal EventArgs? EventArgs { get; private set; }

        /// <inheritdoc/>
        protected override bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            Calls++;
            ManagerType = managerType;
            Sender = sender;
            EventArgs = e;
            return Result;
        }
    }

    /// <summary>Exposes the base hook to verify its inert behavior.</summary>
    private sealed class BaseHookSource : CollectionViewSource
    {
        /// <summary>Invokes the base implementation directly.</summary>
        /// <param name="managerType">The weak-event manager type.</param>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        /// <returns>Whether the notification was handled.</returns>
        internal bool InvokeBase(Type managerType, object sender, EventArgs e)
            => ReceiveWeakEvent(managerType, sender, e);
    }
}
