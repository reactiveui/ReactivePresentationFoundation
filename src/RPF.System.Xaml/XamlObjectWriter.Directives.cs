// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;

namespace System.Xaml;

/// <summary>Applies construction directives and inserts collection or dictionary entries.</summary>
public partial class XamlObjectWriter
{
    /// <summary>The pending tails of collection adds, grouped by native dictionary equality.</summary>
    private readonly Dictionary<object, PendingCollection> _pendingCollectionAdds = new();

    /// <summary>Converts a dictionary key to the declared key type when needed.</summary>
    /// <param name="frame">The destination dictionary.</param>
    /// <param name="key">The original key value.</param>
    /// <returns>The compatible or converted dictionary key.</returns>
    private static object ConvertDictionaryKey(ObjectFrame frame, object key)
    {
        var type = frame.Type.KeyType.UnderlyingType;
        return key is null || type?.IsInstanceOfType(key) != false
            ? key
            : TypeDescriptor.GetConverter(type).ConvertFrom(null, CultureInfo.InvariantCulture, key);
    }

    /// <summary>Applies a directive to an object's construction or scope state.</summary>
    /// <param name="frame">The destination object.</param>
    /// <param name="member">The directive being applied.</param>
    /// <param name="value">The directive value.</param>
    /// <param name="key">The dictionary entry key, if any.</param>
    private void AssignDirective(ObjectFrame frame, XamlMember member, object value, object key)
    {
        var isConnectionId = member == XamlLanguage.ConnectionId;
        if (isConnectionId)
        {
            value = ConvertConnectionIdValue(frame, member, value);
            if (frame.ConnectionValueAssigned)
            {
                throw new XamlDuplicateMemberException(member, frame.Type);
            }

            frame.ConnectionValueAssigned = true;
        }

        AssignDirectiveAlias(frame, (XamlDirective)member, value);
        if (AssignDirectiveValue(frame, member, value, key) || !isConnectionId)
        {
            return;
        }

        AssignConnectionId(frame, value);
        frame.ConnectionValueAssigned = false;
    }

    /// <summary>Applies a directive that does not require connection dispatch.</summary>
    /// <param name="frame">The destination object.</param>
    /// <param name="member">The directive being applied.</param>
    /// <param name="value">The directive value.</param>
    /// <param name="key">The dictionary entry key, if any.</param>
    /// <returns>Whether the directive was handled.</returns>
    private bool AssignDirectiveValue(ObjectFrame frame, XamlMember member, object value, object key)
    {
        if (member == XamlLanguage.Items)
        {
            AddItem(frame, key, value);
            return true;
        }

        if (member == XamlLanguage.Key)
        {
            frame.Key = value;
            return true;
        }

        if (member == XamlLanguage.Name)
        {
            _nameScope.RegisterName((string)value, frame.Instance);
            return true;
        }

        if (member == XamlLanguage.Arguments || member == XamlLanguage.PositionalParameters)
        {
            frame.Arguments.Add(value);
            return true;
        }

        if (member == XamlLanguage.Base)
        {
            AssignBaseUri(frame, value);
            return true;
        }

        if (member != XamlLanguage.FactoryMethod)
        {
            return false;
        }

        frame.FactoryMethod = (string)value;
        return true;
    }

    /// <summary>Dispatches a converted compiled markup connection identifier.</summary>
    /// <param name="frame">The object associated with the identifier.</param>
    /// <param name="value">The converted or original directive value.</param>
    private void AssignConnectionId(ObjectFrame frame, object value)
    {
        var connectionId = (int)value;
        if (ReadRootObjectContext() is not System.Windows.Markup.IComponentConnector connector)
        {
            return;
        }

        ConnectComponent(connector, connectionId, frame.Instance);
    }

