// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks nullable slots in authorized private factory delegates.</summary>
/// <remarks>
/// Source-derived from DynamicMethodRuntime.LoadArguments and Emit_CastTo at
/// dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// Nullable slots use unbox.any on the original null or underlying primitive box.
/// These expectations are not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The non-default nullable integer argument.</summary>
    private const int NullableFactoryNumber = 137;

    /// <summary>Nullable slots accept null and underlying boxes while retaining object identity.</summary>
    /// <param name="nullNumber">Whether the integer slot is null.</param>
    /// <param name="nullBoolean">Whether the Boolean slot is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ElevatedPrivateFactoryPreservesNullableValueSlots(bool nullNumber, bool nullBoolean)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureNullableFactoryAccess(settings, exactType: true);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var marker = new NullableFactoryObservation();
            StartNullableValueFactory(writer, nullNumber ? null : NullableFactoryNumber, nullBoolean ? null : true, marker);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<NullableValueFactoryRoot>();
            var result = (NullableValueFactoryRoot)writer.Result!;
            await Assert.That(result.Number).IsEqualTo(nullNumber ? (int?)null : NullableFactoryNumber);
            await Assert.That(result.Enabled).IsEqualTo(nullBoolean ? (bool?)null : true);
            await Assert.That(result.Marker).IsSameReferenceAs(marker);
            await Assert.That(marker.Calls).IsEqualTo(1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>An assembly grant cannot admit the selected private nullable factory.</summary>
    /// <param name="nullValues">Whether both nullable argument slots are null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullableFactoryArgumentsDoNotBypassPrivateAccess(bool nullValues)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureNullableFactoryAccess(settings, exactType: false);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var marker = new NullableFactoryObservation();
            StartNullableValueFactory(writer, nullValues ? null : NullableFactoryNumber, nullValues ? null : true, marker);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(marker.Calls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Configures exact private owner access or its insufficient assembly grant.</summary>
    /// <param name="settings">The settings receiving access.</param>
    /// <param name="exactType">Whether to grant access to the exact private owner.</param>
    /// <returns>The assertion task.</returns>
    private static async Task ConfigureNullableFactoryAccess(XamlObjectWriterSettings settings, bool exactType)
    {
        if (!exactType)
        {
            await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
            return;
        }

        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var grant = property!.PropertyType.GetMethod("PrivateAccessTo", [typeof(Type)]);
        await Assert.That(grant).IsNotNull();
        property.SetValue(settings, grant!.Invoke(null, [typeof(NullableValueFactoryRoot)]));
    }

    /// <summary>Writes three original fixed argument slots without completing the object.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="number">The nullable integer box.</param>
    /// <param name="enabled">The nullable Boolean box.</param>
    /// <param name="marker">The object identity and callback observation.</param>
    private static void StartNullableValueFactory(XamlObjectWriter writer, object? number, object? enabled, NullableFactoryObservation marker)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(NullableValueFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(nameof(NullableValueFactoryRoot.Create));
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(number);
        writer.WriteValue(enabled);
        writer.WriteValue(marker);
        writer.WriteEndMember();
    }

    /// <summary>Provides nullable slots behind an inapplicable public overload.</summary>
    public sealed class NullableValueFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="NullableValueFactoryRoot"/> class.</summary>
        /// <param name="number">The nullable integer.</param>
        /// <param name="enabled">The nullable Boolean.</param>
        /// <param name="marker">The original object.</param>
        private NullableValueFactoryRoot(int? number, bool? enabled, object marker)
        {
            Number = number;
            Enabled = enabled;
            Marker = marker;
        }

        /// <summary>Gets the nullable integer.</summary>
        public int? Number { get; }

        /// <summary>Gets the nullable Boolean.</summary>
        public bool? Enabled { get; }

        /// <summary>Gets the original object identity.</summary>
        public object Marker { get; }

        /// <summary>Preserves the private signature while forcing three-argument fallback.</summary>
        /// <returns>The inapplicable candidate never returns.</returns>
        public static NullableValueFactoryRoot Create()
        {
            _ = (Func<int?, bool?, object, NullableValueFactoryRoot>)Create;
            throw new InvalidOperationException("Incompatible public candidate must not run.");
        }

        /// <summary>Records body entry after unboxing both nullable slots.</summary>
        /// <param name="number">The nullable integer.</param>
        /// <param name="enabled">The nullable Boolean.</param>
        /// <param name="marker">The original object identity.</param>
        /// <returns>The received arguments.</returns>
        private static NullableValueFactoryRoot Create(int? number, bool? enabled, object marker)
        {
            ((NullableFactoryObservation)marker).Calls++;
            return new(number, enabled, marker);
        }
    }

    /// <summary>Isolates callback observations for each writer.</summary>
    public sealed class NullableFactoryObservation
    {
        /// <summary>Gets or sets the number of private factory calls.</summary>
        public int Calls { get; set; }
    }
}
