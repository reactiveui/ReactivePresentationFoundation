// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks elevated factory output argument initialization and copyback.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.LoadArguments and UnloadArguments at
/// dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Even output arguments
/// load their original array slots into locals before invocation; copyback follows
/// normal return. These white-box observations are not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The number of arguments supplied to the output factory.</summary>
    private const int OutArgumentsFactoryArgumentCount = 2;

    /// <summary>The number of arguments supplied to the alias-observing factory.</summary>
    private const int AliasedArgumentsFactoryArgumentCount = 3;

    /// <summary>Requires an existing boxed value even for an output integer argument.</summary>
    /// <param name="supplyBoxedInteger">Whether the output slot initially contains an integer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElevatedPrivateFactoryLoadsOutputSlotBeforeEnteringBody(bool supplyBoxedInteger)
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var grant = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(grant).IsNotNull();
        property.SetValue(settings, grant!.Invoke(null, [typeof(OutArgumentsFactoryRoot)]));
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var state = new OutArgumentsFactoryState();
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(OutArgumentsFactoryRoot)));
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(nameof(OutArgumentsFactoryRoot.Create));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue(supplyBoxedInteger ? OriginalByRefFactoryNumber : null);
            writer.WriteValue(state);
            writer.WriteEndMember();
            var arguments = await CaptureByRefFactoryArguments(writer);
            await Assert.That(arguments.Length).IsEqualTo(OutArgumentsFactoryArgumentCount);
            var originalSlot = arguments[0];
            if (supplyBoxedInteger)
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<OutArgumentsFactoryRoot>();
                await Assert.That(state.Calls).IsEqualTo(1);
                await Assert.That(arguments[0]).IsEqualTo(ChangedByRefFactoryNumber);
            }
            else
            {
                await Assert.That(() => writer.WriteEndObject()).Throws<NullReferenceException>();
                await Assert.That(state.Calls).IsEqualTo(0);
                await Assert.That(arguments[0]).IsSameReferenceAs(originalSlot);
            }

            await Assert.That(arguments[1]).IsSameReferenceAs(state);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Copies distinct local replacements back to initially aliased input slots.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedPrivateFactoryUsesIndependentLocalsForAliasedReferences()
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var grant = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(grant).IsNotNull();
        property.SetValue(settings, grant!.Invoke(null, [typeof(AliasedArgumentsFactoryRoot)]));
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var original = new object();
            var state = new AliasedArgumentsFactoryState();
            writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(AliasedArgumentsFactoryRoot)));
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(nameof(AliasedArgumentsFactoryRoot.Create));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue(original);
            writer.WriteValue(original);
            writer.WriteValue(state);
            writer.WriteEndMember();
            var arguments = await CaptureByRefFactoryArguments(writer);
            await Assert.That(arguments.Length).IsEqualTo(AliasedArgumentsFactoryArgumentCount);
            await Assert.That(arguments[0]).IsSameReferenceAs(original);
            await Assert.That(arguments[1]).IsSameReferenceAs(original);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<AliasedArgumentsFactoryRoot>();
            await Assert.That(state.Calls).IsEqualTo(1);
            await Assert.That(state.SecondAfterFirstReplacement).IsSameReferenceAs(original);
            await Assert.That(arguments[0]).IsSameReferenceAs(state.FirstReplacement);
            await Assert.That(arguments[1]).IsSameReferenceAs(state.SecondReplacement);
            await Assert.That(arguments[2]).IsSameReferenceAs(state);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Provides an output factory behind an incompatible public candidate.</summary>
    public sealed class OutArgumentsFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="OutArgumentsFactoryRoot"/> class.</summary>
        private OutArgumentsFactoryRoot()
        {
        }

        /// <summary>Preserves the output signature for schema reflection.</summary>
        /// <param name="number">The output integer local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A new root.</returns>
        private delegate OutArgumentsFactoryRoot Factory(out int number, OutArgumentsFactoryState state);

        /// <summary>Forces the transparent path to retry authorized private binding.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static OutArgumentsFactoryRoot Create()
        {
            _ = (Factory)Create;
            throw new InvalidOperationException("Incompatible public candidate must not run.");
        }

        /// <summary>Assigns the output local after recording entry.</summary>
        /// <param name="number">The output integer local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A new root.</returns>
        private static OutArgumentsFactoryRoot Create(out int number, OutArgumentsFactoryState state)
        {
            state.Calls++;
            number = ChangedByRefFactoryNumber;
            return new();
        }
    }

    /// <summary>Records whether initialization reached the factory body.</summary>
    public sealed class OutArgumentsFactoryState
    {
        /// <summary>Gets or sets the factory entry count.</summary>
        public int Calls { get; set; }
    }

    /// <summary>Provides an alias-observing factory behind an incompatible public candidate.</summary>
    public sealed class AliasedArgumentsFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="AliasedArgumentsFactoryRoot"/> class.</summary>
        private AliasedArgumentsFactoryRoot()
        {
        }

        /// <summary>Preserves the reference signature for schema reflection.</summary>
        /// <param name="first">The first reference local.</param>
        /// <param name="second">The second reference local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A new root.</returns>
        private delegate AliasedArgumentsFactoryRoot Factory(ref object first, ref object second, AliasedArgumentsFactoryState state);

        /// <summary>Forces the transparent path to retry authorized private binding.</summary>
        /// <returns>The incompatible candidate never returns.</returns>
        public static AliasedArgumentsFactoryRoot Create()
        {
            _ = (Factory)Create;
            throw new InvalidOperationException("Incompatible public candidate must not run.");
        }

        /// <summary>Changes the first local before observing and replacing the second.</summary>
        /// <param name="first">The first reference local.</param>
        /// <param name="second">The second reference local.</param>
        /// <param name="state">The callback observations.</param>
        /// <returns>A new root.</returns>
        private static AliasedArgumentsFactoryRoot Create(ref object first, ref object second, AliasedArgumentsFactoryState state)
        {
            state.Calls++;
            first = state.FirstReplacement;
            state.SecondAfterFirstReplacement = second;
            second = state.SecondReplacement;
            return new();
        }
    }

    /// <summary>Records local independence and supplies distinct replacement references.</summary>
    public sealed class AliasedArgumentsFactoryState
    {
        /// <summary>Gets the first replacement reference.</summary>
        public object FirstReplacement { get; } = new();

        /// <summary>Gets the second replacement reference.</summary>
        public object SecondReplacement { get; } = new();

        /// <summary>Gets or sets the second local observed after replacing the first.</summary>
        public object? SecondAfterFirstReplacement { get; set; }

        /// <summary>Gets or sets the factory entry count.</summary>
        public int Calls { get; set; }
    }
}
