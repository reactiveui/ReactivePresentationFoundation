# Native dashboard smoke setup

The initial Windows canonical run passed all 17,831 unit tests but its final Microsoft-WPF dashboard route failed rich-future-input and the four dependent stream checks. The later clipboard check passed. The failing report remains in local artifact mentor330-windows-canonical-native-dashboard-failure.txt; it is not counted as a passing canonical run.

A diagnostic-only dashboard run passed with a valid insertion point and keyboard focus, so that run did not prove a permanent focus defect. Controlled native probes on WindowsDesktop10/11 then showed that plain clipboard paste succeeds with either focus state. They also showed that Selection.Text and plain paste both produce ordinary unformatted Run content in this fixture. Focus was not used as an unsupported explanation or as a retry condition.

The actual fixture issue is coupling the unrelated stream-content preparation to shared system clipboard state. DashboardRichTextProbe now prepares that content through Selection.Text, retaining the preceding caret-format assertions and all four stream assertions. Its real clipboard coverage remains: formatted report image/link transfer and the final text copy/paste round trip. Both copy phases clear the clipboard first so stale data cannot make them pass after a no-op copy.

The change contains no assertion removal, retries or timeout extension. After the helper change, all affected published-app smoke routes are rerun on both managed targets: native and portable on Windows, portable on Fedora. The large unit suites are not repeated because production/test implementation inputs were unchanged. The receipt reports these distinct validation bases explicitly.
