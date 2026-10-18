# Client-side provider descriptions

`System.Windows.Automation.ClientSideProviderDescription` stores a provider factory callback and its matching description. The complete managed struct and typed `ClientSideProviderFactoryCallback` pass the recorded four-target build, exact public metadata comparisons, focused tests, coverage, and genuine-reference caller checks. Both physically belong to `UIAutomationClient` (`RPF.UIAutomationClient` project).

The two constructors take `(clientSideProviderFactoryCallback, className)` and `(clientSideProviderFactoryCallback, className, imageName, flags)`. Four getter-only properties expose the stored values: `ClientSideProviderFactoryCallback`, `ClassName`, `ImageName`, and `Flags`.

Both constructors lowercase a non-null class name using `CultureInfo.InvariantCulture`. The four-argument constructor independently lowercases a non-null image name the same way. Null stays null; an empty string stays empty; whitespace is retained. For example, `"BuTToN"` becomes `"button"` and `"APP.EXE"` becomes `"app.exe"`, regardless of the current culture. Neither constructor trims strings.

The two-argument constructor stores a null image name and zero flags. The four-argument constructor stores flags unchanged, including undefined or combined integer values. A default struct contains null class name, image name and callback, and zero flags. Constructors accept a null callback and perform no flag or callback validation.

The callback property returns the same delegate reference supplied to the constructor. Constructing or reading the description does not invoke it. Its exact signature is:

```csharp
public delegate IRawElementProviderSimple ClientSideProviderFactoryCallback(
    IntPtr hwnd, int idChild, int idObject);
```

`IRawElementProviderSimple` is in namespace `System.Windows.Automation.Provider` but physically belongs to `UIAutomationTypes`. The accepted [provider interface foundation](validation/uiautomation-provider-contracts-2026-10-18/README.md) supplies the complete genuine interface and its real `ProviderOptions` dependency. The Client project references Types directly. Namespace membership does not move this interface into `UIAutomationProvider`.

This contract stores description data and a callback. It establishes no provider discovery, registration, native/COM backend, or event loop. The [validation record](validation/client-side-provider-description-2026-10-18/README.md) retains actual root measurements and their platform and release boundaries.
