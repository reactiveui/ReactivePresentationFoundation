// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks getter access on an internal supplied root against pinned WPF source.</summary>
/// <remarks>
/// Dispatch follows PartialTrustTolerantRuntime.GetValue at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Grant expectations exercise the bounded
/// supported access model and are not native WPF or Native AOT receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Gets a hidden owner's collection through the authorized getter.</summary>
    /// <param name="propertyName">The reflected collection property.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether the getter is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.Items), HiddenAssemblyGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.Items), HiddenExactGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.Items), HiddenOtherAssemblyGrant, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PrivateItems), HiddenAssemblyGrant, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PrivateItems), HiddenExactGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PrivateItems), HiddenWrongTypeGrant, false)]
    public async Task HiddenOwnerGetterHonorsGrant(string propertyName, int grant, bool allowed)
    {
        var state = new HiddenMemberState(failFirst: false);
        var root = new XamlConstructionReentrancyParityInternalMemberOwner(state);
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenMemberSettings(root, grant);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var seed = StartHiddenMemberRoot(writer, schema, state);
            writer.WriteEndMember();
            await AssertHiddenMemberSeed(state, seed);
            var property = typeof(XamlConstructionReentrancyParityInternalMemberOwner).GetProperty(propertyName)!;
            writer.WriteStartMember(new HiddenGetterDescriptor(property, schema));
            if (!allowed)
            {
                var exception = await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
                await Assert.That(state.GetterCalls).IsEqualTo(0);
                await Assert.That(state.GetterResult).IsNull();
                await Assert.That(state.Items.Count).IsEqualTo(0);
                return;
            }

            writer.WriteGetObject();
            var value = new object();
            writer.WriteStartMember(XamlLanguage.Items);
            writer.WriteValue(value);
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(state.GetterCalls).IsEqualTo(1);
            await Assert.That(state.GetterResult).IsSameReferenceAs(state.Items);
            await Assert.That(state.Items.Count).IsEqualTo(1);
            await Assert.That(state.Items[0]).IsSameReferenceAs(value);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Reports a reflected getter nonpublic while retaining its default invoker.</summary>
    /// <param name="property">The reflected property.</param>
    /// <param name="schema">The schema context.</param>
    private sealed class HiddenGetterDescriptor(PropertyInfo property, XamlSchemaContext schema) : XamlMember(property, schema)
    {
        /// <inheritdoc/>
        protected override bool LookupIsReadPublic() => false;
    }
}
