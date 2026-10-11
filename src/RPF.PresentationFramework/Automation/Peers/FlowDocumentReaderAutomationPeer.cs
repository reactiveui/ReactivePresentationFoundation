// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="FlowDocumentReader"/> to automation clients.</summary>
public class FlowDocumentReaderAutomationPeer : FrameworkElementAutomationPeer, IMultipleViewProvider
{
    /// <summary>Stores the number of viewing modes.</summary>
    private const int ModeCount = 3;

    /// <summary>Initializes a new instance of the <see cref="FlowDocumentReaderAutomationPeer"/> class.</summary>
    /// <param name="owner">The reader.</param>
    public FlowDocumentReaderAutomationPeer(FlowDocumentReader owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    int IMultipleViewProvider.CurrentView => (int)((FlowDocumentReader)Owner).ViewingMode;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.MultipleView ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    string IMultipleViewProvider.GetViewName(int viewId) => viewId switch
    {
        (int)FlowDocumentReaderViewingMode.Page => "Page",
        (int)FlowDocumentReaderViewingMode.TwoPage => "Two Page",
        (int)FlowDocumentReaderViewingMode.Scroll => "Scroll",
        _ => string.Empty,
    };

    /// <inheritdoc/>
    void IMultipleViewProvider.SetCurrentView(int viewId)
    {
        if (viewId is < 0 or >= ModeCount)
        {
            throw new ArgumentOutOfRangeException(nameof(viewId));
        }

        ((FlowDocumentReader)Owner).SwitchViewingMode((FlowDocumentReaderViewingMode)viewId);
    }

    /// <inheritdoc/>
    int[] IMultipleViewProvider.GetSupportedViews()
    {
        var reader = (FlowDocumentReader)Owner;
        var views = new List<int>(ModeCount);
        if (reader.IsPageViewEnabled)
        {
            views.Add((int)FlowDocumentReaderViewingMode.Page);
        }

        if (reader.IsTwoPageViewEnabled)
        {
            views.Add((int)FlowDocumentReaderViewingMode.TwoPage);
        }

        if (reader.IsScrollViewEnabled)
        {
            views.Add((int)FlowDocumentReaderViewingMode.Scroll);
        }

        return views.ToArray();
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(FlowDocumentReader);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = new List<AutomationPeer>();
        var active = ((FlowDocumentReader)Owner).ActiveViewer;
        var peer = active is null ? null : CreatePeerForElement(active);
        if (peer is not null)
        {
            children.Add(peer);
        }

        return children;
    }
}
