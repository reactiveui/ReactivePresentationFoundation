# General transform groups

GeneralTransformGroup composes arbitrary GeneralTransform children in collection order. It delegates bounds calculation to each child, so a nonlinear transform can implement its own bounds rather than being approximated as an affine matrix. Inverse composes child inverses in reverse order and returns null when inversion is unavailable.

An empty or null child collection cannot transform a point. If a child reports failure, remaining children still process its output, and the group reports failure with the final output. Transform throws when TryTransform reports failure. These behaviors follow the WPF group contract.

GeneralTransformCollection supplies the canonical mutable, freezable collection API, including generic and nongeneric collection access and versioned enumeration. Child mutation propagates through the owner graph; removal detaches ownership. Clones copy the graph and freezing recursively freezes children. The default Children collection is independently materialized from frozen metadata.

GeneralTransform now declares IFormattable and the canonical abstract Inverse property. The source implementation of existing transform classes remains C#. Tests cover nonlinear composition, inverse round trips, aggregate failure, empty behavior, cloning, freezing, child notification and stale enumerator rejection.

This closes the declared API for this bounded group; it does not certify the other Visual coordinate-conversion routes or all platform rendering behavior.
