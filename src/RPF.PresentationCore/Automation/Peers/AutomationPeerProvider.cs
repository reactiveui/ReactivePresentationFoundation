// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Presents an <see cref="AutomationPeer"/> as an <see cref="IRawElementProviderSimple"/> for pattern code that crosses between peers.</summary>
internal sealed partial class AutomationPeerProvider : IRawElementProviderFragmentRoot
{
    /// <summary>The first UI Automation pattern identifier, which is the Invoke pattern.</summary>
    private const int FirstPatternId = 10_000;

    /// <summary>The last UI Automation pattern identifier that maps straight onto the WPF enumeration (Scroll).</summary>
    private const int LastDirectPatternId = 10_004;

    /// <summary>The first identifier after Scroll (ExpandCollapse), which sits one place later in the WPF enumeration.</summary>
    private const int FirstShiftedPatternId = 10_005;

    /// <summary>The last identifier of that run (TableItem).</summary>
    private const int LastShiftedPatternId = 10_013;

    /// <summary>The UI Automation identifier of the Text pattern.</summary>
    private const int TextPatternId = 10_014;

    /// <summary>The UI Automation identifier of the Toggle pattern.</summary>
    private const int TogglePatternId = 10_015;

    /// <summary>The UI Automation identifier of the Transform pattern.</summary>
    private const int TransformPatternId = 10_016;

    /// <summary>The UI Automation identifier of the Scroll item pattern, which does not follow the sequence.</summary>
    private const int ScrollItemPatternId = 10_017;

    /// <summary>The first identifier after the legacy accessibility pattern (ItemContainer).</summary>
    private const int FirstItemContainerPatternId = 10_019;

    /// <summary>The last identifier WPF models (SynchronizedInput).</summary>
    private const int LastSynchronizedInputPatternId = 10_021;

    /// <summary>The UI Automation base for control type identifiers.</summary>
    private const int ControlTypeBase = 50_000;

    /// <summary>The bounding rectangle property identifier.</summary>
    private const int BoundingRectangleId = 30_001;

    /// <summary>The control type property identifier.</summary>
    private const int ControlTypeId = 30_003;

    /// <summary>The localized control type property identifier.</summary>
    private const int LocalizedControlTypeId = 30_004;

    /// <summary>The name property identifier.</summary>
    private const int NameId = 30_005;

    /// <summary>The accelerator key property identifier.</summary>
    private const int AcceleratorKeyId = 30_006;

    /// <summary>The access key property identifier.</summary>
    private const int AccessKeyId = 30_007;

    /// <summary>The keyboard focus property identifier.</summary>
    private const int HasKeyboardFocusId = 30_008;

    /// <summary>The keyboard focusable property identifier.</summary>
    private const int IsKeyboardFocusableId = 30_009;

    /// <summary>The enabled property identifier.</summary>
    private const int IsEnabledId = 30_010;

    /// <summary>The automation identifier property identifier.</summary>
    private const int AutomationIdId = 30_011;

    /// <summary>The class name property identifier.</summary>
    private const int ClassNameId = 30_012;

    /// <summary>The help text property identifier.</summary>
    private const int HelpTextId = 30_013;

    /// <summary>The control element property identifier.</summary>
    private const int IsControlElementId = 30_016;

    /// <summary>The content element property identifier.</summary>
    private const int IsContentElementId = 30_017;

    /// <summary>The password property identifier.</summary>
    private const int IsPasswordId = 30_019;

    /// <summary>The item type property identifier.</summary>
    private const int ItemTypeId = 30_021;

    /// <summary>The process identifier property identifier.</summary>
    private const int ProcessIdId = 30_002;

    /// <summary>The clickable point property identifier.</summary>
    private const int ClickablePointId = 30_014;

    /// <summary>The labeled by property identifier.</summary>
    private const int LabeledById = 30_018;

    /// <summary>The native window handle property identifier. A peer answers null for it, as in WPF; the host provider of the window gives the handle.</summary>
    private const int NativeWindowHandleId = 30_020;

    /// <summary>The framework identifier property identifier.</summary>
    private const int FrameworkIdId = 30_024;

    /// <summary>The position in set property identifier.</summary>
    private const int PositionInSetId = 30_152;

    /// <summary>The size of set property identifier.</summary>
    private const int SizeOfSetId = 30_153;

    /// <summary>The dialog property identifier.</summary>
    private const int IsDialogId = 30_174;

    /// <summary>The offscreen property identifier.</summary>
    private const int IsOffscreenId = 30_022;

    /// <summary>The orientation property identifier.</summary>
    private const int OrientationId = 30_023;

    /// <summary>The required-for-form property identifier.</summary>
    private const int IsRequiredForFormId = 30_025;

    /// <summary>The item status property identifier.</summary>
    private const int ItemStatusId = 30_026;

