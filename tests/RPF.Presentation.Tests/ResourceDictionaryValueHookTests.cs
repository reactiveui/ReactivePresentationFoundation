// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies actual resource override dispatch and retained consumer cache permission.</summary>
[NotInParallel] // Resource mutations in other fixtures invalidate the process-wide resource generation.
public sealed class ResourceDictionaryValueHookTests
{
    /// <summary>The authoritative fixture value.</summary>
    private const string AuthoritativeValue = "authoritative";

    /// <summary>The changed fixture value.</summary>
    private const string ChangedValue = "changed";

    /// <summary>The changing fixture value.</summary>
    private const string ChangingKey = "changing";

    /// <summary>The first fixture value.</summary>
    private const string FirstValue = "first";

    /// <summary>The nested fixture value.</summary>
    private const string NestedValue = "nested";

    /// <summary>The second fixture value.</summary>
    private const string SecondValue = "second";

    /// <summary>The stable fixture value.</summary>
    private const string StableValue = "stable";

    /// <summary>The count of two explicit requests.</summary>
    private const int TwoRequests = 2;

    /// <summary>Direct requests transform raw storage without overwriting it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DirectRequestsReceiveRawValueAndReturnReplacement()
    {
        var dictionary = new HookDictionary { ["key"] = "raw", Replacement = FirstValue };
        var first = dictionary["key"];
        dictionary.Replacement = SecondValue;
        var second = dictionary["key"];
        await Assert.That(first).IsEqualTo(FirstValue);
        await Assert.That(second).IsEqualTo(SecondValue);
        await Assert.That(dictionary.LastRaw).IsEqualTo("raw");
        await Assert.That(dictionary.Calls).IsEqualTo(TwoRequests);
        using var values = ((IDictionary<object, object>)dictionary).Values.GetEnumerator();
        _ = values.MoveNext();
        await Assert.That(values.Current).IsEqualTo("raw");
    }

    /// <summary>Only the dictionary that owns a winning local entry materializes it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MergedWinnerOwnsDispatchAndExistenceDoesNotMaterialize()
    {
        var root = new HookDictionary();
        var first = new HookDictionary { ["key"] = FirstValue };
        var last = new HookDictionary { ["key"] = "last", Replacement = "winner" };
        root.MergedDictionaries.Add(first);
        root.MergedDictionaries.Add(last);
        var exists = root.ContainsKey("key");
        var missing = root.TryGetValue("missing", out _);
        var snapshot = new KeyValuePair<object, object>[1];
        ((ICollection<KeyValuePair<object, object>>)last).CopyTo(snapshot, 0);
        var value = root["key"];
        await Assert.That(exists).IsTrue();
        await Assert.That(missing).IsFalse();
        await Assert.That(snapshot[0].Value).IsEqualTo("last");
        await Assert.That(value).IsEqualTo("winner");
        await Assert.That(root.Calls).IsEqualTo(0);
        await Assert.That(first.Calls).IsEqualTo(0);
        await Assert.That(last.Calls).IsEqualTo(1);
    }

    /// <summary>Base dispatch preserves the raw value and permits normal consumer caching.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CacheableDynamicResourceWaitsForMutation()
    {
        var dictionary = new HookDictionary { ["key"] = "raw" };
        var target = new TextBlock();
        target.Resources.MergedDictionaries.Add(dictionary);
        target.SetResourceReference(TextBlock.TextProperty, "key");
        var initial = target.Text;
        var calls = dictionary.Calls;
        dictionary.Replacement = "replacement";
        var retained = target.Text;
        var retainedCalls = dictionary.Calls;
        dictionary["key"] = ChangedValue;
        var changed = target.Text;
        await Assert.That(initial).IsEqualTo("raw");
        await Assert.That(retained).IsEqualTo("raw");
        await Assert.That(retainedCalls).IsEqualTo(calls);
        await Assert.That(changed).IsEqualTo("replacement");
    }

    /// <summary>False permission refreshes actual local and template consumers without a mutation.</summary>
    /// <param name="template">Whether the expression uses template precedence.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VolatileResourceReevaluatesWithoutMutation(bool template)
    {
        var dictionary = new HookDictionary { ["key"] = "raw", Replacement = FirstValue, Cache = false };
        var target = new TextBlock();
        target.Resources.MergedDictionaries.Add(dictionary);
        if (template)
        {
            target.SetTemplateResourceReference(TextBlock.TextProperty, "key");
        }
        else
        {
            target.SetResourceReference(TextBlock.TextProperty, "key");
        }

        var initial = target.Text;
        var calls = dictionary.Calls;
        dictionary.Replacement = SecondValue;
        var changed = target.Text;
        await Assert.That(initial).IsEqualTo(FirstValue);
        await Assert.That(changed).IsEqualTo(SecondValue);
        await Assert.That(dictionary.Calls).IsGreaterThan(calls);
    }