    /// <summary>Applies the directive converter when its native conversion predicate allows it.</summary>
    /// <param name="frame">The object associated with the identifier.</param>
    /// <param name="member">The connection identifier directive.</param>
    /// <param name="value">The original directive value.</param>
    /// <returns>The converted value or the original value when conversion is unsupported.</returns>
    private object ConvertConnectionIdValue(ObjectFrame frame, XamlMember member, object value)
    {
        if (value is null)
        {
            return null;
        }

        var converter = ValueConverter(member, member.Type);
        using var scope = new AmbientValueScope(this, value);
        var service = WriterServiceProvider.Create(this, frame, member);
        try
        {
            return (_settings.IgnoreCanConvert && value is string) || converter.CanConvertFrom(service, value.GetType())
                ? converter.ConvertFrom(service, CultureInfo.InvariantCulture, value)
                : value;
        }
        catch (Exception error) when (!IsCriticalUriContextError(error))
        {
            throw WriterError($"Failed to create a '{member.Name}' from the text '{value}'.", error);
        }
    }

    /// <summary>Calls the root connector for a compiled markup connection.</summary>
    /// <param name="connector">The root component connector.</param>
    /// <param name="connectionId">The compiler assigned identifier.</param>
    /// <param name="instance">The connected target.</param>
    private void ConnectComponent(System.Windows.Markup.IComponentConnector connector, int connectionId, object instance)
    {
        _initializationRuntime.Connect(this, connector, connectionId, instance);
    }

    /// <summary>Applies a directive's value to its declared property alias.</summary>
    /// <param name="frame">The destination object.</param>
    /// <param name="directive">The directive being applied.</param>
    /// <param name="value">The directive value.</param>
    private void AssignDirectiveAlias(ObjectFrame frame, XamlDirective directive, object value)
    {
        if (directive == XamlLanguage.Key)
        {
            return;
        }

        var property = frame.Type.GetAliasedProperty(directive);
        if (property is null)
        {
            return;
        }

        PrepareMember(frame, property);
        AssignMember(frame, property, ConvertValue(frame, property, value, property.Type), null);
    }

    /// <summary>Adds a value to a collection or dictionary with typed failure wrapping.</summary>
    /// <param name="frame">The destination collection.</param>
    /// <param name="key">The dictionary entry key, if any.</param>
    /// <param name="value">The value to insert.</param>
    private void AddItem(ObjectFrame frame, object key, object value)
    {
        if (PendCollectionAdd(frame, key, value))
        {
            return;
        }

        AddItemCore(frame, key, value);
    }

    /// <summary>Invokes the actual collection add after pending values resolve.</summary>
    /// <param name="frame">The destination collection.</param>
    /// <param name="key">The resolved dictionary key.</param>
    /// <param name="value">The resolved item.</param>
    private void AddItemCore(ObjectFrame frame, object key, object value)
    {
        try
        {
            if (frame.Type.IsDictionary)
            {
                frame.Type.Invoker.AddToDictionary(frame.Instance, ConvertDictionaryKey(frame, key), value);
            }
            else
            {
                frame.Type.Invoker.AddToCollection(frame.Instance, value);
            }
        }
        catch (Exception error)
        {
            var kind = frame.Type.IsDictionary ? "dictionary" : "collection";
            throw RuntimeWriterError($"Add value to {kind} of type '{frame.Type}' threw an exception.", Unwrap(error));
        }
    }

    /// <summary>Retains an unresolved item and every later add to its collection.</summary>
    /// <param name="frame">The destination collection.</param>
    /// <param name="key">The dictionary key or its token.</param>
    /// <param name="value">The item or its token.</param>
    /// <returns>Whether this add belongs to a pending tail.</returns>
    private bool PendCollectionAdd(ObjectFrame frame, object key, object value)
    {
        if (key is not NameFixup && value is not NameFixup &&
            !HasObjectDependencies(key) && !HasObjectDependencies(value) &&
            !_pendingCollectionAdds.ContainsKey(frame.Instance))
        {
            return false;
        }

        ref var pendingSlot = ref CollectionsMarshal.GetValueRefOrAddDefault(_pendingCollectionAdds, frame.Instance, out _);
        pendingSlot ??= new(frame);
        var pending = pendingSlot;

        var add = new PendingCollectionAdd(key, value, _lineNumber, _linePosition);
        pending.Adds.Add(add);
        if (key is NameFixup keyFixup)
        {
            keyFixup.PendingAdd = add;
        }

        if (value is not NameFixup valueFixup)
        {
            return true;
        }

        valueFixup.PendingAdd = add;
        return true;
    }

