# Common-dialog resource Native AOT fixture

The RPF-authored GTK chooser and prompt button labels and invalid-folder warning are checked for all 13 satellite cultures, the neutral culture and parent fallback. On Fedora 45, all 80 fixture cases passed in a strict Native AOT executable; this verifies resource lookup, not native Windows or macOS dialogs or translation quality.

This fixture links the actual common-dialog resource reader and satellite resources into a strict Native AOT TUnit
executable. It checks neutral, translated and parent-culture lookup. It does not include the dialog implementation or
establish Native AOT support for the full folder-dialog path.

On Fedora Linux x64, a strict publish with .NET 10.0.14 Native AOT and the .NET 11 RC3 SDK passed all four fixture cases.
Native AOT localized lookup has not been tested on Windows or macOS.

The fixture also checks the file-dialog invalid-filter, invalid-filter-index and empty-file-name resources in English, French, French-Canadian fallback and Japanese. All eight total resource cases passed in a strict Fedora 45 Linux x64 Native AOT publish on 2026-11-19. The corresponding neutral strings and 13 translations were compared against the WPF 10.0.13 and 11.0.0 source resources; this fixture does not exercise the full dialog implementation or Windows runtime.

Creation and overwrite prompt resources from WPF 11.0.0 are also checked in the same four cultures. All 12 resource cases passed as an unprivileged user in a strict Fedora 45 Linux x64 Native AOT publish. This verifies resource lookup and fallback, not the full dialog or native Windows execution.

The WPF 11.0.0 missing-file warning resource is also checked in those four cultures. All 16 resource cases passed as an unprivileged user in a strict Fedora 45 Linux x64 Native AOT publish. This does not exercise native chooser behavior or Windows runtime.

The RPF GTK folder-name label now uses localized mnemonic text. All 96 resource cases, including the new supported-culture and fallback cases, passed on Fedora 45 in managed execution and a strict Linux x64 Native AOT publish. A source-built showcase smoke on headless Wayland checked the French label and invalid-folder warning; the same label check failed against the prior presentation binary. The showcase output used a test-only PresentationUI dependency entry. The Windows WPF showcase cross-built, but Windows runtime, physical input and visual comparison remain unverified.

For example, on Linux x64:

```sh
dotnet publish validation/CommonDialogResourcesAot/CommonDialogResourcesAot.csproj -c Release -r linux-x64 -o /tmp/rpf-dialog-resources-aot
/tmp/rpf-dialog-resources-aot/CommonDialogResourcesAot --treenode-filter '/*/*/LocalizedResourceTests/*'
```
