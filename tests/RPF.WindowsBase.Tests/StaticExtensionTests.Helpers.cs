// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Own public member fixtures distinguish values and callbacks without inspecting any external implementation.</summary>
public sealed partial class StaticExtensionTests
{
    /// <summary>The ordinary public constant value.</summary>
    private const int SampleNumber = 31;

    /// <summary>The two repeated lookups.</summary>
    private const int RepeatedCalls = 2;

    /// <summary>The mutation plus nested getter calls.</summary>
    private const int NestedGetterCalls = 3;

    /// <summary>The derived public constant value.</summary>
    private const int DerivedNumber = 32;

    /// <summary>The base field hiding control.</summary>
    private const int BaseFieldNumber = 41;

    /// <summary>The complete changed-member control.</summary>
    private const int ChangedMemberNumber = 47;

    /// <summary>The derived field hiding control.</summary>
    private const int DerivedFieldNumber = 52;

    /// <summary>The own private getter result.</summary>
    private const int PrivateGetterNumber = 61;

    /// <summary>The verified runtime-only type history string.</summary>
    private const string ForwardedAssembly = "PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";

    /// <summary>The own enum values supplied to the public extension.</summary>
    [Flags]
    public enum SampleOptions
    {
        /// <summary>No flags are selected.</summary>
        None,
        /// <summary>The first flag.</summary>
        A = 1,
        /// <summary>The second flag.</summary>
        B = 2,
    }

    /// <summary>Creates an extension with a defining type that bypasses services.</summary>
    /// <param name="member">The selected member.</param>
    /// <param name="type">The optional defining type.</param>
    /// <returns>The configured extension.</returns>
    private static StaticExtension Typed(string member, Type? type = null) => new(member) { MemberType = type ?? typeof(Members) };

    /// <summary>Creates the qualified reference used by callback probes.</summary>
    /// <returns>The configured extension.</returns>
    private static StaticExtension Qualified() => new("probe:Members.Reference");

    /// <summary>Retains the actual thrown object instead of relying on localized messages.</summary>
    /// <param name="action">The observed operation.</param>
    /// <returns>The error, or null after success.</returns>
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

    /// <summary>Asserts synchronous callback observations.</summary>
    /// <param name="condition">The required condition.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Require([DoesNotReturnIf(false)] bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Provides a distinct reference for callback type changes.</summary>
    public static class OtherMembers
    {
        /// <summary>The distinct reference result.</summary>
        public static readonly object Reference = new();
    }

    /// <summary>Exposes an own private getter through a public property.</summary>
    public static class PrivateGetter
    {
        /// <summary>Gets or sets the number of getter executions.</summary>
        public static int Reads { get; set; }

        /// <summary>Gets or sets the private value with a public unused write.</summary>
        public static int Restricted
        {
            private get
            {
                Reads++;
                return PrivateGetterNumber;
            }
            set => GC.KeepAlive(value);
        }
    }

    /// <summary>Supplies public static fields/properties and one-shot property callbacks.</summary>
    public class Members
    {
        /// <summary>The ordinary integer result.</summary>
        [SuppressMessage("Style", "SST2311", Justification = "A public literal field is an intentional reflection lookup fixture.")]
        public const int Number = SampleNumber;

        /// <summary>The distinct reparsed-suffix control.</summary>
        [SuppressMessage("Style", "SST2311", Justification = "A public literal field is an intentional reflection lookup fixture.")]
        public const int Padding12345Number = ChangedMemberNumber;

        /// <summary>The stable reference result.</summary>
        public static readonly object Reference = new();

        /// <summary>The private own member used for negative lookup.</summary>
        private static readonly object Hidden = new();

        /// <summary>Gets or sets the one-shot getter callback.</summary>
        public static Action? BeforeRead { get; set; }

        /// <summary>Gets or sets an actual application getter failure.</summary>
        public static Exception? Failure { get; set; }

        /// <summary>Gets or sets the number of property reads.</summary>
        public static int Reads { get; set; }

        /// <summary>Gets a null static value.</summary>
        public static object? NullValue => null;

        /// <summary>Sets an own write-only property.</summary>
        [SuppressMessage("Style", "SST1421", Justification = "The intentionally write-only property is a negative static lookup control.")]
        public static object WriteOnly { set => GC.KeepAlive(value); }

        /// <summary>Gets the reference after consuming an application callback.</summary>
        public static object Property
        {
            get
            {
                Reads++;
                var callback = BeforeRead;
                BeforeRead = null;
                callback?.Invoke();
                if (Failure is { } failure)
                {
                    throw failure;
                }

                return Reference;
            }
        }

        /// <summary>Gets an instance-only value, which static lookup rejects.</summary>
        public object Instance => Reference;

        /// <summary>Uses the private fixture field as a positive own lifetime control.</summary>
        /// <returns>Whether the private object was initialized.</returns>
        public static bool OwnPrivateControl() => Hidden is not null;

