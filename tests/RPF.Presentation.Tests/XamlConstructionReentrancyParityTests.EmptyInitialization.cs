// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks empty initialization against the pinned WPF object-writer source.</summary>
/// <remarks>
/// WriteEndMember calls Logic_CreateFromInitializationValue without requiring WriteValue.
/// That helper reads PreviousType and CurrentInstance before popping the current scope.
/// Expectations derive from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d;
/// these are source-derived checks rather than native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Empty root initialization preserves the open member after reading the sentinel type.</summary>
    /// <param name="custom">Whether the root declares an observable custom converter.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptyRootInitializationRetainsMemberForValueRecovery(bool custom)
    {
        using var writer = new XamlObjectWriter(new());
        var state = new InitializationConversion();
        var lookups = 0;
        state.Lookup = () => lookups++;
        var type = custom ? new InitializationType(writer.SchemaContext, state) : XamlLanguage.String;
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.Initialization);
        try
        {
            await Assert.That(() => writer.WriteEndMember()).Throws<NullReferenceException>();
            await Assert.That(() => writer.WriteEndMember()).Throws<NullReferenceException>();
            await Assert.That(writer.Result).IsNull();
            await Assert.That(lookups).IsEqualTo(0);
            await Assert.That(state.CapabilityCalls).IsEqualTo(0);
            await Assert.That(state.ConvertCalls).IsEqualTo(0);
            writer.WriteValue(InitializationText);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsSameReferenceAs(custom ? state.Result : InitializationText);
            await Assert.That(lookups).IsEqualTo(custom ? 1 : 0);
            await Assert.That(state.ConvertCalls).IsEqualTo(custom ? 1 : 0);
            await Assert.That(state.Input).IsEqualTo(custom ? InitializationText : null);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Empty nested initialization selects the parent converter before value-scope recovery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyNestedInitializationUsesParentConverterAndRetainsChildMember()
    {
        using var writer = new XamlObjectWriter(new());
        var parentState = new InitializationConversion();
        var childState = new InitializationConversion();
        var parentLookups = 0;
        var childLookups = 0;
        parentState.Lookup = () => parentLookups++;
        childState.Lookup = () => childLookups++;
        var parentType = new InitializationType(writer.SchemaContext, parentState);
        var childType = new InitializationType(writer.SchemaContext, childState);
        writer.WriteStartObject(parentType);
        writer.WriteStartMember(parentType.GetMember(nameof(InitializationValue.Payload)));
        writer.WriteStartObject(childType);
        writer.WriteStartMember(XamlLanguage.Initialization);
        try
        {
            // Runtime source-type inspection of the child's null instance fails
            // after selecting the parent converter but before capability dispatch.
            await Assert.That(() => writer.WriteEndMember()).Throws<NullReferenceException>();
            await Assert.That(() => writer.WriteEndMember()).Throws<NullReferenceException>();
            await Assert.That(parentLookups).IsEqualTo(1);
            await Assert.That(childLookups).IsEqualTo(0);
            await Assert.That(parentState.CapabilityCalls).IsEqualTo(0);
            await Assert.That(parentState.ConvertCalls).IsEqualTo(0);
            await Assert.That(childState.ConvertCalls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
            writer.WriteValue(InitializationText);
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(childLookups).IsEqualTo(1);
            await Assert.That(childState.CapabilityCalls).IsEqualTo(1);
            await Assert.That(childState.ConvertCalls).IsEqualTo(1);
            await Assert.That(childState.Input).IsEqualTo(InitializationText);
            await Assert.That(parentState.ConvertCalls).IsEqualTo(0);
            await Assert.That(writer.Result).IsTypeOf<InitializationValue>();
            await Assert.That(((InitializationValue)writer.Result!).Payload).IsSameReferenceAs(childState.Result);
        }
        finally
        {
            writer.Clear();
        }
    }
}
