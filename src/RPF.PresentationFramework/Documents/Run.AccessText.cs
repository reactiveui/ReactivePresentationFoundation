// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>Retains the private mnemonic text-container scope independently of logical children.</summary>
public partial class Run
{
    /// <summary>The private physical scope surrounding the access-key text element.</summary>
    private Run? _accessTextMnemonic;

    /// <summary>The access-text host whose private scope this outer run contains.</summary>
    private AccessText? _accessTextOwner;

    /// <summary>The outer run retaining this private scope's marker.</summary>
    private Run? _accessTextOuter;

    /// <summary>The marker offset captured before the next raw text edit.</summary>
    private int _accessTextMarker;

    /// <summary>Gets whether this scope retains the private mnemonic presentation style after transfer.</summary>
    internal bool IsAccessTextMnemonicScope { get; private set; }

    /// <summary>Extracts a private mnemonic scope before inserting it into another host.</summary>
    internal void DetachAccessTextMnemonicForMove()
    {
        if (_accessTextOuter is not { } outer)
        {
            return;
        }

        outer.Text = outer.PhysicalText.Remove(outer._accessTextMarker, _physicalText.Length + 1);
    }

    /// <summary>Gets the private scope when this run retains an AccessText mnemonic marker.</summary>
    /// <param name="marker">The marker offset in the publicly retained text.</param>
    /// <param name="length">The mnemonic text-element length.</param>
    /// <returns>The private mnemonic scope, or null for ordinary text.</returns>
    internal Run? GetAccessTextMnemonic(out int marker, out int length)
    {
        if (_accessTextMnemonic is { } retained)
        {
            marker = _accessTextMarker;
            length = retained._physicalText.Length;
            return retained;
        }

        for (var owner = Parent; owner is not null; owner = LogicalTreeHelper.GetParent(owner))
        {
            if (owner is not AccessText accessText || !accessText.TryGetRenderingMnemonic(this, out marker, out length))
            {
                continue;
            }

            var text = PhysicalText.Substring(marker + 1, length);
            _accessTextOwner = accessText;
            _accessTextMarker = marker;
            if (_accessTextMnemonic is null || !string.Equals(_accessTextMnemonic.PhysicalText, text, StringComparison.Ordinal))
            {
                if (_accessTextMnemonic is { } previous)
                {
                    _ = previous.SetContainerParentWithoutNotification(null);
                }

                _accessTextMnemonic = new(text);
                _accessTextMnemonic.IsAccessTextMnemonicScope = true;
                _accessTextMnemonic._accessTextOuter = this;
                _ = _accessTextMnemonic.SetContainerParentWithoutNotification(this);
            }

            return _accessTextMnemonic;
        }

        marker = 0;
        length = 0;
        return null;
    }

    /// <summary>Moves a complete mnemonic range replacement before its retained empty scope.</summary>
    /// <param name="text">The range replacement.</param>
    /// <returns>Whether this run is a private mnemonic scope.</returns>
    internal bool TryReplaceAccessTextMnemonicRange(string text)
    {
        if (_accessTextOuter is not { } outer)
        {
            return false;
        }

        outer.ReplaceAccessTextMnemonic(this, 0, _physicalText.Length, text, publishMnemonic: true, moveReplacementOutside: true);
        return true;
    }

    /// <summary>Replaces all private key characters through their retained outer text.</summary>
    /// <param name="text">The accepted private Run.Text value.</param>
    /// <returns>Whether this is a private mnemonic scope.</returns>
    private bool TrySetAccessTextMnemonic(string text)
    {
        if (_accessTextOuter is not { } outer)
        {
            return false;
        }

        outer.ReplaceAccessTextMnemonic(this, 0, _physicalText.Length, text, publishMnemonic: false, moveReplacementOutside: false);
        return true;
    }

    /// <summary>Edits a private key without exposing its scope as a logical child.</summary>
    /// <param name="offset">The first private character.</param>
    /// <param name="removed">The removed character count.</param>
    /// <param name="inserted">The inserted characters.</param>
    /// <returns>Whether this is a private mnemonic scope.</returns>
    private bool TryReplaceAccessTextMnemonic(int offset, int removed, string inserted)
    {
        if (_accessTextOuter is not { } outer)
        {
            return false;
        }

        outer.ReplaceAccessTextMnemonic(this, offset, removed, inserted, publishMnemonic: true, moveReplacementOutside: false);
        return true;
    }

