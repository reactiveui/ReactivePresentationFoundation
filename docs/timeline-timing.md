# Timeline timing contracts

Timeline supplies the canonical AccelerationRatio, DecelerationRatio and Name dependency properties, DesiredFrameRate attached property and accessors, and protected freezing/copy hooks. Individual ratios are finite fractions in [0, 1]. Their sum must not exceed one when checking or creating a frozen timeline snapshot. Names follow WPF's UTF-16 Unicode identifier categories and accept null or empty strings.

Clocks integrate the acceleration/deceleration profile into progress and current time, and report its instantaneous signed speed during forward and reverse playback. The zero-ratio path preserves direct integer-tick timing. Clocks capture timeline values independently of subsequent source mutations. Frozen copies preserve event subscriptions; ordinary mutable clones do not copy those subscriptions.

DesiredFrameRate limits managed scheduled publications while preserving elapsed time. Pending seeks and resumes bypass the limit. The existing shared dispatcher timer has a 16 ms cadence: requesting a faster rate does not increase that cadence or control native compositor presentation. Those scheduling limits remain separate from the delivered property contract and managed throttling.

The implementation and focused Linux tests use C#. SDK/settings-only migration is unchanged. The managed parallel hierarchy is described in [clock trees](clock-trees.md); complete timing-tree event ordering and native WPF presentation parity require further work.
