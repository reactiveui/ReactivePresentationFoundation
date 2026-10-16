// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.Loader;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks public converter policies observed in the contextual official runtime.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>Independent real conversions corresponding to the finite public converter oracle.</summary>
    private static readonly Dictionary<string, Action> ConverterPolicies = new(StringComparer.Ordinal)
    {
        ["healthy:descriptor"] = static () => ConverterDescriptor(ConverterState.Direct),
        ["capabilities"] = static () => ConverterCapabilities(withContext: false),
        ["capabilities-context"] = static () => ConverterCapabilities(withContext: true),
        ["default:descriptor"] = static () => ConverterDescriptor(ConverterState.Default),
        ["default:string"] = static () => ConverterString(ConverterState.Default),
        ["named:descriptor"] = static () => ConverterDescriptor(ConverterState.Named),
        ["named:string"] = static () => ConverterString(ConverterState.Named),
        ["direct:descriptor"] = static () => ConverterDescriptor(ConverterState.Direct),
        ["direct:string"] = static () => ConverterString(ConverterState.Direct),
        ["resolved:descriptor"] = static () => ConverterDescriptor(ConverterState.Resolved),
        ["resolved:string"] = static () => ConverterString(ConverterState.Resolved),
        ["reset-name:descriptor"] = static () => ConverterDescriptor(ConverterState.ResetName),
        ["reset-name:string"] = static () => ConverterString(ConverterState.ResetName),
        ["reset-type:descriptor"] = static () => ConverterDescriptor(ConverterState.ResetType),
        ["reset-type:string"] = static () => ConverterString(ConverterState.ResetType),
        ["derived:descriptor"] = static () => ConverterDescriptor(ConverterState.Derived),
        ["derived:string"] = static () => ConverterString(ConverterState.Derived),
        ["default:object"] = static () => ConverterUnsupported(ConverterState.Default, typeof(object)),
        ["direct:object"] = static () => ConverterUnsupported(ConverterState.Direct, typeof(object)),
        ["direct:int"] = static () => ConverterUnsupported(ConverterState.Direct, typeof(int)),
        ["default:null-destination"] = static () => ConverterNullDestination(new TypeExtension()),
        ["named:null-destination"] = static () => ConverterNullDestination(new TypeExtension(OriginalName)),
        ["direct:null-destination"] = static () => ConverterNullDestination(new TypeExtension(typeof(string))),
        ["default:descriptor-context"] = static () => ConverterDescriptor(ConverterState.Default, withContext: true),
        ["named:descriptor-context"] = static () => ConverterDescriptor(ConverterState.Named, withContext: true),
        ["direct:descriptor-context"] = static () => ConverterDescriptor(ConverterState.Direct, withContext: true),
        ["resolved:descriptor-context"] = static () => ConverterDescriptor(ConverterState.Resolved, withContext: true),
        ["direct:descriptor-context-throws"] = static () => ConverterDescriptor(ConverterState.Direct, withContext: true, throwOnService: true),
        ["direct:string-context"] = static () => ConverterString(ConverterState.Direct, withContext: true),
        ["null-value-descriptor"] = static () => ConverterInvalidDescriptor(null),
        ["null-value-string"] = static () => ConverterWrongString(null, string.Empty),
        ["null-value-null-destination"] = static () => ConverterNullDestination(null),
        ["wrong-value-descriptor"] = static () => ConverterInvalidDescriptor(new ConverterText()),
        ["wrong-value-string"] = static () => ConverterWrongString(new ConverterText(), ConverterText.Text),
        ["wrong-value-null-destination"] = static () => ConverterNullDestination(new ConverterText()),
        ["throwing-value-string"] = ConverterThrowingString,
        ["from-string"] = static () => ConverterFromRejected(OriginalName),
        ["from-type"] = static () => ConverterFromRejected(typeof(string)),
        ["from-null"] = static () => ConverterFromRejected(null),
        ["from-descriptor"] = ConverterFromDescriptor,
    };

    /// <summary>Each row exercises a genuine public conversion and its value/error outcome.</summary>
    /// <param name="scenario">The independently observed converter case.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("healthy:descriptor")]
    [Arguments("capabilities")]
    [Arguments("capabilities-context")]
    [Arguments("default:descriptor")]
    [Arguments("default:string")]
    [Arguments("named:descriptor")]
    [Arguments("named:string")]
    [Arguments("direct:descriptor")]
    [Arguments("direct:string")]
    [Arguments("resolved:descriptor")]
    [Arguments("resolved:string")]
    [Arguments("reset-name:descriptor")]
    [Arguments("reset-name:string")]
    [Arguments("reset-type:descriptor")]
    [Arguments("reset-type:string")]
    [Arguments("derived:descriptor")]
    [Arguments("derived:string")]
    [Arguments("default:object")]
    [Arguments("direct:object")]
    [Arguments("direct:int")]
    [Arguments("default:null-destination")]
    [Arguments("named:null-destination")]
    [Arguments("direct:null-destination")]
    [Arguments("default:descriptor-context")]
    [Arguments("named:descriptor-context")]
    [Arguments("direct:descriptor-context")]
    [Arguments("resolved:descriptor-context")]
    [Arguments("direct:descriptor-context-throws")]
    [Arguments("direct:string-context")]
    [Arguments("null-value-descriptor")]
    [Arguments("null-value-string")]
    [Arguments("null-value-null-destination")]
    [Arguments("wrong-value-descriptor")]
    [Arguments("wrong-value-string")]
    [Arguments("wrong-value-null-destination")]
    [Arguments("throwing-value-string")]
    [Arguments("from-string")]
    [Arguments("from-type")]
    [Arguments("from-null")]
    [Arguments("from-descriptor")]
    public Task ObservedPublicConverterPolicy(string scenario)
    {
        Require(ConverterPolicies.TryGetValue(scenario, out var policy), "Every observed public converter case has an operational assertion.");
        policy!();
        return Task.CompletedTask;
    }

    /// <summary>Real TypeDescriptor consumers discover the attributed converter with default and explicit contextual reflection.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ConverterDiscoveryPreservesContextAndPropertyConverters()
    {
        var initial = AssemblyLoadContext.CurrentContextualReflectionContext;
        var owner = AssemblyLoadContext.GetLoadContext(typeof(TypeExtension).Assembly) ?? throw new InvalidOperationException();
        var direct = PublicConverter();
        using (owner.EnterContextualReflection())
        {
            Require(ReferenceEquals(AssemblyLoadContext.CurrentContextualReflectionContext, owner), "The actual assembly owner supplies the reflection scope.");
            Require(PublicConverter().GetType() == direct.GetType(), "Contextual discovery returns the same attributed converter type.");
            var derived = TypeDescriptor.GetConverter(new ConverterDerived(typeof(string)));
            Require(derived.GetType() == direct.GetType(), "The open derived class inherits the public descriptor contract.");
        }

        Require(ReferenceEquals(AssemblyLoadContext.CurrentContextualReflectionContext, initial), "The prior contextual-reflection scope is restored.");
        var properties = TypeDescriptor.GetProperties(typeof(TypeExtension));
        Require(properties[nameof(TypeExtension.TypeName)]?.Converter is StringConverter, "The name keeps the normal string property converter.");
        Require(properties[nameof(TypeExtension.Type)]?.Converter.GetType() == typeof(TypeConverter), "The Type property keeps its normal BCL converter.");
        return Task.CompletedTask;
    }
}
