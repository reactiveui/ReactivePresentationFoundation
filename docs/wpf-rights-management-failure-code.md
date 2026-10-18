# WPF rights management failure codes

`System.Security.RightsManagement.RightsManagementFailureCode` is a public `System.Int32` enum supplied by `RPF.WindowsBase` in the `WindowsBase` assembly. Its 94 named values preserve the WPF failure-code contract. It has no emitted custom attributes and is not a flags enum.

Illustrative values include:

| Member | Value |
| --- | --- |
| `Success` | `0` |
| `InvalidLicense` | `unchecked((int)0x8004CF00)` |
| `RightNotGranted` | `unchecked((int)0x8004CF05)` |

The hexadecimal values represent signed 32-bit HRESULT constants. The [complete declaration](../src/RPF.WindowsBase/RightsManagement/RightsManagementFailureCode.cs) lists all members and values. Declaring these codes does not provide a rights-management service or native DRM backend.

The [validation dossier](validation/rights-management-failure-code-2026-10-18/README.md) retains original source, licensing, the successful net10.0 owner build, and exact metadata comparisons against genuine WPF 10.0.13 reference and runtime assemblies. Both comparisons passed. These metadata inspections do not establish Windows rights-management behavior.
