# Source repair V566

`Sources/ManipulationSequence.cs`, `HasDifferentCoordinate(float left, float right)`, now directly returns `left != right`, restoring the canonical WPF exact IEEE float movement predicate. The method alone suppresses SST1473 with an exact-compatibility justification; the required `System.Diagnostics.CodeAnalysis` import was added. No tolerance, input restriction, coverage filter, or broad diagnostic suppression was introduced.

The former predicate was `float.IsNaN(left) || float.IsNaN(right) || left.CompareTo(right) != 0`. Equivalence holds for every float input:

- With two NaNs, the former NaN guard is true and IEEE inequality is true, regardless of NaN sign or payload.
- With exactly one NaN, the former NaN guard is true and IEEE inequality is true.
- With either combination of positive and negative zero, both predicates are false: `CompareTo` considers the zeros equal and IEEE inequality does too.
- Equal finite operands yield false in both predicates; unequal finite operands yield true in both.
- Equal infinities yield false in both predicates; opposite infinities, or one infinity and one finite operand, yield true in both.

These cases exhaust the float domain. The operands remain explicitly `float` and the runtime operator retains IEEE semantics. The position helper and its X-before-Y short-circuit evaluation were unchanged.

Before editing, the entire previous source was copied to `/tmp/v566-sequence-before.cs` for old actor/PDB source reproducibility. Its SHA-256 is `b4efda0fe0e4c8aa6f8b127eae120945576b3ba63928601eefd7e60091f5a6aa`.

Current whole-file SHA-256 of `Sources/ManipulationSequence.cs`: `01583b6e47369ec7254328e3816601223f1fd51024b5092e5a83529b6e1d1243`.

This is a source-only repair. No builds, runtime execution, tests, Git, Python, or Node commands were performed. Strict rebuild, 171-member metadata validation, all three frozen corpora, old actor preservation, and shared inventory regeneration remain with the parent task. The actual product source was not promoted.
