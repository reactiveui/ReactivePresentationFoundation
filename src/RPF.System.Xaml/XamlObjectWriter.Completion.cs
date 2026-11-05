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

    /// <summary>The frame distance between an extension and its dictionary destination.</summary>
    private const int GrandParentFrameOffset = 3;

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
            var hasUnresolvedChildren = HasObjectDependencies(frame.Instance);
            if (hasUnresolvedChildren)
            {
                RetainDeferredObject(frame);
                TrackChildDependency(ReadParentFrame(), frame.Instance);
            }
            else
            {
                FlushPendingCollection(frame);
            }

            // Collection callbacks can change the active scope before this check.
            var parent = ReadParentFrame();
            if (parent?.MemberValueAssigned == true)
            {
                var error = new XamlDuplicateMemberException(parent.Member, parent.Type);
                SetExceptionCoordinates(error);
                throw error;
            }

            _result = _initializationRuntime.ReadCurrentInstance(this);
            PopCurrentFrame();
            if (!hasUnresolvedChildren)
            {
                ResolveDependenciesTo(frame.Instance, frame.RegisteredName);
            }

            ResolveFixups(false);
            return;
        }

        EnsureInstance(frame);
        OnAfterProperties((Current ?? _emptyFrame).Instance);
        CompleteObject(Current ?? _emptyFrame);
    }

    /// <summary>Validates the position of an end-object node.</summary>
    private void ValidateEndObject()
    {
        if (Current?.Type is null)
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
        var parent = ReadParentFrame();
        if (parent?.Member is null)
        {
            parent = null;
        }

        object value = frame.Instance;
        if (frame.Type.IsMarkupExtension)
        {
            if (HasObjectDependencies(frame.Instance))
            {
                DeferMarkupExtension(frame, parent);
            }
            else
            {
                FlushPendingCollection(frame);
                EndInitialization(frame);
                var extension = (MarkupExtension)_initializationRuntime.ReadCurrentInstance(this);
                value = ProvideValue(extension, out var handled);
                if (!handled)
                {
                    AttachProvidedValue(value);
                }

                ResolveDependenciesTo(extension, frame.RegisteredName);
                frame.RegisteredName = null;
                ResolveFixups(false);
            }
        }
        else
        {
            CompleteNonMarkupObject(frame, parent, value);
        }

        PublishCompletedScopeResult();
        if (frame.Instance is not NameFixup && !HasObjectDependencies(frame.Instance))
        {
            ResolveDependenciesTo(frame.Instance, frame.RegisteredName);
            ResolveFixups(false);
        }

        if (_scopeDepth != 0 || _inDispose)
        {
            return;
        }

        CompleteRootNameScope(frame);
    }

    /// <summary>Resolves deferred root markup before namescope completion.</summary>
    /// <param name="frame">The completed root scope.</param>
    private void CompleteRootNameScope(ObjectFrame frame)
    {
        if (frame.DeferredMarkupFixup is not null)
        {
            ResolveFixups(true);
        }

        RaiseNameScopeCompletion();
    }

    /// <summary>Publishes the live result and captures the root namescope before popping.</summary>
    private void PublishCompletedScopeResult()
    {
        var instance = _initializationRuntime.ReadCurrentInstance(this);
        _result = instance is NameFixup ? null : instance;
        if (_scopeDepth == 1)
        {
            _completedRootNameScope = ReadCompletionRootNameScope();
        }

        PopCurrentFrame();
    }

    /// <summary>Acquires the physical root namescope before completion pops the live scope.</summary>
    /// <returns>The root namescope used by this writer.</returns>
    private INameScope ReadCompletionRootNameScope()
    {
        var root = _frames.Count == 0 ? _emptyFrame : _frames[0];

        // Native namescope lookup validates the live root type even after a callback clears it.
        if (root.Type is null && root.Instance is INameScope)
        {
            return _nameScope.RootScope;
        }

        if (root.Type.IsNameScope)
        {
            var underlyingNameScope = root.Instance as INameScope;
            ArgumentNullException.ThrowIfNull(underlyingNameScope);
        }

        return _nameScope.RootScope;
    }

    /// <summary>Attaches and initializes a non-markup object.</summary>
    /// <param name="frame">The object being completed.</param>
    /// <param name="parent">The destination object, or null for the root.</param>
    /// <param name="value">The object value.</param>
    private void CompleteNonMarkupObject(ObjectFrame frame, ObjectFrame parent, object value)
    {
        if (value is NameFixup token)
        {
            CompleteNonMarkupFixup(frame, parent, token);

            return;
        }

        RetainDeferredObject(frame);
        TrackChildDependency(parent, value);
        if (_scopeDepth > 1 && !frame.AssignedAtCreation)
        {
            AttachObject(parent, frame, value);
        }

        if (_scopeDepth == 1 && !_inDispose && (_fixups.Count != 0 || _pendingCollectionAdds.Count != 0))
        {
            _result = value;
            ResolveFixups(true);
        }

        if (HasObjectDependencies(frame.Instance))
        {
            return;
        }

        _ = _deferredObjects.Remove(frame.Instance);
        FlushPendingCollection(frame);
        EndInitialization(Current);
    }

    /// <summary>Attaches a construction token or resolves its root graph.</summary>
    /// <param name="frame">The object being completed.</param>
    /// <param name="parent">The destination object, or null for the root.</param>
    /// <param name="token">The construction fixup token.</param>
    private void CompleteNonMarkupFixup(ObjectFrame frame, ObjectFrame parent, NameFixup token)
    {
        if (parent is not null)
        {
            AttachObject(parent, frame, token);
            return;
        }

        AddNameFixup(token);
        if (_inDispose)
        {
            return;
        }

        ResolveFixups(true);
    }

    /// <summary>Evaluates a markup extension with services for its destination.</summary>
    /// <param name="extension">The extension to evaluate.</param>
    /// <param name="handled">Whether the receiver handled the assignment.</param>
    /// <returns>The provided value or delayed name fixup.</returns>
    private object ProvideValue(MarkupExtension extension, out bool handled)
    {
        var parent = ReadParentFrame();
        var member = parent.Member;
        var provider = WriterServiceProvider.Create(this, parent, member, useLiveParent: true);
        handled = ReceiveMarkupExtension(extension, parent, provider);
        if (handled)
        {
            return extension;
        }

        if (_scopeDepth == 1 && _settings.SkipProvideValueOnRoot)
        {
            SetProvidedValueOnCurrentScope(extension);
            return extension;
        }

        var value = _initializationRuntime.ProvideValue(this, extension, provider);
        handled = provider.IsLocallyAssignedValue(extension, value);
        if (value is NameFixup { Direct: false } fixup)
        {
            fixup.Extension = extension;
        }

        SetProvidedValueOnCurrentScope(value);
        return value;
    }

    /// <summary>Stores a provided value in the scope active after user callbacks.</summary>
    /// <param name="value">The provided extension value.</param>
    private void SetProvidedValueOnCurrentScope(object value)
    {
        var parent = ReadParentFrame();
        if (parent.Member is not null)
        {
            if (value is null)
            {
                SetCurrentProvidedType(parent.Member == XamlLanguage.Items ? parent.Type.ItemType : parent.Member.Type);
            }
            else if (value is not NameFixup)
            {
                SetCurrentProvidedType(_schemaContext.GetXamlType(value.GetType()));
            }
        }

        Current.Instance = value;
    }

    /// <summary>Rereads the current scope after resolving potentially reentrant type metadata.</summary>
    /// <param name="type">The already-resolved provided type.</param>
    private void SetCurrentProvidedType(XamlType type) => Current.Type = type;

    /// <summary>Attaches a provided value using the parent left active by callbacks.</summary>
    /// <param name="value">The value stored in the live current scope.</param>
    private void AttachProvidedValue(object value)
    {
        var parent = ReadParentFrame();
        if (parent.Member is null)
        {
            return;
        }

        AttachObject(parent, Current, value);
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
            AttachFixup(parent, child, fixup);
        }
        else
        {
            AssignMember(parent, parent.Member, value, child.Key);
        }
    }

    /// <summary>Records an unresolved child assignment and its collection destination.</summary>
    /// <param name="parent">The destination object.</param>
    /// <param name="child">The completed child frame.</param>
    /// <param name="fixup">The unresolved assignment token.</param>
    private void AttachFixup(ObjectFrame parent, ObjectFrame child, NameFixup fixup)
    {
        fixup.Target = parent;
        fixup.Member = parent.Member;
        fixup.Key = child.Key;
        if (parent.Member == XamlLanguage.Key)
        {
            parent.Key = fixup;
            if (_frames.Count >= GrandParentFrameOffset && _frames[^GrandParentFrameOffset].Type.IsDictionary)
            {
                fixup.DependencyTarget = _frames[^GrandParentFrameOffset];
            }
        }

        AddNameFixup(fixup);
        if (parent.Member != XamlLanguage.Items)
        {
            return;
        }

        AddItem(parent, child.Key, fixup);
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
