// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks pinned WPF first-evaluation cycle diagnostics and independent graph progress.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The native diagnostic before its newline-separated extension list.</summary>
    private const string DeferredMarkupCycleMessage =
        "Cannot call MarkupExtension.ProvideValue because of a cyclical dependency. " +
        "Properties inside a MarkupExtension cannot reference objects that reference the result of the MarkupExtension. " +
        "The affected MarkupExtensions are:";

    /// <summary>The named ordinary owner participating in the cycle.</summary>
    private const string DeferredMarkupOwnerName = "deferredMarkupDiagnosticOwner";

    /// <summary>Cycle entries use saved extension locations and leave exception coordinates unset.</summary>
    /// <param name="line">The extension's saved ending line.</param>
    /// <param name="column">The extension's saved ending column.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, 0)]
    [Arguments(17, 0)]
    [Arguments(17, 4)]
    public async Task DeferredMarkupCycleDiagnosticUsesSavedExtensionLocation(int line, int column)
    {
        var state = new DeferredMarkupState();
        using var writer = new XamlObjectWriter(new());
        try
        {
            StartDeferredMarkupCycleOwner(writer);
            var owner = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
            writer.WriteStartMember(owner.GetMember(nameof(DependencyNode.Value)));
            WriteDeferredMarkupReference(writer, state, DeferredMarkupOwnerName, line, column);
            writer.WriteEndMember();
            writer.SetLineInfo(CallbackLine, CallbackColumn);
            var error = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            var identity = typeof(DeferredMarkupExtension).FullName;
            var entry = identity;
            if (line != 0)
            {
                entry = column == 0
                    ? $"'{identity}' Line number '{line}'."
                    : $"'{identity}' Line number '{line}' and line position '{column}'.";
            }

            await Assert.That(error!.Message).IsEqualTo(DeferredMarkupCycleMessage + Environment.NewLine + entry);
            await Assert.That(error.LineNumber).IsEqualTo(0);
            await Assert.That(error.LinePosition).IsEqualTo(0);
            await Assert.That(state.Events.Contains("ProvideValue")).IsFalse();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Independent eligible evaluations finish before an unrelated residual cycle is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredMarkupAcyclicSiblingRunsBeforeResidualCycleThrows()
    {
        var cyclic = new DeferredMarkupState();
        var ready = new DeferredMarkupState();
        var names = new NameScope();
        var root = new DependencyNode();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
        });
        try
        {
            StartDeferredMarkupCycleOwner(writer);
            var owner = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
            writer.WriteStartMember(owner.GetMember(nameof(DependencyNode.Value)));
            WriteDeferredMarkupReference(writer, cyclic, DeferredMarkupOwnerName, 0, 0);
            writer.WriteEndMember();
            writer.WriteStartMember(owner.GetMember(nameof(DependencyNode.Trigger)));
            WriteDeferredMarkupReference(writer, ready, RequestedName, 0, 0);
            writer.WriteEndMember();
            await Assert.That(ready.Events.Count).IsEqualTo(0);
            var expected = new object();
            names.RegisterName(RequestedName, expected);
            var error = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(string.Join(",", ready.Events)).IsEqualTo("ExtensionEnd,ProvideValue");
            await Assert.That(root.Trigger).IsSameReferenceAs(expected);
            await Assert.That(cyclic.Events.Contains("ProvideValue")).IsFalse();
            await Assert.That(error!.Message).IsEqualTo(DeferredMarkupCycleMessage + Environment.NewLine + typeof(DeferredMarkupExtension).FullName);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Starts the named ordinary owner for a first-evaluation cycle.</summary>
    /// <param name="writer">The active writer.</param>
    private static void StartDeferredMarkupCycleOwner(XamlObjectWriter writer)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(DependencyNode)));
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(DeferredMarkupOwnerName);
        writer.WriteEndMember();
    }

    /// <summary>Writes an extension with a referenced child and a saved closing location.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="state">The observations.</param>
    /// <param name="reference">The requested child registration.</param>
    /// <param name="line">The extension ending line.</param>
    /// <param name="column">The extension ending column.</param>
    private static void WriteDeferredMarkupReference(XamlObjectWriter writer, DeferredMarkupState state, string reference, int line, int column)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(DeferredMarkupExtension));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(DeferredMarkupExtension.State)));
        writer.WriteValue(state);
        writer.WriteEndMember();
        writer.WriteStartMember(type.GetMember(nameof(DeferredMarkupExtension.Input)));
        WriteCollectionReference(writer, reference);
        writer.WriteEndMember();
        writer.SetLineInfo(line, column);
        writer.WriteEndObject();
    }
}
