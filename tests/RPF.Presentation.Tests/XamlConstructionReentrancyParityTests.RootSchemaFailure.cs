// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks supplied-root type validation against the pinned WPF writer.</summary>
/// <remarks>
/// Source-derived from XamlObjectWriter.WriteStartObject at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d; these are not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>A rejected actual root type throws before initialization despite CLR assignability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SuppliedRootRejectedBySchemaThrowsBeforeInitialization()
    {
        var root = new RootSchemaDerived();
        var schema = new RootSchemaContext(null);
        var declared = schema.GetXamlType(typeof(RootSchemaBase));
        var settings = new XamlObjectWriterSettings { RootObjectInstance = root };
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var exception = await Assert.That(() => writer.WriteStartObject(declared)).Throws<InvalidOperationException>();
            var expectedMessage = $"'{schema.GetType()}' blocked the use of type '{typeof(RootSchemaDerived)}' in XAML. " +
                $"If you want to load this type, change '{schema.GetType()}'.GetXamlType to return a non-null value for this type, " +
                "or pass a different value in the schemaContext parameter of the XamlObjectWriter constructor.";
            await Assert.That(exception!.Message).IsEqualTo(expectedMessage);
            await Assert.That(exception.InnerException).IsNull();
            await Assert.That(schema.ActualLookups).IsEqualTo(1);
            await Assert.That(settings.RootObjectInstance).IsSameReferenceAs(root);
            await Assert.That(root.BeginCount).IsEqualTo(0);
            await Assert.That(root.EndCount).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A custom schema can reject an otherwise CLR-compatible supplied root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SuppliedRootHonorsCustomSchemaRejectionBeforeInitialization()
    {
        var root = new RootSchemaDerived();
        var schema = new RootSchemaContext(false);
        var declared = schema.GetXamlType(typeof(RootSchemaBase));
        var settings = new XamlObjectWriterSettings { RootObjectInstance = root };
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await Assert.That(() => writer.WriteStartObject(declared)).Throws<XamlParseException>();
            await Assert.That(schema.AssignmentChecks).IsEqualTo(1);
            await Assert.That(schema.AssignmentTarget).IsSameReferenceAs(declared);
            await Assert.That(settings.RootObjectInstance).IsSameReferenceAs(root);
            await Assert.That(root.BeginCount).IsEqualTo(0);
            await Assert.That(root.EndCount).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A custom schema can accept a supplied root unrelated to the declared CLR type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SuppliedRootHonorsCustomSchemaAcceptanceForUnrelatedClrType()
    {
        var root = new RootSchemaDerived();
        var schema = new RootSchemaContext(true);
        var declared = schema.GetXamlType(typeof(RootSchemaUnrelated));
        var settings = new XamlObjectWriterSettings { RootObjectInstance = root };
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            writer.WriteStartObject(declared);
            await Assert.That(schema.AssignmentChecks).IsEqualTo(1);
            await Assert.That(schema.AssignmentTarget).IsSameReferenceAs(declared);
            await Assert.That(settings.RootObjectInstance).IsSameReferenceAs(root);
            await Assert.That(root.BeginCount).IsEqualTo(1);
            writer.WriteEndObject();
            await Assert.That(root.EndCount).IsEqualTo(1);
            await Assert.That(root.WasInitialized).IsTrue();
            await Assert.That(writer.Result).IsSameReferenceAs(root);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Tracks initialization callbacks on a supplied root.</summary>
    public class RootSchemaBase : ISupportInitialize
    {
        /// <summary>Gets the number of initialization starts.</summary>
        public int BeginCount { get; private set; }

        /// <summary>Gets the number of initialization completions.</summary>
        public int EndCount { get; private set; }

        /// <inheritdoc/>
        public void BeginInit() => BeginCount++;

        /// <inheritdoc/>
        public void EndInit() => EndCount++;
    }

    /// <summary>Provides the actual supplied root type selected by the custom schema.</summary>
    public sealed class RootSchemaDerived : RootSchemaBase
    {
        /// <summary>Gets whether initialization has started and completed once.</summary>
        public bool WasInitialized => BeginCount == 1 && EndCount == 1;
    }

    /// <summary>Provides a declared root type unrelated to the actual supplied root.</summary>
    public sealed class RootSchemaUnrelated
    {
        /// <summary>Gets a value identifying this unrelated type.</summary>
        public string Marker { get; } = "unrelated";
    }

    /// <summary>Controls schema resolution and assignability for the supplied root type.</summary>
    /// <param name="assignable">The custom assignability decision, or null to reject the type.</param>
    private sealed class RootSchemaContext(bool? assignable) : XamlSchemaContext
    {
        /// <summary>The cached custom type descriptor.</summary>
        private RootSchemaType? _actualType;

        /// <summary>Gets the number of actual root type lookups.</summary>
        public int ActualLookups { get; private set; }

        /// <summary>Gets the number of custom assignment checks.</summary>
        public int AssignmentChecks { get; private set; }

        /// <summary>Gets the last declared target passed to the assignment check.</summary>
        public XamlType? AssignmentTarget { get; private set; }

        /// <inheritdoc/>
        public override XamlType GetXamlType(Type type)
        {
            if (type != typeof(RootSchemaDerived))
            {
                return base.GetXamlType(type);
            }

            ActualLookups++;
            return assignable is null ? null! : (_actualType ??= new(this, assignable.Value));
        }

        /// <summary>Records a schema assignment check.</summary>
        /// <param name="target">The declared target type.</param>
        private void RecordAssignment(XamlType target)
        {
            AssignmentChecks++;
            AssignmentTarget = target;
        }

        /// <summary>Provides a test-controlled schema assignment result.</summary>
        /// <param name="schema">The owning test schema.</param>
        /// <param name="assignable">The result to return.</param>
        private sealed class RootSchemaType(RootSchemaContext schema, bool assignable)
            : XamlType(typeof(RootSchemaDerived), schema)
        {
            /// <inheritdoc/>
            public override bool CanAssignTo(XamlType xamlType)
            {
                schema.RecordAssignment(xamlType);
                return assignable;
            }
        }
    }
}
