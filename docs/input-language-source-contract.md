# IInputLanguageSource declaration contract

`System.Windows.Input.IInputLanguageSource` describes a source of input-language information:

```csharp
using System.Collections;
using System.Globalization;

public interface IInputLanguageSource
{
    void Initialize();
    void Uninitialize();
    CultureInfo CurrentInputLanguage { get; set; }
    IEnumerable InputLanguageList { get; }
}
```

It is declared directly in canonical `PresentationCore` (`10.0.0.0`, public key token `31bf3856ad364e35`). The list uses non-generic `System.Collections.IEnumerable`; it has no setter. `CultureInfo` and `IEnumerable` have the exact `System.Runtime` 10.0.0.0 reference identity, token `b03f5f7f11d50a3a`.

The signatures are nullable-oblivious and prescribe no null policy, storage, list enumeration, validation or lifecycle side effects. A consumer may store culture and list references, permit null, and count lifecycle calls:

```csharp
#nullable enable
using System.Collections;
using System.Globalization;
using System.Windows.Input;

public sealed class StoredInputLanguages : IInputLanguageSource
{
    private CultureInfo? culture;
    private readonly IEnumerable? languages;

    public StoredInputLanguages(IEnumerable? languages) => this.languages = languages;

    public int InitializeCount { get; private set; }
    public int UninitializeCount { get; private set; }

    CultureInfo? IInputLanguageSource.CurrentInputLanguage
    {
        get => culture;
        set => culture = value;
    }

    IEnumerable? IInputLanguageSource.InputLanguageList => languages;

    public void Initialize() => InitializeCount++;
    public void Uninitialize() => UninitializeCount++;
}
```

Reference preservation, null acceptance and counters are choices in this example, not extra interface guarantees. The example never enumerates the list or reads or changes OS input state. Implementing this interface alone supplies no `InputLanguageManager`, registration, native/Rust OS bridge or language switching implementation.

The separately accepted [input-language event payload family](input-language-event-payloads.md) supplies passive changing/changed carriers and a typed delegate. It does not connect this source declaration to an event producer or add a manager, registration path, or operating-system integration.

The [fixture](../validation/InputLanguageContractParityV1978/README.md) retains the official declaration and license, metadata/PE checks and bounded consumer checks. The [dated dossier](validation/input-language-source-2026-10-18/README.md) records strict product and SDK builds with zero warnings/errors, exact raw metadata equality, five abstract RVA-zero methods, two properties and zero executable production bodies. It preserves the preceding strict member-order failure and scoped Style/SST1201 suppression; SuppressMessage is not emitted. Production line/branch coverage is N/A.

The genuine SDK generic caller checks culture/list identity and null handling, lifecycle dispatch and exact counters without enumeration or OS changes. Fifteen closure negatives and two expected missing-member compiler failures bound that result. The evidence binds all 1,138 product PDB source documents to a retained source closure; it is source-bound, not exact-current-main provenance or Windows WPF execution.

## Input language manager and keyboard focus

`InputLanguageManager.InputLanguageProperty` defaults to `CultureInfo.InvariantCulture`, as in WPF, and `RestoreInputLanguageProperty` to false. When keyboard focus moves, before the focus events are raised, the manager reads the `InputLanguage` of the element that gets focus: a language other than the invariant one becomes the current language and the language it replaced is remembered. When the new element has no language, the element that lost focus restores the remembered language if its `RestoreInputLanguage` is true. A language change that did not come from focus, reported through `ReportInputLanguageChanged` or made by setting `CurrentInputLanguage`, makes the manager forget the remembered language. The report methods, the language setter and the event handlers reject null.

Differences from WPF: WPF always has a default source for the keyboard layout of the thread and initializes it only when a handler is added and the machine has several layouts. RPF without a registered source tracks the language itself, and a registered source is initialized when it is registered. No source reports the keyboard layout yet, so on every platform the language only changes through the setter, the report methods or focus.

Verified on Linux. Not verified on Windows or macOS.