    /// <summary>Publishes a private edit together with the outer text property that retains its marker.</summary>
    /// <param name="mnemonic">The private character scope.</param>
    /// <param name="offset">The first private character.</param>
    /// <param name="removed">The removed count.</param>
    /// <param name="inserted">The replacement characters.</param>
    /// <param name="publishMnemonic">Whether to publish the private current value.</param>
    /// <param name="moveReplacementOutside">Whether range replacement leaves the private scope empty.</param>
    private void ReplaceAccessTextMnemonic(Run mnemonic, int offset, int removed, string inserted, bool publishMnemonic, bool moveReplacementOutside)
    {
        var owner = _accessTextOwner!;
        var marker = _accessTextMarker;
        var length = mnemonic._physicalText.Length;
        var previous = CaptureDeferredCurrentValue(TextProperty);
        var observerPrevious = CapturePhysicalObserverPrevious(TextProperty, previous, GetPhysicalTextContent);
        var keyPrevious = mnemonic.CaptureDeferredCurrentValue(TextProperty);
        var keyObserverPrevious = mnemonic.CapturePhysicalObserverPrevious(TextProperty, keyPrevious, mnemonic.GetPhysicalTextContent);
        var before = mnemonic._physicalText;
        var key = moveReplacementOutside ? string.Empty : before.Remove(offset, removed).Insert(offset, inserted);
        var replacement = moveReplacementOutside
            ? $"{_physicalText[..marker]}{inserted}_{_physicalText[(marker + 1 + length)..]}"
            : _physicalText.Remove(marker + 1 + offset, removed).Insert(marker + 1 + offset, inserted);
        var container = FindExistingDetachedTextContainer();
        container?.PrepareRunEdit(mnemonic, before, offset, removed, moveReplacementOutside ? 0 : inserted.Length);
        _physicalText = replacement;
        mnemonic._physicalText = key;
        owner.UpdatePhysicalAccessKey(this, moveReplacementOutside ? marker + inserted.Length : marker, key);
        _accessTextMarker = moveReplacementOutside ? marker + inserted.Length : marker;
        var mutation = _physicalMutation;
        var keyMutation = mnemonic._physicalMutation;
        _physicalMutation = new(0, 0, 0);
        mnemonic._physicalMutation = new(offset, removed, key.Length);
        try
        {
            PublishTextRangeChange(previous, replacement, observerPrevious, preserveActivePublication: false);
            if (publishMnemonic)
            {
                mnemonic.PublishTextRangeChange(keyPrevious, key, keyObserverPrevious, preserveActivePublication: false);
            }

            NotifyChanged();
        }
        finally
        {
            _physicalMutation = mutation;
            mnemonic._physicalMutation = keyMutation;
        }
    }

    /// <summary>Shifts the private scope when characters are inserted before its marker.</summary>
    /// <param name="offset">The edited raw offset.</param>
    /// <param name="removed">The removed count.</param>
    /// <param name="inserted">The inserted count.</param>
    private void UpdateAccessTextOuterEdit(int offset, int removed, int inserted)
    {
        if (_accessTextOwner is not { } owner || _accessTextMnemonic is not { } mnemonic)
        {
            return;
        }

        if (offset + removed > _accessTextMarker)
        {
            return;
        }

        _accessTextMarker += inserted - removed;
        owner.UpdatePhysicalAccessKey(this, _accessTextMarker, mnemonic._physicalText);
    }

    /// <summary>Detaches a cached private scope when a user replaces the outer Run.Text value.</summary>
    /// <returns>The pointers whose temporary removal anchors survive the setter publications.</returns>
    private TextPointer[] InvalidateAccessTextMnemonic()
    {
        if (_accessTextOwner is not { } owner || _accessTextMnemonic is not { } mnemonic)
        {
            return [];
        }

        var container = FindExistingDetachedTextContainer();
        var snapshot = container?.GetSnapshot();
        if (!owner.InvalidatePhysicalAccessKey(this))
        {
            return [];
        }

        TextPointer[] pointers = snapshot is null ? [] : container!.PrepareAccessTextRunRemoval(snapshot, mnemonic, this);
        mnemonic._accessTextOuter = null;
        _ = mnemonic.SetContainerParentWithoutNotification(null);
        _accessTextMnemonic = null;
        return pointers;
    }
}
