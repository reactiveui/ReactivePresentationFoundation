# Metadata interpretation correction

The initial progress report incorrectly inferred that candidate return parameters had `HasDefaultValue=false`. The raw metadata JSON shows `true` for all thirteen return parameters in BOTH the reference and candidate. There is no discrepancy.

`metadata-reference-raw.json` and `metadata-candidate-raw.json` compare identically, including every custom attribute, return flag, argument default/optional flag, resolved type, slot, and effective nullable position. `metadata-raw.diff` is empty and `metadata-raw.exit` is zero. The new `Checks metadata-exact` comparator compares every recorded property with NO exclusions.

The earlier `Evidence metadata` comparator unnecessarily removed the derived return flag before comparison. Its guarded source and historical receipt remain unchanged; it is not the final contract comparator. No product annotation/default was changed in response to the incorrect inference.

Raw PE inspection independently records no return Param row on any of the fourteen method headers in either image, no argument Constant rows, no parameter custom attributes, and no custom attributes on the two types. The scoped required-abstract analyzer suppression was not emitted. Signature blob token values differ between images; the public metadata projection separately compares the resolved types exactly. The observations do not establish native Windows runtime behavior.
