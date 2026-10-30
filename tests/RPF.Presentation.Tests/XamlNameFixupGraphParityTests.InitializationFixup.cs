// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks ObjectInitializationValue replay against WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d.</summary>
/// <remarks>XamlObjectWriter.cs 490-503, 548-554, 2553-2562 and 2590-2607 supply these expectations.</remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The name registered for the converted object.</summary>
    private const string ConvertedName = "converted";

    /// <summary>Deferred initialization replays its original scalar and registers its resulting object.</summary>
    /// <param name="forward">Whether a completed sibling satisfies the dependency before final resolution.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitializationFixupReplaysOriginalScalarAndRegistersConvertedObject(bool forward)
    {
        var root = new InitializationFixupRoot();
        var state = new InitializationFixupState();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        var rootType = writer.SchemaContext.GetXamlType(typeof(InitializationFixupRoot));
        writer.WriteStartObject(rootType);
        WriteInitializationFixupValue(writer, rootType, state);
        await Assert.That(root.Value).IsNull();
        await Assert.That(writer.RootNameScope.FindName(ConvertedName)).IsNull();

        // Native final resolution checks simple references before replaying initialization converters.
        if (forward)
        {
            WriteInitializationFixupReference(writer, rootType);
        }

        object? expected = null;
        if (forward)
        {
            writer.WriteStartMember(rootType.GetMember(nameof(InitializationFixupRoot.Trigger)));
            writer.WriteStartObject(XamlLanguage.Object);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue(RequestedName);
            writer.WriteEndMember();
            expected = writer.RootNameScope.FindName(RequestedName);
            writer.WriteEndObject();
            writer.WriteEndMember();
        }

        writer.WriteEndObject();
        await Assert.That(state.Calls).IsEqualTo(expected: 2);
        await Assert.That(state.ReplayInput).IsSameReferenceAs(state.Input);

        // Native NameFixupToken.TargetContext creates a context from the saved stack.
        await Assert.That(state.ReplayContext).IsNotSameReferenceAs(state.InitialContext);
        await Assert.That(state.Available).IsEqualTo(forward);
        await Assert.That(state.Resolved).IsSameReferenceAs(expected);
        await Assert.That(root.Value).IsSameReferenceAs(state.Result);
        if (forward)
        {
            await Assert.That(root.Reference).IsSameReferenceAs(state.Result);
        }

        await Assert.That(writer.RootNameScope.FindName(ConvertedName)).IsSameReferenceAs(state.Result);
        await Assert.That(state.Result.BeginCalls).IsEqualTo(0);
        await Assert.That(state.Result.EndCalls).IsEqualTo(0);
        await Assert.That(root.ReceiverCalls).IsEqualTo(0);
        await Assert.That(root.EndCalls).IsEqualTo(1);
    }

    /// <summary>Writes a reference to the deferred converted value.</summary>
    /// <param name="writer">The active object writer.</param>
    /// <param name="rootType">The root XAML type.</param>
    private static void WriteInitializationFixupReference(XamlObjectWriter writer, XamlType rootType)
    {
        writer.WriteStartMember(rootType.GetMember(nameof(InitializationFixupRoot.Reference)));
        var reference = writer.SchemaContext.GetXamlType(typeof(Reference));
        writer.WriteStartObject(reference);
        writer.WriteStartMember(reference.GetMember(nameof(Reference.Name)));
        writer.WriteValue(ConvertedName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Writes the deferred converted value and its registered name.</summary>
    /// <param name="writer">The active object writer.</param>
    /// <param name="rootType">The root XAML type.</param>
    /// <param name="state">The test-local conversion observations.</param>
    private static void WriteInitializationFixupValue(XamlObjectWriter writer, XamlType rootType, InitializationFixupState state)
    {
        writer.WriteStartMember(rootType.GetMember(nameof(InitializationFixupRoot.Value)));
        writer.WriteStartObject(new InitializationFixupType(writer.SchemaContext, state));
        writer.WriteStartMember(XamlLanguage.Initialization);
        writer.WriteValue(state.Input);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(ConvertedName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Composes the converted property, its reference, and a later dependency.</summary>
    [XamlSetTypeConverter(nameof(ReceiveInitializationFixupConverter))]
    public sealed class InitializationFixupRoot : ISupportInitialize
    {
        /// <summary>Gets or sets the converted child.</summary>
        public InitializationFixupValue? Value { get; set; }

        /// <summary>Gets or sets a dependent reference to the converted child.</summary>
        public object? Reference { get; set; }

        /// <summary>Gets or sets the later dependency.</summary>
        public object? Trigger { get; set; }

        /// <summary>Gets the converter receiver count.</summary>
        public int ReceiverCalls { get; private set; }

        /// <summary>Gets the completed initialization count.</summary>
        public int EndCalls { get; private set; }

        /// <summary>Records an unexpected property-converter dispatch.</summary>
        /// <param name="target">The parent.</param>
        /// <param name="args">The conversion arguments.</param>
        public static void ReceiveInitializationFixupConverter(object target, XamlSetTypeConverterEventArgs args)
            => ((InitializationFixupRoot)target).ReceiverCalls++;

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit() => EndCalls++;
    }

    /// <summary>Tracks initialization calls on a converter-produced object.</summary>
    public sealed class InitializationFixupValue : ISupportInitialize
    {
        /// <summary>Gets the beginning initialization count.</summary>
        public int BeginCalls { get; private set; }

        /// <summary>Gets the completed initialization count.</summary>
        public int EndCalls { get; private set; }

        /// <inheritdoc/>
        public void BeginInit() => BeginCalls++;

        /// <inheritdoc/>
        public void EndInit() => EndCalls++;
    }
}
