// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Markup;
using System.Xaml.Schema;

namespace System.Xaml;

#nullable disable

/// <summary>Observes an object graph once and orders its XAML records.</summary>
internal sealed class XamlObjectGraph
{
    /// <summary>The number of parameters accepted by a dictionary Add method.</summary>
    private const int DictionaryAddArity = 2;

    /// <summary>The schema context selected by the reader.</summary>
    private readonly XamlSchemaContext _schema;

    /// <summary>Whether unannotated read-only content is suppressed.</summary>
    private readonly bool _requireExplicitContentVisibility;

    /// <summary>Whether protected members of the root can be read.</summary>
    private readonly bool _allowProtectedMembersOnRoot;

    /// <summary>The assembly granted access to internal declarations.</summary>
    private readonly Assembly _localAssembly;

    /// <summary>Object identity is independent of application equality methods.</summary>
    private readonly Dictionary<object, ObjectRecord> _objects = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Names allocated by converter callbacks, including objects not yet serialized.</summary>
    private readonly Dictionary<object, string> _names = [with(comparer: ReferenceEqualityComparer.Instance)];

    /// <summary>Namespace prefixes allocated while observing the graph.</summary>
    private readonly Dictionary<string, string> _prefixes = [with(comparer: StringComparer.Ordinal)];

    /// <summary>The original root instance for protected access checks.</summary>
    private object _rootInstance;

    /// <summary>Services supplied to conversion callbacks.</summary>
    private ConversionContext _context;

    /// <summary>The next automatically assigned object name.</summary>
    private int _nextName;

    /// <summary>Initializes a new instance of the <see cref="XamlObjectGraph"/> class.</summary>
    /// <param name="schema">The shared schema context.</param>
    /// <param name="settings">The settings snapshot source.</param>
    internal XamlObjectGraph(XamlSchemaContext schema, XamlObjectReaderSettings settings)
    {
        _schema = schema;
        _requireExplicitContentVisibility = settings?.RequireExplicitContentVisibility ?? false;
        _allowProtectedMembersOnRoot = settings?.AllowProtectedMembersOnRoot ?? false;
        _localAssembly = settings?.LocalAssembly;
    }

