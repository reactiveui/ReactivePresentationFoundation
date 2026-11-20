// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Automation/Peers/DocumentPageViewAutomationPeer.cs.
using System.Globalization;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="DocumentPageView"/> to automation clients.</summary>
public class DocumentPageViewAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="DocumentPageViewAutomationPeer"/> class.</summary>
    /// <param name="owner">The page view.</param>
    public DocumentPageViewAutomationPeer(DocumentPageView owner)
        : base(owner)
    {
    }

    /// <summary>Gets the children of the page view, which it does not expose.</summary>
    /// <returns>Null.</returns>
    protected override List<AutomationPeer> GetChildrenCore() => null!;

    /// <summary>Gets the automation id: the name of the page view, or else <c>DocumentPage</c> and the one based number of the page it shows.</summary>
    /// <returns>The automation id, which is empty when the page view shows no page and has no name.</returns>
    protected override string GetAutomationIdCore()
    {
        var owner = (DocumentPageView)Owner;
        if (!string.IsNullOrEmpty(owner.Name))
        {
            return owner.Name;
        }

        return owner.PageNumber is >= 0 and < int.MaxValue ? string.Create(CultureInfo.InvariantCulture, $"DocumentPage{owner.PageNumber + 1}") : string.Empty;
    }
}
