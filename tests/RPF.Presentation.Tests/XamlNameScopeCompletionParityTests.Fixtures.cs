// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Supplies ordinary CLR graph fixtures for source-derived completion tests.</summary>
public sealed partial class XamlNameScopeCompletionParityTests
{
    /// <summary>Starts a named root and captures two independently requested name-resolution services.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="name">The root registration.</param>
    /// <returns>The root before its final EndObject node.</returns>
    private static ProbeRoot StartRoot(XamlObjectWriter writer, string name)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(ProbeRoot));
        var capture = new RootCapture();
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(name);
        writer.WriteEndMember();
        WriteCapture(writer, type.GetMember(nameof(ProbeRoot.First)), capture);
        WriteCapture(writer, type.GetMember(nameof(ProbeRoot.Second)), capture);
        return capture.Root!;
    }

    /// <summary>Writes one markup extension that captures its root target and returns its name resolver.</summary>
    /// <param name="writer">The writer under test.</param>
    /// <param name="member">The receiving property.</param>
    /// <param name="capture">The graph-local target observation.</param>
    private static void WriteCapture(XamlObjectWriter writer, XamlMember member, RootCapture capture)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(CaptureExtension));
        writer.WriteStartMember(member);
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(CaptureExtension.Capture)));
        writer.WriteValue(capture);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>Writes an unresolved forward reference as a root property value.</summary>
    /// <param name="writer">The writer under test.</param>
    private static void WriteMissingReference(XamlObjectWriter writer)
    {
        var rootType = writer.SchemaContext.GetXamlType(typeof(ProbeRoot));
        var referenceType = writer.SchemaContext.GetXamlType(typeof(Reference));
        writer.WriteStartMember(rootType.GetMember(nameof(ProbeRoot.Value)));
        writer.WriteStartObject(referenceType);
        writer.WriteStartMember(referenceType.GetMember(nameof(Reference.Name)));
        writer.WriteValue(MissingName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>An ordinary root that retains requested name services and an optional reference.</summary>
    public sealed class ProbeRoot
    {
        /// <summary>Gets or sets the first requested name resolver.</summary>
        public IXamlNameResolver? First { get; set; }

        /// <summary>Gets or sets the second requested name resolver.</summary>
        public IXamlNameResolver? Second { get; set; }

        /// <summary>Gets or sets a value that may need a forward reference.</summary>
        public object? Value { get; set; }
    }

    /// <summary>Holds a graph-local target observation without a mutable collection property.</summary>
    public sealed class RootCapture
    {
        /// <summary>Gets or sets the captured extension target.</summary>
        public ProbeRoot? Root { get; set; }
    }

    /// <summary>Captures its parent root without static state and returns the name service.</summary>
    public sealed class CaptureExtension : MarkupExtension
    {
        /// <summary>Gets or sets the target observations owned by the current test graph.</summary>
        public RootCapture? Capture { get; set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var target = (IProvideValueTarget)serviceProvider.GetService(typeof(IProvideValueTarget))!;
            Capture!.Root = (ProbeRoot)target.TargetObject;
            return serviceProvider.GetService(typeof(IXamlNameResolver))!;
        }
    }

    /// <summary>Supplies external lookup without exposing dictionary enumeration.</summary>
    private sealed class LookupOnlyScope : INameScope
    {
        /// <summary>The composed storage used to implement the external contract.</summary>
        private readonly NameScope _scope = new();

        /// <inheritdoc/>
        public object FindName(string name) => _scope.FindName(name);

        /// <inheritdoc/>
        public void RegisterName(string name, object scopedElement) => _scope.RegisterName(name, scopedElement);

        /// <inheritdoc/>
        public void UnregisterName(string name) => _scope.UnregisterName(name);
    }

    /// <summary>Accepts every operation so tests can observe validation performed by the external adapter.</summary>
    private sealed class PermissiveScope : INameScope
    {
        /// <summary>Gets the value returned for every delegated lookup.</summary>
        public object Value { get; } = new();

        /// <summary>Gets the number of delegated lookups.</summary>
        public int FindCount { get; private set; }

        /// <summary>Gets the number of delegated registrations.</summary>
        public int RegisterCount { get; private set; }

        /// <summary>Gets the number of delegated removals.</summary>
        public int UnregisterCount { get; private set; }

        /// <inheritdoc/>
        public object FindName(string name)
        {
            FindCount++;
            return Value;
        }

        /// <inheritdoc/>
        public void RegisterName(string name, object scopedElement) => RegisterCount++;

        /// <inheritdoc/>
        public void UnregisterName(string name) => UnregisterCount++;
    }
}
