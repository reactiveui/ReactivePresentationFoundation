// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks enum binding before elevated factory unboxing.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.LoadArguments and UnloadArguments at
/// dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d and DefaultBinder.BindToMethod
/// at dotnet/runtime v10.0.0. Enum targets are nonprimitive: exact types and null
/// bind, while integer and unrelated enum boxes fail IsAssignableFrom before invocation.
/// Nullable enum targets accept the enum box. Copyback follows normal return only.
/// These expectations are not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The argument kind represented by an integer box.</summary>
    private const int IntegerEnumArgumentKind = 2;

    /// <summary>The enum used by private factories.</summary>
    public enum EnumFactoryValue
    {
        /// <summary>The default bits.</summary>
        None = 0,

        /// <summary>The original bits.</summary>
        Original = 7,

        /// <summary>The replacement bits.</summary>
        Changed = 41,
    }

    /// <summary>An unrelated enum with the same representation.</summary>
    private enum OtherEnumFactoryValue
    {
        /// <summary>The original bits.</summary>
        Original = 7,
    }

    /// <summary>Enum and nullable enum binding rejects foreign boxes before body entry.</summary>
    /// <param name="nullable">Whether the parameter is nullable.</param>
    /// <param name="argumentKind">Exact enum, null, integer, or unrelated enum.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, 0)]
    [Arguments(false, 1)]
    [Arguments(false, IntegerEnumArgumentKind)]
    [Arguments(false, 3)]
    [Arguments(true, 0)]
    [Arguments(true, 1)]
    [Arguments(true, IntegerEnumArgumentKind)]
    [Arguments(true, 3)]
    public async Task ElevatedPrivateEnumFactoryHonorsBinderBeforeUnboxing(bool nullable, int argumentKind)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureEnumFactoryAccess(settings);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var state = new EnumFactoryObservation();
            object? argument = argumentKind switch
            {
                0 => EnumFactoryValue.Original,
                1 => null,
                IntegerEnumArgumentKind => (int)EnumFactoryValue.Original,
                _ => OtherEnumFactoryValue.Original,
            };
            StartEnumValueFactory(writer, nullable ? nameof(EnumValueFactoryRoot.CreateNullable) : nameof(EnumValueFactoryRoot.Create), argument, state);
            if (argumentKind >= IntegerEnumArgumentKind)
            {
                var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsTypeOf<MissingMethodException>();
                await Assert.That(state.Calls).IsEqualTo(0);
                await Assert.That(writer.Result).IsNull();
            }
            else if (!nullable && argumentKind == 1)
            {
                await Assert.That(() => writer.WriteEndObject()).Throws<NullReferenceException>();
                await Assert.That(state.Calls).IsEqualTo(0);
                await Assert.That(writer.Result).IsNull();
            }
            else
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<EnumValueFactoryRoot>();
                await Assert.That(state.Calls).IsEqualTo(1);
                await Assert.That(state.Original).IsEqualTo(argumentKind == 1 ? (EnumFactoryValue?)null : EnumFactoryValue.Original);
            }
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A selected enum reference copies back only after normal return.</summary>
    /// <param name="throwFromBody">Whether mutation is followed by failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElevatedPrivateEnumFactoryCopiesBackOnlyOnSuccess(bool throwFromBody)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureEnumFactoryAccess(settings);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var state = new EnumFactoryObservation { ThrowFromBody = throwFromBody };
            object original = EnumFactoryValue.Original;
            StartEnumValueFactory(writer, nameof(EnumValueFactoryRoot.CreateReference), original, state);
            var arguments = await CaptureByRefFactoryArguments(writer);
            if (throwFromBody)
            {
                var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
                await Assert.That(writer.Result).IsNull();
                await Assert.That(arguments[0]).IsSameReferenceAs(original);
            }
            else
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<EnumValueFactoryRoot>();
                await Assert.That(arguments[0]).IsEqualTo(EnumFactoryValue.Changed);
            }

            await Assert.That(state.Calls).IsEqualTo(1);
            await Assert.That(state.Original).IsEqualTo(EnumFactoryValue.Original);
            await Assert.That(state.Changed).IsEqualTo(EnumFactoryValue.Changed);
            await Assert.That(arguments[1]).IsSameReferenceAs(state);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Grants private access to the factory owner.</summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ConfigureEnumFactoryAccess(XamlObjectWriterSettings settings)
    {
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var grant = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(grant).IsNotNull();
        property.SetValue(settings, grant!.Invoke(null, [typeof(EnumValueFactoryRoot)]));
    }

    /// <summary>Writes original argument slots without invoking the factory.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="method">The method.</param>
    /// <param name="argument">The original box.</param>
    /// <param name="state">The observations.</param>
    private static void StartEnumValueFactory(XamlObjectWriter writer, string method, object? argument, EnumFactoryObservation state)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(EnumValueFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(argument);
        writer.WriteValue(state);
        writer.WriteEndMember();
    }

    /// <summary>Private enum factories behind incompatible public candidates.</summary>
    public sealed class EnumValueFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="EnumValueFactoryRoot"/> class.</summary>
        private EnumValueFactoryRoot()
        {
        }

        /// <summary>Preserves the private reference signature.</summary>
        /// <param name="value">The enum local.</param>
        /// <param name="state">The observations.</param>
        /// <returns>The root.</returns>
        private delegate EnumValueFactoryRoot ReferenceFactory(ref EnumFactoryValue value, EnumFactoryObservation state);

        /// <summary>Forces transparent fallback while preserving the private signature.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static EnumValueFactoryRoot Create()
        {
            _ = (Func<EnumFactoryValue, EnumFactoryObservation, EnumValueFactoryRoot>)Create;
            throw new InvalidOperationException("Incompatible public candidate must not run.");
        }

        /// <summary>Preserves the nullable signature.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static EnumValueFactoryRoot CreateNullable()
        {
            _ = (Func<EnumFactoryValue?, EnumFactoryObservation, EnumValueFactoryRoot>)CreateNullable;
            return Create();
        }

        /// <summary>Preserves the reference signature.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static EnumValueFactoryRoot CreateReference()
        {
            _ = (ReferenceFactory)CreateReference;
            return Create();
        }

        /// <summary>Records the enum.</summary>
        /// <param name="value">The enum.</param>
        /// <param name="state">The observations.</param>
        /// <returns>The root.</returns>
        private static EnumValueFactoryRoot Create(EnumFactoryValue value, EnumFactoryObservation state) => CreateNullable(value, state);

        /// <summary>Records the nullable enum.</summary>
        /// <param name="value">The nullable enum.</param>
        /// <param name="state">The observations.</param>
        /// <returns>The root.</returns>
        private static EnumValueFactoryRoot CreateNullable(EnumFactoryValue? value, EnumFactoryObservation state)
        {
            state.Calls++;
            state.Original = value;
            return new();
        }

        /// <summary>Mutates the local before returning or throwing.</summary>
        /// <param name="value">The local.</param>
        /// <param name="state">The observations.</param>
        /// <returns>The root.</returns>
        private static EnumValueFactoryRoot CreateReference(ref EnumFactoryValue value, EnumFactoryObservation state)
        {
            state.Calls++;
            state.Original = value;
            value = EnumFactoryValue.Changed;
            state.Changed = value;
            if (state.ThrowFromBody)
            {
                throw state.Failure;
            }

            return new();
        }
    }

    /// <summary>Isolates callback observations.</summary>
    public sealed class EnumFactoryObservation
    {
        /// <summary>Gets the exact body failure.</summary>
        public InvalidOperationException Failure { get; } = new("enum factory body");

        /// <summary>Gets or sets whether the body throws.</summary>
        public bool ThrowFromBody { get; set; }

        /// <summary>Gets or sets the callback count.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the received enum.</summary>
        public EnumFactoryValue? Original { get; set; }

        /// <summary>Gets or sets the changed local.</summary>
        public EnumFactoryValue? Changed { get; set; }
    }
}
