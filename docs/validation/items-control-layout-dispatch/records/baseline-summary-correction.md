# Baseline narrative correction

The frozen admission BEFORE-REPORT.md incorrectly generalized all item invalidation rows as 72 B. The original raw 35-row actor output and its summary already record the actual different costs; neither actor nor raw evidence changed. Correct observed per-operation values are:

| Scenario | Bytes |
| --- | ---: |
| Content/User invalidated | 72 |
| Empty own/generated Items invalidated | 72 |
| Nonempty own Items invalidated, 1/16/256 | 112 |
| Generated Items invalidated, 1 | 152 |
| Generated Items invalidated, 16 | 752 |
| Generated Items invalidated, 256 | 10,352 |

These exact 35 values are identical in the separately aligned published-FCE BEFORE and candidate AFTER runs. All cached rows are 0 B. No allocation improvement or regression is inferred. The frozen admission report remains historical, with this correction carried into final documentation.
