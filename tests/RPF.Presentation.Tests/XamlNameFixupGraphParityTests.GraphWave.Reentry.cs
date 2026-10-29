// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks initialization while direct fixup assignment is executing user code.</summary>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>A nested completion cannot initialize the target of an active property assignment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantDirectFixupSetterCompletesBeforeTargetEndInit()
    {
        GraphWaveReentrantNode? child = null;
        var endCallsDuringAssignment = -1;
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            AfterBeginInitHandler = (_, args) =>
            {
                if (args.Instance is not GraphWaveReentrantNode instance)
                {
                    return;
                }

                child = instance;
            },
        });
        try
        {
            var rootType = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
            var childType = writer.SchemaContext.GetXamlType(typeof(GraphWaveReentrantNode));
            writer.WriteStartObject(rootType);
            writer.WriteStartMember(rootType.GetMember(nameof(DependencyNode.Value)));
            writer.WriteStartObject(childType);
            writer.WriteStartMember(childType.GetMember(nameof(GraphWaveReentrantNode.Value)));
            WriteCollectionReference(writer, "graphReentryTarget");
            writer.WriteEndMember();
            writer.WriteEndObject();
            writer.WriteEndMember();
            await Assert.That(child).IsNotNull();
            child!.OnSet = () =>
            {
                writer.WriteEndMember();
                writer.WriteStartMember(rootType.GetMember(nameof(DependencyNode.Probe)));
                writer.WriteStartObject(XamlLanguage.Object);
                writer.WriteEndObject();
                writer.WriteEndMember();
                endCallsDuringAssignment = child.EndCalls;
            };

            writer.WriteStartMember(rootType.GetMember(nameof(DependencyNode.Trigger)));
            WriteGraphWaveNode(writer, "graphReentryTarget", null);
            await Assert.That(endCallsDuringAssignment).IsEqualTo(0);
            await Assert.That(child.EndCalls).IsEqualTo(1);
            await Assert.That(child.EndedDuringAssignment).IsFalse();
            await Assert.That(child.Value).IsNotNull();
            writer.WriteEndObject();
            await Assert.That(child.EndCalls).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Composes a property assignment callback with initialization observations.</summary>
    public sealed class GraphWaveReentrantNode : ISupportInitialize
    {
        /// <summary>Whether the property setter is executing its callback.</summary>
        private bool _isAssigning;

        /// <summary>Gets or sets the callback run during a resolved property assignment.</summary>
        public Action? OnSet { get; set; }

        /// <summary>Gets or sets the reference whose setter reenters the writer.</summary>
        public object? Value
        {
            get;
            set
            {
                field = value;
                _isAssigning = true;
                try
                {
                    OnSet?.Invoke();
                }
                finally
                {
                    _isAssigning = false;
                }
            }
        }

        /// <summary>Gets the number of initialization completions.</summary>
        public int EndCalls { get; private set; }

        /// <summary>Gets a value indicating whether initialization ended inside the setter.</summary>
        public bool EndedDuringAssignment { get; private set; }

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit()
        {
            EndCalls++;
            EndedDuringAssignment |= _isAssigning;
        }
    }
}
