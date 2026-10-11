// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks saved diagnostics when a deferred first evaluation requests another reparse.</summary>
/// <remarks>Pinned WPF 4726a1a94599e1c2aa090f5326e2ca930f016c7d, XamlObjectWriter.cs
/// lines 2487-2505, 2545 and 2590-2597; ClrObjectRuntime.CallProvideValue and CreateException.</remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>The original deferred evaluation line.</summary>
    private const int DeferredReparseOriginalLine = 31;

    /// <summary>The original deferred evaluation column.</summary>
    private const int DeferredReparseOriginalColumn = 7;

    /// <summary>The later replacement evaluation line.</summary>
    private const int DeferredReparseLaterLine = 52;

    /// <summary>The later replacement evaluation column.</summary>
    private const int DeferredReparseLaterColumn = 9;

    /// <summary>The first evaluation and its replacement.</summary>
    private const int DeferredReparseExpectedCalls = 2;

    /// <summary>The second dependency requested by the first extension evaluation.</summary>
    private const string DeferredReparseSecondName = "deferredReparseSecond";

    /// <summary>A replacement token retains wrapping and the original extension coordinates.</summary>
    /// <param name="final">Whether the replacement runs during final graph completion.</param>
    /// <param name="line">The first evaluation's saved line.</param>
    /// <param name="column">The first evaluation's saved column.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, DeferredReparseOriginalLine, DeferredReparseOriginalColumn)]
    [Arguments(true, DeferredReparseOriginalLine, DeferredReparseOriginalColumn)]
    [Arguments(false, 0, 0)]
    [Arguments(true, 0, 0)]
    public async Task DeferredMarkupReplacementReparsePreservesRuntimeDiagnostics(bool final, int line, int column)
    {
        var expected = new InvalidOperationException("deferred replacement evaluation");
        var state = new DeferredReparseState { Error = expected };
        var root = new DependencyNode();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            StartDeferredReparse(writer, state, line, column);
            WriteDeferredReparseTrigger(writer, nameof(DependencyNode.Probe), RequestedName);
            writer.WriteEndObject();
            writer.WriteEndMember();
            await Assert.That(state.Calls).IsEqualTo(1);
            writer.SetLineInfo(DeferredReparseLaterLine, DeferredReparseLaterColumn);
            Action complete;
            if (final)
            {
                complete = writer.WriteEndObject;
            }
            else
            {
                WriteDeferredReparseTrigger(writer, nameof(DependencyNode.Trigger), DeferredReparseSecondName);
                complete = writer.WriteEndObject;
            }

            var error = await Assert.That(complete).Throws<XamlObjectWriterException>();
            await Assert.That(error!.InnerException).IsSameReferenceAs(expected);
            await Assert.That(error.LineNumber).IsEqualTo(line);
            await Assert.That(error.LinePosition).IsEqualTo(column);
            await Assert.That(error.Message).Contains($"Provide value on '{typeof(DeferredReparseExtension)}' threw an exception.");
            await Assert.That(state.Calls).IsEqualTo(DeferredReparseExpectedCalls);
            await Assert.That(state.Available).IsEqualTo(!final);
            await Assert.That(root.Value).IsNull();
            await Assert.That(root.EndCalls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A critical callback error retains its identity through replacement evaluation.</summary>
    /// <param name="final">Whether the replacement runs during final completion.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeferredMarkupReplacementReparsePreservesCriticalException(bool final)
    {
        var expected = new System.Security.SecurityException("critical deferred replacement");
        var state = new DeferredReparseState { Error = expected };
        using var writer = new XamlObjectWriter(new());
        try
        {
            StartDeferredReparse(writer, state, DeferredReparseOriginalLine, DeferredReparseOriginalColumn);
            WriteDeferredReparseTrigger(writer, nameof(DependencyNode.Probe), RequestedName);
            writer.WriteEndObject();
            writer.WriteEndMember();
            await Assert.That(state.Calls).IsEqualTo(1);
            writer.SetLineInfo(DeferredReparseLaterLine, DeferredReparseLaterColumn);
            if (!final)
            {
                WriteDeferredReparseTrigger(writer, nameof(DependencyNode.Trigger), DeferredReparseSecondName);
            }

            var error = await Assert.That(() => writer.WriteEndObject()).Throws<System.Security.SecurityException>();
            await Assert.That(error).IsSameReferenceAs(expected);
            await Assert.That(state.Calls).IsEqualTo(DeferredReparseExpectedCalls);
            await Assert.That(state.Available).IsEqualTo(!final);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Leaves an owner open after reserving a deferred extension assignment.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="state">The callback observations.</param>
    /// <param name="line">The saved ending line.</param>
    /// <param name="column">The saved ending column.</param>
    private static void StartDeferredReparse(XamlObjectWriter writer, DeferredReparseState state, int line, int column)
    {
        var rootType = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
        var extensionType = writer.SchemaContext.GetXamlType(typeof(DeferredReparseExtension));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(DependencyNode.Value)));
        writer.WriteStartObject(extensionType);
        writer.WriteStartMember(extensionType.GetMember(nameof(DeferredReparseExtension.State)));
        writer.WriteValue(state);
        writer.WriteEndMember();
        writer.WriteStartMember(extensionType.GetMember(nameof(DeferredReparseExtension.Input)));
        WriteCollectionReference(writer, RequestedName);
        writer.WriteEndMember();
        writer.SetLineInfo(line, column);
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Leaves a named ordinary child open so its completion triggers available fixups.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="member">The unused owner destination.</param>
    /// <param name="name">The dependency to satisfy.</param>
    private static void WriteDeferredReparseTrigger(XamlObjectWriter writer, string member, string name)
    {
        var rootType = writer.SchemaContext.GetXamlType(typeof(DependencyNode));
        writer.WriteStartMember(rootType.GetMember(member));
        writer.WriteStartObject(XamlLanguage.Object);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(name);
        writer.WriteEndMember();
    }

    /// <summary>Composes the desired callback failure with per-test observations.</summary>
    public sealed class DeferredReparseState
    {
        /// <summary>Gets or sets the error thrown on the replacement evaluation.</summary>
        public Exception? Error { get; set; }

        /// <summary>Gets or sets the number of ProvideValue invocations.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets whether the replacement can request more tokens.</summary>
        public bool Available { get; set; }
    }

    /// <summary>Waits for its input, requests a second dependency, then throws on reparse.</summary>
    public sealed class DeferredReparseExtension : MarkupExtension
    {
        /// <summary>Gets or sets the test-owned observations.</summary>
        public DeferredReparseState? State { get; set; }

        /// <summary>Gets or sets the forward dependency delaying first evaluation.</summary>
        public object? Input { get; set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var state = State!;
            var resolver = (IXamlNameResolver)serviceProvider.GetService(typeof(IXamlNameResolver))!;
            state.Calls++;
            if (state.Calls == 1)
            {
                return resolver.GetFixupToken([DeferredReparseSecondName], false);
            }

            state.Available = resolver.IsFixupTokenAvailable;
            throw state.Error!;
        }
    }
}
