// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Composes reactive condition subscriptions for one element and style.</summary>
internal sealed class StyleTriggerEvaluator
{
    /// <summary>Describes a missing trigger property.</summary>
    private const string MissingTriggerPropertyMessage = "A trigger requires a dependency property.";

    /// <summary>Describes an event trigger without a routed event.</summary>
    private const string MissingEventMessage = "An EventTrigger requires a routed event.";

    /// <summary>Describes an event trigger whose source is not an element that can receive routed events.</summary>
    private const string EventSourceMessage = "An EventTrigger source must be a UIElement or a ContentElement.";

    /// <summary>Describes a missing condition property.</summary>
    private const string MissingConditionPropertyMessage = "A property condition requires a dependency property.";

    /// <summary>Describes a missing binding condition.</summary>
    private const string MissingConditionBindingMessage = "A data condition requires a binding.";

    /// <summary>Stores the target element.</summary>
    private readonly DependencyObject _element;

    /// <summary>Stores the element the bindings of the data conditions are evaluated for.</summary>
    private readonly FrameworkElement? _bindingElement;

    /// <summary>Stores the current owner's refresh callback.</summary>
    private readonly Action _changed;

    /// <summary>Resolves names only within the selected template instance.</summary>
    private readonly Func<string, DependencyObject>? _resolveSource;

    /// <summary>The template the triggers belong to, whose parts their actions may name; null for the triggers of a style.</summary>
    private readonly FrameworkTemplate? _template;

    /// <summary>Retains the same source object for observation and matching.</summary>
    private readonly Dictionary<object, DependencyObject> _sources = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Stores triggers in inherited precedence order.</summary>
    private readonly List<TriggerBase> _triggers = [];

    /// <summary>Stores the event triggers, which run actions rather than match conditions.</summary>
    private readonly List<EventTrigger> _eventTriggers = [];

    /// <summary>Stores dependency property subscriptions.</summary>
    private readonly List<IDisposable> _subscriptions = [];

    /// <summary>Stores binding condition observations.</summary>
    private readonly Dictionary<Data.BindingBase, ConditionBindingObserver> _bindings = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Stores the evaluations of the condition bindings of a content element, which a proxy element evaluates.</summary>
    private readonly Dictionary<Data.BindingBase, StyleBindingProxy> _contentBindings = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Caches the last observed type and converted literal separately for each data condition.</summary>
    private readonly Dictionary<object, BindingValueCache> _bindingValues = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Publishes callbacks only after every condition observation has been retained.</summary>
    private readonly bool _observing;

    /// <summary>Whether each trigger that has enter or exit actions was active when the triggers were last evaluated.</summary>
    private Dictionary<TriggerBase, bool>? _actionStates;

    /// <summary>Rejects notifications captured before observation retirement.</summary>
    private bool _detached;

    /// <summary>Initializes a new instance of the <see cref="StyleTriggerEvaluator"/> class.</summary>
    /// <param name="element">The styled element or content element.</param>
    /// <param name="style">The selected style.</param>
    /// <param name="changed">The refresh callback.</param>
    /// <param name="resolveSource">The optional template source name resolver.</param>
    /// <param name="template">The template the triggers belong to, or null for the triggers of a style.</param>
    /// <param name="bindingElement">The element the bindings of the data conditions are evaluated for, or null for the styled element.</param>
    internal StyleTriggerEvaluator(
        DependencyObject element,
        Style style,
        Action changed,
        Func<string, DependencyObject>? resolveSource = null,
        FrameworkTemplate? template = null,
        FrameworkElement? bindingElement = null)
    {
        _element = element;
        _bindingElement = bindingElement ?? element as FrameworkElement;
        _changed = changed;
        _resolveSource = resolveSource;
        _template = template;
        try
        {
            ObserveTriggers(style);
            _observing = true;
        }
        catch (Exception exception)
        {
            var original = Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            Runtime.ExceptionServices.ExceptionDispatchInfo? failure = original;
            DetachCore(ref failure);
            original.Throw();
        }
    }

