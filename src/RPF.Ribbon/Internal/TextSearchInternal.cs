// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/TextSearchInternal.cs.
using System.Globalization;
using System.Windows.Controls.Ribbon;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Xml;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>
/// Almost the same as the text search of the framework, except for the public properties, which are read from it. The text search finds the items of a set
/// the user types the prefix of; this one also searches the items of the categories of a gallery.
/// </summary>
internal sealed class TextSearchInternal : DependencyObject
{
    /// <summary>The interval of a double click, in milliseconds, of the desktops that have no setting for it: the default of Windows.</summary>
    private const int DefaultDoubleClickMilliseconds = 500;

    /// <summary>The number of double click intervals after which the search forgets what the user typed.</summary>
    private const int TimeoutDoubleClicks = 2;

    /// <summary>The capacity of the list of the typed characters.</summary>
    private const int TypedCharactersCapacity = 10;

    /// <summary>The key that writes the property that holds the instance attached to an items control.</summary>
    private static readonly DependencyPropertyKey TextSearchInternalInstancePropertyKey =
        DependencyProperty.RegisterAttachedReadOnly(
            "TextSearchInternalInstance",
            typeof(TextSearchInternal),
            typeof(TextSearchInternal),
            new FrameworkPropertyMetadata(default(object)));

    /// <summary>The property that holds the instance attached to an items control, so that the instance lives as long as the control.</summary>
    private static readonly DependencyProperty TextSearchInternalInstanceProperty = TextSearchInternalInstancePropertyKey.DependencyProperty;

    /// <summary>The element that evaluates the path of the text of an item.</summary>
    [ThreadStatic]
    private static DummyObject _dummyElement;

    /// <summary>The items control the instance is attached to.</summary>
    private readonly ItemsControl _attachedTo;

    /// <summary>The characters typed so far, one entry for each character.</summary>
    private readonly List<string> _charsEntered = [with(TypedCharactersCapacity)];

    /// <summary>The characters typed so far, as the prefix the items are searched for.</summary>
    private string _prefix;

    /// <summary>Whether the user started typing and the search has not timed out yet.</summary>
    private bool _isActive;

    /// <summary>The index of the item that matched last.</summary>
    private int _matchedItemIndex;

    /// <summary>The index of the child items control that matched last, in a hierarchical search.</summary>
    private int _matchedItemsControlIndex;

    /// <summary>The timer that ends the search when the user stops typing.</summary>
    private DispatcherTimer _timeoutTimer;

    /// <summary>Initializes a new instance of the <see cref="TextSearchInternal"/> class attached to an items control.</summary>
    /// <param name="itemsControl">The items control.</param>
    private TextSearchInternal(ItemsControl itemsControl)
    {
        ArgumentNullException.ThrowIfNull(itemsControl);
        _attachedTo = itemsControl;
        ResetState();
    }

    /// <summary>Gets the element that evaluates the path of the text of an item.</summary>
    private static DummyObject DummyElement => _dummyElement ??= new();

    /// <summary>Gets the instance attached to an items control, or creates and attaches one.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <returns>The instance.</returns>
    internal static TextSearchInternal EnsureInstance(ItemsControl itemsControl)
    {
        if (itemsControl.GetValue(TextSearchInternalInstanceProperty) is TextSearchInternal instance)
        {
            return instance;
        }

        var created = new TextSearchInternal(itemsControl);
        itemsControl.SetValue(TextSearchInternalInstancePropertyKey, created);
        return created;
    }

    /// <summary>Finds the first item of an items control whose text starts with a prefix, as the editable combo box does.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="prefix">The prefix.</param>
    /// <param name="doHierarchicalSearch">Whether the text path comes from the parent items controls too.</param>
    /// <returns>The index of the item, or -1.</returns>
    internal static int FindMatchingPrefix(ItemsControl itemsControl, string prefix, bool doHierarchicalSearch)
    {
        var search = new PrefixSearch(GetPrimaryTextPath(itemsControl, doHierarchicalSearch), prefix, string.Empty, 0, false, false, false);
        return FindMatchingPrefix(itemsControl, in search, out _);
    }

