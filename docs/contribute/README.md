# Contribute

These pages are for people who change Reactive Presentation Foundation (RPF) itself. If you only want to use RPF in an application, start with [getting started](../getting-started/README.md).

| Page | What it covers |
| --- | --- |
| [Build from source](build-from-source.md) | Get the source, build it, and make a local set of packages |
| [Run the tests](run-the-tests.md) | Run the test projects and write a new test |
| [Measure performance](measure-performance.md) | Run a benchmark and check what a change costs |
| [The public API files](public-api-files.md) | Keep the recorded public API in step with the code |
| [Missing WPF API](missing-api-by-assembly.md) | The list of WPF types that still need work |
| [Clean the repository](clean-the-repository.md) | Remove build output safely |
| [Release RPF](release.md) | Sign and publish the packages and editor plugins |

## How work is chosen

The goal is to match the public API of WPF 11 on Windows, Linux and macOS. The [missing WPF API](missing-api-by-assembly.md) page is the single list of work. Pick the next entry, implement it, add tests, and remove the entry in the same commit.

The rules for code, tests, benchmarks and commits are in [`AGENTS.md`](../../AGENTS.md) at the repository root.
