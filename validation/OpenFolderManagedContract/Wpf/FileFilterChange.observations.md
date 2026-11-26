# File callback after a filter change

On 26 November 2026, a synthetic native callback was exercised against genuine
WPF 11.0.0 on Windows. The simulated Shell first supplied a selected file and
then returned filter index 2 while the managed dialog's two-pair filter had
been changed to one pair during the filter-index query. With `ValidateNames`
enabled, both open and save dialogs returned callback HRESULT 0, raised no
`FileOk`, and restored the previous names and filter index. The shortened
filter itself remained in place.

With validation disabled, both dialogs accepted the selected path and index 2.
Unchanged-filter controls verified successful acceptance, a veto and a throwing
handler. All ten new cases passed, as did the full 89-case callback fixture;
the strict build had zero warnings or errors. Results and initial analyzer
failures are retained under `C:/Temp/rpf-filter-change-oracle-20261126`.

These tests call the real WPF callback with a simulated Shell interface. They
establish the callback transaction for the exercised inputs, not a physical
Shell interaction or general visual parity.
