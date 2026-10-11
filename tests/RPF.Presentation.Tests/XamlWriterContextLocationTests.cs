// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies source coordinates used by XAML writer lifecycle callbacks.</summary>
public sealed class XamlWriterContextLocationTests
{
    /// <summary>The callback count in each fixture.</summary>
    private const int CallbackCount = 2;

    /// <summary>The initialized constructor child value.</summary>
    private const string ChildLabel = "constructor child";

    /// <summary>The parent start line in the constructor argument fixture.</summary>
    private const int ParentLineNumber = 10;

    /// <summary>The parent start position in the constructor argument fixture.</summary>
    private const int ParentLinePosition = 2;

    /// <summary>The child start line in the constructor argument fixture.</summary>
    private const int ChildLineNumber = 20;

    /// <summary>The child start position in the constructor argument fixture.</summary>
    private const int ChildLinePosition = 7;

    /// <summary>Checks that nested constructor callbacks use the most recent object start location.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedConstructorCallbacksUseChildStartLocation()
    {
        List<XamlObjectEventArgs> beginArgs = [];
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings
        {
            AfterBeginInitHandler = (_, args) => beginArgs.Add(args),
        });

        var parentType = schema.GetXamlType(typeof(ConstructorParent));
        var childType = schema.GetXamlType(typeof(ConstructorChild));
        writer.SetLineInfo(ParentLineNumber, ParentLinePosition);
        writer.WriteStartObject(parentType);
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.SetLineInfo(ChildLineNumber, ChildLinePosition);
        writer.WriteStartObject(childType);
        writer.WriteStartMember(childType.GetMember(nameof(ConstructorChild.Label)));
        writer.WriteValue(ChildLabel);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();

        await Assert.That(beginArgs.Count).IsEqualTo(CallbackCount);
        var childArgs = beginArgs[0];
        var parentArgs = beginArgs[1];
        var child = childArgs.Instance as ConstructorChild ?? throw new InvalidOperationException("The first callback did not contain the constructor child.");
        var parent = parentArgs.Instance as ConstructorParent ?? throw new InvalidOperationException("The second callback did not contain the constructor parent.");
        await Assert.That(child.Label).IsEqualTo(ChildLabel);
        await Assert.That(parent.Child).IsSameReferenceAs(child);
        await Assert.That(childArgs.ElementLineNumber).IsEqualTo(ChildLineNumber);
        await Assert.That(childArgs.ElementLinePosition).IsEqualTo(ChildLinePosition);
        await Assert.That(parentArgs.ElementLineNumber).IsEqualTo(ChildLineNumber);
        await Assert.That(parentArgs.ElementLinePosition).IsEqualTo(ChildLinePosition);
        await Assert.That(parentArgs.ElementLineNumber).IsNotEqualTo(ParentLineNumber);
        await Assert.That(parentArgs.ElementLinePosition).IsNotEqualTo(ParentLinePosition);
    }

    /// <summary>Checks that the last object-start location survives callback value mismatch and writer clearing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LastObjectStartLocationSurvivesMismatchedValueAndClear()
    {
        List<XamlObjectEventArgs> beginArgs = [];
        var settings = new XamlObjectWriterSettings { AfterBeginInitHandler = (_, args) => beginArgs.Add(args) };
        using var writer = new HookableObjectWriter(new(), settings);

        writer.SetLineInfo(ParentLineNumber, ParentLinePosition);
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(Button)));
        writer.SetLineInfo(ChildLineNumber, ChildLinePosition);
        writer.RaiseAfterBeginInit(new());
        writer.Clear();
        writer.RaiseAfterBeginInit(new());

        await Assert.That(beginArgs.Count).IsEqualTo(CallbackCount);
        foreach (var args in beginArgs)
        {
            await Assert.That(args.ElementLineNumber).IsEqualTo(ParentLineNumber);
            await Assert.That(args.ElementLinePosition).IsEqualTo(ParentLinePosition);
        }
    }

    /// <summary>Provides a meaningful constructor argument for the writer fixture.</summary>
    public sealed class ConstructorParent
    {
        /// <summary>Initializes a new instance of the <see cref="ConstructorParent"/> class.</summary>
        /// <param name="child">The child supplied as a XAML constructor argument.</param>
        public ConstructorParent(ConstructorChild child) => Child = child;

        /// <summary>Gets the child supplied to the constructor.</summary>
        public ConstructorChild Child { get; }
    }

    /// <summary>Provides a default-constructible child for the writer fixture.</summary>
    public sealed class ConstructorChild
    {
        /// <summary>Gets or sets a label that confirms the child was populated.</summary>
        public string Label { get; set; } = string.Empty;
    }

    /// <summary>Exposes the protected begin-initialization hook to the test.</summary>
    private sealed class HookableObjectWriter : XamlObjectWriter
    {
        /// <summary>Initializes a new instance of the <see cref="HookableObjectWriter"/> class.</summary>
        /// <param name="schemaContext">The schema context.</param>
        /// <param name="settings">The writer settings.</param>
        internal HookableObjectWriter(XamlSchemaContext schemaContext, XamlObjectWriterSettings settings)
            : base(schemaContext, settings)
        {
        }

        /// <summary>Invokes the begin-initialization hook for the supplied object.</summary>
        /// <param name="value">The object passed to the callback.</param>
        internal void RaiseAfterBeginInit(object value) => OnAfterBeginInit(value);
    }
}
