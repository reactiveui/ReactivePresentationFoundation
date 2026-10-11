// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace AnimationConverterAot;

/// <summary>Checks preserved static-field metadata under Native AOT.</summary>
public sealed class RegisteredFieldLookupTests
{
    /// <summary>Public inherited static fields retain the same lookup behavior as reflection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredLookupFindsInheritedFields()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(DerivedModel));
        var field = RuntimeTypeRegistry.GetPublicStaticField(typeof(DerivedModel), nameof(BaseModel.InheritedProperty));
        await Assert.That(field!.GetValue(null)).IsEqualTo("inherited");
        await Assert.That(RuntimeTypeRegistry.GetPublicStaticField(typeof(DerivedModel), "inheritedProperty")).IsNull();
        await Assert.That(RuntimeTypeRegistry.GetPublicStaticField(typeof(DerivedModel), "MissingProperty")).IsNull();
    }

    /// <summary>A base type with an inherited public field.</summary>
    public class BaseModel
    {
        /// <summary>A field matching the naming pattern of a dependency property.</summary>
        public static readonly string InheritedProperty = "inherited";

        /// <summary>Gets an instance property on the base model.</summary>
        public string Name => "base";
    }

    /// <summary>A derived type registered as the runtime lookup owner.</summary>
    public sealed class DerivedModel : BaseModel;
}
