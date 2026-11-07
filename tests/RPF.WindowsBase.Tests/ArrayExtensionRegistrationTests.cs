// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that registration leaves normal WPF type callbacks intact.</summary>
public sealed class ArrayExtensionRegistrationTests
{
    /// <summary>A registered runtime type does not replace a custom Type wrapper in normal mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NormalModeRetainsCustomTypeCallbacks()
    {
        const int value = 42;
        RPF.XamlArrayRegistration<int>.Register();
        var type = new ObservedType();
        var extension = new ArrayExtension(type);
        extension.AddChild(value);
        var array = (int[])extension.ProvideValue(null!);

        await Assert.That(type.Calls).IsEqualTo(1);
        await Assert.That(array[0]).IsEqualTo(value);
    }

    /// <summary>Observes access to the underlying runtime type.</summary>
    private sealed class ObservedType() : TypeDelegator(typeof(int))
    {
        /// <inheritdoc/>
        public override Type UnderlyingSystemType
        {
            get
            {
                Calls++;
                return base.UnderlyingSystemType;
            }
        }

        /// <summary>Gets the number of underlying-type callbacks.</summary>
        internal int Calls { get; private set; }
    }
}