    /// <summary>A volatile template expression does not skip later local expressions.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task VolatileTemplateDoesNotSkipLocalPhase()
    {
        var dictionary = new HookDictionary { ["key"] = "raw", Replacement = FirstValue, Cache = false };
        var target = new TextBlock();
        target.Resources.MergedDictionaries.Add(dictionary);
        target.SetTemplateResourceReference(FrameworkElement.ToolTipProperty, "key");
        target.SetResourceReference(TextBlock.TextProperty, "key");
        dictionary.Replacement = SecondValue;
        var text = target.Text;
        var tag = target.ToolTip;
        await Assert.That(text).IsEqualTo(SecondValue);
        await Assert.That(tag).IsEqualTo(SecondValue);
    }

    /// <summary>Cacheable later results cannot erase an earlier volatile permission.</summary>
    /// <param name="volatileTemplate">Whether the volatile result belongs to the template phase.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MixedPermissionsRetainVolatileConsumer(bool volatileTemplate)
    {
        var changing = new HookDictionary { [ChangingKey] = "raw", Replacement = FirstValue, Cache = false };
        var stable = new HookDictionary { [StableValue] = StableValue };
        var target = new TextBlock();
        target.Resources.MergedDictionaries.Add(changing);
        target.Resources.MergedDictionaries.Add(stable);
        target.SetTemplateResourceReference(FrameworkElement.ToolTipProperty, volatileTemplate ? ChangingKey : StableValue);
        target.SetResourceReference(TextBlock.TextProperty, volatileTemplate ? StableValue : ChangingKey);
        _ = target.Text;
        changing.Replacement = SecondValue;
        var text = target.Text;
        var tooltip = target.ToolTip;
        await Assert.That(volatileTemplate ? tooltip : text).IsEqualTo(SecondValue);
        await Assert.That(volatileTemplate ? text : tooltip).IsEqualTo(StableValue);
    }

    /// <summary>Volatile implicit styles refresh defaults without dictionary mutation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task VolatileImplicitStyleReevaluatesWithoutMutation()
    {
        var first = new Style(typeof(TextBlock));
        first.Setters.Add(new Setter(TextBlock.TextProperty, FirstValue));
        var second = new Style(typeof(TextBlock));
        second.Setters.Add(new Setter(TextBlock.TextProperty, SecondValue));
        var dictionary = new HookDictionary { [typeof(TextBlock)] = first, Cache = false };
        var target = new TextBlock();
        target.Resources.MergedDictionaries.Add(dictionary);
        var initial = target.Text;
        dictionary.Replacement = second;
        var changed = target.Text;
        await Assert.That(initial).IsEqualTo(FirstValue);
        await Assert.That(changed).IsEqualTo(SecondValue);
    }

    /// <summary>An implicit lookup callback cannot overwrite the explicit style it installs.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ImplicitHookPreservesLaterExplicitStyle()
    {
        var first = new Style(typeof(TextBlock));
        first.Setters.Add(new Setter(TextBlock.TextProperty, FirstValue));
        var second = new Style(typeof(TextBlock));
        second.Setters.Add(new Setter(TextBlock.TextProperty, SecondValue));
        var target = new TextBlock();
        _ = target.Text;
        var dictionary = new HookDictionary { [typeof(TextBlock)] = first };
        dictionary.Callback = () => target.Style = second;
        target.Resources.MergedDictionaries.Add(dictionary);
        var text = target.Text;
        await Assert.That(target.Style).IsSameReferenceAs(second);
        await Assert.That(text).IsEqualTo(SecondValue);
    }

