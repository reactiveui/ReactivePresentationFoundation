# Value converter type metadata

RPF supplies `System.Windows.Data.ValueConversionAttribute` in PresentationFramework. This public sealed attribute derives from `System.Attribute`, applies to classes, permits multiple declarations and is inherited (`AttributeUsage.Inherited = true`). It describes the source and target types supported by a converter.

```csharp
using System.Windows.Data;

[ValueConversion(typeof(string), typeof(int), ParameterType = typeof(bool))]
public class ConverterMetadataExample
{
}
```

The constructor retains the supplied `Type` references. `SourceType` and `TargetType` are getter-only. A null source throws `ArgumentNullException` with parameter name `sourceType`; a null target throws with parameter name `targetType`. If both are null, the source guard runs first. Non-null types are stored without validating conversion compatibility.

`ParameterType` starts as null and is mutable. It stores each assigned `Type` reference unchanged and can be reset to null. `TypeId` returns the attribute instance itself and remains the same object when `ParameterType` changes. Separate attributes have distinct identity, but inherited `Attribute.Equals` and `Match` compare their field values, including `ParameterType`. Thus equal declarations compare equal, and changing a parameter type can change equality. Null and wrong-type comparisons are false; `IsDefaultAttribute()` is false.

`GetHashCode()` returns `unchecked(SourceType.GetHashCode() + TargetType.GetHashCode())`. It excludes `ParameterType`, so changing the parameter type leaves the hash unchanged; swapping the source and target also leaves the hash unchanged without necessarily preserving equality. Overflow wraps as an unchecked integer sum.

The declarations match the WindowsDesktop **10.0.13 reference** contract, including effective nullable metadata. Constructor parameters and the four properties report unknown nullable state. This metadata does not override the constructor's runtime null guards or prevent a null `ParameterType`.

This attribute provides descriptive metadata. Applying it does not implement conversion, register a converter or automatically integrate a class with the binding engine. The validation establishes this attribute's bounded contract, not broader converter or binding behavior.

[Validation and reproduction](../validation/ValueConversionAttribute/README.md) retain exact selected-type declaration and nullable metadata comparisons, plus **707 matching observation rows** from an unchanged reference-compiled caller against the actual product and genuine managed **10.0.12 runtime oracle**. One focused test passed in each of the collector and plain runs. Whole-file scoped coverage was **12/12 executable lines (100%)**, with **0/0 reported branches (N/A)**.