    /// <summary>Finds the first item whose text starts with a prefix, in the items of an items control or in the items of its children.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="prefix">The prefix.</param>
    /// <param name="doHierarchicalSearch">Whether to search the items of the children, which are items controls.</param>
    /// <param name="matchedChildItemsControl">The child that has the item, in a hierarchical search.</param>
    /// <returns>The item, or null.</returns>
    internal static object FindMatchingPrefix(ItemsControl itemsControl, string prefix, bool doHierarchicalSearch, out ItemsControl matchedChildItemsControl)
    {
        matchedChildItemsControl = null;
        if (!doHierarchicalSearch)
        {
            var matchedIndex = FindMatchingPrefix(itemsControl, prefix, false);
            return matchedIndex == -1 ? null : itemsControl.Items[matchedIndex];
        }

        foreach (var item in itemsControl.Items)
        {
            // Filtered categories are skipped.
            if (itemsControl.ItemContainerGenerator.ContainerFromItem(item) is not ItemsControl { Visibility: Visibility.Visible } childItemsControl)
            {
                continue;
            }

            var matchedIndex = FindMatchingPrefix(childItemsControl, prefix, true);
            if (matchedIndex == -1)
            {
                continue;
            }

            matchedChildItemsControl = childItemsControl;
            return childItemsControl.Items[matchedIndex];
        }

        return null;
    }

    /// <summary>Gets the text of an item the way the search reads it, which needs no bindings of the user.</summary>
    /// <param name="itemsControl">The items control that has the item.</param>
    /// <param name="item">The item.</param>
    /// <param name="doHierarchicalSearch">Whether the text path comes from the parent items controls too.</param>
    /// <returns>The text; empty for no item.</returns>
    internal static string GetPrimaryTextFromItem(ItemsControl itemsControl, object item, bool doHierarchicalSearch) =>
        item is null ? string.Empty : GetPrimaryText(item, GetPrimaryTextPath(itemsControl, doHierarchicalSearch));

    /// <summary>Gets the text of an element for the accessibility: the attached search text, or its string form.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The text.</returns>
    internal static string GetPrimaryText(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var text = (string)element.GetValue(TextSearch.TextProperty);
        return string.IsNullOrEmpty(text) ? element.ToString() : text;
    }

    /// <summary>Gets the time after which the search forgets what the user typed: twice the interval of a double click of the system.</summary>
    /// <returns>The time.</returns>
    internal static TimeSpan GetTimeout() =>
        TimeSpan.FromMilliseconds((OperatingSystem.IsWindows() ? NativeMethods.GetDoubleClickTime() : DefaultDoubleClickMilliseconds) * TimeoutDoubleClicks);

    /// <summary>
    /// Searches the items of the child items controls, which are the categories of a gallery, for the first item that starts with the characters typed,
    /// and moves the focus to it.
    /// </summary>
    /// <param name="nextChar">The character the user typed.</param>
    /// <returns>True when an item matched.</returns>
    internal bool DoHierarchicalSearch(string nextChar)
    {
        var repeatedChar = IsRepeatedCharacter(nextChar);
        var startItemsControlIndex = _isActive ? _matchedItemsControlIndex : 0;
        var itemCount = _attachedTo.Items.Count;
        for (var currentIndex = startItemsControlIndex; currentIndex < itemCount;)
        {
            // Filtered categories are skipped.
            if (_attachedTo.ItemContainerGenerator.ContainerFromIndex(currentIndex) is ItemsControl { Visibility: Visibility.Visible } childItemsControl
                && SearchChild(childItemsControl, currentIndex, startItemsControlIndex, nextChar, repeatedChar))
            {
                return true;
            }

            // Moving next wraps around at the end of the container, and the search stops where it started, but only after the first pass.
            currentIndex = currentIndex + 1 >= itemCount ? 0 : currentIndex + 1;
            if (currentIndex == startItemsControlIndex)
            {
                break;
            }
        }

        return false;
    }

