// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks schema rejection of a factory result against the pinned WPF writer.</summary>
/// <remarks>
/// Source-derived from the factory result type check in XamlObjectWriter at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d; this is not a native runtime receipt.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>A rejected result type throws directly after the factory has run once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FactoryResultRejectedBySchemaThrowsInvalidOperationAfterFactoryCall()
    {
        var schema = new FactoryResultRejectingSchema();
        var owner = schema.GetXamlType(typeof(FactorySchemaOwner));
        await Assert.That(owner).IsNotNull();
        var state = new FactorySchemaCallState();
        using var writer = new XamlObjectWriter(schema);
        try
        {
            writer.WriteStartObject(owner);
            writer.WriteStartMember(XamlLanguage.FactoryMethod);
            writer.WriteValue(nameof(FactorySchemaOwner.Create));
            writer.WriteEndMember();
            writer.WriteStartMember(XamlLanguage.Arguments);
            writer.WriteValue(state);
            writer.WriteEndMember();
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<InvalidOperationException>();
            var expectedMessage = $"'{schema.GetType()}' blocked the use of type '{typeof(FactorySchemaDerived)}' in XAML. " +
                $"If you want to load this type, change '{schema.GetType()}'.GetXamlType to return a non-null value for this type, " +
                "or pass a different value in the schemaContext parameter of the XamlObjectWriter constructor.";
            await Assert.That(exception!.Message).IsEqualTo(expectedMessage);
            await Assert.That(exception.InnerException).IsNull();
            await Assert.That(state.Calls).IsEqualTo(1);
            await Assert.That(state.Result).IsTypeOf<FactorySchemaDerived>();
            await Assert.That(((FactorySchemaDerived)state.Result!).WasProduced).IsTrue();
            await Assert.That(schema.RejectedLookups).IsEqualTo(1);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Records factory entry and the instance produced for one test.</summary>
    public sealed class FactorySchemaCallState
    {
        /// <summary>Gets or sets the factory body entry count.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the instance produced by the factory.</summary>
        public object? Result { get; set; }
    }

    /// <summary>Declares the factory and the type requested by the writer.</summary>
    public class FactorySchemaOwner
    {
        /// <summary>Initializes a new instance of the <see cref="FactorySchemaOwner"/> class.</summary>
        /// <param name="state">The test-local factory state.</param>
        protected FactorySchemaOwner(FactorySchemaCallState state) => State = state;

        /// <summary>Gets the test-local factory state.</summary>
        public FactorySchemaCallState State { get; }

        /// <summary>Returns a derived instance after recording one factory entry.</summary>
        /// <param name="state">The test-local factory state.</param>
        /// <returns>The new derived instance.</returns>
        public static FactorySchemaOwner Create(FactorySchemaCallState state)
        {
            state.Calls++;
            var result = new FactorySchemaDerived(state);
            state.Result = result;
            return result;
        }
    }

    /// <summary>Provides the result type that the custom schema rejects.</summary>
    public sealed class FactorySchemaDerived : FactorySchemaOwner
    {
        /// <summary>Initializes a new instance of the <see cref="FactorySchemaDerived"/> class.</summary>
        /// <param name="state">The test-local factory state.</param>
        public FactorySchemaDerived(FactorySchemaCallState state)
            : base(state)
        {
        }

        /// <summary>Gets whether the factory recorded producing this instance.</summary>
        public bool WasProduced => ReferenceEquals(State.Result, this);
    }

    /// <summary>Rejects only the derived object created by the selected factory.</summary>
    private sealed class FactoryResultRejectingSchema : XamlSchemaContext
    {
        /// <summary>Gets the number of rejected result type lookups.</summary>
        public int RejectedLookups { get; private set; }

        /// <inheritdoc/>
        public override XamlType GetXamlType(Type type)
        {
            if (type == typeof(FactorySchemaDerived))
            {
                RejectedLookups++;
                return null!;
            }

            return base.GetXamlType(type);
        }
    }
}
