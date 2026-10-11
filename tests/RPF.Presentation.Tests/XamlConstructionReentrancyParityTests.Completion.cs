// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks completion callbacks and saved namespace scopes against pinned WPF source.</summary>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Completion publishes the live cleared instance, unless disposal removes the context first.</summary>
    /// <param name="afterHook">Whether the callback runs in AfterEndInit instead of EndInit.</param>
    /// <param name="dispose">Whether the callback disposes the writer after clearing it.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task CompletionClearPreservesCapturedCallbacksAndLiveResultOrdering(bool afterHook, bool dispose)
    {
        using var context = ConstructionContext.Create(false);
        ConfigureCompletionClear(context, afterHook, dispose);
        context.StartRoot();
        WriteLabel(context.Writer, context.RootType);
        await Assert.That(context.Writer.Result).IsEqualTo(AssignedLabel);
        await Assert.That(() => context.Writer.WriteEndObject()).Throws<NullReferenceException>();
        var root = await AssertClearedCompletionCallbacks(context, afterHook, dispose);
        await Assert.That(context.Writer.Result).IsEqualTo(dispose ? AssignedLabel : null);
        if (dispose)
        {
            await Assert.That(() => _ = context.Writer.ShouldProvideLineInfo).Throws<ObjectDisposedException>();
            await Assert.That(() => context.Writer.WriteEndObject()).Throws<ObjectDisposedException>();
            await Assert.That(context.Writer.Result).IsEqualTo(AssignedLabel);
            return;
        }

        await Assert.That(() => context.Writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        await Assert.That(() => context.Writer.WriteEndMember()).Throws<XamlObjectWriterException>();
        await Assert.That(context.Writer.Result).IsNull();
        await Assert.That(context.AfterEnd.Count).IsEqualTo(1);
        context.OnBeginRoot = null;
        context.OnAfterEndRoot = null;
        context.Writer.WriteStartObject(context.RootType);
        context.Writer.WriteEndObject();
        await Assert.That(context.Roots.Count).IsEqualTo(BothConstructedRoots);
        await Assert.That(context.ConstructionCount).IsEqualTo(BothConstructedRoots);
        var recovered = context.Roots[^1];
        await Assert.That(recovered).IsNotSameReferenceAs(root);
        await Assert.That(context.Writer.Result).IsSameReferenceAs(recovered);
        await Assert.That(recovered.ConnectionTarget).IsNull();
        await Assert.That(context.AfterEnd.Count).IsEqualTo(BothConstructedRoots);
        await Assert.That(context.AfterEnd[^1]).IsSameReferenceAs(recovered);
    }

    /// <summary>Saved child writers retain inherited namespace prefixes through Clear and completed-root pop.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SavedFactoryChildRetainsInheritedPrefixThroughClearAndRootPop()
    {
        const string prefix = "p";
        const string inheritedNamespace = "urn:construction-saved-prefix";
        using var parent = new XamlObjectWriter(new());
        parent.WriteNamespace(new(inheritedNamespace, prefix));
        var parentServices = WriteCapturedServicesRoot(parent);
        using var child = parentServices.Factory.GetXamlObjectWriter(new());
        child.Clear();
        var first = WriteCapturedServicesRoot(child);
        await Assert.That(first.Resolver.GetNamespace(prefix)).IsEqualTo(inheritedNamespace);
        child.Clear();
        await Assert.That(first.Resolver.GetNamespace(prefix)).IsEqualTo(inheritedNamespace);
        var second = WriteCapturedServicesRoot(child);
        await Assert.That(second.Resolver.GetNamespace(prefix)).IsEqualTo(inheritedNamespace);
        await Assert.That(second).IsNotSameReferenceAs(first);
        child.Clear();
        await Assert.That(second.Resolver.GetNamespace(prefix)).IsEqualTo(inheritedNamespace);
    }

    /// <summary>Configures one completion callback to clear or clear and dispose its writer.</summary>
    /// <param name="context">The construction scenario.</param>
    /// <param name="afterHook">Whether to clear from the writer hook instead of object initialization.</param>
    /// <param name="dispose">Whether disposal follows the clear.</param>
    private static void ConfigureCompletionClear(ConstructionContext context, bool afterHook, bool dispose)
    {
        if (afterHook)
        {
            context.OnAfterEndRoot = _ => context.ClearForCompletion(dispose);
            return;
        }

        context.OnBeginRoot = root => root.OnEnd = () => context.ClearForCompletion(dispose);
    }

    /// <summary>Checks the original instance's callback identities after live completion scope replacement.</summary>
    /// <param name="context">The construction scenario.</param>
    /// <param name="afterHook">Whether AfterEndInit invoked the reentry callback.</param>
    /// <param name="dispose">Whether the callback disposed the writer.</param>
    /// <returns>The original completed object.</returns>
    private static async Task<ConstructionRoot> AssertClearedCompletionCallbacks(ConstructionContext context, bool afterHook, bool dispose)
    {
        await Assert.That(context.Roots.Count).IsEqualTo(1);
        await Assert.That(context.ConstructionCount).IsEqualTo(1);
        var root = context.Roots[0];
        await Assert.That(context.AfterBegin.Count).IsEqualTo(1);
        await Assert.That(context.Before.Count).IsEqualTo(1);
        await Assert.That(context.After.Count).IsEqualTo(1);
        await Assert.That(context.AfterBegin[0]).IsSameReferenceAs(root);
        await Assert.That(context.Before[0]).IsSameReferenceAs(root);
        await Assert.That(context.After[0]).IsSameReferenceAs(root);
        var hasAfterEnd = !dispose || afterHook;
        await Assert.That(context.AfterEnd.Count).IsEqualTo(hasAfterEnd ? 1 : 0);
        if (hasAfterEnd)
        {
            await Assert.That(context.AfterEnd[0]).IsSameReferenceAs(root);
        }

        var afterEnd = hasAfterEnd ? ",AfterEndInit" : string.Empty;
        await Assert.That(string.Join(",", root.Events)).IsEqualTo($"{ConstructorPrefix}BeginInit,Connect,AfterBeginInit,BeforeProperties,Label,AfterProperties,EndInit{afterEnd}");
        return root;
    }

    /// <summary>Completes a root whose payload captures both saved writer and namespace services.</summary>
    /// <param name="writer">The writer supplying the live service context.</param>
    /// <returns>The captured services after the root has popped.</returns>
    private static CapturedWriterServices WriteCapturedServicesRoot(XamlObjectWriter writer)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(ConstructionRoot));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(ConstructionRoot.Payload)));
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(CaptureWriterServicesExtension)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        return (CapturedWriterServices)((ConstructionRoot)writer.Result).Payload!;
    }
}
