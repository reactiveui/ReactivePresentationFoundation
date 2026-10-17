// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Dispatches markup extensions to their destination receivers.</summary>
public partial class XamlObjectWriter
{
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
}
