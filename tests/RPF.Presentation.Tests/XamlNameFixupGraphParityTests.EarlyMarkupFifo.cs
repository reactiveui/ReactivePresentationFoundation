// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks early first-run markup scheduling against the pinned WPF source.</summary>
/// <remarks>
/// In dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
/// XamlObjectWriter.TriggerNameResolution completes a deferred extension's input and
/// enqueues its MarkupExtensionFirstRun token behind already queued direct fixups.
/// These expectations derive from source and are not a native runtime receipt.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A ready sibling setter runs between extension initialization and first evaluation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EarlyDeferredMarkupFirstRunFollowsQueuedSiblingSetter()
    {
        var state = new DeferredMarkupState();
        var root = new EarlyMarkupFifoRoot { State = state };
        var names = new NameScope();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            RootObjectInstance = root,
            ExternalNameScope = names,
            RegisterNamesOnExternalNamescope = true,
        });
        try
        {
            writer.WriteNamespace(new(DeferredMarkupNamespace, DeferredMarkupPrefix));
            var type = writer.SchemaContext.GetXamlType(typeof(EarlyMarkupFifoRoot));
            writer.WriteStartObject(type);
            writer.WriteStartMember(type.GetMember(nameof(EarlyMarkupFifoRoot.Value)));
            WriteDeferredMarkup(writer, state);
            writer.WriteEndMember();
            writer.WriteStartMember(type.GetMember(nameof(EarlyMarkupFifoRoot.Sibling)));
            WriteCollectionReference(writer, RequestedName);
            writer.WriteEndMember();
            await Assert.That(state.Events.Count).IsEqualTo(0);
            await Assert.That(root.Value).IsNull();
            await Assert.That(root.Sibling).IsNull();

            writer.WriteStartMember(type.GetMember(nameof(EarlyMarkupFifoRoot.Trigger)));
            writer.WriteStartObject(XamlLanguage.Object);
            writer.WriteStartMember(XamlLanguage.Name);
            writer.WriteValue(RequestedName);
            writer.WriteEndMember();
            var expected = names.FindName(RequestedName);
            writer.WriteEndObject();

            // The trigger drains the early queue while the root is still open.
            await Assert.That(expected).IsNotNull();
            await Assert.That(string.Join(",", state.Events)).IsEqualTo("ExtensionEnd,SiblingSetter,ProvideValue");
            await Assert.That(root.Value).IsSameReferenceAs(expected);
            await Assert.That(root.Sibling).IsSameReferenceAs(expected);
            await Assert.That(state.Input).IsSameReferenceAs(expected);
            await Assert.That(state.Target).IsSameReferenceAs(root);
            await Assert.That(state.Root).IsSameReferenceAs(root);

            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(root.Trigger).IsSameReferenceAs(expected);
            await Assert.That(writer.Result).IsSameReferenceAs(root);
            await Assert.That(string.Join(",", state.Events)).IsEqualTo("ExtensionEnd,SiblingSetter,ProvideValue,ParentEnd");
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Composes shared extension observations with a direct-reference setter.</summary>
    public sealed class EarlyMarkupFifoRoot : ISupportInitialize
    {
        /// <summary>Gets or sets the lifecycle observations.</summary>
        public DeferredMarkupState? State { get; set; }

        /// <summary>Gets or sets the deferred markup result.</summary>
        public object? Value { get; set; }

        /// <summary>Gets or sets the sibling reference and records its assignment.</summary>
        public object? Sibling
        {
            get => field;
            set
            {
                field = value;
                State!.Events.Add("SiblingSetter");
            }
        }

        /// <summary>Gets or sets the later named object that drains the early queue.</summary>
        public object? Trigger { get; set; }

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit() => State!.Events.Add("ParentEnd");
    }
}
