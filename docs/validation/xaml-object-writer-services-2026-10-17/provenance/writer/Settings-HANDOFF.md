# XamlObjectWriterSettings draft handoff

Status: complete, frozen, HOLD. This task owns only `ProductDraft/XamlObjectWriterSettings.cs` and this handoff. No product source, project files, frozen caller, corpus, tests, or other drafts were changed. No build, test, or Git operation was run.

Frozen draft SHA256:

```text
f3b62bf3a2c2e9741016071bab4b3f0f231f18db46112ec23e9868957169f061  ProductDraft/XamlObjectWriterSettings.cs
```

The public contract was read from `records/reference-public-contract.json.gz`, Windows Desktop 10.0.13 reference metadata. The class is public, nonsealed, derives from `System.Xaml.XamlWriterSettings`, has public parameterless and `(XamlObjectWriterSettings settings)` constructors, and has 14 public nonvirtual read/write properties. Explicit accessors avoid compiler-generated accessor attributes; nullable annotations are disabled to preserve the canonical unannotated signatures. Constructor parameter `settings` and setter parameter `value` preserve their canonical names. No extra public method, event, interface, or type was added.

There are **five**, not six, handler properties: `AfterBeginInitHandler`, `AfterEndInitHandler`, `AfterPropertiesHandler`, and `BeforePropertiesHandler` use `EventHandler<System.Xaml.XamlObjectEventArgs>`; `XamlSetValueHandler` uses `EventHandler<System.Windows.Markup.XamlSetValueEventArgs>`. There is no `BeforeBeginInitHandler` in the canonical metadata. The writer implementation agent was informed of the precise signatures.

The other properties are five Boolean flags (`IgnoreCanConvert`, `PreferUnconvertedDictionaryKeys`, `RegisterNamesOnExternalNamescope`, `SkipDuplicatePropertyCheck`, `SkipProvideValueOnRoot`) and `AccessLevel`, `ExternalNameScope`, `RootObjectInstance`, `SourceBamlUri`. All flags default false; all references default null. Every value is copied. Root, scope, URI, access level, and delegates retain reference identity, including multicast invocation lists. Replacing any setting after copying does not change the other settings instance. The copy constructor invokes the existing base copy constructor, then `ArgumentNullException.ThrowIfNull(settings)`; the existing base accepts null, so null copying throws the required `ArgumentNullException` with parameter `settings`.

Behavior evidence: canonical `settings.default`, `settings.copy-null`, and all 32 `settings.flags.0` through `settings.flags.31` rows in `records/genuine-final.json.gz`, with caller preparation in `Oracle/Cases.cs` lines 95–115. The null row specifies message `Value cannot be null. (Parameter 'settings')`, HResult -2147467261, no inner error. No test or candidate result is claimed here; root orchestration owns the permitted verification pass.

`AccessLevel` refers to the existing external-owner dependency by its canonical namespace; no local `XamlAccessLevel` was defined. Integration must resolve `System.Xaml.Permissions.XamlAccessLevel` physically from `System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51`, with System.Xaml forwarding as required by the coordinated ambient/access prerequisite. Source text alone cannot guarantee the physical assembly identity; the integration contract check must establish it.

No external implementation source was consulted or copied. Therefore no SettingsGuidance source, license, URL, or hash record is applicable. This implementation follows the public metadata and retained genuine public observations only.