    /// <summary>Searches the items of the attached items control for the first item that starts with the characters typed, and moves the focus to it.</summary>
    /// <param name="nextChar">The character the user typed.</param>
    /// <returns>True when an item matched.</returns>
    internal bool DoSearch(string nextChar)
    {
        // An active search continues with the item that matched.
        var startItemIndex = _isActive ? _matchedItemIndex : 0;
        var search = new PrefixSearch(GetPrimaryTextPath(_attachedTo, false), _prefix, nextChar, startItemIndex, IsRepeatedCharacter(nextChar), false, false);
        var matchedItemIndex = FindMatchingPrefix(_attachedTo, in search, out var wasNewCharUsed);
        if (matchedItemIndex != -1)
        {
            // The focus does not move when the match is the item the search is at.
            if (!_isActive || matchedItemIndex != startItemIndex)
            {
                _ = RibbonHelper.NavigateToItem(_attachedTo, matchedItemIndex, null);
                _matchedItemIndex = matchedItemIndex;
            }

            AcceptCharacter(nextChar, wasNewCharUsed);
        }

        // The timeout only needs to be reset when the search is active: after a failed match there is no state to reset.
        if (_isActive)
        {
            ResetTimeout();
        }

        return matchedItemIndex != -1;
    }

    /// <summary>Removes the last character typed from the prefix, which the backspace key does.</summary>
    /// <returns>True when a character was removed.</returns>
    internal bool DeleteLastCharacter()
    {
        if (!_isActive || _charsEntered.Count == 0)
        {
            return false;
        }

        // The prefix loses as many characters as the last entry has.
        var lastChar = _charsEntered[^1];
        _charsEntered.RemoveAt(_charsEntered.Count - 1);
        _prefix = _prefix[..(_prefix.Length - lastChar.Length)];
        ResetTimeout();
        return true;
    }

    /// <summary>Gets the prefix the search has at this time.</summary>
    /// <returns>The prefix.</returns>
    internal string GetCurrentPrefix() => _prefix;

    /// <summary>
    /// Searches the items of an items control for the first item whose text starts with a prefix. An item that matches the new character is accepted;
    /// when the new character repeats the last one, the next item that matches the old prefix is accepted, so that typing a letter again cycles
    /// through the items that start with it.
    /// </summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="search">What to search for, and where to start.</param>
    /// <param name="wasNewCharUsed">Set to whether the new prefix matched.</param>
    /// <returns>The index of the item, or -1.</returns>
    private static int FindMatchingPrefix(ItemsControl itemsControl, in PrefixSearch search, out bool wasNewCharUsed)
    {
        wasNewCharUsed = false;
        var itemCollection = itemsControl.Items;
        var count = itemCollection.Count;
        var newPrefix = search.Prefix + search.NewChar;

        // With no items there is nothing to match, and an empty prefix would match anything.
        if (count == 0 || string.IsNullOrEmpty(newPrefix))
        {
            return -1;
        }

        var cultureInfo = GetCulture(itemsControl);
        var fallbackMatchIndex = -1;
        var firstItem = true;
        for (var currentIndex = search.StartItemIndex; currentIndex < count;)
        {
            if (itemCollection[currentIndex] is { } item)
            {
                var itemString = GetPrimaryText(item, search.PrimaryTextPath);

                // An item that matches the new prefix ends the search.
                if (StartsWith(itemString, newPrefix, cultureInfo))
                {
                    wasNewCharUsed = true;
                    return currentIndex;
                }

                if (search.LookForFallbackMatchToo)
                {
                    RecordFallbackMatch(itemString, currentIndex, in search, cultureInfo, ref firstItem, ref fallbackMatchIndex);
                }
            }

            // The search stops where it started, but only after the first pass: the start item is processed.
            currentIndex = NextIndex(currentIndex, count, search.InHierarchicalSearch);
            if (currentIndex == search.StartItemIndex)
            {
                break;
            }
        }

        // When the new prefix matched nothing, the item that matched the old prefix is the match.
        return fallbackMatchIndex;
    }

