// SPDX-License-Identifier: MIT
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

// Compile only against the three pinned genuine REF assemblies. Retain this DLL unchanged.
public static class InterfaceSignatures
{
    public static IRawElementProviderSimple? Identity(IRawElementProviderSimple? value) => value;
    public static ITextRangeProvider? Identity(ITextRangeProvider? value) => value;
    public static IDockProvider? Identity(IDockProvider? value) => value;
    public static IExpandCollapseProvider? Identity(IExpandCollapseProvider? value) => value;
    public static IGridItemProvider? Identity(IGridItemProvider? value) => value;
    public static IGridProvider? Identity(IGridProvider? value) => value;
    public static IInvokeProvider? Identity(IInvokeProvider? value) => value;
    public static IItemContainerProvider? Identity(IItemContainerProvider? value) => value;
    public static IMultipleViewProvider? Identity(IMultipleViewProvider? value) => value;
    public static IRangeValueProvider? Identity(IRangeValueProvider? value) => value;
    public static IRawElementProviderAdviseEvents? Identity(IRawElementProviderAdviseEvents? value) => value;
    public static IRawElementProviderFragment? Identity(IRawElementProviderFragment? value) => value;
    public static IRawElementProviderFragmentRoot? Identity(IRawElementProviderFragmentRoot? value) => value;
    public static IRawElementProviderHwndOverride? Identity(IRawElementProviderHwndOverride? value) => value;
    public static IScrollItemProvider? Identity(IScrollItemProvider? value) => value;
    public static IScrollProvider? Identity(IScrollProvider? value) => value;
    public static ISelectionItemProvider? Identity(ISelectionItemProvider? value) => value;
    public static ISelectionProvider? Identity(ISelectionProvider? value) => value;
    public static ISynchronizedInputProvider? Identity(ISynchronizedInputProvider? value) => value;
    public static ITableItemProvider? Identity(ITableItemProvider? value) => value;
    public static ITableProvider? Identity(ITableProvider? value) => value;
    public static ITextProvider? Identity(ITextProvider? value) => value;
    public static IToggleProvider? Identity(IToggleProvider? value) => value;
    public static ITransformProvider? Identity(ITransformProvider? value) => value;
    public static IValueProvider? Identity(IValueProvider? value) => value;
    public static IVirtualizedItemProvider? Identity(IVirtualizedItemProvider? value) => value;
    public static IWindowProvider? Identity(IWindowProvider? value) => value;
}

