// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Dispatches markup extensions to their destination receivers.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Appends the native extension identity and its saved first-evaluation location.</summary>
    /// <param name="message">The accumulated native cycle diagnostic.</param>
    /// <param name="frame">The original extension completion scope.</param>
    private static void AppendDeferredMarkupCycleDescription(System.Text.StringBuilder message, ObjectFrame frame)
    {
        var name = frame.Instance.ToString();
        if (frame.EndLineNumber == 0)
        {
            _ = message.Append(name);
        }
        else if (frame.EndLinePosition == 0)
        {
            _ = message.Append(
                System.Globalization.CultureInfo.CurrentCulture,
                $"'{name}' Line number '{frame.EndLineNumber}'.");
        }
        else
        {
            _ = message.Append(
                System.Globalization.CultureInfo.CurrentCulture,
                $"'{name}' Line number '{frame.EndLineNumber}' and line position '{frame.EndLinePosition}'.");
        }
    }

    /// <summary>Offers an extension to the destination type before evaluating it.</summary>
    /// <param name="extension">The completed extension.</param>
    /// <param name="parent">The destination frame, or null for a root extension.</param>
    /// <param name="provider">The services shared with the extension evaluation.</param>
    /// <returns>Whether the receiver took responsibility for the assignment.</returns>
    private static bool ReceiveMarkupExtension(MarkupExtension extension, ObjectFrame parent, WriterServiceProvider provider)
    {
        var member = parent?.Member;
        if (member?.IsUnknown != false)
        {
            return false;
        }

        var receiverType = member.IsAttachable ? member.DeclaringType : parent.Type;
        var handler = receiverType?.SetMarkupExtensionHandler;
        if (handler is null)
        {
            return false;
        }

        var args = new XamlSetMarkupExtensionEventArgs(member, extension, provider)
        {
            CurrentType = receiverType,
            TargetObject = parent.Instance,
        };
        handler(parent.Instance, args);
        return args.Handled;
    }

    /// <summary>Retains the first extension evaluation until all its properties are available.</summary>
    /// <param name="frame">The extension's original construction scope.</param>
    /// <param name="parent">The original assignment destination, or null for a root.</param>
    private void DeferMarkupExtension(ObjectFrame frame, ObjectFrame parent)
    {
        var member = parent?.Member;
        if (member is { IsDirective: true } && parent.Instance is null && member != XamlLanguage.Key)
        {
            ThrowTransitiveForwardReference(frame, member);
        }

        var provider = WriterServiceProvider.Create(this, parent, member, useLiveParent: true).CreateReparseProvider();
        var fixup = new NameFixup([], false)
        {
            DeferredMarkupFrame = frame,
            Extension = (MarkupExtension)frame.Instance,
            Provider = provider,
            Target = parent,
            Member = member,
            Key = frame.Key,
            LineNumber = _lineNumber,
            LinePosition = _linePosition,
        };
        if (member == XamlLanguage.Key && _frames.Count >= GrandParentFrameOffset && _frames[^GrandParentFrameOffset].Type.IsDictionary)
        {
            fixup.DependencyTarget = _frames[^GrandParentFrameOffset];
        }

        frame.DeferredMarkupFixup = fixup;
        RetainDeferredObject(frame);
        if (parent is null)
        {
            AddNameFixup(fixup);
        }
        else
        {
            AttachObject(parent, frame, fixup);
        }
    }

    /// <summary>Rejects transitive forward references in construction directives using the native diagnostic.</summary>
    /// <param name="frame">The extension whose properties are incomplete.</param>
    /// <param name="member">The construction directive receiving the extension.</param>
    private void ThrowTransitiveForwardReference(ObjectFrame frame, XamlMember member)
    {
        List<string> names = new();
        HashSet<object> visited = [with(comparer: ReferenceEqualityComparer.Instance)];
        CollectMarkupDependentNames(frame.Instance, names, visited);
        var description = string.Create(
            System.Globalization.CultureInfo.CurrentCulture,
            $"Object '{frame.Instance.GetType()}' assigned to directive '{member}' ");
        var dependentNames = string.Join(", ", names);
        var nameDescription = string.Create(
            System.Globalization.CultureInfo.CurrentCulture,
            $"has properties which are references to named object(s) '{dependentNames}' ");
        throw WriterError(description + nameDescription +
            "which have not yet been defined. Forward references, or references to objects that contain forward references, " +
            "are not supported inside object construction directives.");
    }

    /// <summary>Runs the receiver and first ProvideValue using the original destination services.</summary>
    /// <param name="fixup">The reserved assignment for the initialized extension.</param>
    /// <returns>The extension's first provided value.</returns>
    private object CompleteDeferredMarkupExtension(NameFixup fixup)
    {
        var frame = fixup.DeferredMarkupFrame;
        var extension = fixup.Extension;
        var provider = (WriterServiceProvider)fixup.Provider;
        var target = fixup.Target is null ? null : new ObjectFrame(fixup.Target.Type, fixup.Target.Retrieved)
        {
            Instance = fixup.Target.Instance,
            Member = fixup.Member,
        };
        using var lineInfo = OverrideRuntimeLineInfo(frame.EndLineNumber, frame.EndLinePosition);
        if (ReceiveMarkupExtension(extension, target, provider))
        {
            return extension;
        }

        var value = fixup.Member is null && _settings.SkipProvideValueOnRoot
            ? extension
            : _initializationRuntime.ProvideValue(this, extension, provider);
        if (provider.IsLocallyAssignedValue(extension, value))
        {
            return value;
        }

        if (value is NameFixup next)
        {
            TransferDeferredMarkupFixup(fixup, next, extension);
            return value;
        }

        AssignResolvedFixup(fixup, value);
        return value;
    }

    /// <summary>Transfers a first-run reservation to the token returned by the extension.</summary>
    /// <param name="fixup">The original assignment reservation.</param>
    /// <param name="next">The replacement name dependency.</param>
    /// <param name="extension">The extension requesting the new dependency.</param>
    private void TransferDeferredMarkupFixup(NameFixup fixup, NameFixup next, MarkupExtension extension)
    {
        next.Extension = next.Direct ? next.Extension : extension;
        next.Target = fixup.Target;
        next.LineNumber = fixup.LineNumber;
        next.LinePosition = fixup.LinePosition;
        next.DependencyTarget = fixup.DependencyTarget;
        next.Member = fixup.Member;
        next.Key = fixup.Key;
        next.PendingCollectionFrame = fixup.PendingCollectionFrame;
        next.PendingCollectionIndex = fixup.PendingCollectionIndex;
        if (next.PendingCollectionFrame is not null)
        {
            var pending = GetPendingAdd(next);
            if (next.Member == XamlLanguage.Key)
            {
                pending.ResolveKey(next);
            }
            else
            {
                pending.ResolveValue(next);
            }
        }
        else if (next.Member == XamlLanguage.Key)
        {
            next.Target.Key = next;
        }

        AddNameFixup(next);
    }
}