    /// <summary>
    /// Remembers the first item that matches the old prefix, which is accepted when the new prefix matches nothing. The search for it starts after
    /// the current item, and it needs an old prefix; in a hierarchical search the first item counts too.
    /// </summary>
    /// <param name="itemString">The text of the item.</param>
    /// <param name="index">The index of the item.</param>
    /// <param name="search">What to search for.</param>
    /// <param name="cultureInfo">The culture of the comparison.</param>
    /// <param name="firstItem">Whether the item is the first of the items searched.</param>
    /// <param name="fallbackMatchIndex">The index of the item that matched the old prefix, or -1.</param>
    private static void RecordFallbackMatch(string itemString, int index, in PrefixSearch search, CultureInfo cultureInfo, ref bool firstItem, ref int fallbackMatchIndex)
    {
        if ((firstItem && !search.FallbackFirstItemToo) || string.IsNullOrEmpty(search.Prefix))
        {
            firstItem = false;
            return;
        }

        if (fallbackMatchIndex != -1 || !StartsWith(itemString, search.Prefix, cultureInfo))
        {
            return;
        }

        fallbackMatchIndex = index;
    }

    /// <summary>Moves on to the next index, wrapping around at the end except in a hierarchical search, which moves on to the next child.</summary>
    /// <param name="index">The index.</param>
    /// <param name="count">The number of items.</param>
    /// <param name="inHierarchicalSearch">Whether the search is in a child.</param>
    /// <returns>The next index.</returns>
    private static int NextIndex(int index, int count, bool inHierarchicalSearch) => !inHierarchicalSearch && index + 1 >= count ? 0 : index + 1;

    /// <summary>Tells whether a text starts with a prefix, ignoring the case.</summary>
    /// <param name="text">The text.</param>
    /// <param name="prefix">The prefix.</param>
    /// <param name="cultureInfo">The culture of the comparison.</param>
    /// <returns>True when it does.</returns>
    private static bool StartsWith(string text, string prefix, CultureInfo cultureInfo) => text?.StartsWith(prefix, true, cultureInfo) == true;

    /// <summary>Gets the path of the text of the items of an items control.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="doHierarchicalSearch">Whether the path may come from the parent and the grandparent items controls.</param>
    /// <returns>The path; null or empty for none.</returns>
    private static string GetPrimaryTextPath(ItemsControl itemsControl, bool doHierarchicalSearch)
    {
        var primaryTextPath = (string)itemsControl.GetValue(TextSearch.TextPathProperty);
        if (string.IsNullOrEmpty(primaryTextPath))
        {
            primaryTextPath = itemsControl.DisplayMemberPath;
        }

        if (!string.IsNullOrEmpty(primaryTextPath) || !doHierarchicalSearch)
        {
            return primaryTextPath;
        }

        // The parent items control and then its parent supply the path.
        var parentItemsControl = ItemsControl.ItemsControlFromItemContainer(itemsControl);
        if (parentItemsControl is not null)
        {
            primaryTextPath = (string)parentItemsControl.GetValue(TextSearch.TextPathProperty);
        }

        if (!string.IsNullOrEmpty(primaryTextPath))
        {
            return primaryTextPath;
        }

        var grandParentItemsControl = parentItemsControl is null ? null : ItemsControl.ItemsControlFromItemContainer(parentItemsControl);
        return grandParentItemsControl is null ? primaryTextPath : (string)grandParentItemsControl.GetValue(TextSearch.TextPathProperty);
    }

