# ItemPropertyInfo parity validation

This validation covers the bounded `System.ComponentModel.ItemPropertyInfo`
carrier exposed through the RPF WindowsBase facade. Its constructor retains
the supplied name, property type and descriptor, including null values, and
its getters return the stored values and object references unchanged. It does
not exercise or claim collection-view behavior.

## Evidence

The focused validation ran one test over seven genuine caller rows against
the actual product DLL. The complete selected canonical public metadata
comparison passed. Whole-file changed-code coverage for
`src/RPF.WindowsBase/ComponentModel/ItemPropertyInfo.cs` passed at 8/8
executable lines (100%); there are no executable branches (0/0, not
applicable). The run receipts and compacted coverage proof are retained in
[`records/root-v25`](records/root-v25/).

The evidence includes the actual and canonical metadata, metadata comparison,
public results, genuine oracle, runtime inputs, and test and coverage receipts.
The compressed coverage report is
[`coverage.cobertura.xml.gz`](records/root-v25/coverage.cobertura.xml.gz), and
the compressed focused run log is
[`test-run.txt.gz`](records/root-v25/test-run.txt.gz). The captured public
metadata comparison covers declarations, constructor-aware attributes,
effective recursive nullability, modifiers, names, flags and defaults.

## Reproduction

From the repository root, pass the built actor directory containing
`RPF.WindowsBase.dll` to the retained runner:

```sh
validation/ItemPropertyInfoParity/run-focused.sh \
  /path/to/actor-directory root-v25
```

The script verifies the frozen source and caller, runs the focused suite and
metadata comparison against the supplied actor, evaluates whole-file
coverage, and checks that prelaunch restoration preserved the recorded
inputs. Build evidence for the product façade is retained separately with the
product build records.