    /// <summary>Defers collection initialization until its pending adds can execute.</summary>
    /// <param name="frame">The collection being completed.</param>
    /// <returns>Whether initialization will be completed after reference resolution.</returns>
    private bool DeferPendingCollectionInitialization(ObjectFrame frame)
    {
        if (frame.Instance is null || !_pendingCollectionAdds.TryGetValue(frame.Instance, out var pending))
        {
            return false;
        }

        pending.DeferInitialization(frame, _lineNumber, _linePosition);
        return true;
    }

    /// <summary>Executes resolved collection tails before their deferred initialization.</summary>
    /// <param name="final">Whether the root is completing its graph.</param>
    private void FlushPendingCollectionAdds(bool final)
    {
        foreach (var pair in new List<KeyValuePair<object, PendingCollection>>(_pendingCollectionAdds))
        {
            var pending = pair.Value;
            if (!CanFlushPendingCollection(pair, final))
            {
                continue;
            }

            FlushPendingCollection(pair.Key, pending);
        }
    }

    /// <summary>Consumes one ordered tail after its dependency traversal has completed.</summary>
    /// <param name="instance">The destination collection identity.</param>
    /// <param name="pending">The pending tail captured before callbacks.</param>
    private void FlushPendingCollection(object instance, PendingCollection pending)
    {
        if (!_pendingCollectionAdds.TryGetValue(instance, out var current) ||
            !ReferenceEquals(current, pending) || pending.IsFlushing)
        {
            return;
        }

        pending.BeginFlush();
        try
        {
            foreach (var add in pending.Adds)
            {
                using (OverrideRuntimeLineInfo(add.LineNumber, add.LinePosition))
                {
                    AddItemCore(pending.Frame, add.Key, add.Value);
                }
            }

            _ = _pendingCollectionAdds.Remove(instance);
            if (pending.InitializationFrame is { } frame && !frame.Retrieved && !HasObjectDependencies(instance))
            {
                CompletePendingCollectionInitialization(pending, frame);
            }
        }
        finally
        {
            pending.EndFlush();
        }
    }

    /// <summary>Checks that a snapshot still names an idle, resolved collection tail.</summary>
    /// <param name="pair">The collection and queue captured before callbacks.</param>
    /// <param name="final">Whether the root is completing its graph.</param>
    /// <returns>Whether the queue can execute without replaying active or consumed adds.</returns>
    private bool CanFlushPendingCollection(KeyValuePair<object, PendingCollection> pair, bool final)
    {
        var pending = pair.Value;
        return _pendingCollectionAdds.TryGetValue(pair.Key, out var current) &&
            ReferenceEquals(current, pending) && !pending.IsFlushing &&
            (final || pending.InitializationFrame is not null || pending.Frame.Retrieved) &&
            !pending.Adds.Exists(add => add.Key is NameFixup || add.Value is NameFixup ||
                HasCollectionValueDependencies(add.Key, pair.Key) ||
                HasCollectionValueDependencies(add.Value, pair.Key));
    }

    /// <summary>Checks a pending value while ignoring a collection's ordinary self-reference.</summary>
    /// <param name="value">The pending key or item.</param>
    /// <param name="collection">The collection whose ordered tail is being completed.</param>
    /// <returns>Whether another object still has unresolved descendants.</returns>
    private bool HasCollectionValueDependencies(object value, object collection) =>
        !ReferenceEquals(value, collection) && HasObjectDependencies(value);