// These genuine-interface callsites are compile/IL coverage only. The host never invokes them.
// They define no provider implementation, invented backend or default interface body.
public static class CompileOnlyCallsites
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IRawElementProviderSimple(IRawElementProviderSimple p)
    {
        _ = p.ProviderOptions; _ = p.GetPatternProvider(0); _ = p.GetPropertyValue(0); _ = p.HostRawElementProvider;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ITextRangeProvider(ITextRangeProvider p)
    {
        _ = p.Clone(); _ = p.Compare(p); _ = p.CompareEndpoints(default, p, default);
        p.ExpandToEnclosingUnit(default); _ = p.FindAttribute(0, new object(), false);
        _ = p.FindText("", false, false); _ = p.GetAttributeValue(0); _ = p.GetBoundingRectangles();
        _ = p.GetEnclosingElement(); _ = p.GetText(0); _ = p.Move(default, 0);
        _ = p.MoveEndpointByUnit(default, default, 0); p.MoveEndpointByRange(default, p, default);
        p.Select(); p.AddToSelection(); p.RemoveFromSelection(); p.ScrollIntoView(false); _ = p.GetChildren();
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IDockProvider(IDockProvider p) { p.SetDockPosition(default); _ = p.DockPosition; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IExpandCollapseProvider(IExpandCollapseProvider p) { p.Expand(); p.Collapse(); _ = p.ExpandCollapseState; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IGridItemProvider(IGridItemProvider p)
    { _ = p.Row; _ = p.Column; _ = p.RowSpan; _ = p.ColumnSpan; _ = p.ContainingGrid; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IGridProvider(IGridProvider p) { _ = p.GetItem(0, 0); _ = p.RowCount; _ = p.ColumnCount; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IInvokeProvider(IInvokeProvider p) { p.Invoke(); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IItemContainerProvider(IItemContainerProvider p) { _ = p.FindItemByProperty(null!, 0, new object()); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IMultipleViewProvider(IMultipleViewProvider p)
    { _ = p.GetViewName(0); p.SetCurrentView(0); _ = p.CurrentView; _ = p.GetSupportedViews(); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IRangeValueProvider(IRangeValueProvider p)
    { p.SetValue(0); _ = p.Value; _ = p.IsReadOnly; _ = p.Maximum; _ = p.Minimum; _ = p.LargeChange; _ = p.SmallChange; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IRawElementProviderAdviseEvents(IRawElementProviderAdviseEvents p)
    { p.AdviseEventAdded(0, []); p.AdviseEventRemoved(0, []); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IRawElementProviderFragment(IRawElementProviderFragment p)
    { _ = p.Navigate(default); _ = p.GetRuntimeId(); _ = p.BoundingRectangle; _ = p.GetEmbeddedFragmentRoots(); p.SetFocus(); _ = p.FragmentRoot; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IRawElementProviderFragmentRoot(IRawElementProviderFragmentRoot p)
    { _ = p.ElementProviderFromPoint(0, 0); _ = p.GetFocus(); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IRawElementProviderHwndOverride(IRawElementProviderHwndOverride p) { _ = p.GetOverrideProviderForHwnd(IntPtr.Zero); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IScrollItemProvider(IScrollItemProvider p) { p.ScrollIntoView(); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IScrollProvider(IScrollProvider p)
    {
        p.Scroll(default, default); p.SetScrollPercent(0, 0); _ = p.HorizontalScrollPercent;
        _ = p.VerticalScrollPercent; _ = p.HorizontalViewSize; _ = p.VerticalViewSize;
        _ = p.HorizontallyScrollable; _ = p.VerticallyScrollable;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ISelectionItemProvider(ISelectionItemProvider p)
    { p.Select(); p.AddToSelection(); p.RemoveFromSelection(); _ = p.IsSelected; _ = p.SelectionContainer; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ISelectionProvider(ISelectionProvider p)
    { _ = p.GetSelection(); _ = p.CanSelectMultiple; _ = p.IsSelectionRequired; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ISynchronizedInputProvider(ISynchronizedInputProvider p) { p.StartListening(default); p.Cancel(); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ITableItemProvider(ITableItemProvider p) { _ = p.GetRowHeaderItems(); _ = p.GetColumnHeaderItems(); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ITableProvider(ITableProvider p) { _ = p.GetRowHeaders(); _ = p.GetColumnHeaders(); _ = p.RowOrColumnMajor; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ITextProvider(ITextProvider p)
    {
        _ = p.GetSelection(); _ = p.GetVisibleRanges(); _ = p.RangeFromChild(null!);
        _ = p.RangeFromPoint(default(global::System.Windows.Point)); _ = p.DocumentRange; _ = p.SupportedTextSelection;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IToggleProvider(IToggleProvider p) { p.Toggle(); _ = p.ToggleState; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void ITransformProvider(ITransformProvider p)
    { p.Move(0, 0); p.Resize(0, 0); p.Rotate(0); _ = p.CanMove; _ = p.CanResize; _ = p.CanRotate; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IValueProvider(IValueProvider p) { p.SetValue(""); _ = p.Value; _ = p.IsReadOnly; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IVirtualizedItemProvider(IVirtualizedItemProvider p) { p.Realize(); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void IWindowProvider(IWindowProvider p)
    {
        p.SetVisualState(default); p.Close(); _ = p.WaitForInputIdle(0); _ = p.Maximizable; _ = p.Minimizable;
        _ = p.IsModal; _ = p.VisualState; _ = p.InteractionState; _ = p.IsTopmost;
    }
}

public static class InterfaceExercise
{
    public static string Run()
    {
        Type[] types =
        [
            typeof(global::System.Windows.Automation.Provider.IRawElementProviderSimple),
            typeof(global::System.Windows.Automation.Provider.ITextRangeProvider),
            typeof(global::System.Windows.Automation.Provider.IDockProvider),
            typeof(global::System.Windows.Automation.Provider.IExpandCollapseProvider),
            typeof(global::System.Windows.Automation.Provider.IGridItemProvider),
            typeof(global::System.Windows.Automation.Provider.IGridProvider),
            typeof(global::System.Windows.Automation.Provider.IInvokeProvider),
            typeof(global::System.Windows.Automation.Provider.IItemContainerProvider),
            typeof(global::System.Windows.Automation.Provider.IMultipleViewProvider),
            typeof(global::System.Windows.Automation.Provider.IRangeValueProvider),
            typeof(global::System.Windows.Automation.Provider.IRawElementProviderAdviseEvents),
            typeof(global::System.Windows.Automation.Provider.IRawElementProviderFragment),
            typeof(global::System.Windows.Automation.Provider.IRawElementProviderFragmentRoot),
            typeof(global::System.Windows.Automation.Provider.IRawElementProviderHwndOverride),
            typeof(global::System.Windows.Automation.Provider.IScrollItemProvider),
            typeof(global::System.Windows.Automation.Provider.IScrollProvider),
            typeof(global::System.Windows.Automation.Provider.ISelectionItemProvider),
            typeof(global::System.Windows.Automation.Provider.ISelectionProvider),
            typeof(global::System.Windows.Automation.Provider.ISynchronizedInputProvider),
            typeof(global::System.Windows.Automation.Provider.ITableItemProvider),
            typeof(global::System.Windows.Automation.Provider.ITableProvider),
            typeof(global::System.Windows.Automation.Provider.ITextProvider),
            typeof(global::System.Windows.Automation.Provider.IToggleProvider),
            typeof(global::System.Windows.Automation.Provider.ITransformProvider),
            typeof(global::System.Windows.Automation.Provider.IValueProvider),
            typeof(global::System.Windows.Automation.Provider.IVirtualizedItemProvider),
            typeof(global::System.Windows.Automation.Provider.IWindowProvider),
        ];
        var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        if (types.Length != 27 || types.Distinct().Count() != 27 || types.Any(t => !t.IsInterface))
            throw new InvalidDataException("Twenty-seven distinct physical interfaces required.");
        var observations = types.Select(t =>
        {
            var identity = typeof(InterfaceSignatures).GetMethod("Identity", [t])!;
            if (identity.ReturnType != t || identity.Invoke(null, [null]) is not null)
                throw new InvalidDataException("Genuine compiled typed identity failed: " + t);
            var methods = t.GetMethods(flags);
            if (methods.Any(m => !m.IsAbstract || !m.IsVirtual || m.IsStatic))
                throw new InvalidDataException("Abstract instance methods/accessors required.");
            return new
            {
                name = t.FullName, owner = t.Assembly.FullName, path = t.Assembly.Location,
                mvid = t.Module.ModuleVersionId, declaredClrMethods = methods.Length,
                ordinaryMethods = methods.Count(m => !m.IsSpecialName), getters = methods.Count(m => m.IsSpecialName && m.Name.StartsWith("get_", StringComparison.Ordinal)),
                inheritedInterfaces = t.GetInterfaces().Select(i => i.AssemblyQualifiedName).Order(StringComparer.Ordinal).ToArray()
            };
        }).ToArray();
        if (observations.Sum(o => o.declaredClrMethods) != 110 || observations.Sum(o => o.ordinaryMethods) != 65 || observations.Sum(o => o.getters) != 45)
            throw new InvalidDataException("Declared method/getter cardinality differs.");
        return JsonSerializer.Serialize(new
        {
            observations,
            owners = types.Select(t => t.Assembly).Distinct().Select(a => new { identity = a.FullName, path = a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray(),
            boundary = "Only typeof, reflection and null typed-identity binding executed. Provider callsites were not invoked. No provider/backend behavior is claimed."
        }, new JsonSerializerOptions { WriteIndented = true });
    }
}