    /// <summary>Initializes a new instance of the <see cref="AutomationPeerProvider"/> class.</summary>
    /// <param name="peer">The peer being presented.</param>
    internal AutomationPeerProvider(AutomationPeer peer) => Peer = peer;

    /// <inheritdoc/>
    public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

    /// <inheritdoc/>
    public IRawElementProviderSimple HostRawElementProvider => OnPeerThread(ReadHost)!;

    /// <summary>Gets the presented peer.</summary>
    internal AutomationPeer Peer { get; }

    /// <inheritdoc/>
    public object GetPatternProvider(int patternId) => ToPattern(patternId) is { } pattern ? OnPeerThread(() => Peer.GetPattern(pattern))! : null!;

    /// <inheritdoc/>
    public object GetPropertyValue(int propertyId) => OnPeerThread(() => GetValue(propertyId))!;

    /// <summary>Maps a UI Automation pattern identifier to the WPF pattern enumeration.</summary>
    /// <param name="patternId">The identifier.</param>
    /// <returns>The pattern, or null for an identifier WPF has no pattern for.</returns>
    private static PatternInterface? ToPattern(int patternId) => patternId switch
    {
        >= FirstPatternId and <= LastDirectPatternId => (PatternInterface)(patternId - FirstPatternId),
        ScrollItemPatternId => PatternInterface.ScrollItem,
        TextPatternId => PatternInterface.Text,
        TogglePatternId => PatternInterface.Toggle,
        TransformPatternId => PatternInterface.Transform,
        >= FirstShiftedPatternId and <= LastShiftedPatternId => (PatternInterface)(patternId - FirstPatternId + 1),
        >= FirstItemContainerPatternId and <= LastSynchronizedInputPatternId => (PatternInterface)(patternId - FirstPatternId - 1),
        _ => null,
    };

    /// <summary>Flattens a rectangle into the x, y, width, height array UI Automation uses.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The four numbers.</returns>
    private static double[] ToArray(Rect rect) => rect.IsEmpty ? [0, 0, 0, 0] : [rect.X, rect.Y, rect.Width, rect.Height];

    /// <summary>Gets the provider that UI Automation keeps for the window that the peer stands for, as <c>ElementProxy.HostRawElementProvider</c> does.</summary>
    /// <returns>The provider of the window, or null when the peer stands for no window.</returns>
    private IRawElementProviderSimple? ReadHost() => Peer.GetHostRawElementProvider() is { } wrapper ? AutomationInteropProvider.HostProviderFromHandle(wrapper.Handle) : null;

    /// <summary>Reads the clickable point of the peer as the two numbers UI Automation uses.</summary>
    /// <returns>The point, or null when the peer has none.</returns>
    private double[]? ClickablePointOrNull()
    {
        var point = Peer.GetClickablePoint();
        return double.IsNaN(point.X) || double.IsNaN(point.Y) ? null : [point.X, point.Y];
    }

    /// <summary>Reads one property by its UI Automation identifier.</summary>
    /// <param name="propertyId">The identifier.</param>
    /// <returns>The value, or null for an unsupported property.</returns>
    private object? GetValue(int propertyId) => propertyId switch
    {
        BoundingRectangleId => ToArray(Peer.GetBoundingRectangle()),
        ControlTypeId => ControlTypeBase + (int)Peer.GetAutomationControlType(),
        LocalizedControlTypeId => Peer.GetLocalizedControlType(),
        NameId => Peer.GetName(),
        AcceleratorKeyId => Peer.GetAcceleratorKey(),
        AccessKeyId => Peer.GetAccessKey(),
        HasKeyboardFocusId => Peer.HasKeyboardFocus(),
        IsKeyboardFocusableId => Peer.IsKeyboardFocusable(),
        IsEnabledId => Peer.IsEnabled(),
        AutomationIdId => Peer.GetAutomationId(),
        ClassNameId => Peer.GetClassName(),
        HelpTextId => Peer.GetHelpText(),
        IsControlElementId => Peer.IsControlElement(),
        IsContentElementId => Peer.IsContentElement(),
        IsPasswordId => Peer.IsPassword(),
        ItemTypeId => Peer.GetItemType(),
        IsOffscreenId => Peer.IsOffscreen(),
        OrientationId => (int)Peer.GetOrientation(),
        IsRequiredForFormId => Peer.IsRequiredForForm(),
        ProcessIdId => Environment.ProcessId,
        NativeWindowHandleId => null,
        FrameworkIdId => "WPF",
        ClickablePointId => ClickablePointOrNull(),
        LabeledById => Peer.GetLabeledBy() is { } labeledBy ? ProviderOf(labeledBy) : null,
        PositionInSetId => Peer.GetPositionInSet(),
        SizeOfSetId => Peer.GetSizeOfSet(),
        IsDialogId => Peer.IsDialog(),
        ItemStatusId => Peer.GetItemStatus(),
        _ => null,
    };
}
