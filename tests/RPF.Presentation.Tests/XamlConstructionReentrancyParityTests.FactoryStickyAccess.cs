// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks factory access fallback state against the pinned WPF writer.</summary>
/// <remarks>
/// Source-derived from PartialTrustTolerantRuntime.CreateWithFactoryMethod and
/// DynamicMethodRuntime.LoadArguments at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. These are not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The integer supplied before transparent widening or elevated unboxing.</summary>
    private const int StickyFactoryArgument = 7;

    /// <summary>The transparent and elevated attempts used when seeding fallback.</summary>
    private const int StickySeedAttempts = 2;

    /// <summary>Factory retry state persists across Clear but is isolated between writers.</summary>
    /// <param name="accessFailure">Whether the first callback fails with a method-access error.</param>
    /// <param name="publicOwner">Whether the second factory owner is reported public.</param>
    /// <param name="freshWriter">Whether the second factory uses a new writer.</param>
    /// <param name="expectInvalidCast">Whether elevated unboxing should reject the boxed integer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, false, true)]
    [Arguments(false, false, false, false)]
    [Arguments(true, true, false, false)]
    [Arguments(true, false, true, false)]
    public async Task FactoryFallbackStateControlsLaterNonPublicOwner(bool accessFailure, bool publicOwner, bool freshWriter, bool expectInvalidCast)
    {
        var state = new StickyFactoryState(accessFailure);
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        using var seededWriter = new XamlObjectWriter(schema, settings);
        try
        {
            StartStickyFactory(seededWriter, schema.GetXamlType(typeof(StickyFactoryRoot)), nameof(StickyFactoryRoot.Seed), [state]);
            seededWriter.WriteEndObject();
            await Assert.That(state.SeedCalls).IsEqualTo(StickySeedAttempts);
            await Assert.That(state.SeedResult).IsNotNull();
            await Assert.That(seededWriter.Result).IsSameReferenceAs(state.SeedResult);
            await Assert.That(state.SeedResult!.State).IsSameReferenceAs(state);
            seededWriter.Clear();

            using var otherWriter = freshWriter ? new XamlObjectWriter(schema, settings) : null;
            var writer = otherWriter ?? seededWriter;
            try
            {
                var owner = publicOwner ? schema.GetXamlType(typeof(StickyFactoryRoot)) : new StickyNonPublicType(schema);
                await Assert.That(owner.IsPublic).IsEqualTo(publicOwner);
                StartStickyFactory(writer, owner, nameof(StickyFactoryRoot.Widen), [StickyFactoryArgument, state]);
                if (expectInvalidCast)
                {
                    var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                    await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
                    await Assert.That(state.WidenCalls).IsEqualTo(0);
                    await Assert.That(state.WidenResult).IsNull();
                    await Assert.That(writer.Result).IsNull();
                    return;
                }

                writer.WriteEndObject();
                await Assert.That(state.WidenCalls).IsEqualTo(1);
                await Assert.That(state.ReceivedNumber).IsEqualTo((long)StickyFactoryArgument);
                await Assert.That(state.WidenResult).IsNotNull();
                await Assert.That(writer.Result).IsSameReferenceAs(state.WidenResult);
                await Assert.That(state.WidenResult!.State).IsSameReferenceAs(state);
            }
            finally
            {
                writer.Clear();
            }
        }
        finally
        {
            seededWriter.Clear();
        }
    }

    /// <summary>A failed elevated runtime creation leaves the access-denied state set across Clear.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedFactoryElevationLeavesStickyStateWithoutElevatedRuntime()
    {
        var state = new StickyFactoryState(accessFailure: true);
        var schema = new XamlSchemaContext();
        var settings = await CreateMissingStickyAssemblySettings();
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            StartStickyFactory(writer, schema.GetXamlType(typeof(StickyFactoryRoot)), nameof(StickyFactoryRoot.Seed), [state]);
            await Assert.That(() => writer.WriteEndObject()).Throws<FileNotFoundException>();
            await Assert.That(state.SeedCalls).IsEqualTo(1);
            await Assert.That(state.SeedResult).IsNull();
            await Assert.That(writer.Result).IsNull();

            writer.Clear();
            var owner = new StickyNonPublicType(schema);
            await Assert.That(owner.IsPublic).IsFalse();
            StartStickyFactory(writer, owner, nameof(StickyFactoryRoot.Widen), [StickyFactoryArgument, state]);
            await Assert.That(() => writer.WriteEndObject()).Throws<NullReferenceException>();
            await Assert.That(state.SeedCalls).IsEqualTo(1);
            await Assert.That(state.WidenCalls).IsEqualTo(0);
            await Assert.That(state.WidenResult).IsNull();
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates an access grant for an assembly that cannot be loaded.</summary>
    /// <returns>The configured settings.</returns>
    private static async Task<XamlObjectWriterSettings> CreateMissingStickyAssemblySettings()
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var method = property!.PropertyType.GetMethod("AssemblyAccessTo", [typeof(AssemblyName)]);
        await Assert.That(method).IsNotNull();
        var name = new AssemblyName("Rpf.StickyFactoryMissingAssembly, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null");
        var permission = method!.Invoke(null, [name]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        return settings;
    }

    /// <summary>Writes an explicit factory and original argument vector.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="owner">The declared schema type containing the factory.</param>
    /// <param name="method">The unqualified factory method name.</param>
    /// <param name="arguments">The original argument values.</param>
    private static void StartStickyFactory(XamlObjectWriter writer, XamlType owner, string method, object[] arguments)
    {
        writer.WriteStartObject(owner);
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        foreach (var argument in arguments)
        {
            writer.WriteValue(argument);
        }

        writer.WriteEndMember();
    }

    /// <summary>Records factory attempts independently for one test case.</summary>
    public sealed class StickyFactoryState
    {
        /// <summary>Initializes a new instance of the <see cref="StickyFactoryState"/> class.</summary>
        /// <param name="accessFailure">Whether the first callback requests method-access fallback.</param>
        public StickyFactoryState(bool accessFailure) => FirstFailure = accessFailure
            ? new MethodAccessException("seed access failure")
            : new MissingMethodException("seed missing method");

        /// <summary>Gets the exception thrown by the first seed attempt.</summary>
        public Exception FirstFailure { get; }

        /// <summary>Gets or sets the number of seed factory entries.</summary>
        public int SeedCalls { get; set; }

        /// <summary>Gets or sets the number of widening factory entries.</summary>
        public int WidenCalls { get; set; }

        /// <summary>Gets or sets the integer received by the widening factory.</summary>
        public long ReceivedNumber { get; set; }

        /// <summary>Gets or sets the instance returned by the seed factory.</summary>
        public StickyFactoryRoot? SeedResult { get; set; }

        /// <summary>Gets or sets the instance returned by the widening factory.</summary>
        public StickyFactoryRoot? WidenResult { get; set; }
    }

    /// <summary>Provides public factories that expose transparent and elevated argument differences.</summary>
    public sealed class StickyFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="StickyFactoryRoot"/> class.</summary>
        /// <param name="state">The state supplied to the factory.</param>
        private StickyFactoryRoot(StickyFactoryState state) => State = state;

        /// <summary>Gets the state supplied to the factory.</summary>
        public StickyFactoryState State { get; }

        /// <summary>Fails on the first transparent call and succeeds on elevated retry.</summary>
        /// <param name="state">The isolated factory observations.</param>
        /// <returns>The instance created on the second call.</returns>
        public static StickyFactoryRoot Seed(StickyFactoryState state)
        {
            state.SeedCalls++;
            if (state.SeedCalls == 1)
            {
                throw state.FirstFailure;
            }

            return state.SeedResult = new(state);
        }

        /// <summary>Records a value widened by transparent reflection.</summary>
        /// <param name="number">The number accepted as a long.</param>
        /// <param name="state">The isolated invocation observations.</param>
        /// <returns>The created instance.</returns>
        public static StickyFactoryRoot Widen(long number, StickyFactoryState state)
        {
            state.WidenCalls++;
            state.ReceivedNumber = number;
            return state.WidenResult = new(state);
        }
    }

    /// <summary>Reports a visible CLR factory owner as nonpublic to the XAML runtime.</summary>
    /// <param name="schema">The writer's schema context.</param>
    private sealed class StickyNonPublicType(XamlSchemaContext schema) : XamlType(typeof(StickyFactoryRoot), schema)
    {
        /// <inheritdoc/>
        protected override bool LookupIsPublic() => false;
    }
}
