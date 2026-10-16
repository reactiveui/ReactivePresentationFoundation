// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Keeps visited tab occurrences under a stable content region.</summary>
internal sealed class RetainedTabPresentation
{
    /// <summary>Stores presentations by container identity rather than item equality.</summary>
    private readonly Dictionary<TabItem, Entry> _entries = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>Gets the shared content region.</summary>
    internal Grid Host { get; } = new();

    /// <summary>Refreshes existing presentations and realizes the selected occurrence.</summary>
    /// <param name="owner">The tab control.</param>
    /// <param name="tabs">The currently connected occurrences.</param>
    /// <param name="selected">The selected occurrence.</param>
    internal void Refresh(TabControl owner, TabItem[] tabs, TabItem? selected)
    {
        var restoreFocus = false;
        foreach (var tab in tabs)
        {
            restoreFocus |= RefreshTab(owner, tab, ReferenceEquals(tab, selected));
        }

        if (!restoreFocus)
        {
            return;
        }

        _ = selected?.Focus();
    }

    /// <summary>Releases an occurrence and its generated presentation.</summary>
    /// <param name="tab">The removed or replaced occurrence.</param>
    internal void Release(TabItem tab)
    {
        if (!_entries.Remove(tab, out var entry))
        {
            return;
        }

        entry.Presenter.Visibility = Visibility.Collapsed;
        entry.Presenter.Content = null;
        entry.Presenter.ContentTemplate = null;
        entry.ContextBinding.Dispose();
        entry.Presenter.DataContext = null;
        _ = Host.Children.Remove(entry.Presenter);
    }

    /// <summary>Releases all retained presentations.</summary>
    internal void Clear()
    {
        var tabs = new TabItem[_entries.Count];
        _entries.Keys.CopyTo(tabs, 0);
        foreach (var tab in tabs)
        {
            Release(tab);
        }
    }

    /// <summary>Determines whether a presenter owns the focused element's visual tree.</summary>
    /// <param name="presenter">The presentation host.</param>
    /// <returns>Whether keyboard focus lies in the host.</returns>
    private static bool ContainsFocus(ContentPresenter presenter)
    {
        for (var visual = Keyboard.GetContainingVisual(Keyboard.FocusedElement); visual is not null; visual = visual.VisualParent)
        {
            if (ReferenceEquals(visual, presenter))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates one occurrence's presenter and context subscription.</summary>
    /// <param name="tab">The content container.</param>
    /// <param name="template">The explicit template.</param>
    /// <param name="selector">The template selector.</param>
    /// <param name="format">The textual format.</param>
    /// <returns>The retained presentation.</returns>
    private static Entry CreateEntry(TabItem tab, DataTemplate? template, DataTemplateSelector? selector, string? format)
    {
        var resolved = template ?? selector?.SelectTemplate(tab.Content, tab);
        var content = resolved is not null || tab.Content is UIElement || tab.Content is null || format is null
            ? tab.Content
            : string.Format(Globalization.CultureInfo.CurrentCulture, format, tab.Content);
        var presenter = new ContentPresenter { ContentTemplate = resolved, Content = content };
        var contextBinding = (Data.BindingExpression)presenter.SetBinding(FrameworkElement.DataContextProperty, new Data.Binding(nameof(FrameworkElement.DataContext)) { Source = tab });
        return new(tab.Content, template, selector, format, presenter, contextBinding);
    }

    /// <summary>Updates a retained presenter without changing its content tree.</summary>
    /// <param name="owner">The tab control.</param>
    /// <param name="tab">The content container.</param>
    /// <param name="entry">The retained presentation.</param>
    /// <param name="active">Whether the occurrence is selected.</param>
    /// <returns>Whether the newly hidden presenter contains focus.</returns>
    private static bool UpdatePresenter(TabControl owner, TabItem tab, Entry entry, bool active)
    {
        var host = entry.Presenter;
        host.Foreground = tab.Foreground;
        host.FontSize = tab.FontSize;
        host.Padding = owner.Padding;
        var restoreFocus = !active && ContainsFocus(host);
        host.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        return restoreFocus;
    }

    /// <summary>Refreshes one occurrence and reports whether its focus needs restoring.</summary>
    /// <param name="owner">The tab control.</param>
    /// <param name="tab">The content container.</param>
    /// <param name="active">Whether the occurrence is selected.</param>
    /// <returns>Whether focus was held by hidden or replaced content.</returns>
    private bool RefreshTab(TabControl owner, TabItem tab, bool active)
    {
        var ownsTemplate = tab.ContentTemplate is not null || tab.ContentTemplateSelector is not null;
        var template = ownsTemplate ? tab.ContentTemplate : owner.ContentTemplate;
        var selector = ownsTemplate ? tab.ContentTemplateSelector : owner.ContentTemplateSelector;
        var format = tab.ContentStringFormat ?? owner.ContentStringFormat;
        _ = _entries.TryGetValue(tab, out var entry);
        var restoreFocus = false;
        if (entry is { } existing && !existing.Matches(tab.Content, template, selector, format))
        {
            restoreFocus = ContainsFocus(existing.Presenter);
            Release(tab);
            entry = null;
        }

        if (entry is null && active)
        {
            entry = CreateEntry(tab, template, selector, format);
            _entries.Add(tab, entry);
            _ = Host.Children.Add(entry.Presenter);
        }

        if (entry is null)
        {
            return restoreFocus;
        }

        restoreFocus |= UpdatePresenter(owner, tab, entry, active);
        return restoreFocus;
    }

    /// <summary>Stores the inputs that own one generated presentation.</summary>
    /// <param name="content">The original content identity.</param>
    /// <param name="template">The explicit template.</param>
    /// <param name="selector">The template selector.</param>
    /// <param name="format">The textual format.</param>
    /// <param name="presenter">The retained host.</param>
    /// <param name="contextBinding">The tab context subscription.</param>
    private sealed class Entry(object? content, DataTemplate? template, DataTemplateSelector? selector, string? format, ContentPresenter presenter, IDisposable contextBinding)
    {
        /// <summary>Gets the retained presenter.</summary>
        internal ContentPresenter Presenter { get; } = presenter;

        /// <summary>Gets the tab context subscription.</summary>
        internal IDisposable ContextBinding { get; } = contextBinding;

        /// <summary>Checks whether presentation inputs still describe the same tree.</summary>
        /// <param name="currentContent">The current content.</param>
        /// <param name="currentTemplate">The current template.</param>
        /// <param name="currentSelector">The current selector.</param>
        /// <param name="currentFormat">The current format.</param>
        /// <returns>Whether the presentation can be reused.</returns>
        internal bool Matches(object? currentContent, DataTemplate? currentTemplate, DataTemplateSelector? currentSelector, string? currentFormat) =>
            ReferenceEquals(content, currentContent) && ReferenceEquals(template, currentTemplate) &&
            ReferenceEquals(selector, currentSelector) && format == currentFormat;
    }
}
