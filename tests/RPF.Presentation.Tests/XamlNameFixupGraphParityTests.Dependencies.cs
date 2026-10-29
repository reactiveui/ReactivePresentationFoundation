// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Source-derived ordinary-object dependency checks, without native runtime receipts.</summary>
/// <remarks>Pinned WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d:
/// WriteEndObject, ICheckIfInitialized.IsFullyInitialized, CompleteDeferredInitialization.</remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Pending descendants defer every ancestor's initialization.</summary>
    /// <param name="depth">The number of nested objects below the root.</param>
    /// <param name="resolve">Whether to register the missing external name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(1, true)]
    [Arguments(2, true)]
    [Arguments(1, false)]
    [Arguments(2, false)]
    public async Task OrdinaryDescendantReferencesDeferAncestorInitialization(int depth, bool resolve)
    {
        var names = new NameScope();
        var nodes = new List<DependencyNode>();
        var completed = new List<DependencyNode>();
        var capture = new DependencyResolverCapture();
        using var writer = CreateDependencyWriter(names, nodes, completed);
        try
        {
            WritePendingDependencyChain(writer, depth, capture);

            await Assert.That(nodes.Count).IsEqualTo(depth + 1);
            await Assert.That(completed.Count).IsEqualTo(0);
            foreach (var node in nodes)
            {
                await Assert.That(node.EndCalls).IsEqualTo(0);
            }

            var leaf = nodes[^1];
            var resolvedLeaf = capture.Resolver!.Resolve("pendingDependencyLeaf", out var fullyInitialized);
            await Assert.That(resolvedLeaf).IsNull();
            await Assert.That(fullyInitialized).IsFalse();
            if (!resolve)
            {
                await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
                await Assert.That(completed.Count).IsEqualTo(0);
                foreach (var node in nodes)
                {
                    await Assert.That(node.EndCalls).IsEqualTo(0);
                }

                return;
            }

            var target = new object();
            names.RegisterName(RequestedName, target);
            writer.WriteEndObject();
            await Assert.That(leaf.Value).IsSameReferenceAs(target);
            await Assert.That(completed.Count).IsEqualTo(nodes.Count);
            for (var index = 0; index < nodes.Count; index++)
            {
                await Assert.That(completed[index]).IsSameReferenceAs(nodes[^(index + 1)]);
                await Assert.That(nodes[index].EndCalls).IsEqualTo(1);
            }
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a writer observing object creation and completion order.</summary>
    /// <param name="names">The external name scope.</param>
    /// <param name="nodes">The created objects.</param>
    /// <param name="completed">The initialization completion order.</param>
    /// <returns>The observation writer.</returns>
    private static XamlObjectWriter CreateDependencyWriter(NameScope names, List<DependencyNode> nodes, List<DependencyNode> completed)
    {
        return new(new(), new XamlObjectWriterSettings
        {
            ExternalNameScope = names,
            AfterBeginInitHandler = (_, args) =>
            {
                if (args.Instance is not DependencyNode node)
                {
                    return;
                }

                nodes.Add(node);
            },
            AfterEndInitHandler = (_, args) =>
            {
                if (args.Instance is not DependencyNode node)
                {
                    return;
                }

                completed.Add(node);
            },
        });
    }

    /// <summary>Writes and pops the pending descendants while retaining the live root.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="depth">The number of descendants.</param>
    /// <param name="capture">The leaf's retained resolver holder.</param>
    private static void WritePendingDependencyChain(XamlObjectWriter writer, int depth, DependencyResolverCapture capture)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
        writer.WriteStartObject(type);
        for (var index = 0; index < depth; index++)
        {
            writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
            writer.WriteStartObject(type);
        }

        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue("pendingDependencyLeaf");
        writer.WriteEndMember();
        writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Probe)));
        var extension = writer.SchemaContext.GetXamlType(typeof(DependencyResolverExtension));
        writer.WriteStartObject(extension);
        writer.WriteStartMember(extension.GetMember(nameof(DependencyResolverExtension.Capture)));
        writer.WriteValue(capture);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteStartMember(type.GetMember(nameof(DependencyNode.Value)));
        WriteCollectionReference(writer, RequestedName);
        writer.WriteEndMember();
        for (var index = 0; index < depth; index++)
        {
            writer.WriteEndObject();
            writer.WriteEndMember();
        }
    }

    /// <summary>Composes initialization observation with a pending object property.</summary>
    public sealed class DependencyNode : ISupportInitialize
    {
        /// <summary>Gets or sets the descendant or resolved reference.</summary>
        public object? Value { get; set; }

        /// <summary>Gets or sets the capture extension result.</summary>
        public object? Probe { get; set; }

        /// <summary>Gets or sets the object triggering deferred completion.</summary>
        public object? Trigger { get; set; }

        /// <summary>Gets or sets the initialization reentry callback.</summary>
        public Action? OnEnd { get; set; }

        /// <summary>Gets the number of initialization completions.</summary>
        public int EndCalls { get; private set; }

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit()
        {
            EndCalls++;
            OnEnd?.Invoke();
        }
    }

    /// <summary>Retains the resolver supplied on the live leaf.</summary>
    public sealed class DependencyResolverCapture
    {
        /// <summary>Gets or sets the retained resolver.</summary>
        public IXamlNameResolver? Resolver { get; set; }
    }

    /// <summary>Captures a resolver without introducing another dependency.</summary>
    public sealed class DependencyResolverExtension : MarkupExtension
    {
        /// <summary>Gets or sets the test-owned capture.</summary>
        public DependencyResolverCapture? Capture { get; set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            Capture!.Resolver = (IXamlNameResolver)serviceProvider.GetService(typeof(IXamlNameResolver))!;
            return Capture;
        }
    }
}
