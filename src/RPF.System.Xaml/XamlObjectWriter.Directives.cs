// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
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
        var keyType = frame.Type.KeyType;
        var type = keyType.UnderlyingType;
        return key is null || type?.IsInstanceOfType(key) != false
            ? key
            : XamlRegisteredConverter.GetConverter(type, keyType as IXamlRegisteredConverter).ConvertFrom(null, CultureInfo.InvariantCulture, key);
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
            RegisterDirectiveName(frame, (string)value);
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

    /// <summary>Registers a directive name or retains it for delayed construction.</summary>
    /// <param name="frame">The object receiving the name.</param>
    /// <param name="name">The directive name.</param>
    private void RegisterDirectiveName(ObjectFrame frame, string name)
    {
        if (frame.Instance is not NameFixup token)
        {
            _nameScope.RegisterName(name, frame.Instance);
            frame.RegisteredName = name;
            return;
        }

        if (!token.IsInitializationValueFixup || token.Direct)
        {
            return;
        }

        frame.PendingInitializationName = name;
        frame.PendingInitializationNameScope = _nameScope;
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

        if (!_settings.SkipDuplicatePropertyCheck && frame.Members.Contains(property))
        {
            throw new XamlDuplicateMemberException(property, frame.Type);
        }

        _ = frame.Members.Add(property);
        var converted = ConvertConstructionValue(frame, property.TypeConverter, value, property, property.Name);
        AssignMember(frame, property, converted, null);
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
        pendingSlot ??= new();
        var pending = pendingSlot;

        var add = new PendingCollectionAdd(key, value, _lineNumber, _linePosition);
        var index = pending.Adds.Count;
        pending.Adds.Add(add);
        if (key is NameFixup keyFixup)
        {
            keyFixup.PendingCollectionFrame = frame;
            keyFixup.PendingCollectionIndex = index;
        }

        if (value is not NameFixup valueFixup)
        {
            return true;
        }

        valueFixup.PendingCollectionFrame = frame;
        valueFixup.PendingCollectionIndex = index;
        return true;
    }

    /// <summary>Consumes the pending tail for the collection whose graph scope is completing.</summary>
    /// <param name="frame">The current or deferred collection scope.</param>
    private void FlushPendingCollection(ObjectFrame frame)
    {
        if (frame?.Instance is null || !_pendingCollectionAdds.TryGetValue(frame.Instance, out var pending) || pending.IsFlushing)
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
                    AddItemCore(frame, add.Key, add.Value);
                }
            }

            _ = _pendingCollectionAdds.Remove(frame.Instance);
        }
        finally
        {
            pending.EndFlush();
        }
    }

    /// <summary>Retains an ordered pending tail shared by equal collection keys.</summary>
    private sealed class PendingCollection
    {
        /// <summary>Whether this queue is executing callbacks on the current call stack.</summary>
        private bool _isFlushing;

        /// <summary>Gets a value indicating whether callbacks are already consuming this queue.</summary>
        internal bool IsFlushing => _isFlushing;

        /// <summary>Gets the item slots in original stream order.</summary>
        internal List<PendingCollectionAdd> Adds { get; } = new();

        /// <summary>Prevents nested fixup processing from replaying the active queue.</summary>
        internal void BeginFlush() => _isFlushing = true;

        /// <summary>Allows a failed queue to be retried after its callback unwinds.</summary>
        internal void EndFlush() => _isFlushing = false;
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