    /// <summary>Materializes the graph and all namespace declarations.</summary>
    /// <param name="instance">The root object.</param>
    /// <returns>The complete ordered node stream.</returns>
    internal List<XamlObjectNode> Describe(object instance)
    {
        _context = new(this);
        _rootInstance = instance;
        var rootClrType = instance switch
        {
            Type representedType => representedType,
            Array => typeof(ArrayExtension),
            null => typeof(NullExtension),
            _ => instance.GetType(),
        };
        var rootType = _schema.GetXamlType(rootClrType);
        var rootConverter = instance is null or Type or Array ? null : rootType.TypeConverter?.ConverterInstance;
        var namespaceType = _schema.GetXamlType(rootClrType);
        var rootNamespace = namespaceType.PreferredXamlNamespace;
        if (rootNamespace != XamlLanguage.Xaml2006Namespace)
        {
            _prefixes.Add(rootNamespace, string.Empty);
        }

        var root = ObserveObject(instance, rootConverter);
        var nodes = new List<XamlObjectNode>();
        var prefixes = new List<KeyValuePair<string, string>>(_prefixes);
        prefixes.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.Value, right.Value));
        foreach (var prefix in prefixes)
        {
            nodes.Add(new(XamlNodeType.NamespaceDeclaration, new NamespaceDeclaration(prefix.Key, prefix.Value)));
        }

        WriteObject(root, nodes);
        return nodes;
    }

    /// <summary>Applies default, serialization callback, and generated-name suppression.</summary>
    /// <param name="instance">The owning instance.</param>
    /// <param name="record">The destination record.</param>
    /// <param name="member">The schema member.</param>
    /// <param name="value">The observed value.</param>
    /// <returns>Whether a value should be emitted.</returns>
    private static bool TryReadMember(object instance, ObjectRecord record, XamlMember member, out object value)
    {
        value = null;
        var defaultValue = member.UnderlyingMember?.GetCustomAttribute<DefaultValueAttribute>();
        if (defaultValue is not null && Equals(defaultValue.Value, GetMemberValue(instance, member)))
        {
            return false;
        }

        if (defaultValue is null && !ShouldSerialize(instance, member))
        {
            return false;
        }

        if (IsSuppressedName(record, member))
        {
            return false;
        }

        value = ReadMember(record, instance, member);
        return true;
    }

    /// <summary>Checks whether a generated name replaces the original alias member.</summary>
    /// <param name="record">The destination record.</param>
    /// <param name="member">The ordinary member.</param>
    /// <returns>Whether the member has already been replaced.</returns>
    private static bool IsSuppressedName(ObjectRecord record, XamlMember member) =>
        record.Name is not null && member == record.Type.GetAliasedProperty(XamlLanguage.Name) &&
        record.Members.Exists(static item => item.Member == XamlLanguage.Name);

    /// <summary>Orders schema members by CLR declaration, preserving equal-key descriptor order.</summary>
    /// <param name="type">The owning schema type.</param>
    /// <returns>The stable declaration order.</returns>
    private static List<XamlMember> DeclarationMembers(XamlType type)
    {
        var members = new List<XamlMember>();
        foreach (var member in type.GetAllMembers())
        {
            var token = member.UnderlyingMember?.MetadataToken ?? int.MaxValue;
            var index = members.FindIndex(candidate => (candidate.UnderlyingMember?.MetadataToken ?? int.MaxValue) > token);
            members.Insert(index < 0 ? members.Count : index, member);
        }

        return members;
    }

    /// <summary>Maps public constructor argument attributes to their CLR properties.</summary>
    /// <param name="type">The schema type being recreated.</param>
    /// <returns>The first property declared for each constructor argument name.</returns>
    private static Dictionary<string, PropertyInfo> ConstructorProperties(XamlType type)
    {
        Dictionary<string, PropertyInfo> properties = [with(comparer: StringComparer.Ordinal)];
        foreach (var property in RPF.XamlSchemaMemberRegistry.GetProperties(type.UnderlyingType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            var argument = property.GetCustomAttribute<ConstructorArgumentAttribute>();
            if (argument is not null)
            {
                _ = properties.TryAdd(argument.ArgumentName, property);
            }
        }

        return properties;
    }

    /// <summary>Finds the first public constructor described completely by argument properties.</summary>
    /// <param name="type">The schema type.</param>
    /// <param name="properties">The available argument properties.</param>
    /// <returns>The matching constructor, or null.</returns>
    private static ConstructorInfo FindArgumentConstructor(XamlType type, Dictionary<string, PropertyInfo> properties)
    {
        foreach (var constructor in RPF.XamlSchemaMemberRegistry.GetPublicConstructors(type.UnderlyingType))
        {
            if (MatchesArguments(constructor, properties))
            {
                return constructor;
            }
        }

        return null;
    }

    /// <summary>Checks whether every constructor parameter has a matching argument property.</summary>
    /// <param name="constructor">The constructor to check.</param>
    /// <param name="properties">The available argument properties.</param>
    /// <returns>Whether the constructor can be described.</returns>
    private static bool MatchesArguments(ConstructorInfo constructor, Dictionary<string, PropertyInfo> properties)
    {
        foreach (var parameter in constructor.GetParameters())
        {
            if (!properties.TryGetValue(parameter.Name, out var property) || property.PropertyType != parameter.ParameterType)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Queries the serialization callback after default-value suppression.</summary>
    /// <param name="instance">The owning object.</param>
    /// <param name="member">The schema member.</param>
    /// <returns>Whether the member should be serialized.</returns>
    private static bool ShouldSerialize(object instance, XamlMember member)
    {
        try
        {
            return member.Invoker.ShouldSerializeValue(instance) != ShouldSerializeResult.False;
        }
        catch (Exception)
        {
            throw new XamlObjectReaderException($"ShouldSerialize check failed for member '{member}'.");
        }
    }

    /// <summary>Reads one member and wraps a user getter failure.</summary>
    /// <param name="instance">The owning instance.</param>
    /// <param name="member">The schema member.</param>
    /// <returns>The value returned by the member's invoker.</returns>
    private static object GetMemberValue(object instance, XamlMember member)
    {
        try
        {
            return member.Invoker.GetValue(instance);
        }
        catch (Exception exception)
        {
            throw new XamlObjectReaderException($"Get property '{member}' threw an exception.", Unwrap(exception));
        }
    }

    /// <summary>Reads an ordinary member once, including a value already used for a reference name.</summary>
    /// <param name="record">The owning object's observation record.</param>
    /// <param name="instance">The object passed to the invoker.</param>
    /// <param name="member">The schema member.</param>
    /// <returns>The cached or newly observed member value.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1115",
        Justification = "An application invoker can reenter naming services and resize the value dictionary; a CollectionsMarshal reference cannot survive that callback.")]
    private static object ReadMember(ObjectRecord record, object instance, XamlMember member)
    {
        if (!record.Values.TryGetValue(member, out var value))
        {
            value = GetMemberValue(instance, member);
            record.Values.Add(member, value);
        }

        return value;
    }

    /// <summary>Obtains a collection enumerator with the object-reader exception contract.</summary>
    /// <param name="instance">The collection instance.</param>
    /// <param name="type">The collection schema type.</param>
    /// <returns>The collection enumerator, owned by its application collection.</returns>
    private static IEnumerator GetEnumerator(object instance, XamlType type)
    {
        try
        {
            return type.Invoker.GetItems(instance);
        }
        catch (Exception exception)
        {
            throw EnumerationError(type, exception);
        }
    }

    /// <summary>Advances an application enumerator and reads its current value once.</summary>
    /// <param name="enumerator">The application enumerator.</param>
    /// <param name="type">The collection schema type.</param>
    /// <param name="value">The next item, or null at the end.</param>
    /// <returns>Whether another item was obtained.</returns>
    private static bool GetNext(IEnumerator enumerator, XamlType type, out object value)
    {
        try
        {
            if (enumerator.MoveNext())
            {
                value = enumerator.Current;
                return true;
            }
        }
        catch (Exception exception)
        {
            throw EnumerationError(type, exception);
        }

        value = null;
        return false;
    }

    /// <summary>Wraps a collection callback failure.</summary>
    /// <param name="type">The collection schema type.</param>
    /// <param name="exception">The callback exception.</param>
    /// <returns>The public object-reader error.</returns>
    private static XamlObjectReaderException EnumerationError(XamlType type, Exception exception) =>
        new($"Retrieving items in collection or dictionary of type '{type}' threw an exception.", Unwrap(exception));

    /// <summary>Removes the reflection wrapper from an application callback failure.</summary>
    /// <param name="exception">The observed exception.</param>
    /// <returns>The original callback exception when reflection wrapped it.</returns>
    private static Exception Unwrap(Exception exception) => exception is TargetInvocationException { InnerException: not null } invocation ? invocation.InnerException : exception;

    /// <summary>Writes one fully observed object and its ordered members.</summary>
    /// <param name="record">The object record.</param>
    /// <param name="nodes">The destination stream.</param>
    private static void WriteObject(ObjectRecord record, List<XamlObjectNode> nodes)
    {
        nodes.Add(record.IsGetObject ? new(XamlNodeType.GetObject) : new(XamlNodeType.StartObject, record.Type, record.Instance));
        var contentProperty = record.MemberType.ContentProperty;
        foreach (var member in OrderedMembers(record, contentProperty))
        {
            nodes.Add(new(XamlNodeType.StartMember, member.Member));
            WriteMemberContent(member.Content, nodes);
            nodes.Add(new(XamlNodeType.EndMember));
        }

        nodes.Add(new(XamlNodeType.EndObject));
    }

    /// <summary>Writes the observed scalar, object, or argument content of one member.</summary>
    /// <param name="content">The observed content.</param>
    /// <param name="nodes">The destination stream.</param>
    private static void WriteMemberContent(object content, List<XamlObjectNode> nodes)
    {
        if (content is ObjectRecord child)
        {
            WriteObject(child, nodes);
            return;
        }

        if (content is List<ObjectRecord> items)
        {
            foreach (var item in items)
            {
                WriteObject(item, nodes);
            }

            return;
        }

        if (content is List<object> positional)
        {
            WritePositional(positional, nodes);
            return;
        }

        nodes.Add(new(XamlNodeType.Value, content));
    }

    /// <summary>Writes each positional argument using its observed scalar or object form.</summary>
    /// <param name="arguments">The observed positional arguments.</param>
    /// <param name="nodes">The destination stream.</param>
    private static void WritePositional(List<object> arguments, List<XamlObjectNode> nodes)
    {
        foreach (var argument in arguments)
        {
            nodes.Add(new(XamlNodeType.Value, argument));
        }
    }

    /// <summary>Orders member groups and defers dependent assignments until their prerequisites.</summary>
    /// <param name="record">The object whose members are ordered.</param>
    /// <param name="contentProperty">The declared content property.</param>
    /// <returns>The dependency-compatible member order.</returns>
    private static IEnumerable<MemberRecord> OrderedMembers(ObjectRecord record, XamlMember contentProperty)
    {
        var pending = SortMembers(record.Members, contentProperty);
        while (pending.Count != 0)
        {
            var index = pending.FindIndex(member => !HasPendingDependency(member, pending));
            if (index < 0)
            {
                index = pending.Count - 1;
            }

            var next = pending[index];
            pending.RemoveAt(index);
            yield return next;
        }
    }

    /// <summary>Sorts observed members stably by group, content status, directive status, and name.</summary>
    /// <param name="members">The observed members.</param>
    /// <param name="contentProperty">The declared content property.</param>
    /// <returns>The stable sorted member list.</returns>
    private static List<MemberRecord> SortMembers(List<MemberRecord> members, XamlMember contentProperty)
    {
        var sorted = new List<MemberRecord>(members.Count);
        foreach (var member in members)
        {
            var index = sorted.FindIndex(candidate => CompareMembers(candidate, member, contentProperty) > 0);
            sorted.Insert(index < 0 ? sorted.Count : index, member);
        }

        return sorted;
    }

    /// <summary>Compares two members using the observed serialization ordering rules.</summary>
    /// <param name="left">The first member.</param>
    /// <param name="right">The second member.</param>
    /// <param name="contentProperty">The declared content property.</param>
    /// <returns>The relative serialization order.</returns>
    private static int CompareMembers(MemberRecord left, MemberRecord right, XamlMember contentProperty)
    {
        var order = left.Order.CompareTo(right.Order);
        if (order != 0)
        {
            return order;
        }

        order = (left.Member == contentProperty).CompareTo(right.Member == contentProperty);
        if (order != 0)
        {
            return order;
        }

        order = right.Member.IsDirective.CompareTo(left.Member.IsDirective);
        return order != 0 ? order : StringComparer.Ordinal.Compare(left.Member.Name, right.Member.Name);
    }

    /// <summary>Checks whether a member still has an un-emitted dependency.</summary>
    /// <param name="member">The member being considered.</param>
    /// <param name="pending">The members remaining to be emitted.</param>
    /// <returns>Whether a prerequisite remains.</returns>
    private static bool HasPendingDependency(MemberRecord member, List<MemberRecord> pending)
    {
        foreach (var dependency in member.Member.DependsOn)
        {
            if (pending.Exists(candidate => candidate.Member == dependency))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether the declared CLR collection exposes an item-adding contract.</summary>
    /// <param name="type">The property's declared collection schema type.</param>
    /// <returns>Whether the declaration supports collection content.</returns>
    private static bool CanPopulateCollection(XamlType type)
    {
        var clrType = type.UnderlyingType;
        if (clrType is null || typeof(IList).IsAssignableFrom(clrType) || typeof(IDictionary).IsAssignableFrom(clrType))
        {
            return true;
        }

        var arity = type.IsDictionary ? DictionaryAddArity : 1;
        return RPF.XamlCollectionMethodRegistry.HasAddMethod(clrType, arity);
    }

    /// <summary>Describes an object or emits an identity reference to a previous object.</summary>
    /// <param name="instance">The original object.</param>
    /// <param name="instanceConverter">A converter already selected for the root, or null.</param>
    /// <returns>The observed object record.</returns>
    private ObjectRecord ObserveObject(object instance, TypeConverter instanceConverter = null)
    {
        var reference = ObserveReference(instance);
        if (reference is not null)
        {
            return reference;
        }

        var record = CreateRecord(instance, out var source);
        if (ObserveSpecial(record))
        {
            return record;
        }

        RegisterIdentity(record);
        var type = record.Type;
        var converter = instanceConverter ?? type.TypeConverter?.ConverterInstance;
        if (TryConvert(record.Instance, converter, type.ValueSerializer?.ConverterInstance, out var converted))
        {
            return ObserveConversion(record, converted);
        }

        record.MemberType = _schema.GetXamlType(source.GetType());
        if (record.MemberType.ConstructionRequiresArguments && !ObserveArguments(record.Instance, record))
        {
            throw new XamlObjectReaderException($"Unable to serialize type '{type.UnderlyingType}'.  Verify that the type is public and either has a default constructor or an instance descriptor.");
        }

        RegisterType(type);
        if (!record.IsComplete)
        {
            ObserveRecordMembers(source, record);
        }

        return record;
    }

    /// <summary>Creates a reference record for a non-atomic object already observed.</summary>
    /// <param name="instance">The original CLR instance.</param>
    /// <returns>A reference record, or null for an independently serialized value.</returns>
    private ObjectRecord ObserveReference(object instance)
    {
        if (instance is null || !_objects.TryGetValue(instance, out var previous) || previous.IsAtomic)
        {
            return null;
        }

        var reference = new ObjectRecord(_schema.GetXamlType(typeof(Reference)), instance);
        reference.Members.Add(new(XamlLanguage.PositionalParameters, NameObject(previous)));
        RegisterType(reference.Type);
        return reference;
    }

    /// <summary>Selects the public markup form and its member source.</summary>
    /// <param name="instance">The original CLR instance.</param>
    /// <param name="source">The object whose members describe the markup form.</param>
    /// <returns>The object record with the original instance association.</returns>
    private ObjectRecord CreateRecord(object instance, out object source)
    {
        source = instance;
        if (instance is Type representedType)
        {
            instance = new TypeExtension(representedType);
        }
        else if (instance is Array array)
        {
            source = new ArrayExtension(array);
        }

        var type = _schema.GetXamlType(source is ArrayExtension ? typeof(ArrayExtension) : instance?.GetType() ?? typeof(NullExtension));
        return new(type, instance);
    }

    /// <summary>Observes the null and CLR-type forms that have no ordinary member traversal.</summary>
    /// <param name="record">The selected markup record.</param>
    /// <returns>Whether the record is complete.</returns>
    private bool ObserveSpecial(ObjectRecord record)
    {
        if (record.Instance is null)
        {
            RegisterType(record.Type);
            return true;
        }

        if (record.Instance is not TypeExtension extension || extension.Type is null)
        {
            return false;
        }

        RegisterType(record.Type);
        record.Members.Add(new(XamlLanguage.PositionalParameters, TypeName(extension.Type)));
        return true;
    }

    /// <summary>Validates visibility and registers an object before application callbacks run.</summary>
    /// <param name="record">The object being observed.</param>
    private void RegisterIdentity(ObjectRecord record)
    {
        var type = record.Type;
        if (!type.IsPublic && type.UnderlyingType?.Assembly != _localAssembly && !IsWrittenAsMarkup(record))
        {
            throw new XamlObjectReaderException($"Type '{type.UnderlyingType}' not visible. If the type is local, please set the LocalAssembly field in XamlReaderSettings.");
        }

        _objects[record.Instance] = record;
        if (!_names.TryGetValue(record.Instance, out var existingName))
        {
            return;
        }

        var alias = record.Type.GetAliasedProperty(XamlLanguage.Name);
        var actualName = alias is null ? null : ReadMember(record, record.Instance, alias) as string;
        if (!string.IsNullOrEmpty(actualName))
        {
            record.Name = actualName;
            return;
        }

        record.Name = existingName;
        record.Members.Add(new(XamlLanguage.Name, existingName));
        _ = FindPrefix(XamlLanguage.Xaml2006Namespace);
    }

    /// <summary>Determines whether a markup extension stands for an object, so that its own type never appears in the XAML.</summary>
    /// <param name="record">The object being observed.</param>
    /// <returns>Whether the converter of the object's type writes a markup extension.</returns>
    private bool IsWrittenAsMarkup(ObjectRecord record) =>
        record.Type.TypeConverter?.ConverterInstance is { } converter && CanConvert(converter, record.Instance, typeof(MarkupExtension), false);

    /// <summary>Observes the result of a schema converter or serializer.</summary>
    /// <param name="record">The original record.</param>
    /// <param name="converted">The converted scalar or markup extension.</param>
    /// <returns>The complete converted record.</returns>
    private ObjectRecord ObserveConversion(ObjectRecord record, object converted)
    {
        if (converted is MarkupExtension markup)
        {
            if (ReferenceEquals(record.Instance, _rootInstance))
            {
                _ = _prefixes.Remove(record.Type.PreferredXamlNamespace);
                var markupNamespace = _schema.GetXamlType(markup.GetType()).PreferredXamlNamespace;
                if (markupNamespace != XamlLanguage.Xaml2006Namespace)
                {
                    _prefixes[markupNamespace] = string.Empty;
                }
            }

            return ObserveObject(markup);
        }

        RegisterType(record.Type);
        record.Members.Add(new(XamlLanguage.Initialization, converted));
        record.IsAtomic = true;
        return record;
    }

    /// <summary>Observes attached, ordinary, and collection members of a record.</summary>
    /// <param name="source">The member source.</param>
    /// <param name="record">The destination record.</param>
    private void ObserveRecordMembers(object source, ObjectRecord record)
    {
        var type = record.MemberType;
        ObserveAttached(record.Instance, record);
        ObserveMembers(source, record);
        if (!type.IsCollection && !type.IsDictionary)
        {
            return;
        }

        ObserveItems(source, type, record);
    }

    /// <summary>Observes readable ordinary members through their schema invokers.</summary>
    /// <param name="instance">The object whose members are read.</param>
    /// <param name="record">The destination object record.</param>
    private void ObserveMembers(object instance, ObjectRecord record)
    {
        foreach (var member in MembersForInstance(instance, record.MemberType))
        {
            if (!CanObserveMember(instance, record, member) || !TryReadMember(instance, record, member, out var value))
            {
                continue;
            }

            if (member.IsReadOnly)
            {
                ObserveReadOnly(value, record, member);
            }
            else
            {
                record.Members.Add(ObserveMemberValue(member, value));
            }
        }
    }

    /// <summary>Includes protected root declarations omitted by the ordinary schema member list.</summary>
    /// <param name="instance">The member source.</param>
    /// <param name="type">The schema type.</param>
    /// <returns>The declarations visible to this object reader.</returns>
    private List<XamlMember> MembersForInstance(object instance, XamlType type)
    {
        var members = DeclarationMembers(type);
        if (!_allowProtectedMembersOnRoot || !ReferenceEquals(instance, _rootInstance))
        {
            return members;
        }

        foreach (var property in RPF.XamlSchemaMemberRegistry.GetProperties(type.UnderlyingType, BindingFlags.Instance | BindingFlags.NonPublic))
        {
            if (property.GetMethod?.IsFamilyAndAssembly == true && !members.Exists(member => member.Name == property.Name))
            {
                members.Add(_schema.GetProperty(property));
            }
        }

        return members;
    }

    /// <summary>Checks whether an ordinary member participates in serialization.</summary>
    /// <param name="instance">The owning instance.</param>
    /// <param name="record">The destination record.</param>
    /// <param name="member">The schema member.</param>
    /// <returns>Whether the member can be observed.</returns>
    private bool CanObserveMember(object instance, ObjectRecord record, XamlMember member)
    {
        if (record.ConstructorMembers.Contains(member.Name) || member.IsEvent || member.SerializationVisibility == DesignerSerializationVisibility.Hidden)
        {
            return false;
        }

        if (!IsAccessible(member, instance, false))
        {
            return false;
        }

        return member.IsReadOnly
            ? !_requireExplicitContentVisibility || member.SerializationVisibility == DesignerSerializationVisibility.Content
            : IsAccessible(member, instance, true);
    }

    /// <summary>Observes the items of a readable collection without writing its property.</summary>
    /// <param name="value">The collection value.</param>
    /// <param name="record">The owning record.</param>
    /// <param name="member">The read-only member.</param>
    private void ObserveReadOnly(object value, ObjectRecord record, XamlMember member)
    {
        if (value is null || (!member.Type.IsCollection && !member.Type.IsDictionary))
        {
            return;
        }

        if (!CanPopulateCollection(member.Type))
        {
            return;
        }

        var content = new ObjectRecord(member.Type, null) { IsGetObject = true };
        ObserveItems(value, member.Type, content);
        if (content.Members.Count == 0)
        {
            return;
        }

        record.Members.Add(new(member, content));
    }

    /// <summary>Observes the constructor arguments required to recreate an immutable object.</summary>
    /// <param name="instance">The original instance.</param>
    /// <param name="record">The destination record.</param>
    /// <returns>Whether public constructor arguments were found.</returns>
    private bool ObserveArguments(object instance, ObjectRecord record)
    {
        if (!TryReadDescriptorArguments(instance, record, out var arguments))
        {
            var properties = ConstructorProperties(record.MemberType);
            var constructor = FindArgumentConstructor(record.MemberType, properties);
            if (constructor is null)
            {
                if (properties.Count != 0)
                {
                    throw new XamlObjectReaderException($"Unable to find a suitable constructor for the specified constructor arguments on type '{record.Type.UnderlyingType}'.");
                }

                return false;
            }

            arguments = ReadConstructorArguments(instance, record, constructor, properties);
        }

        ObserveArgumentMember(record, arguments);
        return true;
    }

    /// <summary>Reads the arguments provided by a schema converter's instance descriptor.</summary>
    /// <param name="instance">The original object.</param>
    /// <param name="record">The destination record.</param>
    /// <param name="arguments">The descriptor arguments when a descriptor is supported.</param>
    /// <returns>Whether the converter supplies an instance descriptor.</returns>
    private bool TryReadDescriptorArguments(object instance, ObjectRecord record, out List<object> arguments)
    {
        arguments = null;
        var converter = record.MemberType.TypeConverter?.ConverterInstance;
        if (converter is null || !CanConvert(converter, instance, typeof(InstanceDescriptor), false))
        {
            return false;
        }

        var descriptor = (InstanceDescriptor)ConvertValue(converter, instance, typeof(InstanceDescriptor));
        record.IsComplete = descriptor.IsComplete;
        arguments = [];
        foreach (var argument in descriptor.Arguments)
        {
            arguments.Add(argument);
        }

        return true;
    }

    /// <summary>Reads constructor property values through shared schema member invokers.</summary>
    /// <param name="instance">The original object.</param>
    /// <param name="record">The destination record.</param>
    /// <param name="constructor">The selected constructor.</param>
    /// <param name="properties">The properties associated with argument names.</param>
    /// <returns>The ordered constructor argument values.</returns>
    private List<object> ReadConstructorArguments(object instance, ObjectRecord record, ConstructorInfo constructor, Dictionary<string, PropertyInfo> properties)
    {
        var arguments = new List<object>();
        foreach (var parameter in constructor.GetParameters())
        {
            var property = properties[parameter.Name];
            var member = record.MemberType.GetMember(property.Name) ?? _schema.GetProperty(property);
            arguments.Add(GetMemberValue(instance, member));
            _ = record.ConstructorMembers.Add(member.Name);
        }

        return arguments;
    }

    /// <summary>Emits positional markup arguments or object-valued construction arguments.</summary>
    /// <param name="record">The destination record.</param>
    /// <param name="arguments">The observed argument values.</param>
    private void ObserveArgumentMember(ObjectRecord record, List<object> arguments)
    {
        if (record.MemberType.IsMarkupExtension)
        {
            var positional = new List<object>();
            foreach (var argument in arguments)
            {
                positional.Add(ObservePositionalArgument(argument));
            }

            if (!positional.Exists(static argument => argument is ObjectRecord))
            {
                record.Members.Add(new(XamlLanguage.PositionalParameters, positional));
                return;
            }

            ObserveObjectArguments(record, arguments, positional);
            return;
        }

        ObserveObjectArguments(record, arguments, null);
    }

    /// <summary>Writes object-valued constructor arguments, reusing already observed object forms.</summary>
    /// <param name="record">The destination record.</param>
    /// <param name="arguments">The original argument values.</param>
    /// <param name="observed">Previously observed positional forms, or null.</param>
    private void ObserveObjectArguments(ObjectRecord record, List<object> arguments, List<object> observed)
    {
        var objects = new List<ObjectRecord>(arguments.Count);
        for (var index = 0; index < arguments.Count; index++)
        {
            objects.Add(observed?[index] is ObjectRecord item ? item : ObserveObject(arguments[index]));
        }

        record.Members.Add(new(XamlLanguage.Arguments, objects));
        _ = FindPrefix(XamlLanguage.Xaml2006Namespace);
    }

    /// <summary>Chooses the string or object form for one positional argument.</summary>
    /// <param name="argument">The constructor argument.</param>
    /// <returns>The argument's serialized content.</returns>
    private object ObservePositionalArgument(object argument) =>
        argument is not null && TryConvert(argument, _schema.GetXamlType(argument.GetType()).TypeConverter?.ConverterInstance, null, out var text)
            ? text
            : ObserveObject(argument);

    /// <summary>Checks public, local-assembly, and protected-root member access.</summary>
    /// <param name="member">The schema member.</param>
    /// <param name="instance">The owning instance.</param>
    /// <param name="write">Whether setter access is required.</param>
    /// <returns>Whether the member can be used by this reader.</returns>
    private bool IsAccessible(XamlMember member, object instance, bool write)
    {
        if (write ? member.IsWritePublic : member.IsReadPublic)
        {
            return true;
        }

        var method = write ? member.Invoker.UnderlyingSetter : member.Invoker.UnderlyingGetter;
        return method is not null && (IsLocalAccessible(method) || IsProtectedAccessible(instance, method));
    }

    /// <summary>Checks access to a method granted by the configured local assembly.</summary>
    /// <param name="method">The member accessor.</param>
    /// <returns>Whether local assembly access is sufficient.</returns>
    private bool IsLocalAccessible(MethodInfo method) => method.DeclaringType.Assembly == _localAssembly &&
        (method.IsPublic || method.IsAssembly || method.IsFamilyOrAssembly);

    /// <summary>Checks the optional protected access granted only on the root.</summary>
    /// <param name="instance">The owning object.</param>
    /// <param name="method">The member accessor.</param>
    /// <returns>Whether root access is sufficient.</returns>
    private bool IsProtectedAccessible(object instance, MethodInfo method) =>
        _allowProtectedMembersOnRoot && ReferenceEquals(instance, _rootInstance) &&
        (method.IsFamily || method.IsFamilyOrAssembly || method.IsFamilyAndAssembly);

    /// <summary>Observes attached values from a single property-store copy.</summary>
    /// <param name="instance">The owning object.</param>
    /// <param name="record">The destination record.</param>
    private void ObserveAttached(object instance, ObjectRecord record)
    {
        var count = AttachablePropertyServices.GetAttachedPropertyCount(instance);
        if (count == 0)
        {
            return;
        }

        var attached = new KeyValuePair<AttachableMemberIdentifier, object>[count];
        AttachablePropertyServices.CopyPropertiesTo(instance, attached, 0);
        foreach (var property in attached)
        {
            var owner = _schema.GetXamlType(property.Key.DeclaringType);
            var member = owner.GetAttachableMember(property.Key.MemberName)
                ?? throw new XamlObjectReaderException($"Unable to find an attachable property named '{owner.UnderlyingType.Namespace}.{owner.Name}' on type '{property.Key.MemberName}'.");

            if (member.SerializationVisibility != DesignerSerializationVisibility.Hidden)
            {
                RegisterType(owner);
                record.Members.Add(ObserveMemberValue(member, property.Value));
            }
        }
    }

    /// <summary>Chooses a scalar member value or a nested object record.</summary>
    /// <param name="member">The member being serialized.</param>
    /// <param name="value">The already observed value.</param>
    /// <returns>The member's complete content.</returns>
    private MemberRecord ObserveMemberValue(XamlMember member, object value)
    {
        if (value is not null && TryConvertMember(member, value, out var text))
        {
            return new(member, text is MarkupExtension markup ? ObserveObject(markup) : text);
        }

        return new(member, value is string textValue ? textValue : ObserveObject(value));
    }

    /// <summary>Uses member conversion metadata and the runtime value's serializer fallback.</summary>
    /// <param name="member">The member being serialized.</param>
    /// <param name="value">The already observed member value.</param>
    /// <param name="text">The scalar or markup conversion result.</param>
    /// <returns>Whether the member supports conversion.</returns>
    private bool TryConvertMember(XamlMember member, object value, out object text)
    {
        var converter = member.TypeConverter?.ConverterInstance;
        var serializer = member.ValueSerializer?.ConverterInstance;
        if (serializer is null && value is not string)
        {
            serializer = _schema.GetXamlType(value.GetType()).ValueSerializer?.ConverterInstance;
        }

        return TryConvert(value, converter, serializer, out text);
    }

    /// <summary>Observes collection items and dictionary entries without changing the collection.</summary>
    /// <param name="instance">The collection instance.</param>
    /// <param name="type">Its declared collection type.</param>
    /// <param name="record">The destination object record.</param>
    private void ObserveItems(object instance, XamlType type, ObjectRecord record)
    {
        var items = new List<ObjectRecord>();
        var enumerator = GetEnumerator(instance, type);
        while (GetNext(enumerator, type, out var value))
        {
            items.Add(type.IsDictionary ? ObserveDictionaryItem(value, type) : ObserveObject(value));
        }

        if (items.Count == 0)
        {
            return;
        }

        record.Members.Add(new(XamlLanguage.Items, items));
    }

    /// <summary>Observes one dictionary item and its explicit or aliased key.</summary>
    /// <param name="entry">The entry returned by the application's enumerator.</param>
    /// <param name="type">The dictionary schema type.</param>
    /// <returns>The value object with its key member.</returns>
    private ObjectRecord ObserveDictionaryItem(object entry, XamlType type)
    {
        ReadDictionaryEntry(entry, out var key, out var value);
        var item = ObserveObject(value);
        var keyAlias = item.Type.GetAliasedProperty(XamlLanguage.Key);
        if (keyAlias is not null && Equals(GetMemberValue(value, keyAlias), key))
        {
            return item;
        }

        item.Members.Add(ObserveDictionaryKey(key, type.KeyType));
        _ = FindPrefix(XamlLanguage.Xaml2006Namespace);
        return item;
    }

    /// <summary>Reads a non-generic or method-based dictionary entry.</summary>
    /// <param name="entry">The enumerator's entry value.</param>
    /// <param name="key">The entry key.</param>
    /// <param name="value">The entry value.</param>
    private void ReadDictionaryEntry(object entry, out object key, out object value)
    {
        if (entry is DictionaryEntry pair)
        {
            key = pair.Key;
            value = pair.Value;
            return;
        }

        var entryType = _schema.GetXamlType(entry.GetType());
        key = GetMemberValue(entry, entryType.GetMember("Key") ?? _schema.GetProperty(RPF.XamlDictionaryEntryRegistry.GetProperty(entryType.UnderlyingType, "Key")));
        value = GetMemberValue(entry, entryType.GetMember("Value") ?? _schema.GetProperty(RPF.XamlDictionaryEntryRegistry.GetProperty(entryType.UnderlyingType, "Value")));
    }

    /// <summary>Chooses the scalar or object form of a dictionary key.</summary>
    /// <param name="key">The original key.</param>
    /// <param name="type">The dictionary's declared key type.</param>
    /// <returns>The explicit key member record.</returns>
    private MemberRecord ObserveDictionaryKey(object key, XamlType type)
    {
        if (key is not null && TryConvert(key, type.TypeConverter?.ConverterInstance, type.ValueSerializer?.ConverterInstance, out var text))
        {
            return new(XamlLanguage.Key, text is MarkupExtension markup ? ObserveObject(markup) : text);
        }

        return new(XamlLanguage.Key, ObserveObject(key));
    }

    /// <summary>Converts through the public schema converter contract.</summary>
    /// <param name="value">The object to convert.</param>
    /// <param name="converter">The schema-selected converter.</param>
    /// <param name="serializer">The schema-selected value serializer.</param>
    /// <param name="text">The converted string.</param>
    /// <returns>Whether a reversible string conversion is supported.</returns>
    private bool TryConvert(object value, TypeConverter converter, ValueSerializer serializer, out object text)
    {
        var previous = _context.CurrentInstance;
        _context.CurrentInstance = value;
        try
        {
            if (converter is not null)
            {
                try
                {
                    if (serializer?.CanConvertToString(value, _context) == true)
                    {
                        text = serializer.ConvertToString(value, _context);
                        return true;
                    }

                    if (CanConvert(converter, value, typeof(MarkupExtension), false))
                    {
                        text = ConvertValue(converter, value, typeof(MarkupExtension));
                        return true;
                    }

                    if (CanConvert(converter, value, typeof(string), true) && CanConvert(converter, value, typeof(string), false))
                    {
                        text = (string)ConvertValue(converter, value, typeof(string));
                        return true;
                    }
                }
                catch (Exception exception) when (exception is not XamlObjectReaderException)
                {
                    throw new XamlObjectReaderException($"Failed to convert '{value.GetType()}' to type 'System.String'.", Unwrap(exception));
                }
            }
        }
        finally
        {
            _context.CurrentInstance = previous;
        }

        text = null;
        return false;
    }

    /// <summary>Queries converter support with the current instance and canonical error wrapping.</summary>
    /// <param name="converter">The schema converter.</param>
    /// <param name="value">The current instance.</param>
    /// <param name="type">The source or destination type.</param>
    /// <param name="from">Whether conversion from the type is being queried.</param>
    /// <returns>Whether the converter supports the requested conversion.</returns>
    private bool CanConvert(TypeConverter converter, object value, Type type, bool from)
    {
        var previous = _context.CurrentInstance;
        _context.CurrentInstance = value;
        try
        {
            return from ? converter.CanConvertFrom(_context, type) : converter.CanConvertTo(_context, type);
        }
        catch (Exception exception)
        {
            var direction = from ? "from" : "to";
            const string explanation = "This generally indicates an incorrectly implemented TypeConverter.";
            var message = $"Failed to check convertibility {direction} type '{type}' using '{converter.GetType()}'. {explanation}";
            throw new XamlObjectReaderException(message, Unwrap(exception));
        }
        finally
        {
            _context.CurrentInstance = previous;
        }
    }

    /// <summary>Converts one value with the current instance and canonical error wrapping.</summary>
    /// <param name="converter">The schema converter.</param>
    /// <param name="value">The instance being converted.</param>
    /// <param name="destination">The requested result type.</param>
    /// <returns>The converter's result.</returns>
    private object ConvertValue(TypeConverter converter, object value, Type destination)
    {
        var previous = _context.CurrentInstance;
        _context.CurrentInstance = value;
        try
        {
            return converter.ConvertTo(_context, CultureInfo.InvariantCulture, value, destination);
        }
        catch (Exception exception)
        {
            throw new XamlObjectReaderException($"Failed to convert '{value.GetType()}' to type '{destination}'.", Unwrap(exception));
        }
        finally
        {
            _context.CurrentInstance = previous;
        }
    }

    /// <summary>Allocates a name for an object referenced more than once.</summary>
    /// <param name="record">The original object record.</param>
    /// <returns>The name used by reference records.</returns>
    private string NameObject(ObjectRecord record)
    {
        if (record.Name is null)
        {
            var alias = record.Type.GetAliasedProperty(XamlLanguage.Name);
            var existing = alias is null ? null : ReadMember(record, record.Instance, alias) as string;
            if (!string.IsNullOrEmpty(existing))
            {
                record.Name = existing;
                return existing;
            }

            record.Name = AllocateName(record.Instance);
            if (alias is not null)
            {
                _ = record.Members.RemoveAll(member => member.Member == alias);
            }

            record.Members.Add(new(XamlLanguage.Name, record.Name));
            _ = FindPrefix(XamlLanguage.Xaml2006Namespace);
        }

        return record.Name;
    }

    /// <summary>Allocates a stable converter-requested name by reference identity.</summary>
    /// <param name="value">The object requiring a name.</param>
    /// <returns>The existing or newly allocated name.</returns>
    private string AllocateName(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        ref var name = ref CollectionsMarshal.GetValueRefOrAddDefault(_names, value, out var exists);
        if (!exists)
        {
            name = $"__ReferenceID{_nextName.ToString(CultureInfo.InvariantCulture)}";
            _nextName++;
        }

        return name;
    }

    /// <summary>Resolves a converter's name request from current CLR metadata before allocating a name.</summary>
    /// <param name="value">The requested instance.</param>
    /// <returns>The current runtime name, including an empty name, or an allocated reference name.</returns>
    private string GetServiceName(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var alias = _schema.GetXamlType(value.GetType()).GetAliasedProperty(XamlLanguage.Name);
        if (alias is not null && GetMemberValue(value, alias) is string name)
        {
            return name;
        }

        return _objects.TryGetValue(value, out var record) ? NameObject(record) : AllocateName(value);
    }

    /// <summary>Registers the namespace and type arguments of a serialized object.</summary>
    /// <param name="type">The type written to the stream.</param>
    private void RegisterType(XamlType type)
    {
        _ = FindPrefix(type.PreferredXamlNamespace);
        if (type.TypeArguments is null)
        {
            return;
        }

        foreach (var argument in type.TypeArguments)
        {
            RegisterType(argument);
        }
    }

    /// <summary>Formats a CLR type through schema and namespace services.</summary>
    /// <param name="type">The CLR type.</param>
    /// <returns>The qualified XAML type name.</returns>
    private string TypeName(Type type) => new XamlTypeName(_schema.GetXamlType(type)).ToString(_context);

    /// <summary>Allocates one deterministic, nonconflicting prefix per namespace.</summary>
    /// <param name="xmlns">The namespace URI.</param>
    /// <returns>The namespace prefix.</returns>
    private string FindPrefix(string xmlns)
    {
        if (_prefixes.TryGetValue(xmlns, out var prefix))
        {
            return prefix;
        }

        var candidate = _schema.GetPreferredPrefix(xmlns);
        prefix = candidate;
        for (var suffix = 1; _prefixes.ContainsValue(prefix); suffix++)
        {
            prefix = candidate + suffix.ToString(CultureInfo.InvariantCulture);
        }

        _prefixes.Add(xmlns, prefix);
        return prefix;
    }

    /// <summary>Retains an observed object separately from all references to it.</summary>
    /// <param name="type">The object's schema type.</param>
    /// <param name="instance">The original CLR instance.</param>
    private sealed class ObjectRecord(XamlType type, object instance)
    {
        /// <summary>Gets the schema type.</summary>
        internal XamlType Type { get; } = type;

        /// <summary>Gets or sets the schema descriptor selected independently for construction and member discovery.</summary>
        internal XamlType MemberType { get; set; } = type;

        /// <summary>Gets the original CLR instance.</summary>
        internal object Instance { get; } = instance;

        /// <summary>Gets the observed members.</summary>
        internal List<MemberRecord> Members { get; } = [];

        /// <summary>Gets names of ordinary properties already supplied as constructor arguments.</summary>
        internal HashSet<string> ConstructorMembers { get; } = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Gets member values already observed through the schema invoker.</summary>
        internal Dictionary<XamlMember, object> Values { get; } = [];

        /// <summary>Gets or sets the assigned reference name.</summary>
        internal string Name { get; set; }

        /// <summary>Gets or sets a value indicating whether this is read-only collection content.</summary>
        internal bool IsGetObject { get; set; }

        /// <summary>Gets or sets a value indicating whether this object is serialized as an independent scalar.</summary>
        internal bool IsAtomic { get; set; }

        /// <summary>Gets or sets a value indicating whether constructor data describes the complete object.</summary>
        internal bool IsComplete { get; set; }
    }

    /// <summary>Retains a member's scalar value, child object, or collection items.</summary>
    /// <param name="member">The public schema member.</param>
    /// <param name="content">The observed member content.</param>
    private sealed class MemberRecord(XamlMember member, object content)
    {
        /// <summary>The ordering group for scalar members.</summary>
        private const int ScalarOrder = 1;

        /// <summary>The ordering group for ordinary nested objects.</summary>
        private const int ObjectOrder = 2;

        /// <summary>The ordering group for read-only collection content.</summary>
        private const int ReadOnlyContentOrder = 3;

        /// <summary>The final ordering group for collection items.</summary>
        private const int ItemsOrder = 4;

        /// <summary>Gets the public schema member.</summary>
        internal XamlMember Member { get; } = member;

        /// <summary>Gets the observed content.</summary>
        internal object Content { get; } = content;

        /// <summary>Gets the markup, scalar, ordinary-object, or collection ordering group.</summary>
        internal int Order
        {
            get
            {
                if (Member == XamlLanguage.Arguments)
                {
                    return ObjectOrder;
                }

                return Member == XamlLanguage.PositionalParameters ? ScalarOrder : Content switch
                {
                    ObjectRecord { Type.IsMarkupExtension: true } => 0,
                    ObjectRecord { IsGetObject: true } => ReadOnlyContentOrder,
                    ObjectRecord => ObjectOrder,
                    List<ObjectRecord> => ItemsOrder,
                    _ => ScalarOrder,
                };
            }
        }
    }

    /// <summary>Supplies the public converter services for the current value.</summary>
    /// <param name="graph">The graph being observed.</param>
    private sealed class ConversionContext(XamlObjectGraph graph) : IValueSerializerContext, IXamlSchemaContextProvider, INamespacePrefixLookup, IXamlNameProvider
    {
        /// <inheritdoc/>
        public IContainer Container => null;

        /// <inheritdoc/>
        public object Instance => CurrentInstance;

        /// <inheritdoc/>
        public PropertyDescriptor PropertyDescriptor => null;

        /// <inheritdoc/>
        public XamlSchemaContext SchemaContext => graph._schema;

        /// <summary>Gets or sets the current converter instance argument.</summary>
        internal object CurrentInstance { get; set; }

        /// <inheritdoc/>
        public object GetService(Type serviceType) =>
            serviceType == typeof(IValueSerializerContext) || serviceType == typeof(ITypeDescriptorContext) ||
            serviceType == typeof(IXamlSchemaContextProvider) || serviceType == typeof(INamespacePrefixLookup) ||
            serviceType == typeof(IXamlNameProvider) ? this : null;

        /// <inheritdoc/>
        public string LookupPrefix(string ns) => graph.FindPrefix(ns);

        /// <inheritdoc/>
        public string GetName(object value) => graph.GetServiceName(value);

        /// <inheritdoc/>
        public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) =>
            (graph._schema.GetXamlType(descriptor.ComponentType).GetMember(descriptor.Name)?.ValueSerializer ??
             graph._schema.GetXamlType(descriptor.PropertyType).ValueSerializer)?.ConverterInstance ??
            ValueSerializer.GetSerializerFor(descriptor) ??
            Internal.ValueSerializerRuntime.GetConverterSerializer(graph._schema.GetXamlType(descriptor.PropertyType).TypeConverter?.ConverterInstance);

        /// <inheritdoc/>
        public ValueSerializer GetValueSerializerFor(Type type)
        {
            var xamlType = graph._schema.GetXamlType(type);
            return xamlType.ValueSerializer?.ConverterInstance ?? ValueSerializer.GetSerializerFor(type) ??
                Internal.ValueSerializerRuntime.GetConverterSerializer(xamlType.TypeConverter?.ConverterInstance);
        }

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => false;
    }
}
