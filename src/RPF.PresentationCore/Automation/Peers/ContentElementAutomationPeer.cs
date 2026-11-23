// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ContentElement"/> to automation clients.</summary>
public class ContentElementAutomationPeer : AutomationPeer
{
    /// <summary>Stores the adaptor that exposes the synchronized input pattern, once it is requested.</summary>
    private MS.Internal.Automation.SynchronizedInputAdaptor? _synchronizedInputPattern;

    /// <summary>Initializes a new instance of the <see cref="ContentElementAutomationPeer"/> class.</summary>
    /// <param name="owner">The content element.</param>
    public ContentElementAutomationPeer(ContentElement owner)
    {
        Owner = owner;
    }

    /// <summary>Gets the element this peer describes.</summary>
    public ContentElement Owner { get; }

    /// <summary>Gets the peer for an element, creating and caching it on first use.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The peer, or null when the element type has no peer.</returns>
    public static AutomationPeer? CreatePeerForElement(ContentElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.GetAutomationPeer();
    }

    /// <summary>Gets the peer for an element only if it was already created.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The cached peer, or null.</returns>
    public static AutomationPeer? FromElement(ContentElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element.PeekAutomationPeer();
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.SynchronizedInput ? _synchronizedInputPattern ??= new MS.Internal.Automation.SynchronizedInputAdaptor(Owner) : null;

    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore() => AutomationProperties.GetAcceleratorKey(Owner);

    /// <inheritdoc/>
    protected override string GetAccessKeyCore() => AutomationProperties.GetAccessKey(Owner);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override string GetAutomationIdCore() => string.Empty;

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore() => Rect.Empty;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => [];

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override Point GetClickablePointCore() => new(double.NaN, double.NaN);

    /// <inheritdoc/>
    protected override AutomationHeadingLevel GetHeadingLevelCore() => AutomationProperties.GetHeadingLevel(Owner);

    /// <inheritdoc/>
    protected override string GetHelpTextCore() => string.Empty;

    /// <inheritdoc/>
    protected override string GetItemStatusCore() => AutomationProperties.GetItemStatus(Owner);

    /// <inheritdoc/>
    protected override string GetItemTypeCore() => AutomationProperties.GetItemType(Owner);

    /// <inheritdoc/>
    protected override AutomationPeer? GetLabeledByCore() => null;

    /// <inheritdoc/>
    protected override AutomationLiveSetting GetLiveSettingCore() => AutomationProperties.GetLiveSetting(Owner);

    /// <inheritdoc/>
    protected override string GetNameCore() => AutomationProperties.GetName(Owner);

    /// <inheritdoc/>
    protected override AutomationOrientation GetOrientationCore() => AutomationOrientation.None;

    /// <inheritdoc/>
    protected override int GetPositionInSetCore() => 0;

    /// <inheritdoc/>
    protected override int GetSizeOfSetCore() => 0;

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Owner.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => true;

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;

    /// <inheritdoc/>
    protected override bool IsDialogCore() => false;

    /// <inheritdoc/>
    protected override bool IsEnabledCore() => Owner.IsEnabled;

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore() => Owner.Focusable && Owner.IsEnabled;

    /// <inheritdoc/>
    protected override bool IsOffscreenCore() => false;

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => false;

    /// <inheritdoc/>
    protected override bool IsRequiredForFormCore() => false;

    /// <inheritdoc/>
    protected override void SetFocusCore() => _ = Owner.Focus();
}
