// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Scope transitions adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable
namespace System.Xaml;

/// <summary>Completes member values and retrieves existing collection instances.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Completes the current member.</summary>
    public override void WriteEndMember()
    {
        ThrowIfDisposed();
        if (CaptureDeferredNode(XamlNodeType.EndMember, null))
        {
            return;
        }

        var frame = ValidateEndMember();
        _nextNodeMustBeEndMember = false;
        _result = null;
        if (frame.Member == XamlLanguage.Arguments || frame.Member == XamlLanguage.PositionalParameters)
        {
            CompleteConstructorArguments(frame.Member);
        }
        else if (frame.Member == XamlLanguage.Initialization)
        {
            _ = CompleteMemberValue(frame);
        }
        else if (Current.Type is null)
        {
            frame.Value = Current.Instance;
            frame.HasValue = true;
            if (!CompleteMemberValue(frame))
            {
                PopCurrentFrame();
            }
        }

        // Member conversion and assignment can move the active scope.
        frame = Current ?? _emptyFrame;
        frame.Member = null;
        frame.Value = null;
        frame.HasValue = false;
        frame.MemberValueAssigned = false;
    }

    /// <summary>Retrieves the existing value of a read-only collection member.</summary>
    public override void WriteGetObject()
    {
        ThrowIfDisposed();
        if (CaptureDeferredNode(XamlNodeType.GetObject, null))
        {
            return;
        }

        CheckValueBoundary();
        var parentMember = ValidateGetObject();
        _result = null;
        PrepareGetObjectScope();
        var parent = ReadParentFrame();
        if (parent?.Instance is null && parentMember != XamlLanguage.Arguments)
        {
            // Native LiftScope changes depth, while construction still observes this untyped frame.
            _scopeDepth--;
            EnsureInstance(Current ?? _emptyFrame);
            _scopeDepth++;
        }

        var frame = Current ?? _emptyFrame;
        frame.Retrieved = true;
        var parentInstance = ReadParentFrame()?.Instance;
        frame.Type = parentMember.Type;
        var value = GetExistingMemberValue(parentMember, parentInstance);

        // A getter can change the active scope before returning its instance.
        var target = Current ?? _emptyFrame;
        target.Instance = value;
    }

    /// <summary>Checks whether a directive supplies construction inputs.</summary>
    /// <param name="property">The directive to inspect.</param>
    /// <returns>Whether object construction must wait for its value.</returns>
    private static bool DelaysConstruction(XamlMember property) => property == XamlLanguage.Initialization ||
        property == XamlLanguage.Arguments || property == XamlLanguage.PositionalParameters ||
        property == XamlLanguage.FactoryMethod || property == XamlLanguage.TypeArguments || property == XamlLanguage.Base;

    /// <summary>Recognizes directives forbidden after an instance already exists.</summary>
    /// <param name="property">The proposed member.</param>
    /// <returns>Whether this is a native text-construction directive.</returns>
    private static bool IsTextConstructionDirective(XamlMember property) => property == XamlLanguage.Arguments ||
        property == XamlLanguage.FactoryMethod || property == XamlLanguage.PositionalParameters || property == XamlLanguage.TypeArguments;

    /// <summary>Checks whether a member requires an instance before receiving its value.</summary>
    /// <param name="frame">The object receiving the member.</param>
    /// <param name="property">The proposed member.</param>
    /// <returns>Whether member processing must create or use the object instance.</returns>
    private static bool MemberRequiresInstance(ObjectFrame frame, XamlMember property) =>
        !DelaysConstruction(property) && !(property == XamlLanguage.Key && frame.Instance is null) &&
        !(frame.Retrieved && frame.Instance is null && property == XamlLanguage.Uid &&
            frame.Type.GetAliasedProperty(XamlLanguage.Uid) is null);

    /// <summary>Reuses an untyped namespace scope or pushes the existing-value scope.</summary>
    private void PrepareGetObjectScope()
    {
        if (Current?.Type is not null)
        {
            PushFrame(new(null)
            {
                NamespaceRestore = _pendingNamespaceRestore ?? new Dictionary<string, string>(_namespaces, StringComparer.Ordinal),
            });
        }

        _pendingNamespaceRestore = null;
    }

    /// <summary>Invokes an existing-value getter and reports its native failure.</summary>
    /// <param name="parentMember">The member being retrieved.</param>
    /// <param name="parentInstance">The instance supplying the member.</param>
    /// <returns>The non-null retrieved value.</returns>
    private object GetExistingMemberValue(XamlMember parentMember, object parentInstance)
    {
        object value;
        if (!parentMember.IsDirective)
        {
            value = GetMemberWithAccess(parentMember, parentInstance);
        }
        else
        {
            try
            {
                value = parentMember.Type.Invoker.CreateInstance(null);
            }
            catch (Exception error) when (!IsCriticalUriContextError(error))
            {
                throw WriterError($"Get property '{parentMember}' threw an exception.", Unwrap(error));
            }
        }

        return value ?? throw WriterError($"Collection property '{parentInstance.GetType()}'.'{parentMember.Name}' is null.");
    }

    /// <summary>Checks duplicate members and starts construction when required.</summary>
    /// <param name="frame">The object receiving the member.</param>
    /// <param name="property">The proposed member.</param>
    private void PrepareMember(ObjectFrame frame, XamlMember property)
    {
        if (!_settings.SkipDuplicatePropertyCheck && frame.Members.Contains(property))
        {
            var error = new XamlDuplicateMemberException(property, frame.Type);
            SetExceptionCoordinates(error);
            throw error;
        }

        _ = frame.Members.Add(property);
        CheckLateConstructionDirective(frame, property);
        CheckTypeConvertedMember(frame, property);
        if (MemberRequiresInstance(frame, property))
        {
            if (frame.Retrieved && frame.Instance is null)
            {
                var error = new XamlInternalException("Failed attempting to create an Implicit Type with a constructor.");
                SetExceptionCoordinates(error);
                throw error;
            }

            EnsureInstance(frame);
        }

        if (!property.IsUnknown)
        {
            return;
        }

        throw WriterError($"Cannot set unknown member '{property}'.");
    }

    /// <summary>Completes the current argument collection after validating its native scope type.</summary>
    /// <param name="property">The argument directive being completed.</param>
    private void CompleteConstructorArguments(XamlMember property)
    {
        if (property == XamlLanguage.PositionalParameters && !Current.Type.IsMarkupExtension)
        {
            var error = new XamlInternalException("Type with positional parameters is not a markup extension.");
            SetExceptionCoordinates(error);
            throw error;
        }

        if (property == XamlLanguage.PositionalParameters)
        {
            ConvertPositionalArguments(Current);
            return;
        }

        // A namespace scope has no current collection even when its parent owns the directive.
        Current.ConstructorArguments = Current.Arguments.ToArray();
    }

    /// <summary>Rejects ordinary members on non-null values produced by initialization syntax.</summary>
    /// <param name="frame">The current member owner.</param>
    /// <param name="property">The already-open and duplicate-checked member.</param>
    private void CheckTypeConvertedMember(ObjectFrame frame, XamlMember property)
    {
        if (frame.Instance is null || !frame.IsTypeConvertedObject)
        {
            return;
        }

        if (!property.IsDirective && !property.IsAttachable)
        {
            throw WriterError($"Setting properties is not allowed on a type converted instance. Property = '{property.Name}'");
        }

        if (!property.IsAttachable || frame.Instance is not NameFixup fixup)
        {
            return;
        }

        throw WriterError($"Cannot set property '{property}' on object '{frame.Type}' because the object is a forward or incompletely initialized reference. " +
            $"The unresolved name(s) are: '{string.Join(", ", fixup.Names)}'.");
    }

    /// <summary>Rejects construction inputs after tracking the already-open member and duplicate state.</summary>
    /// <param name="frame">The member owner.</param>
    /// <param name="property">The tracked construction directive.</param>
    private void CheckLateConstructionDirective(ObjectFrame frame, XamlMember property)
    {
        if (frame.Instance is null || !IsTextConstructionDirective(property))
        {
            return;
        }

        throw WriterError($"Construction directive '{property.Name}' must be an attribute or the first property element.");
    }

    /// <summary>Validates the position of an end-member node.</summary>
    /// <returns>The typed frame containing the member being completed.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201", Justification = "The canonical writer throws NullReferenceException for EndMember after a completed root.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2409", Justification = "The canonical writer throws NullReferenceException for EndMember after a completed root.")]
    private ObjectFrame ValidateEndMember()
    {
        if (_frames.Count == 0 && Current.Type is null)
        {
            if (_hasRoot)
            {
                throw new NullReferenceException();
            }

            throw WriterError("XAML Node Stream: EndMember must follow StartObject and StartMember.");
        }

        var frame = Current.Type is null ? ReadParentFrame() : Current;
        if (frame?.Member is not null)
        {
            return frame;
        }

        throw WriterError(Current.Type is null
            ? "XAML Node Stream: EndMember must follow StartObject and StartMember."
            : $"XAML Node Stream: Missing StartMember on Type '{Current.Type}' before EndMember.");
    }

    /// <summary>Validates the position of a collection retrieval node.</summary>
    /// <returns>The property whose existing value is requested.</returns>
    private XamlMember ValidateGetObject()
    {
        var frame = Current?.Type is null && _scopeDepth + (_savedAmbientContext?.Count ?? 0) > 1 ? ReadParentFrame() : Current;
        if (frame?.Member is not null)
        {
            return frame.Member;
        }

        throw WriterError(frame?.Type is null
            ? "XAML Node Stream: GetObject must follow a StartObject and StartMember."
            : $"XAML Node Stream: GetObject requires a StartMember after StartObject '{frame.Type}'.");
    }
}
