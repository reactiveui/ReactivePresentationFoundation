# XAML object reader

`XamlObjectReader` reads an existing CLR object graph as a sequence of XAML nodes. It is useful when a caller needs to inspect or pass an object graph through a XAML node pipeline. Unlike `XamlXmlReader`, it does not parse markup text.

```csharp
using System.Xaml;

using var reader = new XamlObjectReader(existingObject);
while (reader.Read())
{
    switch (reader.NodeType)
    {
        case XamlNodeType.StartObject:
            Console.WriteLine(reader.Type);
            break;
        case XamlNodeType.StartMember:
            Console.WriteLine(reader.Member);
            break;
        case XamlNodeType.Value:
            Console.WriteLine(reader.Value);
            break;
    }
}
```

The constructors accept an object, an optional `XamlSchemaContext`, and optional `XamlObjectReaderSettings`. A null schema context is rejected. The reader uses the supplied schema context for type and member descriptors and returns that same context through `SchemaContext`. The settings snapshot affects graph description; see [object reader settings](xaml-object-reader-settings.md).

## Reading behavior

The reader describes the graph when it is constructed, then `Read()` advances through that fixed node sequence. The stream contains namespace declarations followed by object, member, value, and matching end nodes. `IsEof` becomes true after a read past the final node. `Close()` follows the inherited reader contract; it does not dispose the graph's objects or their collections. `Instance` is the existing CLR instance associated with a start-object record, and the active `Type`, `Member`, `Namespace`, and `Value` getters return data only for their corresponding node kinds.

The graph traversal reads schema-visible members through their `XamlMember` invokers. Default-valued members, members rejected by `ShouldSerializeValue`, hidden serialization members, events, inaccessible members, and members represented by constructor arguments can be omitted. Content and member ordering account for content properties, directives, and `DependsOn`. Read-only collection content is described through the declared collection contract and getter; collection enumeration can invoke application code. An enumerator acquired from the application's collection remains owned by that collection and is not disposed by the reader.

Repeated object identity is represented with reference markup where needed, while value-like atomic instances can be represented independently. Null, `Type`, and array values use their XAML markup forms. Type converters and value serializers can produce initialization values or markup extension nodes; their conversion callbacks run while the graph is being described. The reader records markup extension objects and their members, but does not call `ProvideValue` or otherwise evaluate a markup extension. Services exposed to converter and serializer callbacks describe the current graph context, including namespace, schema, name, and root-instance information where available.

Visibility follows the schema descriptor and reader settings. Nonpublic types are rejected unless they belong to `LocalAssembly`; protected members can be included for the root when `AllowProtectedMembersOnRoot` is enabled. `RequireExplicitContentVisibility` controls implicit read-only content. These settings affect the description and are not general access grants for arbitrary members.

Types that need constructor arguments are described with positional-parameter nodes when the public constructor can be matched to properties marked with `ConstructorArgumentAttribute`. The reader inspects the existing instance to find those argument values. It does not call application constructors to recreate graph objects. More generally, this reader does not construct the described application object graph: it observes existing instances, getters, serializers, converters, collection enumeration, and serialization callbacks. Those user callbacks may have their own side effects.

Failures in getters, serialization callbacks, converters, serializers, and collection enumeration are surfaced as `XamlObjectReaderException` according to the particular operation. The exception can carry an underlying callback exception. Since graph description happens in the constructor, a traversal failure can occur before the first call to `Read()`.

## Scope and validation

RPF's implementation is source-guided by Microsoft's public WPF `XamlObjectReader` source, with behavior checked against genuine public runtime calls. It does not inspect private Microsoft members or method bodies. The tested contract is scoped to the recorded cases; it does not claim complete WPF or native-platform parity.

[Parity and reproduction evidence](../validation/XamlObjectReaderParity/README.md) records the actual product DLL run and the separate genuine-runtime observations. The object reader settings contract is documented separately in [xaml-object-reader-settings.md](xaml-object-reader-settings.md).