    /// <summary>Releases all subscriptions when the selected style changes.</summary>
    internal void Detach()
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        DetachCore(ref failure);
        failure?.Throw();
    }

    /// <summary>Preserves transition history for trigger definitions retained by the same style.</summary>
    /// <param name="previous">The retired observation of that style.</param>
    internal void CopyActionStatesFrom(StyleTriggerEvaluator previous)
    {
        if (previous._actionStates is not { } states)
        {
            return;
        }

        foreach (var trigger in _triggers)
        {
            if (states.TryGetValue(trigger, out var active))
            {
                _actionStates ??= [with(comparer: ReferenceEqualityComparer.Instance)];
                _actionStates[trigger] = active;
            }
        }
    }

    /// <summary>Collects active trigger setters above ordinary style setters.</summary>
    /// <param name="values">The effective style values.</param>
    internal void CollectValues(Dictionary<DependencyProperty, object?> values)
    {
        List<(TriggerBase Trigger, bool Active)>? transitions = null;
        foreach (var trigger in _triggers)
        {
            if (!MatchesAndTracks(trigger, ref transitions))
            {
                continue;
            }

            foreach (var setter in trigger.Setters)
            {
                Style.AddSetterValue(setter, values);
            }
        }

        RunActions(transitions);
    }

    /// <summary>Visits active setters while retaining template target names.</summary>
    /// <param name="apply">The setter visitor.</param>
    internal void CollectSetters(Action<Setter> apply)
    {
        List<(TriggerBase Trigger, bool Active)>? transitions = null;
        foreach (var trigger in _triggers)
        {
            if (!MatchesAndTracks(trigger, ref transitions))
            {
                continue;
            }

            foreach (var setter in trigger.Setters)
            {
                apply(Style.RequireSetter(setter));
            }
        }

        RunActions(transitions);
    }

    /// <summary>Records one observation per source identity and dependency property.</summary>
    /// <param name="properties">The distinct observed properties by source.</param>
    /// <param name="source">The actual dependency object.</param>
    /// <param name="property">The observed dependency property.</param>
    private static void AddProperty(Dictionary<DependencyObject, HashSet<DependencyProperty>> properties, DependencyObject source, DependencyProperty property)
    {
        ref var observed = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(properties, source, out _);
        observed ??= [];
        _ = observed.Add(property);
    }

    /// <summary>Uses invariant English conversion and retains the original literal on noncritical failure.</summary>
    /// <param name="type">The observed binding type.</param>
    /// <param name="literal">The declared string value.</param>
    /// <returns>The converted value or original literal.</returns>
    private static object? ConvertLiteral(Type type, string literal)
    {
        var converter = RPF.RuntimeTypeRegistry.GetConverter(type);
        if (!converter.CanConvertFrom(typeof(string)))
        {
            return literal;
        }

        try
        {
            return converter.ConvertFromString(null, Globalization.CultureInfo.GetCultureInfo("en-US"), literal);
        }
        catch (Exception exception) when (!Data.BindingExpression.IsCriticalException(exception))
        {
            return literal;
        }
    }

    /// <summary>Converts data condition literals using the canonical observed-type cache.</summary>
    /// <param name="condition">The identity of the compiled data condition.</param>
    /// <param name="value">The current binding value.</param>
    /// <param name="expected">The declared condition value.</param>
    /// <returns>Whether the condition matches.</returns>
    private bool MatchesValue(object condition, object? value, object? expected)
    {
        if (value is not null and not string && expected is string text)
        {
            expected = ReadConvertedLiteral(condition, value.GetType(), text);
        }

        return Equals(value, expected);
    }

    /// <summary>Retains the last conversion per condition while accommodating live template definitions.</summary>
    /// <param name="condition">The condition identity.</param>
    /// <param name="type">The observed binding type.</param>
    /// <param name="literal">The declared string value.</param>
    /// <returns>The converted value or original literal.</returns>
    private object? ReadConvertedLiteral(object condition, Type type, string literal)
    {
        if (_bindingValues.TryGetValue(condition, out var cached) && cached.Type == type && cached.Literal == literal)
        {
            return cached.Value;
        }

        var converted = ConvertLiteral(type, literal);
        _bindingValues[condition] = new(type, literal, converted);
        return converted;
    }

    /// <summary>Registers conditions only after retaining ownership of their refresh callback.</summary>
    /// <param name="style">The validated selected style.</param>
    private void ObserveTriggers(Style style)
    {
        CollectTriggers(style);
        var properties = new Dictionary<DependencyObject, HashSet<DependencyProperty>>(ReferenceEqualityComparer.Instance);
        foreach (var trigger in _triggers)
        {
            ObserveTrigger(trigger, properties, NotifyChanged);
        }

        foreach (var source in properties)
        {
            foreach (var property in source.Value)
            {
                _subscriptions.Add(source.Key.ObserveChanges(property).Subscribe(new ChangeObserver(NotifyChanged)));
            }
        }

        foreach (var trigger in _eventTriggers)
        {
            ObserveEvent(trigger);
        }
    }

    /// <summary>Observes the routed event of an event trigger on its source, running its actions while the style is applied.</summary>
    /// <param name="trigger">The event trigger.</param>
    private void ObserveEvent(EventTrigger trigger)
    {
        var routedEvent = trigger.RoutedEvent ?? throw new InvalidOperationException(MissingEventMessage);
        var relay = new EventRelay(trigger, _element);
        switch (ResolveConditionSource(trigger, trigger.SourceName))
        {
            case UIElement source:
            {
                Action<RoutedEventArgs> observer = relay.Invoke;
                source.AddRouteObserver(routedEvent, observer);
                _subscriptions.Add(new RouteSubscription(source, routedEvent, observer));
                break;
            }

            case ContentElement content:
            {
                var handler = new RoutedEventHandler(relay.Handle);
                content.AddHandler(routedEvent, handler);
                _subscriptions.Add(new ContentRouteSubscription(content, routedEvent, handler));
                break;
            }

            default:
                throw new InvalidOperationException(EventSourceMessage);
        }
    }

    /// <summary>Releases every partially installed observation, retaining the original failure.</summary>
    /// <param name="failure">The original setup error or first release error.</param>
    private void DetachCore(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        var subscriptions = new IDisposable[_subscriptions.Count + _bindings.Count + _contentBindings.Count];
        _subscriptions.CopyTo(subscriptions);
        var index = _subscriptions.Count;
        foreach (var binding in _bindings.Values)
        {
            subscriptions[index] = binding;
            index++;
        }

        foreach (var proxy in _contentBindings.Values)
        {
            subscriptions[index] = proxy;
            index++;
        }

        _subscriptions.Clear();
        _bindings.Clear();
        _contentBindings.Clear();
        foreach (var subscription in subscriptions)
        {
            try
            {
                subscription.Dispose();
            }
            catch (Exception exception)
            {
                failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Ignores late callbacks from an observation whose owner has already retired it.</summary>
    private void NotifyChanged()
    {
        if (_detached || !_observing)
        {
            return;
        }

        _changed();
    }

    /// <summary>Collects triggers from base styles before derived styles.</summary>
    /// <param name="style">The validated style.</param>
    private void CollectTriggers(Style style)
    {
        if (style.BasedOn is { } inherited)
        {
            CollectTriggers(inherited);
        }

        foreach (var trigger in style.Triggers)
        {
            if (trigger is EventTrigger eventTrigger)
            {
                _eventTriggers.Add(eventTrigger);
            }
            else
            {
                _triggers.Add(trigger);
            }
        }
    }

    /// <summary>Creates the evaluation of a condition binding of a content element, once for each distinct binding.</summary>
    /// <param name="content">The content element.</param>
    /// <param name="binding">The condition binding.</param>
    /// <param name="changed">The refresh callback.</param>
    private void AddContentBinding(FrameworkContentElement content, Data.BindingBase binding, Action changed)
    {
        if (_contentBindings.ContainsKey(binding))
        {
            return;
        }

        _contentBindings[binding] = StyleBindingProxy.Create(content, binding, changed, observed: true);
    }

    /// <summary>Creates one observation for each distinct binding.</summary>
    /// <param name="binding">The condition binding.</param>
    /// <param name="changed">The refresh callback.</param>
    private void AddBinding(Data.BindingBase? binding, Action changed)
    {
        if (binding is null)
        {
            throw new InvalidOperationException(MissingConditionBindingMessage);
        }

        if (_element is FrameworkContentElement content)
        {
            AddContentBinding(content, binding, changed);
            return;
        }

        ref var observation = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_bindings, binding, out var exists);
        if (exists)
        {
            return;
        }

        var retained = new ConditionBindingObserver(_bindingElement!, ResolveTemplateElementName(binding), changed);
        observation = retained;
        retained.Initialize();
    }

    /// <summary>
    /// Points a condition binding of a template trigger that names a part of the template (ElementName) at that part, as WPF resolves such
    /// names in the name scope of the template; other bindings are used as they are.
    /// </summary>
    /// <param name="binding">The condition binding.</param>
    /// <returns>The binding to observe.</returns>
    private Data.BindingBase ResolveTemplateElementName(Data.BindingBase binding)
    {
        if (_template is null || _resolveSource is null || binding is not Data.Binding { ElementName: { Length: > 0 } name } named)
        {
            return binding;
        }

        DependencyObject source;
        try
        {
            source = _resolveSource(name);
        }
        catch (InvalidOperationException)
        {
            return binding;
        }

        return new Data.Binding
        {
            Source = source,
            Path = named.Path,
            Mode = Data.BindingMode.OneWay,
            Converter = named.Converter,
            ConverterParameter = named.ConverterParameter,
            ConverterCulture = named.ConverterCulture,
            FallbackValue = named.FallbackValue,
            TargetNullValue = named.TargetNullValue,
            StringFormat = named.StringFormat,
        };
    }

    /// <summary>
    /// Tells whether a trigger is active and, for a trigger with enter or exit actions, notes when that changed since the triggers were
    /// last evaluated. As in WPF, a trigger that is active when it is first evaluated runs its enter actions.
    /// </summary>
    /// <param name="trigger">The trigger.</param>
    /// <param name="transitions">The triggers whose actions are to run once the evaluation is done.</param>
    /// <returns>Whether the trigger is active.</returns>
    private bool MatchesAndTracks(TriggerBase trigger, ref List<(TriggerBase Trigger, bool Active)>? transitions)
    {
        var active = Matches(trigger);
        if (!trigger.HasActions)
        {
            return active;
        }

        _actionStates ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        var known = _actionStates.TryGetValue(trigger, out var previous);
        _actionStates[trigger] = active;
        if (known ? previous != active : active)
        {
            (transitions ??= []).Add((trigger, active));
        }

        return active;
    }

    /// <summary>Runs the enter actions of the triggers that became active and the exit actions of those that stopped being active.</summary>
    /// <param name="transitions">The triggers that changed, or null when none did.</param>
    private void RunActions(List<(TriggerBase Trigger, bool Active)>? transitions)
    {
        if (transitions is null || _detached)
        {
            return;
        }

        foreach (var (trigger, active) in transitions)
        {
            trigger.InvokeActions(active, _element, _template);
        }
    }

    /// <summary>Evaluates one trigger against current effective values.</summary>
    /// <param name="trigger">The trigger.</param>
    /// <returns>Whether all conditions match.</returns>
    private bool Matches(TriggerBase trigger) => trigger switch
    {
        Trigger property => Equals(ReadTriggerValue(property), property.Value),
        DataTrigger data => data.EffectiveBinding is { } binding && MatchesValue(data, ReadBindingValue(binding), data.EffectiveValue),
        MultiTrigger multi => MatchConditions(multi.EffectiveConditions, false),
        MultiDataTrigger multi => MatchConditions(multi.EffectiveConditions, true),
        _ => throw new InvalidOperationException("The trigger type is not supported."),
    };

    /// <summary>Evaluates a conjunction of property or binding conditions.</summary>
    /// <param name="conditions">The conditions.</param>
    /// <param name="useBindings">Whether to compare binding values.</param>
    /// <returns>Whether every condition matches.</returns>
    private bool MatchConditions(IReadOnlyList<Condition> conditions, bool useBindings)
    {
        foreach (var condition in conditions)
        {
            var value = useBindings
                ? ReadBindingValue(condition.Binding ?? throw new InvalidOperationException(MissingConditionBindingMessage))
                : ReadConditionValue(condition);
            if (!(useBindings ? MatchesValue(condition, value, condition.Value) : Equals(value, condition.Value)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads the current value from the owned single or aggregate observation.</summary>
    /// <param name="binding">The observed binding.</param>
    /// <returns>The converted condition value.</returns>
    private object? ReadBindingValue(Data.BindingBase binding) =>
        _contentBindings.TryGetValue(binding, out var proxy) ? proxy.Value : _bindings[binding].ReadValue();

    /// <summary>Observes the conditions for one supported trigger shape.</summary>
    /// <param name="trigger">The trigger definition.</param>
    /// <param name="properties">The observed dependency properties.</param>
    /// <param name="changed">The refresh callback.</param>
    private void ObserveTrigger(TriggerBase trigger, Dictionary<DependencyObject, HashSet<DependencyProperty>> properties, Action changed)
    {
        if (trigger is Trigger propertyTrigger)
        {
            AddProperty(properties, ResolveSource(propertyTrigger), propertyTrigger.Property ?? throw new InvalidOperationException(MissingTriggerPropertyMessage));
            return;
        }

        if (trigger is DataTrigger dataTrigger)
        {
            AddBinding(dataTrigger.EffectiveBinding, changed);
            return;
        }

        var conditions = trigger switch
        {
            MultiTrigger multi => multi.EffectiveConditions,
            MultiDataTrigger multi => multi.EffectiveConditions,
            _ => throw new InvalidOperationException("The trigger cannot be observed."),
        };
        foreach (var condition in conditions)
        {
            if (trigger is MultiDataTrigger)
            {
                AddBinding(condition.Binding, changed);
            }
            else
            {
                AddProperty(properties, ResolveConditionSource(condition, condition.SourceName), condition.Property ?? throw new InvalidOperationException(MissingConditionPropertyMessage));
            }
        }
    }

    /// <summary>Reads the resolved source without reentering container style selection.</summary>
    /// <param name="trigger">The property trigger.</param>
    /// <returns>The source's effective property value.</returns>
    private object? ReadTriggerValue(Trigger trigger)
    {
        var source = _sources[trigger];
        var property = trigger.Property ?? throw new InvalidOperationException(MissingTriggerPropertyMessage);
        return ReadValue(source, property);
    }

    /// <summary>Reads the effective value of a property of a source without entering the style selection of the element.</summary>
    /// <param name="source">The source.</param>
    /// <param name="property">The property.</param>
    /// <returns>The effective value.</returns>
    private object? ReadValue(DependencyObject source, DependencyProperty property) => source switch
    {
        FrameworkElement element when ReferenceEquals(element, _element) => element.ReadEffectiveValue(property),
        FrameworkContentElement content when ReferenceEquals(content, _element) => content.ReadEffectiveValue(property),
        _ => source.GetValue(property),
    };

    /// <summary>Resolves a named source once for the lifetime of its condition observation.</summary>
    /// <param name="trigger">The property trigger.</param>
    /// <returns>The container or actual named source.</returns>
    private DependencyObject ResolveSource(Trigger trigger) => ResolveConditionSource(trigger, trigger.SourceName);

    /// <summary>Reads the same source identity retained by the property condition subscription.</summary>
    /// <param name="condition">The property condition.</param>
    /// <returns>The current effective condition value.</returns>
    private object? ReadConditionValue(Condition condition)
    {
        var source = _sources[condition];
        var property = condition.Property ?? throw new InvalidOperationException(MissingConditionPropertyMessage);
        return ReadValue(source, property);
    }

    /// <summary>Resolves a condition source once and preserves its actual dependency object identity.</summary>
    /// <param name="condition">The owning condition or trigger.</param>
    /// <param name="name">The explicit source name, or null for self.</param>
    /// <returns>The retained source object.</returns>
    private DependencyObject ResolveConditionSource(object condition, string? name)
    {
        ref var source = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_sources, condition, out var exists);
        if (!exists)
        {
            source = name is not null
                ? _resolveSource?.Invoke(name) ?? throw new InvalidOperationException($"Template source '{name}' was not found.")
                : _element;
        }

        return source!;
    }

    /// <summary>Runs the actions of one event trigger against the element that owns it.</summary>
    /// <param name="trigger">The event trigger.</param>
    /// <param name="owner">The element that owns the trigger.</param>
    private sealed class EventRelay(EventTrigger trigger, DependencyObject owner)
    {
        /// <summary>Runs the actions for one occurrence of the routed event.</summary>
        /// <param name="e">The routed event data, which the actions do not use.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1461", Justification = "Route observers receive the routed event data, but trigger actions run from the trigger alone.")]
        public void Invoke(RoutedEventArgs e) => trigger.InvokeActions(owner);

        /// <summary>Runs the actions for one occurrence of the routed event of a content element.</summary>
        /// <param name="sender">The content element that raised the event.</param>
        /// <param name="e">The routed event data, which the actions do not use.</param>
        public void Handle(object sender, RoutedEventArgs e) => trigger.InvokeActions(owner);
    }

    /// <summary>Removes one event observer when the style is detached.</summary>
    /// <param name="source">The element that the observer is registered on.</param>
    /// <param name="routedEvent">The observed routed event.</param>
    /// <param name="observer">The registered observer.</param>
    private sealed class RouteSubscription(UIElement source, RoutedEvent routedEvent, Action<RoutedEventArgs> observer) : IDisposable
    {
        /// <summary>Removes the observer.</summary>
        public void Dispose() => source.RemoveRouteObserver(routedEvent, observer);
    }

    /// <summary>Removes one event handler from a content element when the style is detached.</summary>
    /// <param name="source">The content element that the handler is registered on.</param>
    /// <param name="routedEvent">The observed routed event.</param>
    /// <param name="handler">The registered handler.</param>
    private sealed class ContentRouteSubscription(ContentElement source, RoutedEvent routedEvent, RoutedEventHandler handler) : IDisposable
    {
        /// <summary>Removes the handler.</summary>
        public void Dispose() => source.RemoveHandler(routedEvent, handler);
    }

    /// <summary>Requests reevaluation through the reactive property stream.</summary>
    /// <param name="changed">The refresh callback.</param>
    private sealed class ChangeObserver(Action changed) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <summary>Refreshes on an effective dependency property change.</summary>
        /// <param name="value">The property change.</param>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => changed();

        /// <summary>Propagates a property stream failure.</summary>
        /// <param name="error">The failure.</param>
        public void OnError(Exception error) => throw new InvalidOperationException("A trigger observation failed.", error);

        /// <summary>Completes the observation.</summary>
        public void OnCompleted()
        {
        }
    }

    /// <summary>Retains a condition literal converted for its last non-string binding type.</summary>
    /// <param name="Type">The observed binding type.</param>
    /// <param name="Literal">The declared literal, including live template changes.</param>
    /// <param name="Value">The converted literal or original string when conversion failed.</param>
    private sealed record BindingValueCache(Type Type, string Literal, object? Value);
}
