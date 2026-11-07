// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Xaml;
using RPF;

namespace RPF.XamlDictionaryEntryReader.Tests;

/// <summary>Checks the dictionary-entry fallback in the actual XAML object reader.</summary>
[NotInParallel]
public sealed class DictionaryEntryReaderTests
{
    /// <summary>The feature switch controlling unrestricted reflection.</summary>
    private const string ReflectionSwitch = "RPF.XamlDictionaryEntryReflectionFallbackEnabled";

    /// <summary>The expected schema lookup and getter order.</summary>
    private static readonly string[] ExpectedEvents = ["lookup Key", "get Key", "lookup Value", "get Value"];

    /// <summary>The events observed before a value registration failure.</summary>
    private static readonly string[] ExpectedKeyOnly = ["get Key"];

    /// <summary>Captures the default before any test changes the switch.</summary>
    private static readonly bool DefaultReflection;

    /// <summary>Captures the default before any test changes the switch.</summary>
    static DictionaryEntryReaderTests() => DefaultReflection = XamlDictionaryEntryRegistry.ReflectionFallbackEnabled;

    /// <summary>Registered-only fallback still honors a schema-supplied key before looking up the value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaKeyPrecedesRegisteredValue()
    {
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            XamlDictionaryEntryRegistry.Register(typeof(Entry));
            var events = new List<string>();
            var values = new List<object>();
            var inKey = false;
            var observedKey = false;
            using var reader = new XamlObjectReader(new MethodMap(events), new EntrySchema(events));
            while (reader.Read())
            {
                if (reader.NodeType == XamlNodeType.StartMember && reader.Member == XamlLanguage.Key)
                {
                    inKey = true;
                }
                else if (reader.NodeType == XamlNodeType.EndMember)
                {
                    inKey = false;
                }

                if (reader.NodeType == XamlNodeType.Value)
                {
                    values.Add(reader.Value);
                    observedKey |= inKey && Equals(reader.Value, "key");
                }
            }

            await Assert.That(events).IsEquivalentTo(ExpectedEvents, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(observedKey).IsTrue();
            await Assert.That(values.Contains("42")).IsTrue();
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, true);
        }
    }

    /// <summary>Ordinary applications retain reflection for entries not explicitly registered.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultReflectionHandlesUnregisteredEntry()
    {
        await Assert.That(DefaultReflection).IsTrue();
        AppContext.SetSwitch(ReflectionSwitch, true);
        using var reader = new XamlObjectReader(new UnregisteredMap());
        var values = new List<object>();
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.Value)
            {
                values.Add(reader.Value);
            }
        }

        await Assert.That(values.Contains("other-key")).IsTrue();
    }

    /// <summary>Registered-only fallback reports an unregistered type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRegistrationIsReported()
    {
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(static () => new XamlObjectReader(new UnregisteredMap())).Throws<InvalidOperationException>();
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, true);
        }
    }

    /// <summary>A schema supplying both members does not require fallback registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaMembersDoNotRequireRegistration()
    {
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var reader = new XamlObjectReader(new UnregisteredMap(), new BothMemberSchema());
            var count = 0;
            while (reader.Read())
            {
                count++;
            }

            await Assert.That(count).IsGreaterThan(0);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, true);
        }
    }

    /// <summary>The key getter runs before a missing value-fallback registration is reported.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingValueRegistrationFollowsSchemaKey()
    {
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var events = new List<string>();
            await Assert.That(() => new XamlObjectReader(new UnregisteredMap(events), new BothMemberSchema(keyOnly: true))).Throws<InvalidOperationException>();
            await Assert.That(events).IsEquivalentTo(ExpectedKeyOnly, TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, true);
        }
    }

    /// <summary>Non-generic DictionaryEntry items do not need fallback metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionaryEntryNeedsNoRegistration()
    {
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var reader = new XamlObjectReader(new Hashtable { ["key"] = "value" });
            var count = 0;
            while (reader.Read())
            {
                count++;
            }

            await Assert.That(count).IsGreaterThan(0);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, true);
        }
    }

    /// <summary>A method-based dictionary supplies its own enumerator.</summary>
    public sealed class MethodMap : IEnumerable<Entry>
    {
        /// <summary>The observable entry events.</summary>
        private readonly List<string> _events;

        /// <summary>Initializes a new instance of the <see cref="MethodMap"/> class.</summary>
        public MethodMap()
            : this([])
        {
        }

        /// <summary>Initializes a new instance of the <see cref="MethodMap"/> class.</summary>
        /// <param name="events">The observable entry events.</param>
        public MethodMap(List<string> events) => _events = events;

        /// <summary>Provides the dictionary shape used by the schema.</summary>
        /// <param name="key">The key.</param>
        /// <param name="value">The value.</param>
        public void Add(string key, int value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public IEnumerator<Entry> GetEnumerator()
        {
            yield return new(_events);
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>An entry with read-only properties omitted by ordinary XAML member lookup.</summary>
    /// <param name="events">The observable entry events.</param>
    public sealed class Entry(List<string> events)
    {
        /// <summary>The test value.</summary>
        private const int TestValue = 42;

        /// <summary>Gets the key.</summary>
        public string Key
        {
            get
            {
                events.Add("get Key");
                return "key";
            }
        }

        /// <summary>Gets the value.</summary>
        public int Value
        {
            get
            {
                events.Add("get Value");
                return TestValue;
            }
        }
    }

    /// <summary>A map yielding entries that are deliberately not registered.</summary>
    public sealed class UnregisteredMap : IEnumerable<UnregisteredEntry>
    {
        /// <summary>The observable getter events.</summary>
        private readonly List<string> _events;

        /// <summary>Initializes a new instance of the <see cref="UnregisteredMap"/> class.</summary>
        public UnregisteredMap()
            : this([])
        {
        }

        /// <summary>Initializes a new instance of the <see cref="UnregisteredMap"/> class.</summary>
        /// <param name="events">The observable getter events.</param>
        public UnregisteredMap(List<string> events) => _events = events;

        /// <summary>Provides the dictionary shape used by the schema.</summary>
        /// <param name="key">The key.</param>
        /// <param name="value">The value.</param>
        public void Add(string key, int value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public IEnumerator<UnregisteredEntry> GetEnumerator()
        {
            yield return new(_events);
        }

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>An unregistered read-only entry.</summary>
    /// <param name="events">The observable getter events.</param>
    public sealed class UnregisteredEntry(List<string> events)
    {
        /// <summary>Gets the key.</summary>
        public string Key
        {
            get
            {
                events.Add("get Key");
                return "other-key";
            }
        }

        /// <summary>Gets the value.</summary>
        public int Value => 1;
    }

    /// <summary>Supplies both schema members for an otherwise unregistered entry.</summary>
    /// <param name="keyOnly">Whether only the key is supplied.</param>
    private sealed class BothMemberSchema(bool keyOnly = false) : XamlSchemaContext
    {
        /// <inheritdoc/>
        public override XamlType GetXamlType(Type type) => type == typeof(UnregisteredEntry) ? new BothMemberType(this, keyOnly) : base.GetXamlType(type);
    }

    /// <summary>Provides custom members independently of the fallback registry.</summary>
    /// <param name="schema">The owning schema.</param>
    /// <param name="keyOnly">Whether only the key is supplied.</param>
    private sealed class BothMemberType(XamlSchemaContext schema, bool keyOnly) : XamlType(typeof(UnregisteredEntry), schema)
    {
        /// <inheritdoc/>
        protected override XamlMember LookupMember(string name, bool skipReadOnlyCheck) =>
            name == "Key" || (!keyOnly && name == "Value") ? new XamlMember(typeof(UnregisteredEntry).GetProperty(name)!, SchemaContext) : null!;
    }

    /// <summary>Supplies a custom schema member for the key only.</summary>
    /// <param name="events">The lookup event sink.</param>
    private sealed class EntrySchema(List<string> events) : XamlSchemaContext
    {
        /// <inheritdoc/>
        public override XamlType GetXamlType(Type type) => type == typeof(Entry) ? new EntryType(this, events) : base.GetXamlType(type);
    }

    /// <summary>Returns the schema key and leaves the value to the fallback.</summary>
    /// <param name="schema">The owning schema.</param>
    /// <param name="events">The lookup event sink.</param>
    private sealed class EntryType(XamlSchemaContext schema, List<string> events) : XamlType(typeof(Entry), schema)
    {
        /// <inheritdoc/>
        protected override XamlMember LookupMember(string name, bool skipReadOnlyCheck)
        {
            events.Add($"lookup {name}");
            return name == "Key" ? new XamlMember(typeof(Entry).GetProperty(name)!, SchemaContext) : null!;
        }
    }
}
