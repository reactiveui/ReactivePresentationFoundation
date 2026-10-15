using System.ComponentModel;

namespace RPF.Geometry.Discovery;

// Functional loader control only: this is not a product geometry type or attribute.
[TypeConverter("RPF.Geometry.Discovery.Converters.ScalarValueConverter, RPF.Geometry.Discovery.Converter")]
public readonly record struct ScalarValue(double Amount);
