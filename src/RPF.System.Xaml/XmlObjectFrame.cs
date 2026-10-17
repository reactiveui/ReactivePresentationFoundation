// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Retains the lexical scope and pending member of an open object.</summary>
internal sealed class XmlObjectFrame
{
    /// <summary>The scalar extension members awaiting a lexical representation.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1401", Justification = "The XML writer exclusively owns this internal state carrier.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2322", Justification = "The XML writer owns and mutates this buffered member list.")]
    internal readonly List<(XamlMember Member, string Value, bool IsMarkup)> PendingMembers = new();

    /// <summary>The owner while an extension may still become an attribute.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1401", Justification = "The XML writer exclusively owns this internal state carrier.")]
    internal XmlObjectFrame PendingOwner;

    /// <summary>The XML prefix chosen for the object before its first XML callback.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1401", Justification = "The XML writer exclusively owns and selects this internal state carrier's object prefix.")]
    internal string Prefix;

    /// <summary>Whether the buffered value is extension syntax.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1401", Justification = "The XML writer exclusively owns this internal state carrier.")]
    internal bool ValueIsMarkup;

    /// <summary>The completed object represented by a pending markup value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1401", Justification = "The XML writer exclusively owns this internal state carrier.")]
    internal XmlObjectFrame ValueObject;

    /// <summary>Initializes a new instance of the <see cref="XmlObjectFrame"/> class.</summary>
    /// <param name="type">The object type.</param>
    /// <param name="ns">The selected namespace.</param>
    /// <param name="prefix">The selected prefix.</param>
    /// <param name="scope">The complete prefix scope.</param>
    /// <param name="declarations">The local declarations.</param>
    /// <param name="isGetObject">Whether this is an existing collection.</param>
    internal XmlObjectFrame(
        XamlType type,
        string ns,
        string prefix,
        Dictionary<string, string> scope,
        SortedDictionary<string, string> declarations,
        bool isGetObject = false)
    {
        Type = type;
        Namespace = ns;
        Prefix = prefix;
        Scope = scope;
        Declarations = declarations;
        IsGetObject = isGetObject;
        ContentStarted = isGetObject;
    }

    /// <summary>Gets the type represented by this object.</summary>
    internal XamlType Type { get; }

    /// <summary>Gets the namespace chosen through the public type callback.</summary>
    internal string Namespace { get; }

    /// <summary>Gets a value indicating whether this frame retrieves an existing collection.</summary>
    internal bool IsGetObject { get; }

    /// <summary>Gets the prefixes shared with the writer's lexical scope operations.</summary>
    internal Dictionary<string, string> Scope { get; }

    /// <summary>Gets local declarations awaiting the end of the attribute section.</summary>
    internal SortedDictionary<string, string> Declarations { get; }

    /// <summary>Gets the set used to track members started in this object.</summary>
    internal HashSet<XamlMember> Members { get; } = new();

    /// <summary>Gets or sets the active member, or null between members.</summary>
    internal XamlMember Member { get; set; }

    /// <summary>Gets or sets the scalar buffered until its member ends or becomes content.</summary>
    internal string Value { get; set; }

    /// <summary>Gets the active member's additional namespace bindings.</summary>
    internal Dictionary<string, string> MemberScope { get; } = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Gets declarations needed by the active member's qualified values.</summary>
    internal SortedDictionary<string, string> MemberDeclarations { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets or sets a value indicating whether the active member received a value or object.</summary>
    internal bool HasValue { get; set; }

    /// <summary>Gets or sets a value indicating whether the current member became element content.</summary>
    internal bool MemberElement { get; set; }

    /// <summary>Gets or sets a value indicating whether the current member creates a property element.</summary>
    internal bool MemberWrapper { get; set; }

    /// <summary>Gets or sets a value indicating whether the object's attribute section ended.</summary>
    internal bool ContentStarted { get; set; }

    /// <summary>Clears member buffering after a successful member end.</summary>
    internal void EndMember()
    {
        Member = null;
        Value = null;
        ValueIsMarkup = false;
        ValueObject = null;
        MemberScope.Clear();
        MemberDeclarations.Clear();
        HasValue = false;
        MemberElement = false;
        MemberWrapper = false;
    }
}
