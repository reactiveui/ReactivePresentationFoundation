// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Annotations;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using MS.Internal.Annotations.Anchoring;

namespace System.Windows.Controls.Primitives;

/// <summary>Provides the base class for controls that display paginated documents.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares DocumentViewerBase abstract with no abstract members; the public contract requires it.")]
[ContentProperty("Document")]
public abstract class DocumentViewerBase : Control, IAddChild, IServiceProvider
{
    /// <summary>Identifies the document displayed by the viewer.</summary>
    public static readonly DependencyProperty DocumentProperty = DependencyProperty.Register(
        nameof(Document),
        typeof(IDocumentPaginatorSource),
        typeof(DocumentViewerBase),
        new FrameworkPropertyMetadata(
            null,
            static (owner, e) => ((DocumentViewerBase)owner).DocumentChanged((IDocumentPaginatorSource?)e.OldValue, (IDocumentPaginatorSource?)e.NewValue)));

    /// <summary>Identifies the <see cref="PageCount"/> property.</summary>
    public static readonly DependencyProperty PageCountProperty;

    /// <summary>Identifies the <see cref="MasterPageNumber"/> property.</summary>
    public static readonly DependencyProperty MasterPageNumberProperty;

    /// <summary>Identifies the <see cref="CanGoToPreviousPage"/> property.</summary>
    public static readonly DependencyProperty CanGoToPreviousPageProperty;

    /// <summary>Identifies the <see cref="CanGoToNextPage"/> property.</summary>
    public static readonly DependencyProperty CanGoToNextPageProperty;

    /// <summary>Identifies the attached property that marks the master page view.</summary>
    public static readonly DependencyProperty IsMasterPageProperty = DependencyProperty.RegisterAttached(
        "IsMasterPage",
        typeof(bool),
        typeof(DocumentViewerBase),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the read-only <see cref="PageCount"/> property.</summary>
    protected static readonly DependencyPropertyKey PageCountPropertyKey;

    /// <summary>Identifies the read-only <see cref="MasterPageNumber"/> property.</summary>
    protected static readonly DependencyPropertyKey MasterPageNumberPropertyKey;

    /// <summary>Identifies the read-only <see cref="CanGoToPreviousPage"/> property.</summary>
    protected static readonly DependencyPropertyKey CanGoToPreviousPagePropertyKey;

    /// <summary>Identifies the read-only <see cref="CanGoToNextPage"/> property.</summary>
    protected static readonly DependencyPropertyKey CanGoToNextPagePropertyKey;

    /// <summary>Displays the pages when no template supplies page views.</summary>
    private readonly FrameworkElement _defaultView = new DocumentPageView();

    /// <summary>Stores the page views.</summary>
    private ReadOnlyCollection<DocumentPageView> _pageViews = new([]);

    /// <summary>Stores whether the page views are being updated, which ends a request for them that the update itself makes.</summary>
    private bool _updatingPageViews;

    /// <summary>Stores the displayed document.</summary>
    private IDocumentPaginatorSource? _document;

    /// <summary>Stores whether the default view is a visual child, which it is only while the viewer has no template.</summary>
    private bool _defaultViewAttached;

    /// <summary>Stores the print job that is under way, or null.</summary>
    private DocumentPrintJob? _printJob;

    /// <summary>Initializes static members of the <see cref="DocumentViewerBase"/> class.</summary>
    static DocumentViewerBase()
    {
        PageCountPropertyKey = RegisterKey(nameof(PageCount), 0);
        PageCountProperty = PageCountPropertyKey.DependencyProperty;
        MasterPageNumberPropertyKey = RegisterKey(nameof(MasterPageNumber), 0);
        MasterPageNumberProperty = MasterPageNumberPropertyKey.DependencyProperty;
        CanGoToPreviousPagePropertyKey = RegisterKey(nameof(CanGoToPreviousPage), false);
        CanGoToPreviousPageProperty = CanGoToPreviousPagePropertyKey.DependencyProperty;
        CanGoToNextPagePropertyKey = RegisterKey(nameof(CanGoToNextPage), false);
        CanGoToNextPageProperty = CanGoToNextPagePropertyKey.DependencyProperty;
        Bind(NavigationCommands.PreviousPage, static v => v.OnPreviousPageCommand(), static v => v.CanGoToPreviousPage);
        Bind(NavigationCommands.NextPage, static v => v.OnNextPageCommand(), static v => v.CanGoToNextPage);
        Bind(NavigationCommands.FirstPage, static v => v.OnFirstPageCommand(), static _ => true);
        Bind(NavigationCommands.LastPage, static v => v.OnLastPageCommand(), static _ => true);
        Bind(ApplicationCommands.Print, static v => v.OnPrintCommand(), static v => v.Document is not null && !v.IsPrintInProgress);
        Bind(ApplicationCommands.CancelPrint, static v => v.OnCancelPrintCommand(), static v => v.IsPrintInProgress);
        CommandManager.RegisterClassCommandBinding(
            typeof(DocumentViewerBase),
            new(NavigationCommands.GoToPage, static (s, e) => ExecuteGoToPage((DocumentViewerBase)s, e.Parameter), static (_, e) => e.CanExecute = true));
    }

    /// <summary>Occurs when the page view collection changes.</summary>
    public event EventHandler? PageViewsChanged;

    /// <summary>Gets or sets the document to display.</summary>
    public IDocumentPaginatorSource? Document { get => _document; set => SetValue(DocumentProperty, value); }

    /// <summary>Gets the number of pages currently available.</summary>
    public int PageCount => (int)GetValue(PageCountProperty)!;

    /// <summary>Gets the one-based number of the master page, or zero without content.</summary>
    public virtual int MasterPageNumber => (int)GetValue(MasterPageNumberProperty)!;

    /// <summary>Gets a value indicating whether the master page can move to the previous page.</summary>
    public virtual bool CanGoToPreviousPage => (bool)GetValue(CanGoToPreviousPageProperty)!;

    /// <summary>Gets a value indicating whether the master page can move to the next page.</summary>
    public virtual bool CanGoToNextPage => (bool)GetValue(CanGoToNextPageProperty)!;

    /// <summary>Gets the page views of the viewer.</summary>
    public ReadOnlyCollection<DocumentPageView> PageViews
    {
        get
        {
            if (_pageViews.Count == 0 && !_updatingPageViews)
            {
                UpdatePageViews();
            }

            return _pageViews;
        }
    }

    /// <summary>Gets a value indicating whether a print job is under way, which enables CancelPrint and disables Print.</summary>
    internal virtual bool IsPrintInProgress => _printJob is not null;

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren => _document is null ? Panel.EmptyLogicalChildren : new SingleChildEnumerator(_document);

    /// <summary>Gets whether the element is the master page view.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The attached value.</returns>
    public static bool GetIsMasterPage(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsMasterPageProperty)!;
    }

