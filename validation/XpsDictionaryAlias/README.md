# Shared resource dictionary storage

This isolated harness starts a single `Application` per process. WPF publishes it on construction; the RPF fixture explicitly activates it through the public `PresentationRuntime.ActivateApplication` host bootstrap before loading a source. The reference project pins both WPF frameworks to 10.0.13 and disables roll-forward. A restrictive dictionary loads an XPS dictionary MIME part whose root is a `StaticResource` referring to an existing application resource dictionary. This exercises generic dictionary source loading directly; it does not inject an XPS schema or claim to test the unmodified packaged-page loader.

The WPF reference test verifies shared entries and synchronization root, mutations through both dictionaries, replacement of the destination's old merged collection, and sharing of an already-created merged collection. A collection first created on the source after adoption is not shared. A failed subsequent source assignment clears the shared entries while leaving the existing merged collection in place. The test also checks WPF's owner-specific dynamic-resource notifications: shared entries do not imply that a write through one dictionary invalidates the other dictionary's owner.

Initialization and read-only state remain independent for the two dictionaries. An RPF-only check additionally exercises concurrent writes through both aliases and access while holding the shared synchronization root; it does not claim WPF supports concurrent dictionary writes.

The analyzer-enabled reference test passes on Windows against WPF 10.0.13; the same assertions pass against RPF on Windows and Linux. The application-publication difference remains outside this test's scope. These results do not establish macOS or full API parity.