    /// <summary>A later dynamic-resource callback settles actual style replacement or removal.</summary>
    /// <param name="template">Whether the callback belongs to a template expression.</param>
    /// <param name="clear">Whether the callback removes a previously local style.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task DynamicHookSettlesLaterStyleMutation(bool template, bool clear)
    {
        var first = new Style(typeof(TextBlock));
        first.Setters.Add(new Setter(TextBlock.TextProperty, FirstValue));
        var second = new Style(typeof(TextBlock));
        second.Setters.Add(new Setter(TextBlock.TextProperty, SecondValue));
        var target = new TextBlock();
        var dictionary = new HookDictionary { [typeof(TextBlock)] = first, ["key"] = "raw", Cache = false };
        target.Resources.MergedDictionaries.Add(dictionary);
        if (clear)
        {
            target.Style = second;
        }

        if (template)
        {
            target.SetTemplateResourceReference(FrameworkElement.ToolTipProperty, "key");
        }
        else
        {
            target.SetResourceReference(FrameworkElement.ToolTipProperty, "key");
        }

        dictionary.CallbackKey = "key";
        dictionary.Callback = () =>
        {
            if (clear)
            {
                target.ClearValue(FrameworkElement.StyleProperty);
            }
            else
            {
                target.Style = second;
            }
        };
        var text = target.Text;
        await Assert.That(text).IsEqualTo(clear ? FirstValue : SecondValue);
    }

    /// <summary>A callback that replaces an expression keeps its later authoritative value.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HookReplacementPreservesLaterLocalValue()
    {
        var dictionary = new HookDictionary { ["key"] = "raw", Cache = false };
        var target = new TextBlock();
        target.Resources.MergedDictionaries.Add(dictionary);
        target.SetResourceReference(TextBlock.TextProperty, "key");
        dictionary.Callback = () => target.Text = AuthoritativeValue;
        var actual = target.Text;
        await Assert.That(actual).IsEqualTo(AuthoritativeValue);
        await Assert.That(target.Text).IsEqualTo(AuthoritativeValue);
    }

    /// <summary>Callback failures propagate without poisoning subsequent resolution.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HookExceptionPropagatesAndSubsequentLookupRecovers()
    {
        var dictionary = new HookDictionary { ["key"] = "raw" };
        var failure = new InvalidOperationException("hook failure");
        dictionary.Callback = () => throw failure;
        Exception? actual = null;
        try
        {
            _ = dictionary["key"];
        }
        catch (InvalidOperationException exception)
        {
            actual = exception;
        }

        await Assert.That(actual).IsSameReferenceAs(failure);
        await Assert.That(dictionary["key"]).IsEqualTo("raw");
    }

    /// <summary>Nested requests and a callback mutation keep the next resource generation observable.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NestedRequestAndMutationRemainObservable()
    {
        var dictionary = new HookDictionary { ["key"] = "raw", [NestedValue] = NestedValue, Cache = false };
        var target = new TextBlock();
        target.Resources.MergedDictionaries.Add(dictionary);
        target.SetResourceReference(TextBlock.TextProperty, "key");
        object? nested = null;
        dictionary.Callback = () =>
        {
            nested = dictionary[NestedValue];
            dictionary["key"] = ChangedValue;
        };
        var inFlight = target.Text;
        var current = target.Text;
        await Assert.That(nested).IsEqualTo(NestedValue);
        await Assert.That(inFlight).IsEqualTo("raw");
        await Assert.That(current).IsEqualTo(ChangedValue);
    }

    /// <summary>A failing volatile request leaves the actual consumer ready for its next read.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ConsumerRecoversAfterHookFailure()
    {
        var dictionary = new HookDictionary { ["key"] = "raw", Cache = false };
        var target = new TextBlock();
        target.Resources.MergedDictionaries.Add(dictionary);
        target.SetResourceReference(TextBlock.TextProperty, "key");
        dictionary.Callback = static () => throw new InvalidOperationException("consumer hook failure");
        await Assert.That(() => target.Text).Throws<InvalidOperationException>();
        dictionary.Replacement = "recovered";
        await Assert.That(target.Text).IsEqualTo("recovered");
    }

    /// <summary>Provides an operational override with controllable transformation and cache policy.</summary>
    private sealed class HookDictionary : ResourceDictionary
    {
        /// <summary>Gets or sets the substitute, or null to retain the base value.</summary>
        internal object? Replacement { get; set; }

        /// <summary>Gets or sets cache permission.</summary>
        internal bool Cache { get; set; } = true;

        /// <summary>Gets the callback count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the most recent raw input.</summary>
        internal object? LastRaw { get; private set; }

        /// <summary>Gets or sets a one-shot reentrant callback.</summary>
        internal Action? Callback { get; set; }

        /// <summary>Gets or sets the key that admits the one-shot callback.</summary>
        internal object? CallbackKey { get; set; }

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            base.OnGettingValue(key, ref value, out canCache);
            Calls++;
            LastRaw = value;
            if (CallbackKey is null || Equals(key, CallbackKey))
            {
                var callback = Callback;
                Callback = null;
                callback?.Invoke();
            }

            value = Replacement ?? value;
            canCache = Cache;
        }
    }
}
