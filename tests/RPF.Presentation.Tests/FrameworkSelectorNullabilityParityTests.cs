// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks selector nullability metadata against the WPF reference assembly.</summary>
public sealed class FrameworkSelectorNullabilityParityTests
{
    /// <summary>The selector types and their exposed methods have oblivious reference signatures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectorMethodsHaveNoNullableMetadata()
    {
        var dataType = typeof(DataTemplateSelector);
        var styleType = typeof(StyleSelector);
        var itemType = typeof(ItemContainerTemplateSelector);
        var groupType = typeof(GroupStyleSelector);
        await Assert.That(HasNullableAttributes(dataType.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(styleType.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(itemType.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(groupType.GetCustomAttributesData())).IsFalse();
        await CheckMethod(dataType.GetMethod(nameof(DataTemplateSelector.SelectTemplate))!);
        await CheckMethod(styleType.GetMethod(nameof(StyleSelector.SelectStyle))!);
        await CheckMethod(itemType.GetMethod(nameof(ItemContainerTemplateSelector.SelectTemplate))!);
        await CheckMethod(groupType.GetMethod("Invoke")!);
        await CheckMethod(groupType.GetMethod("BeginInvoke")!);
        await CheckMethod(groupType.GetMethod("EndInvoke")!);
    }

    /// <summary>Base implementations accept null arguments and choose no template or style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseSelectorsReturnNullForNullInputs()
    {
        var data = new DataTemplateSelector();
        var style = new StyleSelector();
        var item = new ItemSelectorProbe();
        var dataResult = data.SelectTemplate(null!, null!);
        var styleResult = style.SelectStyle(null!, null!);
        var itemResult = item.SelectTemplate(null!, null!);

        await Assert.That(dataResult).IsNull();
        await Assert.That(styleResult).IsNull();
        await Assert.That(itemResult).IsNull();
    }

    /// <summary>Checks method and parameter attributes and the reflection nullability interpretation.</summary>
    /// <param name="method">The selector or delegate method.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckMethod(MethodInfo method)
    {
        var context = new NullabilityInfoContext();
        await Assert.That(HasNullableAttributes(method.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(method.ReturnParameter.GetCustomAttributesData())).IsFalse();
        await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        foreach (var parameter in method.GetParameters())
        {
            await Assert.That(HasNullableAttributes(parameter.GetCustomAttributesData())).IsFalse();
            if (parameter.ParameterType.IsValueType)
            {
                continue;
            }

            await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(context.Create(parameter).WriteState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Finds either compiler nullable attribute in a metadata row.</summary>
    /// <param name="attributes">The attributes directly applied to the member.</param>
    /// <returns>Whether nullable metadata is present.</returns>
    private static bool HasNullableAttributes(IEnumerable<CustomAttributeData> attributes)
    {
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeType.FullName is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Exposes the abstract selector's base implementation.</summary>
    private sealed class ItemSelectorProbe : ItemContainerTemplateSelector;
}