    /// <summary>
    /// Gets the text of an item: the attached search text, else the text the path of the items gives, else the text of the item as an element, else
    /// its string form.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="primaryTextPath">The path of the text of an item.</param>
    /// <returns>The text.</returns>
    private static string GetPrimaryText(object item, string primaryTextPath)
    {
        if (item is DependencyObject itemObject && (string)itemObject.GetValue(TextSearch.TextProperty) is { Length: > 0 } primaryText)
        {
            return primaryText;
        }

        if (string.IsNullOrEmpty(primaryTextPath))
        {
            return ConvertToPlainText(item);
        }

        // The path is evaluated by a binding of a dummy element to the item.
        DummyElement.DataContext = item;
        DummyElement.SetBindingPath(primaryTextPath);
        return ConvertToPlainText(DummyElement.Content);
    }

    /// <summary>Converts an object to plain text, which WPF does with an internal method of the element.</summary>
    /// <param name="o">The object.</param>
    /// <returns>The text.</returns>
    private static string ConvertToPlainText(object o) => o switch
    {
        null => string.Empty,
        HeaderedContentControl headeredContent => ConvertToPlainText(headeredContent.Header),
        ContentControl content => ConvertToPlainText(content.Content),
        HeaderedItemsControl headeredItems => ConvertToPlainText(headeredItems.Header),
        TextBlock textBlock => textBlock.Text,
        TextBox textBox => textBox.Text,
        _ => o.ToString(),
    };

