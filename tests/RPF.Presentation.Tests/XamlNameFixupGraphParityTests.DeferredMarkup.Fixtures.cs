// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Observations composed into deferred markup fixtures.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Writes the deferred extension without closing its owner.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="state">The observations.</param>
    private static void WriteDeferredMarkup(XamlObjectWriter writer, DeferredMarkupState state)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(DeferredMarkupExtension));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(DeferredMarkupExtension.State)));
        writer.WriteValue(state);
        writer.WriteEndMember();
        writer.WriteStartMember(type.GetMember(nameof(DeferredMarkupExtension.Input)));
        WriteCollectionReference(writer, RequestedName);
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>Retains observations without shared mutable state.</summary>
    public sealed class DeferredMarkupState
    {
        /// <summary>Gets the observed lifecycle order.</summary>
        public List<string> Events { get; } = [];

        /// <summary>Gets or sets the provided result.</summary>
        public object? Input { get; set; }

        /// <summary>Gets or sets the saved property target.</summary>
        public object? Target { get; set; }

        /// <summary>Gets or sets the saved member.</summary>
        public object? Member { get; set; }

        /// <summary>Gets or sets the saved root.</summary>
        public object? Root { get; set; }

        /// <summary>Gets or sets the saved namespace mapping.</summary>
        public string? Namespace { get; set; }

        /// <summary>Gets or sets the final fixup availability.</summary>
        public bool FixupsAvailable { get; set; }

        /// <summary>Gets or sets whether the receiver handles the assignment.</summary>
        public bool Handle { get; set; }
    }

    /// <summary>Provides its child only after the child's forward reference resolves.</summary>
    public sealed class DeferredMarkupExtension : MarkupExtension, ISupportInitialize
    {
        /// <summary>Gets or sets the observations.</summary>
        public DeferredMarkupState? State { get; set; }

        /// <summary>Gets or sets the unresolved child.</summary>
        public object? Input { get; set; }

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit() => State!.Events.Add("ExtensionEnd");

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var state = State!;
            state.Events.Add("ProvideValue");
            state.Input = Input;
            var target = (IProvideValueTarget)serviceProvider.GetService(typeof(IProvideValueTarget))!;
            state.Target = target.TargetObject;
            state.Member = target.TargetProperty;
            state.Root = ((IRootObjectProvider)serviceProvider.GetService(typeof(IRootObjectProvider))!).RootObject;
            state.Namespace = ((IXamlNamespaceResolver)serviceProvider.GetService(typeof(IXamlNamespaceResolver))!).GetNamespace(DeferredMarkupPrefix);
            state.FixupsAvailable = ((IXamlNameResolver)serviceProvider.GetService(typeof(IXamlNameResolver))!).IsFixupTokenAvailable;
            return Input!;
        }
    }

    /// <summary>Observes deferred receiver dispatch and parent initialization.</summary>
    [XamlSetMarkupExtension(nameof(ReceiveDeferredMarkup))]
    public sealed class DeferredMarkupRoot : ISupportInitialize
    {
        /// <summary>Gets or sets the observations.</summary>
        public DeferredMarkupState? State { get; set; }

        /// <summary>Gets or sets the provided value.</summary>
        public object? Value { get; set; }

        /// <summary>Handles the deferred assignment if requested.</summary>
        /// <param name="target">The saved receiver.</param>
        /// <param name="args">The deferred markup event.</param>
        public static void ReceiveDeferredMarkup(object target, XamlSetMarkupExtensionEventArgs args)
        {
            var root = (DeferredMarkupRoot)target;
            var state = root.State!;
            state.Events.Add("Receiver");
            if (!state.Handle)
            {
                return;
            }

            root.Value = ((DeferredMarkupExtension)args.MarkupExtension).Input;
            args.Handled = true;
        }

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit() => State!.Events.Add("ParentEnd");
    }
}
