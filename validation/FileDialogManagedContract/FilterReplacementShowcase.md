# Opt-in file filter replacement experiment

The existing showcase's file chooser workspace contains an unchecked
**Experiment: veto once and shorten managed filter** option. It creates no
timer or background operation and does not stop either application or
dispatcher.

Enable the option, then open an open-file or save-file chooser. Select the
second inclusive filter and an existing file. Confirm once: the first
`FileOk` shortens only the managed `Filter` to one pair and vetoes the
selection. Leave the native second filter selected and confirm again. Cancel
at any time. The experiment supplies two inclusive filters, starts at index
2, enables validation and disables extension addition, prompts, recent
registration and save write-access probing. Ordinary reject/throw controls
are ignored while the experiment is enabled.

The report shows the actual native result, managed filter mutation, callback
count, retained names and retained filter index. It does not describe retained
names as a new selection. All previous read/write targets are cleared and
their actions disabled before the experiment starts; the experiment returns
before the ordinary accepted-result path can enable them. Its event handler
is detached when the native call unwinds.

`FileDialogFilterReplacementExperiment` is the exact production helper linked
into `RPF.Dashboard.Tests`. Five Windows .NET 11.0.0 TUnit cases passed with no
skips, covering the wrong-filter veto, one-time replacement, a subsequent
callback, cancellation before mutation, and completion reports for acceptance
and cancellation. The SDK 11.0.100 strict official test-project build completed
with zero warnings/errors. Mtpunittestmcp reports 20/20 executable lines and
6/6 branches covered in the helper. Evidence is retained at
`C:/Temp/rpf-filter-change-showcase-20261126` (`build2.log`, `test.log`, `results`,
and `helper.cobertura.xml`); the initial analyzer findings remain in `build.log`.

The exact changed window, formatter and helper also compiled with zero
warnings/errors in the standalone `WindowCompile.csproj` receipt under that
directory against the previously verified RPF runtime closure. This is a
targeted compile, not a build of the full showcase. Native interaction in the
showcase, native filter retention and actual button states have not been
observed by these managed tests. The separately executed synthetic WPF oracle
establishes the native callback's filter-failure result; it does not prove the
showcase UI interaction.

On Fedora 45 WSL2, the same five focused Dashboard cases passed with no skips
and the test project built without warnings or errors using the explicit
version override. The initial build without that override emitted version
detection warnings; its log was retained. This is managed helper coverage,
not a native showcase UI run.
