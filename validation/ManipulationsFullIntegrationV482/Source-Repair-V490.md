# Processor source repair V490

Only InertiaProcessor2D.cs and ManipulationProcessor2D.cs were repaired by this worker. No builds, runtime runs, tests, Git operations, or shared manifest regeneration were performed.

Changes: normalized style, XML documentation, private field naming and member ordering; preserved CAS event accessors; extracted inertia event dispatch and no-velocity validation without changing floating-point operation order, event state transitions, or exception propagation. Existing exact-double compatibility suppression remains; no new suppressions were added.

The internal settings adapter is now created at the original settings argument evaluation on the first ProcessManipulators call, avoiding constructor receiver escape. Its allocation moves from construction to first processing; current settings remain read live and public validation/callback ordering is preserved.

SHA-256:

- `InertiaProcessor2D.cs`: `86ea01339eea8e842214236b93e6b56f403975dc710e318db51eeb9adc4fc6b5`
- `ManipulationProcessor2D.cs`: `7bd9768f9856603c0dc90ecdb6bf6a88eaf93e2171419ce41ad48f0adf0bd8d1`
