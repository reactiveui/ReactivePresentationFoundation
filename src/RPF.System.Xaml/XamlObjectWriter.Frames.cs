// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Xaml;

/// <summary>Retains object, member and delayed reference state between node operations.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Requires EndMember after a scalar value node.</summary>
    private void CheckValueBoundary()
    {
        if (Current?.HasValue != true)
        {
            return;
        }

        throw WriterError("XAML Node Stream: Value nodes must be followed by EndMember.");
    }

    /// <summary>Formats an operation's missing-member diagnostic.</summary>
    /// <param name="operation">The attempted node operation.</param>
    /// <returns>The canonical transition message.</returns>
    private string MissingMember(string operation) => $"XAML Node Stream: {operation} requires a StartMember after StartObject '{Current.Type}'.";

    /// <summary>Formats an operation's unclosed-member diagnostic.</summary>
    /// <param name="operation">The attempted node operation.</param>
    /// <returns>The canonical transition message.</returns>
    private string OpenMember(string operation) => $"XAML Node Stream: Missing EndMember for '{Current.Type}.{Current.Member}' before {operation}.";

    /// <summary>Retains the construction and member state of one open object.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1401", Justification = "This private state carrier exposes fields only to the containing writer implementation.")]
    private sealed class ObjectFrame
    {
        /// <summary>The declared object type.</summary>
        internal readonly XamlType Type;

        /// <summary>The source line at which the object's start node appeared.</summary>
        internal readonly int StartLineNumber;

        /// <summary>The source position at which the object's start node appeared.</summary>
        internal readonly int StartLinePosition;

        /// <summary>Whether this frame represents an existing collection.</summary>
        internal readonly bool Retrieved;

        /// <summary>The members already started on this object.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2322", Justification = "The containing writer owns and mutates this private frame's member set.")]
        internal readonly HashSet<XamlMember> Members = new();

        /// <summary>The ordered constructor or factory arguments.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2322", Justification = "The containing writer owns and mutates this private frame's argument list.")]
        internal readonly List<object> Arguments = new();

        /// <summary>The constructed or retrieved instance.</summary>
        internal object Instance;

        /// <summary>Whether an instance has been assigned.</summary>
        internal bool Created;

        /// <summary>Whether property callbacks have begun.</summary>
        internal bool BeforeProperties;

        /// <summary>Whether initialization completed.</summary>
        internal bool Initialized;

        /// <summary>The currently open member.</summary>
        internal XamlMember Member;

        /// <summary>The pending scalar member value.</summary>
        internal object Value;

        /// <summary>Whether a scalar awaits EndMember.</summary>
        internal bool HasValue;

        /// <summary>The key used when attaching this dictionary entry.</summary>
        internal object Key;

        /// <summary>The factory method used for construction.</summary>
        internal string FactoryMethod;

        /// <summary>The namespace snapshot preceding this object.</summary>
        internal Dictionary<string, string> NamespaceRestore;

        /// <summary>Initializes a new instance of the <see cref="ObjectFrame"/> class.</summary>
        /// <param name="type">The declared object type.</param>
        /// <param name="startLineNumber">The line of the object's start node.</param>
        /// <param name="startLinePosition">The position of the object's start node.</param>
        /// <param name="retrieved">Whether the instance came from a collection member.</param>
        internal ObjectFrame(XamlType type, int startLineNumber, int startLinePosition, bool retrieved = false)
        {
            Type = type;
            StartLineNumber = startLineNumber;
            StartLinePosition = startLinePosition;
            Retrieved = retrieved;
        }
    }

    /// <summary>Retains an assignment waiting for named objects to become available.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1401", Justification = "This private state carrier exposes fields only to the containing writer implementation.")]
    private sealed class NameFixup
    {
        /// <summary>The names required before this assignment can complete.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2322", Justification = "The private fixup retains its own defensive copy and exposes no public collection.")]
        internal readonly string[] Names;

        /// <summary>Whether the resolved object can be assigned directly.</summary>
        internal readonly bool Direct;

        /// <summary>The destination object frame.</summary>
        internal ObjectFrame Target;

        /// <summary>The destination member.</summary>
        internal XamlMember Member;

        /// <summary>The dictionary entry key.</summary>
        internal object Key;

        /// <summary>The extension to reevaluate after resolution.</summary>
        internal System.Windows.Markup.MarkupExtension Extension;

        /// <summary>The original extension service provider.</summary>
        internal IServiceProvider Provider;

        /// <summary>Initializes a new instance of the <see cref="NameFixup"/> class.</summary>
        /// <param name="names">The required object names.</param>
        /// <param name="direct">Whether the resolved value can be assigned directly.</param>
        internal NameFixup(IEnumerable<string> names, bool direct)
        {
            List<string> snapshot = new(names);
            Names = snapshot.ToArray();
            Direct = direct;
        }
    }
}
