// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies how <see cref="CommandConverter"/> is discovered and how it finds commands without reflection over unknown types.</summary>
[NotInParallel]
public sealed class CommandConverterDiscoveryTests
{
    /// <summary>Verifies the BCL command interface resolves to the converter through the type descriptor.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CommandInterfaceResolvesToTheConverter()
    {
        await Assert.That(TypeDescriptor.GetConverter(typeof(ICommand))).IsTypeOf<CommandConverter>();
    }

    /// <summary>Verifies the commands of the framework resolve while reflection fallback is disabled.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FrameworkCommandsResolveWithoutReflectionFallback()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var configured) ? configured : RuntimeFeature.IsDynamicCodeSupported;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var converter = new CommandConverter();

            await Assert.That(converter.ConvertFrom("Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
            await Assert.That(converter.ConvertFrom("BrowseBack")).IsSameReferenceAs(NavigationCommands.BrowseBack);
            await Assert.That(converter.ConvertFrom("MoveToLineEnd")).IsSameReferenceAs(EditingCommands.MoveToLineEnd);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }
}
