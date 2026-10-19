# Exact normalized symbolic IL

`MetadataInspector` decodes every selected body with `System.Reflection.Metadata` and `PEReader`, removes only `nop`, resolves every metadata token to an owner-qualified symbol, normalizes short and long argument/branch aliases, and compares the complete ordered instruction array. Any additional meaningful instruction, branch, call, load, store, stack operation, throw, or return fails exact comparison.

## Candidate and official runtime carrier

```text
GeometryHitTestResult::.ctor(Visual, IntersectionDetail)
ldarg:0
ldarg:1
call:method:System.Windows.Media.HitTestResult::.ctor(System.Windows.DependencyObject)->System.Void
ldarg:0
ldarg:2
stfld:field:System.Windows.Media.GeometryHitTestResult::_intersectionDetail:System.Windows.Media.IntersectionDetail
ret

GeometryHitTestResult::get_IntersectionDetail()
ldarg:0
ldfld:field:System.Windows.Media.GeometryHitTestResult::_intersectionDetail:System.Windows.Media.IntersectionDetail
ret

GeometryHitTestResult::get_VisualHit()
ldarg:0
call:method:System.Windows.Media.HitTestResult::get_VisualHit()->System.Windows.DependencyObject
castclass:type:System.Windows.Media.Visual
ret
```

## Candidate base

```text
HitTestResult::.ctor(DependencyObject)
ldarg:0
call:method:System.Object::.ctor()->System.Void
ldarg:0
ldarg:1
call:method:System.Windows.Media.HitTestResult::set_HitVisual(System.Windows.DependencyObject)->System.Void
ret

HitTestResult::.ctor()
ldarg:0
call:method:System.Object::.ctor()->System.Void
ret

HitTestResult::get_VisualHit()
ldarg:0
call:method:System.Windows.Media.HitTestResult::get_HitVisual()->System.Windows.DependencyObject
ret
```

## Official runtime base adaptation

The official runtime constructor and getter use the runtime's private `_visualHit` field instead of the candidate's already-owned `HitVisual` storage seam:

```text
HitTestResult::.ctor(DependencyObject): ldarg:0; call:Object::.ctor; ldarg:0; ldarg:1; stfld:_visualHit; ret
HitTestResult::get_VisualHit(): ldarg:0; ldfld:_visualHit; ret
```

## Official reference stubs

The reference carrier constructor calls the parameterless base constructor and returns. Its selected getters, and the reference base getter, are exactly `ldnull; throw`. These stub bodies are profile-specific exact arrays rather than runtime behavior claims.

The self-test mutates every serialized contract leaf and invokes `Verify` on every mutant. It also inserts `dup`, `pop`, a branch, a second store, and an extra call into passing bodies; every meaningful mutation must be rejected. A synthetic `nop` insertion documents the sole normalization rule and is rejected at the serialized-contract layer because exact expected arrays never contain `nop`.
