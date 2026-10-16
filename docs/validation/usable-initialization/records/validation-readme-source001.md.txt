# UsableDuringInitializationAttribute validation

Source-only fixture proposal; none of these projects or new tests has been compiled or run yet. Genuine and SourceSdk link the same physical Shared/Calls.cs. Keep its original source and genuine DLL unchanged after the first successful pinned-reference build.

The genuine project reads public Microsoft reference headers10.0.13 only. Set PublicReferenceRoot to the package directory containing microsoft.netcore.app.ref and microsoft.windowsdesktop.app.ref. SourceSdk imports actual RPF SDK props/targets; set RpfRepositoryRoot to a complete checkout, RpfRuntimeDirectory to a coherent frozen18-product directory and RPFCompilerPath to the full existing compiler DLL path. No copied native/full-runtime closure or Browser option is needed.

After compiler admission, execute Control and Operations through the existing real WpfCompatibilityHost observer, requiring private System.Xaml with the candidate hash. Control uses existing ConstructorArgumentAttribute and must remain healthy before and after. Operations is expected to encounter a missing type before implementation; this is not an observed failure yet. Runtime checks cover values, actual reflection and TypeDescriptor class inheritance/replacement. No XAML schema consumer is claimed.

NegativeGenuine and NegativeSourceSdk share NegativeShared/Calls.cs. With the attribute available, exact expected compiler failures are CS0579 (duplicate attribute) and CS0592 (property target). Freeze and compare actual diagnostics rather than treating any nonzero exit as success. Before absence on RPF, missing-type diagnostics are a separate baseline and must not be relabelled as usage verification.

Planned post-admission measurement uses one frozen actor before/after: constructor expected24B on current64-bit runtime (unmeasured), retained getter0B (unmeasured), held-allocation positive control. Permanent tests cover background finite-thread reads and forced-GC release against a retained control. Native Windows runtime behavior is not certified.
