using System.ComponentModel;
using System.Runtime.Loader;
using System.Windows;

namespace NameCompatibilityFixture;

public static partial class KnownSignatureGaps
{
    public static int ConverterCanonicalOwner()
    {
        var thickness = TypeDescriptor.GetConverter(typeof(Thickness));
        var radius = TypeDescriptor.GetConverter(typeof(CornerRadius));
        return typeof(ThicknessConverter).Assembly.GetName().Name == "PresentationFramework"
            && typeof(CornerRadiusConverter).Assembly.GetName().Name == "PresentationFramework"
            && thickness.GetType() == typeof(ThicknessConverter) && radius.GetType() == typeof(CornerRadiusConverter)
            && IsThickness(thickness.ConvertFromInvariantString("1,2"), 1, 2, 1, 2)
            && IsRadius(radius.ConvertFromInvariantString("1,2,3,4"), 1, 2, 3, 4) ? Success : 0;
    }

    public static int ConverterDiscoveryIdentity()
    {
        // Deliberately avoid converter TypeRefs here: the returned identity must be observed.
        var records = new List<object>();
        var success = true;
        foreach (var valueType in new[] { typeof(Thickness), typeof(CornerRadius) })
        {
            var attribute = valueType.GetCustomAttributes(typeof(TypeConverterAttribute), false).Cast<TypeConverterAttribute>().SingleOrDefault();
            var converter = TypeDescriptor.GetConverter(valueType);
            var converterType = converter.GetType();
            var converted = converter.ConvertFromInvariantString("1,2,3,4");
            var exactType = converterType.FullName == valueType.FullName + "Converter"
                && converterType.Assembly.GetName().Name == "PresentationFramework"
                && ReferenceEquals(AssemblyLoadContext.GetLoadContext(converterType.Assembly), AssemblyLoadContext.GetLoadContext(valueType.Assembly));
            var exactValue = valueType == typeof(Thickness) ? IsThickness(converted, 1, 2, 3, 4) : IsRadius(converted, 1, 2, 3, 4);
            success &= exactType && exactValue;
            records.Add(new
            {
                valueType = valueType.AssemblyQualifiedName, converterType = converterType.AssemblyQualifiedName,
                attributeConverterTypeName = attribute?.ConverterTypeName, exactType, exactValue,
                valueContext = AssemblyLoadContext.GetLoadContext(valueType.Assembly)?.Name,
                converterContext = AssemblyLoadContext.GetLoadContext(converterType.Assembly)?.Name,
                valueInDefaultContext = ReferenceEquals(AssemblyLoadContext.GetLoadContext(valueType.Assembly), AssemblyLoadContext.Default),
            });
        }
        Report(nameof(ConverterDiscoveryIdentity), records);
        return success ? Success : 0;
    }
}