    /// <summary>Gets the culture of an element, which the comparison of the text uses.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The culture, or null when the language has none.</returns>
    private static CultureInfo GetCulture(DependencyObject element)
    {
        if (element.GetValue(FrameworkElement.LanguageProperty) is not XmlLanguage language)
        {
            return null;
        }

        try
        {
            return language.GetSpecificCulture();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Searches the items of one child of a hierarchical search.</summary>
    /// <param name="childItemsControl">The child.</param>
    /// <param name="currentIndex">The index of the child.</param>
    /// <param name="startItemsControlIndex">The index of the child the search started at.</param>
    /// <param name="nextChar">The character the user typed.</param>
    /// <param name="repeatedChar">Whether the character repeats the last one.</param>
    /// <returns>True when an item matched, which ends the search.</returns>
    private bool SearchChild(ItemsControl childItemsControl, int currentIndex, int startItemsControlIndex, string nextChar, bool repeatedChar)
    {
        // An active search continues with the item that matched.
        var startItemIndex = _isActive ? _matchedItemIndex : 0;
        var search = new PrefixSearch(
            GetPrimaryTextPath(childItemsControl, true),
            _prefix,
            nextChar,
            startItemIndex,
            repeatedChar,
            true,
            currentIndex != startItemsControlIndex);
        var matchedItemIndex = FindMatchingPrefix(childItemsControl, in search, out var wasNewCharUsed);
        if (matchedItemIndex != -1)
        {
            // The focus does not move when the match is the item the search is at.
            if (!_isActive || matchedItemIndex != startItemIndex || currentIndex != startItemsControlIndex)
            {
                _ = RibbonHelper.NavigateToItem(childItemsControl, matchedItemIndex, null);
                _matchedItemIndex = matchedItemIndex;
                _matchedItemsControlIndex = currentIndex;
            }

            AcceptCharacter(nextChar, wasNewCharUsed);
        }

        // The timeout only needs to be reset when the search is active: after a failed match there is no state to reset.
        if (_isActive)
        {
            ResetTimeout();
        }

        if (matchedItemIndex != -1)
        {
            return true;
        }

        // The next child starts with its first item.
        _matchedItemIndex = 0;
        return false;
    }

    /// <summary>Tells whether a character repeats the last character typed, which makes the search cycle through the items.</summary>
    /// <param name="nextChar">The character.</param>
    /// <returns>True when it repeats.</returns>
    private bool IsRepeatedCharacter(string nextChar) =>
        _charsEntered.Count > 0 && (GetCulture(_attachedTo) ?? CultureInfo.CurrentCulture).CompareInfo.Compare(_charsEntered[^1], nextChar, CompareOptions.IgnoreCase) == 0;

    /// <summary>Keeps the character in the prefix when it matched, and starts the search.</summary>
    /// <param name="nextChar">The character.</param>
    /// <param name="wasNewCharUsed">Whether the new prefix matched.</param>
    private void AcceptCharacter(string nextChar, bool wasNewCharUsed)
    {
        if (wasNewCharUsed)
        {
            _prefix += nextChar;
            _charsEntered.Add(nextChar);
        }

        // The user started typing, with success, so the search is active.
        _isActive = true;
    }

    /// <summary>Starts the timer that ends the search, or restarts it.</summary>
    private void ResetTimeout()
    {
        if (_timeoutTimer is null)
        {
            _timeoutTimer = new(DispatcherPriority.Normal);
            _timeoutTimer.Tick += OnTimeout;
        }
        else
        {
            _timeoutTimer.Stop();
        }

        _timeoutTimer.Interval = GetTimeout();
        _timeoutTimer.Start();
    }

    /// <summary>Forgets what the user typed once the time ran out.</summary>
    /// <param name="sender">The timer.</param>
    /// <param name="e">The event data.</param>
    private void OnTimeout(object sender, EventArgs e) => ResetState();

    /// <summary>Returns the search to the state before the user typed.</summary>
    private void ResetState()
    {
        _isActive = false;
        _prefix = string.Empty;
        _matchedItemIndex = -1;
        _matchedItemsControlIndex = -1;
        _charsEntered.Clear();
        _timeoutTimer?.Stop();
        _timeoutTimer = null;
    }

    /// <summary>What to search the items of an items control for, and where to start.</summary>
    /// <param name="PrimaryTextPath">The path of the text of an item.</param>
    /// <param name="Prefix">The characters typed before.</param>
    /// <param name="NewChar">The character typed now.</param>
    /// <param name="StartItemIndex">The index to start at.</param>
    /// <param name="LookForFallbackMatchToo">Whether an item that matches the old prefix is accepted when none matches the new one.</param>
    /// <param name="InHierarchicalSearch">Whether the items control is a child, so that the search does not wrap around at its end.</param>
    /// <param name="FallbackFirstItemToo">Whether the first item counts for the fallback match.</param>
    private readonly record struct PrefixSearch(
        string PrimaryTextPath,
        string Prefix,
        string NewChar,
        int StartItemIndex,
        bool LookForFallbackMatchToo,
        bool InHierarchicalSearch,
        bool FallbackFirstItemToo);

    /// <summary>An element that reads the text of an item through the path of the text, by a binding to the item.</summary>
    private sealed class DummyObject : FrameworkElement
    {
        /// <summary>Identifies the content dependency property, which the binding sets.</summary>
        private static readonly DependencyProperty ContentProperty = DependencyProperty.Register(nameof(Content), typeof(object), typeof(DummyObject));

        /// <summary>The path the binding has now.</summary>
        private string _bindingPath;

        /// <summary>Gets the value the binding read.</summary>
        internal object Content => GetValue(ContentProperty);

        /// <summary>Sets the path of the binding, which replaces the binding when it differs from the current one.</summary>
        /// <param name="path">The path.</param>
        internal void SetBindingPath(string path)
        {
            if (string.Equals(_bindingPath, path, StringComparison.Ordinal))
            {
                return;
            }

            _bindingPath = path;
            var binding = new Binding { Mode = BindingMode.OneWay };
            if (DataContext is XmlNode)
            {
                // The items that are XML nodes need an XPath, as the selector uses for them.
                binding.XPath = path;
                binding.Path = new("/InnerText");
            }
            else
            {
                binding.Path = new(path);
            }

            _ = SetBinding(ContentProperty, binding);
        }
    }
}
