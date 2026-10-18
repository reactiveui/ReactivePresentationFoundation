# Actual per-section coverage and tests

| Section | Tests | Executable lines | Branches | Raw metadata |
| --- | ---: | ---: | ---: | --- |
| Three inertia wrappers plus AngleUtil | 29 | 129/129 | 66/66 | Three public types runtime/reference PASS |
| ValueSource plus internal enum | 8 | 19/19 | 8/8 | ValueSource runtime/reference PASS; enum declaration-only |
| XmlAttributeProperties | 11 | 45/45 | 2/2 | Runtime PASS; reference BeforeFieldInit difference preserved |
| IHierarchicalVirtualizationAndScrollInfo | 9 | 0, N/A | 0, N/A | Runtime/reference PASS |
| ValidationError alignment | 6 | 17/17 | 0, N/A | Runtime/reference PASS |
| Total | 63 | 210/210 | 76/76 | Seven runtime PASS, six reference PASS |

AngleUtil alone has 2/2 lines and zero branches (N/A). The three inertia wrappers have respectively 47, 39 and 41 executable lines, and 22 branches each. Whole-file gate results are authoritative. The internal enum's executable denominators are zero, N/A. BindingExpression adds eight reconciled regression tests outside these 63 and outside the coverage scope.
