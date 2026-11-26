# Empty open-file callback results

On 26 November 2026, a genuine WPF 11.0.0 callback was exercised with a
simulated Shell open-dialog result array containing zero items. Six TUnit
cases passed without skips, covering `ValidateNames` enabled and disabled,
and acceptance, veto and a throwing `FileOk` handler. The strict build had
zero warnings or errors; the oracle source matched its PDB checksum.

In all cases WPF called `FileOk` once with an empty `FileNames` array and
empty `FileName`. Acceptance returned HRESULT 0 and retained the empty result.
A veto returned HRESULT 1 and restored the previous selection and filter
index. A throwing handler returned HRESULT 0 and likewise restored them.
Evidence is under `C:/Temp/rpf-empty-open-oracle-20261126`.

This observation concerns a synthetic successful Shell result. It does not
establish that an interactive Shell or GTK chooser allows a user to accept
without selecting a file. RPF's managed GTK callback currently rejects an
empty result before `FileOk`; native chooser admission must be considered
separately before changing that boundary.
