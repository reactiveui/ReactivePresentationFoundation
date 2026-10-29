// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Completes objects, evaluates extensions and publishes completed results.</summary>
public partial class XamlObjectWriter
{
    /// <summary>The frame distance between an object and its parent.</summary>
    private const int ParentFrameOffset = 2;

    /// <summary>Completes the current object and attaches it to its parent.</summary>
    public override void WriteEndObject()
    {
        ThrowIfDisposed();
        if (CaptureDeferredNode(XamlNodeType.EndObject, null))
        {
            return;
        }

        CheckValueBoundary();
        ValidateEndObject();
        var frame = Current;
        if (frame.Retrieved)
        {
            var parent = _frames.Count < ParentFrameOffset ? null : _frames[_frames.Count - ParentFrameOffset];
            if (parent?.MemberValueAssigned == true)
            {
                var error = new XamlDuplicateMemberException(parent.Member, parent.Type);
                SetExceptionCoordinates(error);
                throw error;
            }

            _frames.RemoveAt(_frames.Count - 1);
            RestoreNamespaces(frame);
            _result = frame.Instance;
            return;
        }

        var createdAtEnd = !frame.Created;
        EnsureInstance(frame);
        if (createdAtEnd)
        {
            EnsureBeforeProperties(frame);
        }

        OnAfterProperties(frame.Instance);
        CompleteObject(frame);
    }

    /// <summary>Validates the position of an end-object node.</summary>
    private void ValidateEndObject()
    {
        if (Current is null)
        {
            throw WriterError("XAML Node Stream: Missing CurrentObject before EndObject.");
        }

        if (Current.Member is null)
        {
            return;
        }

        throw WriterError(OpenMember("EndObject"));
    }

    /// <summary>Attaches an object and completes initialization before publishing it.</summary>
    /// <param name="frame">The object being completed.</param>
    private void CompleteObject(ObjectFrame frame)
    {
        var parent = _frames.Count < ParentFrameOffset ? null : _frames[_frames.Count - ParentFrameOffset];
        object value = frame.Instance;
        if (value is MarkupExtension extension)
        {
            EndInitialization(frame);
            value = ProvideValue(extension, frame, parent, out var handled);
            if (!handled)
            {
                AttachObject(parent, frame, value);
            }
        }
        else
        {
            AttachObject(parent, frame, value);
            if (parent is null && _fixups.Count != 0)
            {
                _result = value;
                ResolveFixups(true);
            }

            EndInitialization(frame);
        }

        _frames.RemoveAt(_frames.Count - 1);
        RestoreNamespaces(frame);
        _result = value is NameFixup ? null : value;
        if (frame.Instance is not MarkupExtension)
        {
            ResolveFixups(false);
        }

        if (parent is not null)
        {
            return;
        }

        foreach (var service in _services.ToArray())
        {
            service.CompleteScope();
        }
    }

    /// <summary>Evaluates a markup extension with services for its destination.</summary>
    /// <param name="extension">The extension to evaluate.</param>
    /// <param name="frame">The extension's object frame.</param>
    /// <param name="parent">The destination object, or null for the root.</param>
    /// <param name="handled">Whether the receiver handled the assignment.</param>
    /// <returns>The provided value or delayed name fixup.</returns>
    private object ProvideValue(MarkupExtension extension, ObjectFrame frame, ObjectFrame parent, out bool handled)
    {
        var provider = WriterServiceProvider.Create(this, parent, parent?.Member);
        handled = ReceiveMarkupExtension(extension, parent, provider);
        if (handled)
        {
            return extension;
        }

        if (parent is null && _settings.SkipProvideValueOnRoot)
        {
            return extension;
        }

        try
        {
            var value = extension.ProvideValue(provider);
            handled = provider.IsLocallyAssignedValue(value);
            if (value is NameFixup { Direct: false } fixup)
            {
                fixup.Extension = extension;
            }

            return value;
        }
        catch (Exception error)
        {
            throw WriterError($"Provide value on '{frame.Type}' threw an exception.", Unwrap(error));
        }
    }

    /// <summary>Assigns a child value immediately or queues its delayed name fixup.</summary>
    /// <param name="parent">The destination object, or null for the root.</param>
    /// <param name="child">The completed child frame.</param>
    /// <param name="value">The evaluated child value.</param>
    private void AttachObject(ObjectFrame parent, ObjectFrame child, object value)
    {
        if (parent is null)
        {
            return;
        }

        if (parent.Instance is not null &&
            !(parent.Member.IsDirective && (parent.Member.Type.IsCollection || parent.Member.Type.IsDictionary)))
        {
            if (parent.MemberValueAssigned)
            {
                var error = new XamlDuplicateMemberException(parent.Member, parent.Type);
                SetExceptionCoordinates(error);
                throw error;
            }

            parent.MemberValueAssigned = true;
        }

        if (value is NameFixup fixup)
        {
            fixup.Target = parent;
            fixup.Member = parent.Member;
            fixup.Key = child.Key;
            _fixups.Add(fixup);
        }
        else
        {
            AssignMember(parent, parent.Member, value, child.Key);
        }
    }

    /// <summary>Restores the namespace scope preceding an object.</summary>
    /// <param name="frame">The completed object frame.</param>
    private void RestoreNamespaces(ObjectFrame frame)
    {
        _namespaces.Clear();
        foreach (var pair in frame.NamespaceRestore)
        {
            _namespaces.Add(pair.Key, pair.Value);
        }

        _pendingNamespaceRestore = null;
    }
}