    /// <summary>Runs deferred EndInit with its saved target coordinates before restoring callbacks.</summary>
    /// <param name="pending">The saved collection initialization context.</param>
    /// <param name="frame">The completed collection frame.</param>
    private void CompletePendingCollectionInitialization(PendingCollection pending, ObjectFrame frame)
    {
        frame.CompletingInitialization = true;
        using (OverrideRuntimeLineInfo(pending.InitializationLineNumber, pending.InitializationLinePosition))
        {
            _initializationRuntime.Initialize(this, frame.Type, frame.Instance, false);
        }

        frame.Initialized = true;
        OnAfterEndInit(frame.Instance);
        _ = _deferredObjects.Remove(frame.Instance);
        frame.CompletingInitialization = false;
    }

    /// <summary>Retains one collection's ordered pending tail and initialization target.</summary>
    /// <param name="Frame">The collection's destination frame.</param>
    private sealed record PendingCollection(ObjectFrame Frame)
    {
        /// <summary>Whether this queue is executing callbacks on the current call stack.</summary>
        private bool _isFlushing;

        /// <summary>The collection waiting for its EndInit callback.</summary>
        private ObjectFrame _initializationFrame;

        /// <summary>The source line saved when the collection scope completed.</summary>
        private int _initializationLineNumber;

        /// <summary>The source position saved when the collection scope completed.</summary>
        private int _initializationLinePosition;

        /// <summary>Gets a value indicating whether callbacks are already consuming this queue.</summary>
        internal bool IsFlushing => _isFlushing;

        /// <summary>Gets the item slots in original stream order.</summary>
        internal List<PendingCollectionAdd> Adds { get; } = new();

        /// <summary>Gets or sets the collection waiting for its EndInit callback.</summary>
        internal ObjectFrame InitializationFrame => _initializationFrame;

        /// <summary>Gets the deferred initialization source line.</summary>
        internal int InitializationLineNumber => _initializationLineNumber;

        /// <summary>Gets the deferred initialization source position.</summary>
        internal int InitializationLinePosition => _initializationLinePosition;

        /// <summary>Prevents nested fixup processing from replaying the active queue.</summary>
        internal void BeginFlush() => _isFlushing = true;

        /// <summary>Allows a failed queue to be retried after its callback unwinds.</summary>
        internal void EndFlush() => _isFlushing = false;

        /// <summary>Retains the completed collection for initialization after its adds.</summary>
        /// <param name="frame">The collection frame that completed its node scope.</param>
        /// <param name="lineNumber">The collection completion source line.</param>
        /// <param name="linePosition">The collection completion source position.</param>
        internal void DeferInitialization(ObjectFrame frame, int lineNumber, int linePosition)
        {
            _initializationFrame = frame;
            _initializationLineNumber = lineNumber;
            _initializationLinePosition = linePosition;
        }
    }

    /// <summary>Retains both token slots and the source coordinates of one add.</summary>
    /// <param name="Key">The dictionary key or its unresolved token.</param>
    /// <param name="Value">The item or its unresolved token.</param>
    /// <param name="LineNumber">The original item line number.</param>
    /// <param name="LinePosition">The original item line position.</param>
    private sealed record PendingCollectionAdd(object Key, object Value, int LineNumber, int LinePosition)
    {
        /// <summary>The dictionary key as its token resolves.</summary>
        private object _key = Key;

        /// <summary>The item as its token resolves.</summary>
        private object _value = Value;

        /// <summary>Gets the current key.</summary>
        public object Key => _key;

        /// <summary>Gets the current value.</summary>
        public object Value => _value;

        /// <summary>Replaces the key token with its resolved object.</summary>
        /// <param name="value">The resolved key.</param>
        internal void ResolveKey(object value) => _key = value;

        /// <summary>Replaces the item token with its resolved object.</summary>
        /// <param name="value">The resolved item.</param>
        internal void ResolveValue(object value) => _value = value;
    }
}