        /// <summary>Clears callback observations between tests.</summary>
        public static void Reset()
        {
            BeforeRead = null;
            Failure = null;
            Reads = 0;
        }

        /// <summary>Exposes a public nested defining type.</summary>
        public static class Nested
        {
            /// <summary>The nested type's public reference.</summary>
            [SuppressMessage("Style", "SST1484", Justification = "The nested defining type intentionally exposes the same public member name.")]
            public static readonly object Reference = Members.Reference;
        }
    }

    /// <summary>Hides the inherited public integer with another public integer.</summary>
    public sealed class DerivedMembers : Members
    {
        /// <summary>The derived integer result.</summary>
        [SuppressMessage("Style", "SST2311", Justification = "A public literal field is an intentional reflection lookup fixture.")]
        [SuppressMessage("Style", "SST1206", Justification = "C# requires the new modifier before const for this intentional inherited-field hiding fixture.")]
        public new const int Number = DerivedNumber;
    }

    /// <summary>Provides the base field in a cross-kind hiding pair.</summary>
    [SuppressMessage("Style", "SST1432", Justification = "An inheritable fixture is required to test cross-kind member hiding.")]
    public class BaseField
    {
        /// <summary>The public base field.</summary>
        public static readonly int Conflict = BaseFieldNumber;
    }

    /// <summary>Hides a base field with a public property that must not be selected.</summary>
    public sealed class DerivedProperty : BaseField
    {
        /// <summary>Gets an error if property lookup incorrectly precedes inherited field lookup.</summary>
        public static new int Conflict => throw new InvalidOperationException("The base field should be selected.");
    }

    /// <summary>Provides the base property in a cross-kind hiding pair.</summary>
    [SuppressMessage("Style", "SST1432", Justification = "An inheritable fixture is required to test cross-kind member hiding.")]
    public class BaseProperty
    {
        /// <summary>Gets an error if property lookup incorrectly precedes the derived field.</summary>
        public static int Conflict => throw new InvalidOperationException("The derived field should be selected.");
    }

    /// <summary>Hides a base property with a public field.</summary>
    public sealed class DerivedField : BaseProperty
    {
        /// <summary>The public derived field.</summary>
        public static new readonly int Conflict = DerivedFieldNumber;
    }

    /// <summary>Supplies an actual resolver while counting calls and consuming callbacks before invocation.</summary>
    /// <param name="type">The type returned by the resolver.</param>
    private sealed class Services(Type type) : IServiceProvider, IXamlTypeResolver
    {
        /// <summary>Gets or sets the one-shot service callback.</summary>
        public Action? BeforeService { get; set; }

        /// <summary>Gets or sets the one-shot resolver callback.</summary>
        public Action? BeforeResolve { get; set; }

        /// <summary>Gets or sets an actual application service failure.</summary>
        public Exception? ServiceFailure { get; set; }

        /// <summary>Gets or sets an actual application resolver failure.</summary>
        public Exception? ResolveFailure { get; set; }

        /// <summary>Gets or sets whether the service is unavailable.</summary>
        public bool Missing { get; set; }

        /// <summary>Gets or sets whether the resolver returns null.</summary>
        public bool NullType { get; set; }

        /// <summary>Gets the number of service requests.</summary>
        public int ServiceCalls { get; private set; }

        /// <summary>Gets the number of resolver requests.</summary>
        public int ResolveCalls { get; private set; }

        /// <summary>Gets the last type spelling.</summary>
        public string? LastName { get; private set; }

        /// <summary>Returns the current service after the consumed application callback.</summary>
        /// <param name="serviceType">The requested service identity.</param>
        /// <returns>The resolver or null.</returns>
        public object? GetService(Type serviceType)
        {
            ServiceCalls++;
            var callback = BeforeService;
            BeforeService = null;
            callback?.Invoke();
            if (ServiceFailure is { } failure)
            {
                throw failure;
            }

            return !Missing && serviceType == typeof(IXamlTypeResolver) ? this : null;
        }

        /// <summary>Returns the configured type after the consumed resolver callback.</summary>
        /// <param name="qualifiedTypeName">The exact requested spelling.</param>
        /// <returns>The type, or the deliberately invalid null result.</returns>
        public Type Resolve(string qualifiedTypeName)
        {
            ResolveCalls++;
            LastName = qualifiedTypeName;
            var callback = BeforeResolve;
            BeforeResolve = null;
            callback?.Invoke();
            if (ResolveFailure is { } failure)
            {
                throw failure;
            }

            return NullType ? null! : type;
        }
    }

    /// <summary>Exercises the inherited public virtual slot without adding a new slot.</summary>
    private sealed class OverrideExtension : StaticExtension
    {
        /// <summary>Returns the ordinary test marker through the inherited slot.</summary>
        /// <param name="serviceProvider">Unused services.</param>
        /// <returns>The marker.</returns>
        public override object ProvideValue(IServiceProvider serviceProvider) => SampleNumber;
    }
}
