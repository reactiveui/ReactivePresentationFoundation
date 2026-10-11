// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks live scopes after markup receivers reenter the writer.</summary>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The original extension and the extension opened during its completion callback.</summary>
    private const int BothReceiverExtensions = 2;

    /// <summary>A handled receiver leaves the live scope untouched after clearing or replacing its parent.</summary>
    /// <param name="replacement">Whether the receiver constructs a replacement root before returning.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HandledMarkupReceiverPreservesLiveScopeAfterClear(bool replacement)
    {
        using var context = ConstructionContext.Create(false);
        var observed = ConfigureHandledMarkupReceiver(context, replacement);
        context.StartRoot();
        var payload = context.RootType.GetMember(nameof(ConstructionRoot.Payload));
        context.Writer.WriteStartMember(payload);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var original = context.Roots[0];
        context.Writer.WriteStartObject(context.Writer.SchemaContext.GetXamlType(typeof(ReceiverProbeExtension)));
        if (replacement)
        {
            context.Writer.WriteEndObject();
        }
        else
        {
            await Assert.That(() => context.Writer.WriteEndObject()).Throws<NullReferenceException>();
        }

        await Assert.That(observed.Calls).IsEqualTo(1);
        await Assert.That(observed.Sender).IsSameReferenceAs(original);
        await Assert.That(observed.Args!.Member).IsSameReferenceAs(payload);
        await Assert.That(observed.Args.Handled).IsTrue();
        var extension = (ReceiverProbeExtension)observed.Args.MarkupExtension;
        await Assert.That(extension.ProvideCount).IsEqualTo(0);
        await Assert.That(original.Payload).IsNull();
        await Assert.That(context.After.Count).IsEqualTo(0);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(0);
        if (replacement)
        {
            await Assert.That(context.Roots.Count).IsEqualTo(BothConstructedRoots);
            var live = context.Roots[^1];
            await Assert.That(context.Writer.Result).IsSameReferenceAs(live);
            await Assert.That(live.Label).IsEqualTo(AssignedLabel);
            await Assert.That(live.ConnectionTarget).IsNull();
            return;
        }

        await Assert.That(context.Writer.Result).IsNull();
        await Assert.That(() => context.Writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        await Assert.That(() => context.Writer.WriteEndMember()).Throws<XamlObjectWriterException>();
        context.OnMarkupReceiver = null;
        context.Writer.WriteStartObject(context.RootType);
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(BothConstructedRoots);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(context.Roots[^1]);
        await Assert.That(context.Roots[^1]).IsNotSameReferenceAs(original);
    }

    /// <summary>An unhandled receiver changes the parent observed by the extension's live target service.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnhandledMarkupReceiverProvideValueObservesReplacementParent()
    {
        using var context = ConstructionContext.Create(false);
        MarkupReceiverObservation observed = new();
        context.OnMarkupReceiver = (sender, args) =>
        {
            observed.Calls++;
            observed.Sender = sender;
            observed.Args = args;
            context.Writer.Clear();
            context.Writer.WriteStartObject(context.RootType);
            context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Payload)));
            context.Writer.WriteStartObject(context.Writer.SchemaContext.GetXamlType(typeof(object)));
        };
        context.StartRoot();
        var payload = context.RootType.GetMember(nameof(ConstructionRoot.Payload));
        context.Writer.WriteStartMember(payload);
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var original = context.Roots[0];
        context.Writer.WriteStartObject(context.Writer.SchemaContext.GetXamlType(typeof(ReceiverProbeExtension)));
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(BothConstructedRoots);
        var liveParent = context.Roots[^1];
        var extension = (ReceiverProbeExtension)observed.Args!.MarkupExtension;
        await Assert.That(observed.Calls).IsEqualTo(1);
        await Assert.That(observed.Sender).IsSameReferenceAs(original);
        await Assert.That(observed.Args.Handled).IsFalse();
        await Assert.That(extension.ProvideCount).IsEqualTo(1);
        await Assert.That(extension.ObservedTargetObject).IsSameReferenceAs(liveParent);
        await Assert.That(extension.ObservedTargetProperty).IsSameReferenceAs(payload.UnderlyingMember);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(extension.ReturnedValue);
        await Assert.That(liveParent.Payload).IsSameReferenceAs(extension.ReturnedValue);
        await Assert.That(original.Payload).IsNull();
        await Assert.That(context.After.Count).IsEqualTo(0);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(0);
        context.Writer.WriteEndMember();
        context.Writer.WriteEndObject();
        await Assert.That(context.Writer.Result).IsSameReferenceAs(liveParent);
        await Assert.That(context.After.Count).IsEqualTo(1);
        await Assert.That(context.AfterEnd.Count).IsEqualTo(1);
        await Assert.That(context.After[0]).IsSameReferenceAs(liveParent);
        await Assert.That(context.AfterEnd[0]).IsSameReferenceAs(liveParent);
    }

    /// <summary>Extension completion selects the replacement parent's handler and current extension.</summary>
    /// <param name="afterHook">Whether the replacement scope opens in AfterEndInit instead of EndInit.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExtensionCompletionReceiverUsesCurrentParentMemberAndInstance(bool afterHook)
    {
        using var context = ConstructionContext.Create(false);
        MarkupReceiverObservation observed = new();
        var originalHandlerCalls = 0;
        context.OnMarkupReceiver = (_, args) =>
        {
            originalHandlerCalls++;
            args.Handled = true;
        };
        context.OnAlternateMarkupReceiver = (sender, args) =>
        {
            observed.Calls++;
            observed.Sender = sender;
            observed.Args = args;
            args.Handled = true;
        };
        var extensions = ConfigureExtensionCompletionSwitch(context, afterHook);
        context.StartRoot();
        context.Writer.WriteStartMember(context.RootType.GetMember(nameof(ConstructionRoot.Payload)));
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        var originalParent = context.Roots[0];
        context.Writer.WriteStartObject(context.Writer.SchemaContext.GetXamlType(typeof(ReceiverProbeExtension)));
        context.Writer.WriteEndObject();
        await Assert.That(extensions.Count).IsEqualTo(BothReceiverExtensions);
        await Assert.That(originalHandlerCalls).IsEqualTo(0);
        await Assert.That(observed.Calls).IsEqualTo(1);
        await Assert.That(observed.Sender).IsTypeOf<AlternateReceiverRoot>();
        var parent = (AlternateReceiverRoot)observed.Sender!;
        var member = context.Writer.SchemaContext.GetXamlType(typeof(AlternateReceiverRoot)).GetMember(nameof(AlternateReceiverRoot.Value));
        await Assert.That(observed.Args!.Member).IsSameReferenceAs(member);
        await Assert.That(observed.Args.MarkupExtension).IsSameReferenceAs(extensions[1]);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(extensions[1]);
        await Assert.That(extensions[0].EndCount).IsEqualTo(1);
        await Assert.That(extensions[1].EndCount).IsEqualTo(0);
        await Assert.That(extensions[0].ProvideCount).IsEqualTo(0);
        await Assert.That(extensions[1].ProvideCount).IsEqualTo(0);
        await Assert.That(originalParent.Payload).IsNull();
        await Assert.That(parent.Value).IsNull();
        await Assert.That(parent.BeginCount).IsEqualTo(1);
        await Assert.That(parent.EndCount).IsEqualTo(0);
        context.Writer.WriteEndMember();
        context.Writer.WriteEndObject();
        await Assert.That(context.Writer.Result).IsSameReferenceAs(parent);
        await Assert.That(parent.EndCount).IsEqualTo(1);
        await Assert.That(extensions[1].EndCount).IsEqualTo(0);
    }

    /// <summary>Opens the alternate receiver scope during the original extension's completion.</summary>
    /// <param name="context">The writer containing the original extension.</param>
    /// <param name="afterHook">Whether to switch during the after-end writer hook.</param>
    /// <returns>The extensions observed before initialization completion.</returns>
    private static List<ReceiverProbeExtension> ConfigureExtensionCompletionSwitch(ConstructionContext context, bool afterHook)
    {
        List<ReceiverProbeExtension> extensions = [];
        context.OnBeginExtension = extension =>
        {
            extensions.Add(extension);
            if (afterHook || extensions.Count != 1)
            {
                return;
            }

            extension.OnEnd = () => OpenAlternateReceiverScope(context);
        };
        context.OnAfterEndExtension = extension =>
        {
            if (!afterHook || !ReferenceEquals(extension, extensions[0]))
            {
                return;
            }

            OpenAlternateReceiverScope(context);
        };
        return extensions;
    }

    /// <summary>Leaves an initialized replacement extension active under a distinct parent and member.</summary>
    /// <param name="context">The writer whose extension callback changes scopes.</param>
    private static void OpenAlternateReceiverScope(ConstructionContext context)
    {
        var type = context.Writer.SchemaContext.GetXamlType(typeof(AlternateReceiverRoot));
        context.Writer.Clear();
        context.Writer.WriteStartObject(type);
        context.Writer.WriteStartMember(type.GetMember(nameof(AlternateReceiverRoot.Value)));
        context.Writer.WriteStartObject(context.Writer.SchemaContext.GetXamlType(typeof(ReceiverProbeExtension)));
        context.Writer.WriteStartMember(XamlLanguage.Name);
        context.Writer.WriteEndMember();
    }

    /// <summary>Configures a receiver that handles the extension before changing the live writer scope.</summary>
    /// <param name="context">The writer scenario containing the receiving parent.</param>
    /// <param name="replacement">Whether the callback creates a replacement root.</param>
    /// <returns>The original handler arguments and sender.</returns>
    private static MarkupReceiverObservation ConfigureHandledMarkupReceiver(ConstructionContext context, bool replacement)
    {
        MarkupReceiverObservation observed = new();
        context.OnMarkupReceiver = (sender, args) =>
        {
            observed.Calls++;
            observed.Sender = sender;
            observed.Args = args;
            args.Handled = true;
            context.Writer.Clear();
            if (!replacement)
            {
                return;
            }

            context.Writer.WriteStartObject(context.RootType);
            WriteLabel(context.Writer, context.RootType);
        };
        return observed;
    }
}
