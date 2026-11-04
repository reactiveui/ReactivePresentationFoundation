// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Documents.Serialization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies serializer descriptor metadata, validation and identity semantics.</summary>
public sealed class SerializerDescriptorTests
{
    /// <summary>The default serializer name.</summary>
    private const string DefaultName = "Serializer";

    /// <summary>The default manufacturer name.</summary>
    private const string DefaultManufacturer = "Manufacturer";

    /// <summary>The default manufacturer website.</summary>
    private const string DefaultWebsite = "https://example.com/";

    /// <summary>The default serialized file extension.</summary>
    private const string DefaultExtension = ".document";

    /// <summary>The manufacturer website getter index.</summary>
    private const int WebsiteIndex = 2;

    /// <summary>The file extension getter index.</summary>
    private const int ExtensionIndex = 3;

    /// <summary>A null factory reports the WPF parameter name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullFactoryThrows()
    {
        var exception = await Assert.That(static () => SerializerDescriptor.CreateFromFactoryInstance(null!)).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("factoryInstance");
    }

    /// <summary>Null metadata stops validation at the first failing getter.</summary>
    /// <param name="nullIndex">The index of the getter returning null.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(WebsiteIndex)]
    [Arguments(ExtensionIndex)]
    public async Task NullMetadataValidatesInOrder(int nullIndex)
    {
        var factory = new RecordingFactory { NullIndex = nullIndex };
        var exception = await Assert.That(() => SerializerDescriptor.CreateFromFactoryInstance(factory)).Throws<ArgumentException>();
        await Assert.That(exception!.ParamName).IsNull();
        await Assert.That(string.Join(",", factory.Calls)).IsEqualTo(string.Join(",", Enumerable.Range(0, nullIndex + 1)));
    }

    /// <summary>Creation snapshots metadata after validating every getter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValidFactoryCapturesMetadataAndAssemblyIdentity()
    {
        var factory = new RecordingFactory();
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(factory);
        var factoryType = factory.GetType();
        await Assert.That(string.Join(",", factory.Calls)).IsEqualTo("0,1,2,3,0,1,2,3");
        await Assert.That(descriptor.DisplayName).IsEqualTo(DefaultName);
        await Assert.That(descriptor.ManufacturerName).IsEqualTo(DefaultManufacturer);
        await Assert.That(descriptor.ManufacturerWebsite).IsEqualTo(new(DefaultWebsite));
        await Assert.That(descriptor.DefaultFileExtension).IsEqualTo(DefaultExtension);
        await Assert.That(descriptor.AssemblyName).IsEqualTo(factoryType.Assembly.FullName);
        await Assert.That(descriptor.AssemblyPath).IsEqualTo(factoryType.Assembly.Location);
        await Assert.That(descriptor.AssemblyVersion).IsEqualTo(factoryType.Assembly.GetName().Version);
        await Assert.That(descriptor.FactoryInterfaceName).IsEqualTo(factoryType.FullName);
        await Assert.That(descriptor.WinFXVersion).IsEqualTo(typeof(Button).Assembly.GetName().Version);
        await Assert.That(descriptor.IsLoadable).IsTrue();
        factory.Name = "Changed";
        await Assert.That(descriptor.DisplayName).IsEqualTo(DefaultName);
        await Assert.That(factory.WriterCalls).IsEqualTo(0);
    }

