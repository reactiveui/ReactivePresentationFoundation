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
        if (!_nextNodeMustBeEndMember)
        {
            return;
        }

        throw WriterError("XAML Node Stream: Value nodes must be followed by EndMember.");
    }

    /// <summary>Pops the scope active after a callback and restores its namespace bindings.</summary>
    private void PopCurrentFrame()
    {
        var frame = Current;
        _scopeDepth--;
        if (_frames.Count == 0)
        {
            _emptyFrame = null;
        }
        else
        {
            _frames.RemoveAt(_frames.Count - 1);
        }

        RestoreNamespaces(frame);
    }

    /// <summary>Pushes a physical frame and advances the independent logical depth.</summary>
    /// <param name="frame">The new active frame.</param>
    private void PushFrame(ObjectFrame frame)
    {
        _frames.Add(frame);
        _scopeDepth++;
    }

    /// <summary>Reads the frame immediately outside the active scope.</summary>
    /// <returns>The parent frame, or null at the root boundary.</returns>
    private ObjectFrame ReadParentFrame()
    {
        if (_frames.Count == 0)
        {
            return null;
        }

        return _frames.Count < ParentFrameOffset ? _emptyFrame : _frames[^ParentFrameOffset];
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
        /// <summary>The members already started on this object.</summary>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2322", Justification = "The containing writer owns and mutates this private frame's member set.")]
        internal readonly HashSet<XamlMember> Members = new();

        /// <summary>Whether this frame represents an existing collection.</summary>
        internal bool Retrieved;

        /// <summary>The declared object type.</summary>
        internal XamlType Type;

        /// <summary>The constructed or retrieved instance.</summary>
        internal object Instance;

        /// <summary>Whether the instance was attached while initialization was in progress.</summary>
        internal bool AssignedAtCreation;

        /// <summary>Whether initialization completed.</summary>
        internal bool Initialized;

        /// <summary>The name registered for this object's identity.</summary>
        internal string RegisteredName;

        /// <summary>Whether deferred initialization has begun and its parent notification is pending.</summary>
        internal bool CompletingInitialization;

        /// <summary>The unresolved child objects whose initialization precedes this object.</summary>
        internal List<object> UnresolvedChildren;

        /// <summary>The first markup evaluation awaiting this frame's initialization.</summary>
        internal NameFixup DeferredMarkupFixup;

        /// <summary>The source line retained when initialization is deferred.</summary>
        internal int EndLineNumber;

        /// <summary>The source position retained when initialization is deferred.</summary>
        internal int EndLinePosition;

        /// <summary>Whether initialization syntax supplied this object through a type converter.</summary>
        internal bool IsTypeConvertedObject;

        /// <summary>The name awaiting an initialization converter's delayed result.</summary>
        internal string PendingInitializationName;

        /// <summary>The name scope receiving the delayed initialization result.</summary>
        internal WriterNameScope PendingInitializationNameScope;

        /// <summary>The active argument collection; null on scopes without an argument directive.</summary>
        internal List<object> Arguments;

        /// <summary>The completed constructor arguments, separate from the open argument collection.</summary>
        internal object[] ConstructorArguments;

        /// <summary>The currently open member.</summary>
        internal XamlMember Member;

        /// <summary>The pending scalar member value.</summary>
        internal object Value;

        /// <summary>Whether a scalar awaits EndMember.</summary>
        internal bool HasValue;

        /// <summary>Whether an object value has already been assigned to the open member.</summary>
        internal bool MemberValueAssigned;

        /// <summary>Whether the current connection value has begun assignment.</summary>
        internal bool ConnectionValueAssigned;

        /// <summary>The key used when attaching this dictionary entry.</summary>
        internal object Key;

        /// <summary>The factory method used for construction.</summary>
        internal string FactoryMethod;

        /// <summary>The namespace snapshot preceding this object.</summary>
        internal Dictionary<string, string> NamespaceRestore;

        /// <summary>Initializes a new instance of the <see cref="ObjectFrame"/> class.</summary>
        /// <param name="type">The declared object type.</param>
        /// <param name="retrieved">Whether the instance came from a collection member.</param>
        internal ObjectFrame(XamlType type, bool retrieved = false)
        {
            Type = type;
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

        /// <summary>The object captured when an early direct dependency is satisfied.</summary>
        internal object ReferencedObject;

        /// <summary>The unresolved names still occupying graph name buckets.</summary>
        internal List<string> RemainingNames;

        /// <summary>The scope identities captured when the token was requested.</summary>
        internal WriterNameScope Scope;

        /// <summary>The destination object frame.</summary>
        internal ObjectFrame Target;

        /// <summary>The dictionary whose initialization depends on a delayed key.</summary>
        internal ObjectFrame DependencyTarget;

        /// <summary>The destination member.</summary>
        internal XamlMember Member;

        /// <summary>The dictionary entry key.</summary>
        internal object Key;

        /// <summary>The collection used to locate the queued entry when this token resolves.</summary>
        internal ObjectFrame PendingCollectionFrame;

        /// <summary>The queued entry's index in the collection's pending tail.</summary>
        internal int PendingCollectionIndex;

        /// <summary>The extension to reevaluate after resolution.</summary>
        internal System.Windows.Markup.MarkupExtension Extension;

        /// <summary>The original scalar input for a delayed property conversion.</summary>
        internal object ConverterInput;

        /// <summary>Whether this token reparses a property conversion rather than an extension.</summary>
        internal bool IsPropertyValueFixup;

        /// <summary>Whether this token reparses an initialization conversion.</summary>
        internal bool IsInitializationValueFixup;

        /// <summary>The initialization type whose converter must be replayed.</summary>
        internal XamlType InitializationType;

        /// <summary>The converted object's frame, independent of its assignment destination.</summary>
        internal ObjectFrame InitializationFrame;

        /// <summary>The original extension service provider.</summary>
        internal IServiceProvider Provider;

        /// <summary>The runtime line captured when the original token was requested.</summary>
        internal int LineNumber;

        /// <summary>The runtime position captured when the original token was requested.</summary>
        internal int LinePosition;

        /// <summary>The extension frame awaiting its first evaluation, rather than a name reparse.</summary>
        internal ObjectFrame DeferredMarkupFrame;

        /// <summary>Initializes a new instance of the <see cref="NameFixup"/> class.</summary>
        /// <param name="names">The required object names.</param>
        /// <param name="direct">Whether the resolved value can be assigned directly.</param>
        internal NameFixup(IEnumerable<string> names, bool direct)
        {
            List<string> snapshot = new(names);
            Names = snapshot.ToArray();
            RemainingNames = snapshot;
            Direct = direct;
        }

        /// <summary>Gets the graph destination independently of the saved key receiver.</summary>
        internal ObjectFrame GraphTarget => DependencyTarget ?? Target;
    }
}
