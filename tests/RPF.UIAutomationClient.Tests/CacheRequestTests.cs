// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using Condition = System.Windows.Automation.Condition;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies the cache requests and the cached information of elements.</summary>
[NotInParallel]
public sealed class CacheRequestTests
{
    /// <summary>Verifies an element found under a request holds the properties and the patterns the request asked for.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CachesPropertiesAndPatterns()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            var request = new CacheRequest();
            request.Add(AutomationElement.NameProperty);
            request.Add(AutomationElement.ControlTypeProperty);
            request.Add(InvokePattern.Pattern);
            request.Add(TogglePattern.Pattern);
            AutomationElement button;
            using (request.Activate())
            {
                button = UiaFind.ById(window, UiaFind.ButtonId);
            }

            scene.Button.Content = "Changed";
            var invoke = (InvokePattern)button.GetCachedPattern(InvokePattern.Pattern);
            return UiaFind.Join(
                button.Cached.Name,
                button.Current.Name,
                button.Cached.ControlType.Id == ControlType.Button.Id,
                invoke.GetType().Name,
                button.TryGetCachedPattern(TogglePattern.Pattern, out _),
                UiaFind.Throws<InvalidOperationException, AutomationElement>(static e => e.GetCachedPattern(ValuePattern.Pattern), button),
                UiaFind.Throws<InvalidOperationException, AutomationElement>(static e => _ = e.Cached.AutomationId, button),
                UiaFind.Throws<InvalidOperationException, InvokePattern>(static p => p.Invoke(), invoke));
        });

        await Assert.That(result).IsEqualTo("OK|Changed|True|InvokePattern|False|True|True|True");
    }

    /// <summary>Verifies the cached pattern reports the cached values of its properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CachesThePropertiesOfAPattern()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var request = new CacheRequest();
            request.Add(ValuePattern.Pattern);
            var edit = UiaFind.ById(UiaFind.WindowOf(scene), UiaFind.EditId).GetUpdatedCache(request);
            scene.TextBox.Text = "later";
            var pattern = (ValuePattern)edit.GetCachedPattern(ValuePattern.Pattern);
            var currentRefused = UiaFind.Throws<InvalidOperationException, ValuePattern>(static p => _ = p.Current.Value, pattern);
            return UiaFind.Join(pattern.Cached.Value, pattern.Cached.IsReadOnly, edit.GetCachedPropertyValue(ValuePattern.ValueProperty), currentRefused);
        });

        await Assert.That(result).IsEqualTo("hello|False|hello|True");
    }

    /// <summary>Verifies children are cached in the view of the request and know their parent.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CachesChildrenAndParents()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            var panel = TreeWalker.ControlViewWalker.GetParent(UiaFind.ById(window, UiaFind.ButtonId));
            var request = new CacheRequest { TreeScope = TreeScope.Element | TreeScope.Children };
            request.Add(AutomationElement.AutomationIdProperty);
            var cachedPanel = panel.GetUpdatedCache(request);
            var children = cachedPanel.CachedChildren;
            var uncached = panel.GetUpdatedCache(new());
            var parentRefused = UiaFind.Throws<InvalidOperationException, AutomationElement>(static e => _ = e.CachedParent, uncached);
            return UiaFind.Join(children.Count, children[0].Cached.AutomationId, children[0].CachedParent == panel, parentRefused);
        });

        await Assert.That(result).IsEqualTo("5|okButton|True|True");
    }

    /// <summary>Verifies descendants are cached through the levels of the tree.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CachesDescendants()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var request = new CacheRequest { TreeScope = TreeScope.Element | TreeScope.Descendants, TreeFilter = Condition.TrueCondition };
            var window = UiaFind.WindowOf(scene).GetUpdatedCache(request);
            return CountCached(window) == UiaFind.WindowOf(scene).FindAll(TreeScope.Descendants, Condition.TrueCondition).Count;
        });

        await Assert.That(result).IsTrue();
    }

    /// <summary>Verifies an element returned in the mode None holds the cache only.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReturnsCachedElementsInTheModeNone()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var request = new CacheRequest { AutomationElementMode = AutomationElementMode.None };
            request.Add(AutomationElement.NameProperty);
            var button = UiaFind.ById(UiaFind.WindowOf(scene), UiaFind.ButtonId).GetUpdatedCache(request);
            return UiaFind.Join(
                button.Cached.Name,
                UiaFind.Throws<InvalidOperationException, AutomationElement>(static e => _ = e.Current, button),
                UiaFind.Throws<InvalidOperationException, AutomationElement>(static e => e.GetCurrentPattern(InvokePattern.Pattern), button),
                button.GetRuntimeId().Length > 0);
        });

        await Assert.That(result).IsEqualTo("OK|True|True|True");
    }

    /// <summary>Verifies the stack of requests: current, push, pop and the rules for changing a request.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ManagesTheStackOfRequests()
    {
        var result = await UiaScene.Run(static () =>
        {
            var first = new CacheRequest();
            var second = first.Clone();
            var initial = CacheRequest.Current;
            first.Push();
            var afterPush = ReferenceEquals(CacheRequest.Current, first);
            var changeWhileActive = UiaFind.Throws<InvalidOperationException, CacheRequest>(static r => r.Add(AutomationElement.NameProperty), first);
            second.Push();
            var popWrong = UiaFind.Throws<InvalidOperationException, CacheRequest>(static r => r.Pop(), first);
            second.Pop();
            first.Pop();
            second.Add(AutomationElement.NameProperty);
            using (second.Activate())
            {
                afterPush &= ReferenceEquals(CacheRequest.Current, second);
            }

            return UiaFind.Join(
                afterPush,
                changeWhileActive,
                popWrong,
                ReferenceEquals(CacheRequest.Current, initial),
                UiaFind.Throws<InvalidOperationException, CacheRequest>(static r => r.Add(AutomationElement.NameProperty), CacheRequest.Current),
                UiaFind.Throws<ArgumentException, CacheRequest>(static r => r.TreeScope = TreeScope.Parent, first),
                UiaFind.Throws<ArgumentException, CacheRequest>(static r => r.TreeScope = 0, first),
                UiaFind.Throws<ArgumentNullException, CacheRequest>(static r => r.TreeFilter = null!, first),
                UiaFind.Throws<InvalidOperationException, CacheRequest>(static r => r.Pop(), first));
        });

        await Assert.That(result).IsEqualTo("True|True|True|True|True|True|True|True|True");
    }

    /// <summary>Counts an element and the elements cached below it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The number of elements below it.</returns>
    private static int CountCached(AutomationElement element)
    {
        var count = 0;
        foreach (AutomationElement child in element.CachedChildren)
        {
            count += 1 + CountCached(child);
        }

        return count;
    }
}
