// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Windows;

namespace RPF.Baml.Tests;

/// <summary>Verifies that component hydration establishes an explicit root namescope.</summary>
public sealed class NameScopeHydrationTests
{
    /// <summary>The synthetic BAML VersionCount value.</summary>
    private const int VersionCount = 3;

    /// <summary>The synthetic BAML VersionMinor value.</summary>
    private const ushort VersionMinor = 96;

    /// <summary>The synthetic BAML ElementEndRecord value.</summary>
    private const byte ElementEndRecord = 4;

    /// <summary>The synthetic BAML DocumentEndRecord value.</summary>
    private const byte DocumentEndRecord = 2;

    /// <summary>The synthetic BAML ElementStartRecord value.</summary>
    private const byte ElementStartRecord = 3;

    /// <summary>The synthetic BAML TypeInfoRecord value.</summary>
    private const byte TypeInfoRecord = 29;

    /// <summary>The synthetic BAML NameRecord value.</summary>
    private const byte NameRecord = 25;

    /// <summary>The name assigned to the existing root by the test document.</summary>
    private const string RootName = "HydratedRoot";

    /// <summary>The name assigned to the document's realized child.</summary>
    private const string ChildName = "HydratedChild";

    /// <summary>Attaches the scope before registering either the root or its child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachesRootScopeBeforeRegisteringNames()
    {
        var root = new UserControl();
        await Assert.That(NameScope.GetNameScope(root)).IsNull();
        await using var stream = CreateDocument(includeChild: true);
        new BamlComponentLoader().Load(root, stream);

        var scope = NameScope.GetNameScope(root);
        await Assert.That(scope).IsNotNull();
        await Assert.That(ReferenceEquals(scope.FindName(RootName), root)).IsTrue();
        await Assert.That(ReferenceEquals(scope.FindName(ChildName), root.Content)).IsTrue();
        await Assert.That(ReferenceEquals(root.FindName(ChildName), root.Content)).IsTrue();
    }

    /// <summary>Retains existing registrations when loading into a scope-owning root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesExistingAttachedScope()
    {
        var root = new UserControl();
        var existing = new NameScope();
        var retained = new object();
        existing.RegisterName("Retained", retained);
        NameScope.SetNameScope(root, existing);
        await using var stream = CreateDocument(includeChild: true);
        new BamlComponentLoader().Load(root, stream);

        await Assert.That(ReferenceEquals(NameScope.GetNameScope(root), existing)).IsTrue();
        await Assert.That(ReferenceEquals(existing.FindName("Retained"), retained)).IsTrue();
        await Assert.That(ReferenceEquals(existing.FindName(RootName), root)).IsTrue();
        await Assert.That(ReferenceEquals(existing.FindName(ChildName), root.Content)).IsTrue();
    }

    /// <summary>Uses intrinsic scope precedence without overwriting an attached scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesIntrinsicScopePrecedence()
    {
        var root = new IntrinsicScopeRoot();
        var attached = new NameScope();
        NameScope.SetNameScope(root, attached);
        await using var stream = CreateDocument(includeChild: true);
        new BamlComponentLoader().Load(root, stream);

        await Assert.That(ReferenceEquals(NameScope.GetNameScope(root), attached)).IsTrue();
        await Assert.That(ReferenceEquals(root.Scope.FindName(RootName), root)).IsTrue();
        await Assert.That(ReferenceEquals(root.Scope.FindName(ChildName), root.Content)).IsTrue();
        await Assert.That(attached.FindName(RootName)).IsNull();
        await Assert.That(attached.FindName(ChildName)).IsNull();
    }

    /// <summary>Supports a nonvisual framework root with the same explicit scope contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachesScopeToFrameworkContentRoot()
    {
        var root = new FrameworkContentElement();
        await using var stream = CreateDocument(includeChild: false);
        new BamlComponentLoader().Load(root, stream);

        await Assert.That(NameScope.GetNameScope(root)).IsNotNull();
        await Assert.That(ReferenceEquals(root.FindName(RootName), root)).IsTrue();
    }

    /// <summary>Writes a bounded synthetic BAML document with explicit name records.</summary>
    /// <param name="includeChild">Whether a named TextBlock is added to the root.</param>
    /// <returns>The document positioned at its signature.</returns>
    private static MemoryStream CreateDocument(bool includeChild)
    {
        var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            var signature = Encoding.Unicode.GetBytes("MSBAML");
            writer.Write(signature.Length);
            writer.Write(signature);
            for (var index = 0; index < VersionCount; index++)
            {
                writer.Write((ushort)0);
                writer.Write(VersionMinor);
            }

            WriteType(writer);
            WriteElement(writer, 0);
            WriteName(writer, RootName);
            if (includeChild)
            {
                WriteElement(writer, 1);
                WriteName(writer, ChildName);
                writer.Write(ElementEndRecord);
            }

            writer.Write(ElementEndRecord);
            writer.Write(DocumentEndRecord);
        }

        stream.Position = 0;
        return stream;
    }

    /// <summary>Writes a short metadata record for the realized child type.</summary>
    /// <param name="writer">The document writer.</param>
    private static void WriteType(BinaryWriter writer)
    {
        const string typeName = "System.Windows.Controls.TextBlock";
        writer.Write(TypeInfoRecord);
        writer.Write7BitEncodedInt(sizeof(short) + sizeof(short) + 1 + typeName.Length + 1);
        writer.Write((short)1);
        writer.Write((short)0);
        writer.Write(typeName);
    }

    /// <summary>Writes an element-start record.</summary>
    /// <param name="writer">The document writer.</param>
    /// <param name="typeId">The type identifier.</param>
    private static void WriteElement(BinaryWriter writer, short typeId)
    {
        writer.Write(ElementStartRecord);
        writer.Write(typeId);
        writer.Write((byte)0);
    }

    /// <summary>Writes a definition-attribute name record.</summary>
    /// <param name="writer">The document writer.</param>
    /// <param name="name">The ASCII name to register.</param>
    private static void WriteName(BinaryWriter writer, string name)
    {
        writer.Write(NameRecord);
        writer.Write7BitEncodedInt(1 + name.Length + sizeof(short) + 1);
        writer.Write(name);
        writer.Write((short)-1);
    }

    /// <summary>Provides an intrinsic scope through composition with the public name dictionary.</summary>
    private sealed class IntrinsicScopeRoot : UserControl, INameScope
    {
        /// <summary>Gets the scope receiving intrinsic name operations.</summary>
        internal NameScope Scope { get; } = new();

        /// <inheritdoc/>
        object INameScope.FindName(string name) => Scope.FindName(name);

        /// <inheritdoc/>
        void INameScope.RegisterName(string name, object scopedElement) => Scope.RegisterName(name, scopedElement);

        /// <inheritdoc/>
        void INameScope.UnregisterName(string name) => Scope.UnregisterName(name);
    }
}
