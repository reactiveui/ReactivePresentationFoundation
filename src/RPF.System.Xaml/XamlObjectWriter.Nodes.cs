// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Collection directive value handling adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable
namespace System.Xaml;

/// <summary>Validates and starts object, member, scalar and namespace nodes.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Writes the beginning of an object.</summary>
    /// <param name="xamlType">The object's schema type.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical writer override names this parameter xamlType while the canonical base uses type.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The canonical writer override names this parameter xamlType while the canonical base uses type.")]
    public override void WriteStartObject(XamlType xamlType)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(xamlType);
        if (CaptureDeferredNode(XamlNodeType.StartObject, xamlType))
        {
            return;
        }

        _startObjectLineNumber = _lineNumber;
        _startObjectLinePosition = _linePosition;
        CheckValueBoundary();
        ValidateStartObject(xamlType);

        _result = null;
        if (_scopeDepth == 1)
        {
            _hasRoot = true;
        }

        var reuseScope = Current?.Type is null;
        var frame = reuseScope ? Current ?? _emptyFrame : new ObjectFrame(xamlType);
        frame.Type = xamlType;
        frame.NamespaceRestore = _pendingNamespaceRestore ?? frame.NamespaceRestore ?? new Dictionary<string, string>(_namespaces, StringComparer.Ordinal);
        _pendingNamespaceRestore = null;
        if (!ReferenceEquals(frame, Current))
        {
            PushFrame(frame);
        }

        InitializeConfiguredRoot(frame);
    }

    /// <summary>Writes a namespace mapping.</summary>
    /// <param name="namespaceDeclaration">The mapping.</param>
    public override void WriteNamespace(NamespaceDeclaration namespaceDeclaration)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(namespaceDeclaration);
        if (CaptureDeferredNode(XamlNodeType.NamespaceDeclaration, namespaceDeclaration))
        {
            return;
        }

        CheckValueBoundary();
        if (Current?.Type is not null && Current.Member is null)
        {
            throw WriterError(MissingMember($"'{namespaceDeclaration.Prefix}'='{namespaceDeclaration.Namespace}' Namespace Declaration"));
        }

        _pendingNamespaceRestore ??= new Dictionary<string, string>(_namespaces, StringComparer.Ordinal);
        if (Current?.Type is not null)
        {
            PushFrame(new(null) { NamespaceRestore = _pendingNamespaceRestore });
        }

        _namespaces[namespaceDeclaration.Prefix] = namespaceDeclaration.Namespace;
    }

    /// <summary>Writes the beginning of a member.</summary>
    /// <param name="property">The member.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical writer override names this parameter property while the canonical base uses xamlMember.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The canonical writer override names this parameter property while the canonical base uses xamlMember.")]
    public override void WriteStartMember(XamlMember property)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(property);
        if (CaptureDeferredNode(XamlNodeType.StartMember, property))
        {
            return;
        }

        CheckValueBoundary();
        if (property == XamlLanguage.UnknownContent)
        {
            throw WriterError($"Type '{Current?.Type}' does not have a content property. " +
                "Specify the name of the property to set, or add a ContentPropertyAttribute or TypeConverterAttribute on the type.");
        }

        if (property.IsUnknown)
        {
            throw WriterError($"Cannot set unknown member '{property}'.");
        }

        ValidateStartMember(property);
        var frame = Current;
        frame.Member = property;
        PrepareMember(frame, property);
        PrepareArgumentCollection(property);
        BeginDeferredMember(property);
    }

    /// <summary>Writes a scalar member value.</summary>
    /// <param name="value">The value, including null.</param>
    public override void WriteValue(object value)
    {
        ThrowIfDisposed();
        if (CaptureDeferredNode(XamlNodeType.Value, value))
        {
            return;
        }

        ValidateValue(value);
        _result = null;
        var parent = Current;
        var member = parent.Member;
        var valueFrame = new ObjectFrame(null)
        {
            Instance = value,
            NamespaceRestore = new(_namespaces, StringComparer.Ordinal),
        };
        PushFrame(valueFrame);
        _nextNodeMustBeEndMember = true;
        if (!IsImmediateCollectionDirective(member))
        {
            return;
        }

        _nextNodeMustBeEndMember = false;
        AssignDirective(parent, member, member == XamlLanguage.PositionalParameters ? new PositionalArgument(value) : value, null);
        PopCurrentFrame();
    }

    /// <summary>Checks whether a collection directive consumes each scalar value immediately.</summary>
    /// <param name="member">The member receiving the scalar.</param>
    /// <returns>Whether the scalar should be applied without an EndMember boundary.</returns>
    private static bool IsImmediateCollectionDirective(XamlMember member) => member?.IsDirective == true &&
        (member.Type.IsCollection || member.Type.IsDictionary) &&
        (member == XamlLanguage.Items || member == XamlLanguage.Arguments || member == XamlLanguage.PositionalParameters);

    /// <summary>Creates the current collection independently of completed constructor arguments.</summary>
    /// <param name="property">The argument directive being started.</param>
    private void PrepareArgumentCollection(XamlMember property)
    {
        if (property != XamlLanguage.Arguments && property != XamlLanguage.PositionalParameters)
        {
            return;
        }

        Current.Arguments = new();
    }

    /// <summary>Validates the type and position of an object node.</summary>
    /// <param name="xamlType">The proposed object type.</param>
    private void ValidateStartObject(XamlType xamlType)
    {
        if (Current?.Type is not null && Current.Member is null)
        {
            throw WriterError(MissingMember($"StartObject '{xamlType}'"));
        }

        if (!xamlType.IsUnknown)
        {
            return;
        }

        throw WriterError($"Cannot create unknown type '{xamlType}'.");
    }

    /// <summary>Creates the configured root instance when starting the root object.</summary>
    /// <param name="frame">The frame for the started object.</param>
    private void InitializeConfiguredRoot(ObjectFrame frame)
    {
        if (_scopeDepth != 1 || _settings.RootObjectInstance is null)
        {
            return;
        }

        // The configured root replaces even an instance returned into Clear's untyped scope.
        frame.Instance = null;
        EnsureInstance(frame);
    }

    /// <summary>Validates the position of a scalar node.</summary>
    /// <param name="value">The proposed scalar value.</param>
    private void ValidateValue(object value)
    {
        if (Current is null || _nextNodeMustBeEndMember)
        {
            throw WriterError($"XAML Node Stream: Value of '{value}' must follow a StartObject and StartMember.");
        }

        if (Current.Member is not null)
        {
            return;
        }

        throw WriterError(Current.Type is null
            ? $"XAML Node Stream: Value of '{value}' must follow a StartObject and StartMember."
            : MissingMember($"Value of '{value}'"));
    }

    /// <summary>Validates the position of a member node.</summary>
    /// <param name="property">The proposed member.</param>
    private void ValidateStartMember(XamlMember property)
    {
        if (Current?.Type is null)
        {
            throw WriterError($"XAML Node Stream: Missing StartObject before StartMember '{property}'.");
        }

        if (Current.Member is null)
        {
            return;
        }

        throw WriterError(OpenMember($"StartMember '{property}'"));
    }
}
