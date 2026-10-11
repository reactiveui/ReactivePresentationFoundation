// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF nullable metadata contract for attached rendering settings.</summary>
public sealed class RenderOptionsContractTests
{
    /// <summary>The number of public attached dependency-property identifiers.</summary>
    private const int FieldCount = 6;

    /// <summary>The number of attached accessors accepting a target object.</summary>
    private const int AccessorCount = 12;

    /// <summary>The public members declared directly by the static settings class.</summary>
    private const BindingFlags DeclaredMembers = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Public fields and target parameters preserve WPF's nullable-oblivious metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferenceAnnotationsAndTargetNamesMatchWpf()
    {
        NullabilityInfoContext context = new();
        var fields = typeof(RenderOptions).GetFields(DeclaredMembers);
        await Assert.That(fields.Length).IsEqualTo(FieldCount);
        foreach (var field in fields)
        {
            await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
            await Assert.That(context.Create(field).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        var accessors = 0;
        foreach (var method in typeof(RenderOptions).GetMethods(DeclaredMembers))
        {
            var parameters = method.GetParameters();
            if (parameters.Length == 0 || parameters[0].ParameterType != typeof(DependencyObject))
            {
                continue;
            }

            accessors++;
            await Assert.That(parameters[0].Name).IsEqualTo("target");
            await Assert.That(context.Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        await Assert.That(accessors).IsEqualTo(AccessorCount);
    }
}
