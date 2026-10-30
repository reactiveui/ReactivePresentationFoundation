// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks elevated factory access for protected CLR member visibility.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.InvokeFactoryMethod and CreateDynamicMethod at
/// dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d. The elevated invoker
/// binds all static candidates and emits a call hosted by the granted module or type.
/// These checks are not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Specifies a protected factory.</summary>
    private const int ProtectedFactoryFamily = 0;

    /// <summary>Specifies a private protected factory.</summary>
    private const int ProtectedFactoryFamilyAndAssembly = 1;

    /// <summary>Specifies a protected internal factory.</summary>
    private const int ProtectedFactoryFamilyOrAssembly = 2;

    /// <summary>Specifies that no access is granted.</summary>
    private const int ProtectedFactoryNoGrant = 0;

    /// <summary>Specifies access to the factory owner's assembly.</summary>
    private const int ProtectedFactoryAssemblyGrant = 1;

    /// <summary>Specifies exact private access to the owner.</summary>
    private const int ProtectedFactoryPrivateGrant = 2;

    /// <summary>Specifies access to an unrelated assembly.</summary>
    private const int ProtectedFactoryUnrelatedGrant = 3;

    /// <summary>Only authorized protected factories run after public binding fails.</summary>
    /// <param name="visibility">The protected visibility being exercised.</param>
    /// <param name="grant">The supplied access grant.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ProtectedFactoryFamily, ProtectedFactoryNoGrant)]
    [Arguments(ProtectedFactoryFamily, ProtectedFactoryAssemblyGrant)]
    [Arguments(ProtectedFactoryFamily, ProtectedFactoryPrivateGrant)]
    [Arguments(ProtectedFactoryFamily, ProtectedFactoryUnrelatedGrant)]
    [Arguments(ProtectedFactoryFamilyAndAssembly, ProtectedFactoryNoGrant)]
    [Arguments(ProtectedFactoryFamilyAndAssembly, ProtectedFactoryAssemblyGrant)]
    [Arguments(ProtectedFactoryFamilyAndAssembly, ProtectedFactoryPrivateGrant)]
    [Arguments(ProtectedFactoryFamilyAndAssembly, ProtectedFactoryUnrelatedGrant)]
    [Arguments(ProtectedFactoryFamilyOrAssembly, ProtectedFactoryNoGrant)]
    [Arguments(ProtectedFactoryFamilyOrAssembly, ProtectedFactoryAssemblyGrant)]
    [Arguments(ProtectedFactoryFamilyOrAssembly, ProtectedFactoryPrivateGrant)]
    [Arguments(ProtectedFactoryFamilyOrAssembly, ProtectedFactoryUnrelatedGrant)]
    public async Task ProtectedFactoryAccessUsesGrantedModuleOrExactType(int visibility, int grant)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureProtectedFactoryGrant(settings, grant);
        using var writer = new XamlObjectWriter(new(), settings);
        var state = new ProtectedFactoryCallState();
        try
        {
            StartProtectedFactory(writer, visibility, state);

            var authorized = grant == ProtectedFactoryPrivateGrant ||
                (grant == ProtectedFactoryAssemblyGrant && visibility == ProtectedFactoryFamilyOrAssembly);
            if (authorized)
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<ProtectedFactoryRoot>();
                await Assert.That(((ProtectedFactoryRoot)writer.Result!).State).IsSameReferenceAs(state);
                await Assert.That(state.Calls).IsEqualTo(1);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            if (grant == ProtectedFactoryNoGrant)
            {
                await Assert.That(exception!.InnerException).IsTypeOf<MissingMethodException>();
            }
            else
            {
                await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            }

            await Assert.That(writer.Result).IsNull();
            await Assert.That(state.Calls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the factory and its explicit original argument.</summary>
    /// <param name="writer">The writer receiving the nodes.</param>
    /// <param name="visibility">The protected visibility being exercised.</param>
    /// <param name="state">The per-call observation state.</param>
    private static void StartProtectedFactory(XamlObjectWriter writer, int visibility, ProtectedFactoryCallState state)
    {
        var method = visibility switch
        {
            ProtectedFactoryFamily => nameof(ProtectedFactoryRoot.CreateFamily),
            ProtectedFactoryFamilyAndAssembly => nameof(ProtectedFactoryRoot.CreateFamilyAndAssembly),
            _ => nameof(ProtectedFactoryRoot.CreateFamilyOrAssembly),
        };
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ProtectedFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(state);
        writer.WriteEndMember();
    }

    /// <summary>Configures the requested access grant through the official settings property.</summary>
    /// <param name="settings">The settings to configure.</param>
    /// <param name="grant">The access grant to apply.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ConfigureProtectedFactoryGrant(XamlObjectWriterSettings settings, int grant)
    {
        if (grant == ProtectedFactoryNoGrant)
        {
            return;
        }

        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var isPrivate = grant == ProtectedFactoryPrivateGrant;
        var method = property!.PropertyType.GetMethod(isPrivate ? "PrivateAccessTo" : "AssemblyAccessTo", [isPrivate ? typeof(Type) : typeof(Assembly)]);
        await Assert.That(method).IsNotNull();
        object target = grant switch
        {
            ProtectedFactoryPrivateGrant => typeof(ProtectedFactoryRoot),
            ProtectedFactoryUnrelatedGrant => typeof(string).Assembly,
            _ => typeof(ProtectedFactoryRoot).Assembly,
        };
        var permission = method!.Invoke(null, [target]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
    }

    /// <summary>Provides protected factory methods behind inapplicable public candidates.</summary>
    public class ProtectedFactoryRoot
    {
        /// <summary>The failure raised if a public candidate unexpectedly runs.</summary>
        private const string IncompatiblePublicCandidate = "The incompatible public candidate must not run.";

        /// <summary>Initializes a new instance of the <see cref="ProtectedFactoryRoot"/> class.</summary>
        /// <param name="state">The state passed to the factory.</param>
        protected ProtectedFactoryRoot(ProtectedFactoryCallState state) => State = state;

        /// <summary>Gets the exact state passed to the selected factory.</summary>
        public ProtectedFactoryCallState State { get; }

        /// <summary>Provides an incompatible public candidate for protected binding.</summary>
        /// <returns>This candidate must never execute.</returns>
        public static ProtectedFactoryRoot CreateFamily()
        {
            _ = (Func<ProtectedFactoryCallState, ProtectedFactoryRoot>)CreateFamily;
            throw new InvalidOperationException(IncompatiblePublicCandidate);
        }

        /// <summary>Provides an incompatible public candidate for private protected binding.</summary>
        /// <returns>This candidate must never execute.</returns>
        public static ProtectedFactoryRoot CreateFamilyAndAssembly()
        {
            _ = (Func<ProtectedFactoryCallState, ProtectedFactoryRoot>)CreateFamilyAndAssembly;
            throw new InvalidOperationException(IncompatiblePublicCandidate);
        }

        /// <summary>Provides an incompatible public candidate for protected internal binding.</summary>
        /// <returns>This candidate must never execute.</returns>
        public static ProtectedFactoryRoot CreateFamilyOrAssembly()
        {
            _ = (Func<ProtectedFactoryCallState, ProtectedFactoryRoot>)CreateFamilyOrAssembly;
            throw new InvalidOperationException(IncompatiblePublicCandidate);
        }

        /// <summary>Constructs through protected internal visibility.</summary>
        /// <param name="state">The test's per-call observation state.</param>
        /// <returns>The constructed root.</returns>
        protected internal static ProtectedFactoryRoot CreateFamilyOrAssembly(ProtectedFactoryCallState state) => CreateFamily(state);

        /// <summary>Constructs through protected visibility.</summary>
        /// <param name="state">The test's per-call observation state.</param>
        /// <returns>The constructed root.</returns>
        protected static ProtectedFactoryRoot CreateFamily(ProtectedFactoryCallState state) => CreateFamilyAndAssembly(state);

        /// <summary>Constructs through private protected visibility.</summary>
        /// <param name="state">The test's per-call observation state.</param>
        /// <returns>The constructed root.</returns>
        private protected static ProtectedFactoryRoot CreateFamilyAndAssembly(ProtectedFactoryCallState state) => CreateFromState(state);

        /// <summary>Records the invocation and preserves the supplied state identity.</summary>
        /// <param name="state">The test's per-call observation state.</param>
        /// <returns>The constructed root.</returns>
        private static ProtectedFactoryRoot CreateFromState(ProtectedFactoryCallState state)
        {
            var derived = new ProtectedFactoryDerived(state);
            derived.RecordInvocation();
            return new(state);
        }
    }

    /// <summary>Exercises the protected owner's inheritance and records factory calls.</summary>
    public sealed class ProtectedFactoryDerived : ProtectedFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ProtectedFactoryDerived"/> class.</summary>
        /// <param name="state">The test's per-call observation state.</param>
        public ProtectedFactoryDerived(ProtectedFactoryCallState state)
            : base(state)
        {
        }

        /// <summary>Records one successful factory invocation against the shared state.</summary>
        public void RecordInvocation() => State.Calls++;
    }

    /// <summary>Holds the factory body invocation count for one test.</summary>
    public sealed class ProtectedFactoryCallState
    {
        /// <summary>Gets or sets the number of times the protected factory ran.</summary>
        public int Calls { get; set; }
    }
}
