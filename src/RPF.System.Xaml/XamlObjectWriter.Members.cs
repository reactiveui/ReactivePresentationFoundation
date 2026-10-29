// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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

        ValidateEndMember();
        var frame = Current;
        if (frame.HasValue)
        {
            CompleteMemberValue(frame);
        }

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
        ValidateGetObject();
        var parent = Current;
        var parentMember = parent.Member;
        _result = null;
        EnsureInstance(parent);
        var parentInstance = parent.Instance;
        var frame = new ObjectFrame(parentMember.Type, true)
        {
            NamespaceRestore = _pendingNamespaceRestore ?? new Dictionary<string, string>(_namespaces, StringComparer.Ordinal),
        };
        _pendingNamespaceRestore = null;
        _frames.Add(frame);
        object value;
        try
        {
            value = parentMember.Invoker.GetValue(parentInstance);
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError($"Get property '{parentMember}' threw an exception.", Unwrap(error));
        }

        if (value is null)
        {
            throw WriterError($"Collection property '{parentInstance.GetType()}'.'{parentMember.Name}' is null.");
        }

        // A getter can change the active scope before returning its instance.
        var target = Current ?? _emptyFrame;
        target.Instance = value;
        target.Created = true;

        // Native instance assignment bypasses construction and its before-properties callback.
        target.BeforeProperties = true;
    }

    /// <summary>Checks whether a directive supplies construction inputs.</summary>
    /// <param name="property">The directive to inspect.</param>
    /// <returns>Whether object construction must wait for its value.</returns>
    private static bool DelaysConstruction(XamlMember property) => property == XamlLanguage.Initialization ||
        property == XamlLanguage.Arguments || property == XamlLanguage.PositionalParameters ||
        property == XamlLanguage.FactoryMethod || property == XamlLanguage.TypeArguments || property == XamlLanguage.Base;

    /// <summary>Checks whether a member requires an instance before receiving its value.</summary>
    /// <param name="frame">The object receiving the member.</param>
    /// <param name="property">The proposed member.</param>
    /// <returns>Whether member processing must create or use the object instance.</returns>
    private static bool MemberRequiresInstance(ObjectFrame frame, XamlMember property) =>
        !DelaysConstruction(property) && !(property == XamlLanguage.Key && !frame.Created) &&
        !(frame.Retrieved && !frame.Created && property == XamlLanguage.Uid &&
            frame.Type.GetAliasedProperty(XamlLanguage.Uid) is null);

    /// <summary>Checks duplicate members and starts construction when required.</summary>
    /// <param name="frame">The object receiving the member.</param>
    /// <param name="property">The proposed member.</param>
    private void PrepareMember(ObjectFrame frame, XamlMember property)
    {
        if (!_settings.SkipDuplicatePropertyCheck && frame.Members.Contains(property))
        {
            throw new XamlDuplicateMemberException(property, frame.Type);
        }

        _ = frame.Members.Add(property);
        if (MemberRequiresInstance(frame, property))
        {
            if (frame.Retrieved && !frame.Created)
            {
                var error = new XamlInternalException("Failed attempting to create an Implicit Type with a constructor.");
                SetExceptionCoordinates(error);
                throw error;
            }

            EnsureInstance(frame);
            EnsureBeforeProperties(frame);
        }

        if (!property.IsUnknown)
        {
            return;
        }

        throw WriterError($"Cannot set unknown member '{property}'.");
    }

    /// <summary>Validates the position of an end-member node.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201", Justification = "The canonical writer throws NullReferenceException for EndMember after a completed root.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2409", Justification = "The canonical writer throws NullReferenceException for EndMember after a completed root.")]
    private void ValidateEndMember()
    {
        if (Current is null)
        {
            if (_hasRoot)
            {
                throw new NullReferenceException();
            }

            throw WriterError("XAML Node Stream: EndMember must follow StartObject and StartMember.");
        }

        if (Current.Member is not null)
        {
            return;
        }

        throw WriterError($"XAML Node Stream: Missing StartMember on Type '{Current.Type}' before EndMember.");
    }

    /// <summary>Validates the position of a collection retrieval node.</summary>
    private void ValidateGetObject()
    {
        if (Current is null)
        {
            throw WriterError("XAML Node Stream: GetObject must follow a StartObject and StartMember.");
        }

        if (Current.Member is not null)
        {
            return;
        }

        throw WriterError(MissingMember("GetObject"));
    }
}
