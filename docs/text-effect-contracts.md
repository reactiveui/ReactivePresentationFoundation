# Text effect resources

`System.Windows.Media.TextEffect` describes a range of text positions with optional foreground, transform and clip resources. The managed resource uses WPF dependency-property defaults, validation, typed cloning and freezing. The resource API does not itself apply effects to renderer text runs.

PositionStart and PositionCount default to zero and individually accept every nonnegative integer. Neither property clamps a range to text length nor rejects a sum that would overflow. Negative property assignments fail dependency-property validation with ArgumentException. The constructor checks a negative positionCount first with ArgumentOutOfRangeException; a negative positionStart reaches dependency-property validation instead. All three child resources default to null and participate in the Freezable graph.

The [official constructor](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/TextEffect.cs) and [generated resource](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/TextEffect.cs) guide the behavior. `TextEffectTests` checks range boundaries, null resources, child freezing and independent clones. SDK/settings-only migration remains unchanged.
