// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks qualified factories under derived-type private access grants.</summary>
/// <remarks>
/// Source-derived from ClrObjectRuntime.GetFactoryMethod and DynamicMethodRuntime.CreateDynamicMethod
/// at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, and CLR member access rules.
/// These same-assembly cases are not native WPF runtime receipts and do not cover friend assemblies.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Checks family access against derived and unrelated same-assembly private-type grants.</summary>
    /// <param name="methodName">The qualified factory method suffix.</param>
    /// <param name="derived">Whether the private access type derives from the factory owner.</param>
    /// <param name="authorized">Whether the selected member is accessible under the grant.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner.CreateFamily), true, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner.CreateFamily), false, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner.CreateFamilyAndAssembly), true, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner.CreateFamilyAndAssembly), false, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner.CreateFamilyOrAssembly), true, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner.CreateFamilyOrAssembly), false, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner.CreatePrivate), true, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner.CreatePrivate), false, false)]
    public async Task QualifiedFactoryUsesDerivedGrantForFamilyAccess(string methodName, bool derived, bool authorized)
    {
        using var writer = await CreateDerivedGrantWriter(derived);
        var state = new XamlConstructionReentrancyParityTestsFactoryDerivedAccessState();
        try
        {
            WriteQualifiedDerivedFactory(writer, methodName, state);
            if (authorized)
            {
                writer.WriteEndObject();
                await Assert.That(writer.Result).IsTypeOf<XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner>();
                await Assert.That(((XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner)writer.Result!).State).IsSameReferenceAs(state);
                await Assert.That(state.Calls).IsEqualTo(1);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(writer.Result).IsNull();
            await Assert.That(state.Calls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a writer with the selected private-type access grant.</summary>
    /// <param name="derived">Whether the grant belongs to the derived type.</param>
    /// <returns>The configured writer.</returns>
    private static async Task<XamlObjectWriter> CreateDerivedGrantWriter(bool derived)
    {
        var settings = new XamlObjectWriterSettings();
        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var method = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(method).IsNotNull();
        var grantType = derived ? typeof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessCaller) : typeof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessUnrelated);
        var permission = method!.Invoke(null, [grantType]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        return new(new(), settings);
    }

    /// <summary>Writes a qualified base-owner factory and its explicit argument.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="methodName">The factory method name.</param>
    /// <param name="state">The factory call observation state.</param>
    private static void WriteQualifiedDerivedFactory(XamlObjectWriter writer, string methodName, XamlConstructionReentrancyParityTestsFactoryDerivedAccessState state)
    {
        var assemblyName = typeof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner).Assembly.GetName().Name;
        writer.WriteNamespace(new($"clr-namespace:RPF.Presentation.Tests;assembly={assemblyName}", "p"));
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue($"p:{nameof(XamlConstructionReentrancyParityTestsFactoryDerivedAccessOwner)}.{methodName}");
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(state);
        writer.WriteEndMember();
    }
}
