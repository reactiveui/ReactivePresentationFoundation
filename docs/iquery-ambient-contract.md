# IQueryAmbient source compatibility

`System.Windows.Markup.IQueryAmbient` uses WPF's nullable-oblivious `propertyName` boundary. An ordinary WPF caller can forward a nullable string variable without changing its source or adding a null-forgiving operator:

```csharp
public static bool IsAvailable(IQueryAmbient scope, string? propertyName)
    => scope.IsAmbientPropertyAvailable(propertyName);
```

This preserves the original method name, parameter name, bool return and interface inheritance. Existing public, explicit and nullable-accepting implementations remain supported. Each implementation determines whether the named property is ambient in its current scope; nullable metadata alone does not define runtime null handling or thread ownership.

The annotation correction retains FrameworkElement's resource queries and owner-thread behavior. It adds no storage or runtime path. See the [validation record](validation/iquery-ambient-annotations/README.md) and [portable callers](../validation/IQueryAmbient/README.md) for exact compilation and runtime evidence, including the genuine-WPF-reference-compiled caller and remaining platform limits.
