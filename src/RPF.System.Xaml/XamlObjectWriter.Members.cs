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
        EnsureInstance(parent);
        object value;
        try
        {
            value = parent.Member.Invoker.GetValue(parent.Instance);
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError($"Get property '{parent.Member}' threw an exception.", Unwrap(error));
        }

        if (value is null)
        {
            throw WriterError($"Collection property '{parent.Instance.GetType()}'.'{parent.Member.Name}' is null.");
        }

        _frames.Add(new(parent.Member.Type, true) { Instance = value, Created = true });
        _result = null;
    }

    /// <summary>Checks whether a directive supplies construction inputs.</summary>
    /// <param name="property">The directive to inspect.</param>
    /// <returns>Whether object construction must wait for its value.</returns>
    private static bool DelaysConstruction(XamlMember property) => property == XamlLanguage.Initialization ||
        property == XamlLanguage.Arguments || property == XamlLanguage.PositionalParameters ||
        property == XamlLanguage.FactoryMethod || property == XamlLanguage.TypeArguments || property == XamlLanguage.Base;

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
        if (!DelaysConstruction(property) && !(property == XamlLanguage.Key && !frame.Created))
        {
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