    /// <summary>Empty strings and relative manufacturer websites are valid metadata.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyMetadataIsAccepted()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory
        {
            Name = string.Empty,
            Manufacturer = string.Empty,
            Extension = string.Empty,
            Website = new("relative", UriKind.Relative),
        });
        await Assert.That(descriptor.DisplayName).IsEqualTo(string.Empty);
        await Assert.That(descriptor.ManufacturerName).IsEqualTo(string.Empty);
        await Assert.That(descriptor.DefaultFileExtension).IsEqualTo(string.Empty);
        await Assert.That(descriptor.ManufacturerWebsite.IsAbsoluteUri).IsFalse();
    }

    /// <summary>WPF does not validate metadata returned by the second getter invocation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SecondReadReturnsNullIsStored()
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory { NullOnSecondRead = true });
        await Assert.That(descriptor.DisplayName).IsNull();
        await Assert.That(descriptor.ManufacturerName).IsNull();
        await Assert.That(descriptor.ManufacturerWebsite).IsNull();
        await Assert.That(descriptor.DefaultFileExtension).IsNull();
        await Assert.That(descriptor.IsLoadable).IsTrue();
    }

    /// <summary>Identity ignores manufacturer metadata and hashes the WPF identity string.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ManufacturerDoesNotAffectEquality()
    {
        var first = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory());
        var second = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory
        {
            Manufacturer = "Other",
            Website = new("https://other.example/"),
        });
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(second.Equals(first)).IsTrue();
        await Assert.That(first.Equals(first)).IsTrue();
        object unrelated = new();
        await Assert.That(first.Equals(unrelated)).IsFalse();
        var identity = $"{first.DisplayName}/{first.AssemblyName}/{first.AssemblyPath}/{first.FactoryInterfaceName}/{first.AssemblyVersion}/{first.WinFXVersion}";
        await Assert.That(first.GetHashCode()).IsEqualTo(identity.GetHashCode());
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>The extension affects equality but is deliberately absent from the WPF hash.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DifferentExtensionIsUnequalWithSameHash()
    {
        var first = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory());
        var second = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory { Extension = ".other" });
        var renamed = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory { Name = "serializer" });
        await Assert.That(first.Equals(second)).IsFalse();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(first.Equals(renamed)).IsFalse();
    }

    /// <summary>Null and unrelated objects never equal a serializer descriptor.</summary>
    /// <param name="candidate">The unrelated comparison value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("unrelated")]
    public async Task UnrelatedValueIsUnequal(object? candidate)
    {
        var descriptor = SerializerDescriptor.CreateFromFactoryInstance(new RecordingFactory());
        await Assert.That(descriptor.Equals(candidate)).IsFalse();
    }

    /// <summary>Records factory property reads without creating a serializer writer.</summary>
    private sealed class RecordingFactory : ISerializerFactory
    {
        /// <summary>Gets the getter invocation order.</summary>
        public List<int> Calls { get; } = [];

        /// <summary>Gets or sets the getter index returning null.</summary>
        public int NullIndex { get; set; } = -1;

        /// <summary>Gets or sets a value indicating whether second reads return null.</summary>
        public bool NullOnSecondRead { get; set; }

        /// <summary>Gets or sets the serializer name.</summary>
        public string Name { get; set; } = DefaultName;

        /// <summary>Gets or sets the manufacturer name.</summary>
        public string Manufacturer { get; set; } = DefaultManufacturer;

        /// <summary>Gets or sets the manufacturer website.</summary>
        public Uri Website { get; set; } = new(DefaultWebsite);

        /// <summary>Gets or sets the file extension.</summary>
        public string Extension { get; set; } = DefaultExtension;

        /// <summary>Gets the number of writer creation calls.</summary>
        public int WriterCalls { get; private set; }

        /// <inheritdoc/>
        public string DisplayName => Read(0, Name);

        /// <inheritdoc/>
        public string ManufacturerName => Read(1, Manufacturer);

        /// <inheritdoc/>
        public Uri ManufacturerWebsite => Read(WebsiteIndex, Website);

        /// <inheritdoc/>
        public string DefaultFileExtension => Read(ExtensionIndex, Extension);

        /// <inheritdoc/>
        public SerializerWriter CreateSerializerWriter(Stream stream)
        {
            WriterCalls++;
            throw new NotSupportedException();
        }

        /// <summary>Records a metadata read and applies the configured null behavior.</summary>
        /// <typeparam name="T">The metadata type.</typeparam>
        /// <param name="index">The getter index.</param>
        /// <param name="value">The configured metadata.</param>
        /// <returns>The metadata value.</returns>
        private T Read<T>(int index, T value)
            where T : class
        {
            var repeat = Calls.Contains(index);
            Calls.Add(index);
            return index == NullIndex || (NullOnSecondRead && repeat) ? null! : value;
        }
    }
}
