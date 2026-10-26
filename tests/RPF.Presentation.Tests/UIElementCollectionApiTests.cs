// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks native declarations, split parenting and underlying collection authority.</summary>
[NotInParallel]
public sealed class UIElementCollectionApiTests
{
    /// <summary>The finite foreign-thread completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The native public and protected method count, excluding the constructor.</summary>
    private const int NativeMethodCount = 20;

    /// <summary>Native exposes Object and only the three nongeneric collection interfaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclarationSurfaceMatchesNative()
    {
        var type = typeof(UIElementCollection);
        List<string> interfaces = [];
        foreach (var contract in type.GetInterfaces())
        {
            interfaces.Add(contract.FullName!);
        }

        interfaces.Sort(StringComparer.Ordinal);
        List<string> methods = [];
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            if (method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly)
            {
                methods.Add(method.Name);
            }
        }

        await Assert.That(type.BaseType == typeof(object)).IsTrue();
        await Assert.That(string.Join(",", interfaces)).IsEqualTo("System.Collections.ICollection,System.Collections.IEnumerable,System.Collections.IList");
        await Assert.That(methods.Count).IsEqualTo(NativeMethodCount);
        await Assert.That(type.GetConstructors().Length).IsEqualTo(1);
        await Assert.That(type.GetMethod(nameof(UIElementCollection.Remove), [typeof(UIElement)])!.ReturnType == typeof(void)).IsTrue();
        await Assert.That(type.GetMethod(nameof(UIElementCollection.GetEnumerator))!.ReturnType == typeof(IEnumerator)).IsTrue();
    }

    /// <summary>The split-parent constructor and formatted native null-visual parameter identity are preserved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorContractMatchesNative()
    {
        var constructor = typeof(UIElementCollection).GetConstructor([typeof(UIElement), typeof(FrameworkElement)])!;
        var parameters = constructor.GetParameters();
        var error = Capture(static () => _ = new UIElementCollection(null!, null));
        await Assert.That(parameters[0].Name).IsEqualTo("visualParent");
        await Assert.That(parameters[1].Name).IsEqualTo("logicalParent");
        await Assert.That(error is ArgumentNullException).IsTrue();
        await Assert.That((error as ArgumentException)?.ParamName).IsEqualTo("'visualParent' must be provided when instantiating 'System.Windows.Controls.UIElementCollection'.");
    }

    /// <summary>Logical assignment initializes before insertion; visual-only assignment initializes inside visual publication.</summary>
    /// <param name="logicalParent">Whether to use an independent logical parent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SplitParentInitializationMatchesNative(bool logicalParent)
    {
        var visual = new UIElement();
        var logical = logicalParent ? new FrameworkElement() : null;
        var children = new UIElementCollection(visual, logical);
        var child = new Border();
        var calls = 0;
        var observed = string.Empty;
        child.Initialized += (_, _) =>
        {
            calls++;
            observed = $"{children.Count}:{ReferenceEquals(child.Parent, logical)}:{ReferenceEquals(VisualTreeHelper.GetParent(child), visual)}";
        };
        var index = children.Add(child);
        await Assert.That(index).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(observed).IsEqualTo(logicalParent ? "0:True:False" : "1:True:True");
        await Assert.That(ReferenceEquals(child.Parent, logical)).IsTrue();
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetParent(child), visual)).IsTrue();
        children.Remove(child);
        await Assert.That(child.Parent is null && child.VisualParent is null).IsTrue();
    }

    /// <summary>The protected hooks assign logical ownership without inventing collection or visual membership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedLogicalHooksRemainIndependent()
    {
        var logical = new FrameworkElement();
        var children = new HookCollection(new UIElement(), logical);
        var child = new Border();
        var nullError = Capture(() => children.Set(null));
        children.Set(child);
        var assigned = ReferenceEquals(child.Parent, logical) && child.VisualParent is null && child.IsInitialized && children.Count == 0;
        children.ClearParent(child);
        await Assert.That(nullError).IsNull();
        await Assert.That(assigned).IsTrue();
        await Assert.That(child.Parent).IsNull();
        await Assert.That(children.Count).IsEqualTo(0);
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        await Assert.That(typeof(UIElementCollection).GetMethod("SetLogicalParent", flags) is { IsFamily: true, IsVirtual: false }).IsTrue();
        await Assert.That(typeof(UIElementCollection).GetMethod("ClearLogicalParent", flags) is { IsFamily: true, IsVirtual: false }).IsTrue();
    }

    /// <summary>SyncRoot exposes the actual mutable VisualCollection and its native boxed enumerator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SyncRootSharesActualVisualSlots()
    {
        var visual = new UIElement();
        var children = new UIElementCollection(visual, new FrameworkElement());
        var root = (VisualCollection)children.SyncRoot;
        var raw = new DrawingVisual();
        _ = root.Add(raw);
        var iterator = children.GetEnumerator();
        var advanced = iterator.MoveNext();
        var same = ReferenceEquals(iterator.Current, raw);
        await Assert.That(ReferenceEquals(children.SyncRoot, root) && !ReferenceEquals(children.SyncRoot, children)).IsTrue();
        await Assert.That(children.Count).IsEqualTo(1);
        await Assert.That(children[0] is null).IsTrue();
        await Assert.That(advanced && same).IsTrue();
        await Assert.That(iterator.GetType().FullName).IsEqualTo("System.Windows.Media.VisualCollection+Enumerator");
        await Assert.That(ReferenceEquals(VisualTreeHelper.GetParent(raw), visual)).IsTrue();
        root.Remove(raw);
        await Assert.That(children.Count).IsEqualTo(0);
    }

    /// <summary>Panel-backed mutation reads owner state first, while plain visual parents preserve native staged validation.</summary>
    /// <param name="panel">Whether the visual parent is a Panel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignAccessOrderingMatchesNative(bool panel)
    {
        var children = panel ? new StackPanel().Children : new UIElementCollection(new UIElement(), null);
        var child = new Border();
        _ = children.Add(child);
        var visuals = (VisualCollection)children.SyncRoot;
        Action[] actions =
        [
            () => _ = children[0],
            () => _ = visuals[0],
            () => children[0] = child,
            () => children.Add(null!),
            () => children.Insert(-1, null!),
            () => children.Capacity = -1,
            () => children.RemoveRange(-1, 0),
        ];
        var results = CaptureForeign(actions);
        const string Rejected = "InvalidOperationException";
        var expected = panel
            ? $"ok,ok,{Rejected},{Rejected},{Rejected},{Rejected},{Rejected}"
            : $"ok,ok,ok,ArgumentNullException,ArgumentNullException,{Rejected},{Rejected}";
        await Assert.That(string.Join(",", results)).IsEqualTo(expected);
        await Assert.That(children.Count).IsEqualTo(1);
    }

    /// <summary>Runs bounded actual calls on a foreign thread.</summary>
    /// <param name="actions">The calls to observe.</param>
    /// <returns>The native-style exception type observations.</returns>
    private static string[] CaptureForeign(Action[] actions)
    {
        var result = new string[actions.Length];
        var thread = new Thread(() =>
        {
            for (var index = 0; index < actions.Length; index++)
            {
                result[index] = Capture(actions[index])?.GetType().Name ?? "ok";
            }
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("Foreign collection observations did not complete.");
        }

        return result;
    }

    /// <summary>Captures an actual operation failure.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original exception, if any.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Exposes only the native protected logical-parent hooks.</summary>
    private sealed class HookCollection : UIElementCollection
    {
        /// <summary>Initializes a new instance of the <see cref="HookCollection"/> class.</summary>
        /// <param name="visual">The visual parent.</param>
        /// <param name="logical">The logical parent.</param>
        internal HookCollection(UIElement visual, FrameworkElement logical)
            : base(visual, logical)
        {
        }

        /// <summary>Invokes the native logical assignment hook.</summary>
        /// <param name="child">The child.</param>
        internal void Set(UIElement? child) => SetLogicalParent(child!);

        /// <summary>Invokes the native logical withdrawal hook.</summary>
        /// <param name="child">The child.</param>
        internal void ClearParent(UIElement child) => ClearLogicalParent(child);
    }
}