    /// <summary>Marks the element as the master page view.</summary>
    /// <param name="element">The element to write.</param>
    /// <param name="value">The value.</param>
    public static void SetIsMasterPage(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsMasterPageProperty, value);
    }

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdatePageViews();
    }

    /// <summary>Moves the master page to the previous page.</summary>
    public void PreviousPage() => OnPreviousPageCommand();

    /// <summary>Moves the master page to the next page.</summary>
    public void NextPage() => OnNextPageCommand();

    /// <summary>Moves the master page to the first page.</summary>
    public void FirstPage() => OnFirstPageCommand();

    /// <summary>Moves the master page to the last page.</summary>
    public void LastPage() => OnLastPageCommand();

    /// <summary>Moves the master page to a page.</summary>
    /// <param name="pageNumber">The one-based page number.</param>
    public void GoToPage(int pageNumber) => OnGoToPageCommand(pageNumber);

    /// <summary>Shows the print dialog and prints the document; this is the Print command.</summary>
    public void Print() => OnPrintCommand();

    /// <summary>Cancels the print job that is under way; this is the CancelPrint command.</summary>
    public void CancelPrint() => OnCancelPrintCommand();

    /// <summary>Gets whether the master page can move to a page.</summary>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <returns>True when the page can be reached.</returns>
    public virtual bool CanGoToPage(int pageNumber) =>
        (pageNumber > 0 && pageNumber <= PageCount) ||
        (_document is not null && pageNumber - 1 == PageCount && !_document.DocumentPaginator.IsPageCountValid);

    /// <summary>Gets whether a view is the master page view of the viewer.</summary>
    /// <param name="pageView">The view.</param>
    /// <returns>True when the view is the master page view.</returns>
    internal bool IsMasterPageView(DocumentPageView pageView) => ReferenceEquals(pageView, GetMasterPageView());

    /// <inheritdoc/>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (Document is not null)
        {
            throw new ArgumentException("DocumentViewerBase can have only one document.", nameof(value));
        }

        Document = value as IDocumentPaginatorSource ?? throw new ArgumentException("The value is not an IDocumentPaginatorSource.", nameof(value));
    }

    /// <inheritdoc/>
    void IAddChild.AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("DocumentViewerBase does not accept text.", nameof(text));
    }

    /// <inheritdoc/>
    object? IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        return serviceType == typeof(DocumentViewerBase) ? this : null;
    }

    /// <inheritdoc/>
    internal override Size MeasureControlContent(Size availableSize)
    {
        if (Template is not null)
        {
            AttachDefaultView(false);
            return base.MeasureControlContent(availableSize);
        }

        AttachDefaultView(true);

        // A viewer with no template shows its default view, which has to receive the paginator before it is measured.
        _ = PageViews;
        _defaultView.Measure(availableSize);
        return _defaultView.DesiredSize;
    }

    /// <inheritdoc/>
    internal override Size ArrangeControlContent(Size finalSize)
    {
        if (Template is not null)
        {
            return base.ArrangeControlContent(finalSize);
        }

        _defaultView.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new DocumentViewerBaseAutomationPeer(this);

    /// <summary>Called when the display resolution changes.</summary>
    /// <param name="oldDpi">The previous scale.</param>
    /// <param name="newDpi">The new scale.</param>
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        (_document as FlowDocument)?.SetDpi(newDpi);
    }

    /// <summary>Rebuilds the page view collection.</summary>
    protected void InvalidatePageViews()
    {
        UpdatePageViews();
        InvalidateMeasure();
    }

    /// <summary>Gets the master page view.</summary>
    /// <returns>The view marked as master, otherwise the first view, otherwise null.</returns>
    protected DocumentPageView? GetMasterPageView()
    {
        for (var i = 0; i < _pageViews.Count; i++)
        {
            if (GetIsMasterPage(_pageViews[i]))
            {
                return _pageViews[i];
            }
        }

        return _pageViews.Count > 0 ? _pageViews[0] : null;
    }

    /// <summary>Creates the collection of views used to display the document.</summary>
    /// <param name="changed">True when the collection differs from <see cref="PageViews"/>.</param>
    /// <returns>The views.</returns>
    protected virtual ReadOnlyCollection<DocumentPageView> GetPageViewsCollection(out bool changed)
    {
        var views = new List<DocumentPageView>(1);
        if (Template is null)
        {
            views.Add((DocumentPageView)_defaultView);
        }
        else
        {
            FindPageViews(this, views);
        }

        for (var i = 0; i < _pageViews.Count; i++)
        {
            _pageViews[i].DocumentPaginator = null;
        }

        changed = true;
        return new(views);
    }

    /// <summary>Called when the page view collection changed.</summary>
    protected virtual void OnPageViewsChanged()
    {
        PageViewsChanged?.Invoke(this, EventArgs.Empty);
        OnMasterPageNumberChanged();
    }

    /// <summary>Called when the master page number changed.</summary>
    protected virtual void OnMasterPageNumberChanged() => UpdateReadOnlyProperties(true, true);

    /// <summary>Called when an element requests to be brought into view.</summary>
    /// <param name="element">The element.</param>
    /// <param name="rect">The region to show.</param>
    /// <param name="pageNumber">The one-based page containing the element.</param>
    protected virtual void OnBringIntoView(DependencyObject element, Rect rect, int pageNumber)
    {
        ArgumentNullException.ThrowIfNull(element);
        OnGoToPageCommand(pageNumber);
    }

    /// <summary>Handles the PreviousPage command.</summary>
    protected virtual void OnPreviousPageCommand()
    {
        if (!CanGoToPreviousPage)
        {
            return;
        }

        ShiftPagesByOffset(-1);
    }

    /// <summary>Handles the NextPage command.</summary>
    protected virtual void OnNextPageCommand()
    {
        if (!CanGoToNextPage)
        {
            return;
        }

        ShiftPagesByOffset(1);
    }

    /// <summary>Handles the FirstPage command.</summary>
    protected virtual void OnFirstPageCommand() => ShiftPagesByOffset(1 - MasterPageNumber);

    /// <summary>Handles the LastPage command.</summary>
    protected virtual void OnLastPageCommand() => ShiftPagesByOffset(PageCount - MasterPageNumber);

    /// <summary>Handles the GoToPage command.</summary>
    /// <param name="pageNumber">The one-based page number.</param>
    protected virtual void OnGoToPageCommand(int pageNumber)
    {
        if (!CanGoToPage(pageNumber))
        {
            return;
        }

        ShiftPagesByOffset(pageNumber - MasterPageNumber);
    }

    /// <summary>Handles the Print command: shows the print dialog and writes the document to the print queue the user chose, in the background.</summary>
    protected virtual void OnPrintCommand()
    {
        // Only one print job is allowed.
        if (_printJob is not null || _document is null)
        {
            return;
        }

        if (DocumentPrintJob.ShowDialog(_document) is not { } job)
        {
            return;
        }

        _printJob = job;
        CommandManager.InvalidateRequerySuggested();
        try
        {
            job.Start(HandlePrintFinished);
        }
        catch
        {
            CleanUpPrintOperation();
            throw;
        }
    }

    /// <summary>Handles the CancelPrint command: cancels the print job that is under way.</summary>
    protected virtual void OnCancelPrintCommand() => _printJob?.Cancel();

    /// <summary>Called when the <see cref="Document"/> changed.</summary>
    protected virtual void OnDocumentChanged()
    {
        var paginator = _document?.DocumentPaginator;
        for (var i = 0; i < _pageViews.Count; i++)
        {
            _pageViews[i].DocumentPaginator = paginator;
        }

        UpdateReadOnlyProperties(true, true);
    }

    /// <summary>Registers a read-only integer property of the viewer.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <returns>The key.</returns>
    private static DependencyPropertyKey RegisterKey(string name, int defaultValue) =>
        DependencyProperty.RegisterReadOnly(name, typeof(int), typeof(DocumentViewerBase), new FrameworkPropertyMetadata(defaultValue));

    /// <summary>Registers a read-only Boolean property of the viewer.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <returns>The key.</returns>
    private static DependencyPropertyKey RegisterKey(string name, bool defaultValue) =>
        DependencyProperty.RegisterReadOnly(name, typeof(bool), typeof(DocumentViewerBase), new FrameworkPropertyMetadata(defaultValue));

    /// <summary>Registers a class command binding.</summary>
    /// <param name="command">The command.</param>
    /// <param name="execute">The action.</param>
    /// <param name="canExecute">The enabled test.</param>
    private static void Bind(RoutedCommand command, Action<DocumentViewerBase> execute, Func<DocumentViewerBase, bool> canExecute) =>
        CommandManager.RegisterClassCommandBinding(
            typeof(DocumentViewerBase),
            new(command, (s, _) => execute((DocumentViewerBase)s), (s, e) => e.CanExecute = canExecute((DocumentViewerBase)s)));

    /// <summary>Executes GoToPage with a command parameter.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <param name="parameter">The page number parameter.</param>
    private static void ExecuteGoToPage(DocumentViewerBase viewer, object? parameter)
    {
        if (parameter is null)
        {
            return;
        }

        try
        {
            var page = Convert.ToInt32(parameter, Globalization.CultureInfo.CurrentCulture);
            if (page >= 0)
            {
                viewer.OnGoToPageCommand(page);
            }
        }
        catch (Exception ex) when (ex is InvalidCastException or OverflowException or FormatException)
        {
            // Unconvertible parameters are ignored as in WPF.
        }
    }

    /// <summary>Collects the page views of the template.</summary>
    /// <param name="root">The element to search.</param>
    /// <param name="views">Receives the views.</param>
    private static void FindPageViews(DependencyObject root, List<DocumentPageView> views)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is DocumentPageView view)
            {
                views.Add(view);
            }
            else
            {
                FindPageViews(child, views);
            }
        }
    }

    /// <summary>Ends the print operation when the job has ended, whether it was completed or canceled.</summary>
    /// <param name="canceled">Whether the job was canceled.</param>
    private void HandlePrintFinished(bool canceled) => CleanUpPrintOperation();

    /// <summary>Forgets the print job and makes Print available again.</summary>
    private void CleanUpPrintOperation()
    {
        if (_printJob is null)
        {
            return;
        }

        _printJob = null;
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Makes the default view a visual child while the viewer has no template, and removes it again once a template shows the pages.</summary>
    /// <param name="attach">Whether the default view shows.</param>
    private void AttachDefaultView(bool attach)
    {
        if (attach == _defaultViewAttached)
        {
            return;
        }

        _defaultViewAttached = attach;
        if (attach)
        {
            AddChildVisual(_defaultView);
            return;
        }

        RemoveChildVisual(_defaultView);
    }

    /// <summary>Replaces the document.</summary>
    /// <param name="oldDocument">The previous document.</param>
    /// <param name="newDocument">The new document.</param>
    private void DocumentChanged(IDocumentPaginatorSource? oldDocument, IDocumentPaginatorSource? newDocument)
    {
        _document = newDocument;
        if (oldDocument is not null)
        {
            (oldDocument.DocumentPaginator as DynamicDocumentPaginator)?.PaginationCompleted -= HandlePaginationCompleted;
            RemoveLogicalChild(oldDocument);
        }

        if (newDocument is not null)
        {
            (newDocument.DocumentPaginator as DynamicDocumentPaginator)?.PaginationCompleted += HandlePaginationCompleted;
            AddLogicalChild(newDocument);
            (newDocument as FlowDocument)?.SetDpi(new(1, 1));
        }

        SetupAnnotationContent(newDocument);

        (UIElementAutomationPeer.FromElement(this) as DocumentViewerBaseAutomationPeer)?.InvalidatePeer();
        OnDocumentChanged();
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Updates the page count and the navigation properties after the document was paginated again.</summary>
    /// <param name="sender">The paginator.</param>
    /// <param name="e">The event data.</param>
    private void HandlePaginationCompleted(object? sender, EventArgs e) => UpdateReadOnlyProperties(true, false);

    /// <summary>Tells the annotation service how to reach the viewer from the document, and which processor describes its content.</summary>
    /// <param name="document">The document, or null.</param>
    private void SetupAnnotationContent(IDocumentPaginatorSource? document)
    {
        if (document is FlowDocument flowDocument)
        {
            flowDocument.SetValue(PathNode.HiddenParentProperty, this);
            ClearValue(AnnotationService.SubTreeProcessorIdProperty);
            AnnotationService.SetDataId(this, AnnotationService.FlowDocumentDataId);
            return;
        }

        ClearValue(AnnotationService.DataIdProperty);
        if (document is not (FixedDocument or FixedDocumentSequence) || document is not DependencyObject content)
        {
            ClearValue(AnnotationService.SubTreeProcessorIdProperty);
            return;
        }

        AnnotationService.SetSubTreeProcessorId(this, FixedPageProcessor.Id);
        AnnotationService.SetSubTreeProcessorId(content, FixedPageProcessor.Id);
        content.SetValue(PathNode.HiddenParentProperty, this);
    }

    /// <summary>Rebuilds the page views from <see cref="GetPageViewsCollection"/>.</summary>
    private void UpdatePageViews()
    {
        if (_updatingPageViews)
        {
            return;
        }

        _updatingPageViews = true;
        try
        {
            UpdatePageViewsCore();
        }
        finally
        {
            _updatingPageViews = false;
        }
    }

    /// <summary>Collects the page views and gives them the paginator of the document.</summary>
    private void UpdatePageViewsCore()
    {
        var views = GetPageViewsCollection(out var changed);
        if (!changed)
        {
            return;
        }

        var masters = 0;
        for (var i = 0; i < views.Count; i++)
        {
            masters += GetIsMasterPage(views[i]) ? 1 : 0;
        }

        if (masters > 1)
        {
            throw new ArgumentException("Only one page view can be the master page.");
        }

        _pageViews = views;
        var paginator = _document?.DocumentPaginator;
        for (var i = 0; i < views.Count; i++)
        {
            views[i].DocumentPaginator = paginator;
        }

        OnPageViewsChanged();
    }

    /// <summary>Updates the read-only navigation properties.</summary>
    /// <param name="pageCountChanged">Whether the page count changed.</param>
    /// <param name="masterPageChanged">Whether the master page changed.</param>
    private void UpdateReadOnlyProperties(bool pageCountChanged, bool masterPageChanged)
    {
        var paginator = _document?.DocumentPaginator;
        if (pageCountChanged)
        {
            SetValue(PageCountPropertyKey, paginator?.PageCount ?? 0);
        }

        if (masterPageChanged)
        {
            var master = _document is not null ? GetMasterPageView() : null;
            var number = master is null ? 0 : master.PageNumber + 1;
            SetValue(MasterPageNumberPropertyKey, number);
            SetValue(CanGoToPreviousPagePropertyKey, number > 1);
        }

        var next = paginator is not null && (MasterPageNumber < paginator.PageCount || !paginator.IsPageCountValid);
        SetValue(CanGoToNextPagePropertyKey, next);
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Shifts every page view by an offset.</summary>
    /// <param name="offset">The page offset.</param>
    private void ShiftPagesByOffset(int offset)
    {
        if (offset == 0)
        {
            return;
        }

        for (var i = 0; i < _pageViews.Count; i++)
        {
            _pageViews[i].PageNumber += offset;
        }

        OnMasterPageNumberChanged();
    }

    /// <summary>Enumerates a single logical child.</summary>
    /// <param name="child">The child.</param>
    private sealed class SingleChildEnumerator(object child) : IEnumerator
    {
        /// <summary>Stores the position.</summary>
        private int _index = -1;

        /// <inheritdoc/>
        public object Current => _index == 0 ? child : throw new InvalidOperationException();

        /// <inheritdoc/>
        public bool MoveNext()
        {
            _index++;
            return _index < 1;
        }

        /// <inheritdoc/>
        public void Reset() => _index = -1;
    }
}
