// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonKeyTipAndContentSyncHelper.cs.
using System.Globalization;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Keeps the key tip of a control and the access key in the text of its content the same.</summary>
internal static class KeyTipAndContentSyncHelper
{
    /// <summary>Decides which of the key tip and the content leads, and brings the other into line.</summary>
    /// <param name="syncElement">The control.</param>
    /// <param name="contentProperty">The property that holds the content.</param>
    internal static void Sync(ISyncKeyTipAndContent syncElement, DependencyProperty contentProperty)
    {
        if (syncElement.SyncingKeyTipAndContent)
        {
            return;
        }

        var element = (DependencyObject)syncElement;
        try
        {
            syncElement.SyncingKeyTipAndContent = true;
            if (!syncElement.KeepKeyTipAndContentInSync)
            {
                ChooseSource(syncElement, element, contentProperty);
            }

            element.CoerceValue(contentProperty);
            element.CoerceValue(KeyTipService.KeyTipProperty);
        }
        finally
        {
            syncElement.SyncingKeyTipAndContent = false;
        }
    }

    /// <summary>Brings the content into line when the key tip changed.</summary>
    /// <param name="syncElement">The control.</param>
    /// <param name="contentProperty">The property that holds the content.</param>
    internal static void OnKeyTipChanged(ISyncKeyTipAndContent syncElement, DependencyProperty contentProperty)
    {
        if (syncElement.SyncingKeyTipAndContent)
        {
            return;
        }

        if (syncElement.KeepKeyTipAndContentInSync)
        {
            syncElement.KeepKeyTipAndContentInSync = false;
            if (syncElement.IsKeyTipSyncSource)
            {
                ((DependencyObject)syncElement).CoerceValue(contentProperty);
            }
        }

        Sync(syncElement, contentProperty);
    }

    /// <summary>Takes the key tip from the access key in the content when the content leads.</summary>
    /// <param name="syncElement">The control.</param>
    /// <param name="baseValue">The key tip that was set.</param>
    /// <param name="contentProperty">The property that holds the content.</param>
    /// <returns>The key tip.</returns>
    internal static object CoerceKeyTip(ISyncKeyTipAndContent syncElement, object baseValue, DependencyProperty contentProperty)
    {
        if (!syncElement.KeepKeyTipAndContentInSync || syncElement.IsKeyTipSyncSource)
        {
            return baseValue;
        }

        syncElement.KeepKeyTipAndContentInSync = false;
        if (!string.IsNullOrEmpty((string)baseValue) || ((DependencyObject)syncElement).GetValue(contentProperty) is not string stringContent)
        {
            return baseValue;
        }

        var accessIndex = RibbonHelper.FindAccessKeyMarker(stringContent);
        if (accessIndex < 0 || accessIndex >= stringContent.Length - 1)
        {
            return baseValue;
        }

        syncElement.KeepKeyTipAndContentInSync = true;
        return StringInfo.GetNextTextElement(stringContent, accessIndex + 1);
    }

    /// <summary>Brings the key tip into line when the content changed.</summary>
    /// <param name="syncElement">The control.</param>
    /// <param name="contentProperty">The property that holds the content.</param>
    internal static void OnContentPropertyChanged(ISyncKeyTipAndContent syncElement, DependencyProperty contentProperty)
    {
        if (syncElement.SyncingKeyTipAndContent)
        {
            return;
        }

        if (syncElement.KeepKeyTipAndContentInSync)
        {
            syncElement.KeepKeyTipAndContentInSync = false;
            if (!syncElement.IsKeyTipSyncSource)
            {
                ((DependencyObject)syncElement).CoerceValue(KeyTipService.KeyTipProperty);
            }
        }

        Sync(syncElement, contentProperty);
    }

    /// <summary>Puts the access key into the content when the key tip leads.</summary>
    /// <param name="syncElement">The control.</param>
    /// <param name="baseValue">The content that was set.</param>
    /// <returns>The content.</returns>
    internal static object CoerceContentProperty(ISyncKeyTipAndContent syncElement, object baseValue)
    {
        if (!syncElement.KeepKeyTipAndContentInSync || !syncElement.IsKeyTipSyncSource)
        {
            return baseValue;
        }

        syncElement.KeepKeyTipAndContentInSync = false;
        if (baseValue is not string stringContent || RibbonHelper.FindAccessKeyMarker(stringContent) >= 0)
        {
            return baseValue;
        }

        var keyTip = KeyTipService.GetKeyTip((DependencyObject)syncElement);
        if (string.IsNullOrEmpty(keyTip))
        {
            return baseValue;
        }

        var accessorIndex = stringContent.IndexOf(keyTip[0]);
        if (accessorIndex < 0)
        {
            return baseValue;
        }

        syncElement.KeepKeyTipAndContentInSync = true;
        return $"{stringContent[..accessorIndex]}_{stringContent[accessorIndex..]}";
    }

    /// <summary>Decides from the key tip and the text of the content which of the two the other follows.</summary>
    /// <param name="syncElement">The control.</param>
    /// <param name="element">The control as a dependency object.</param>
    /// <param name="contentProperty">The property that holds the content.</param>
    private static void ChooseSource(ISyncKeyTipAndContent syncElement, DependencyObject element, DependencyProperty contentProperty)
    {
        if (element.GetValue(contentProperty) is not string stringContent)
        {
            return;
        }

        var keyTip = KeyTipService.GetKeyTip(element);
        var accessKeyIndex = RibbonHelper.FindAccessKeyMarker(stringContent);
        if (!string.IsNullOrEmpty(keyTip))
        {
            if (accessKeyIndex == -1 && stringContent.Contains(keyTip[0], StringComparison.Ordinal))
            {
                syncElement.KeepKeyTipAndContentInSync = true;
                syncElement.IsKeyTipSyncSource = true;
            }
        }
        else if (accessKeyIndex != -1)
        {
            syncElement.KeepKeyTipAndContentInSync = true;
            syncElement.IsKeyTipSyncSource = false;
        }
    }
}
