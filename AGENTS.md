# DryWetMIDI agent instructions

This file is the single source of repository rules for AI agent pull requests and contributions. Read the surrounding code before editing; preserve existing public API behavior and naming.

## Repository layout

- `DryWetMidi/` – the library (`netstandard2.1` and several `net*` targets).
- `DryWetMidi.Tests/` – NUnit tests for the library.
- `Docs/` – DocFX documentation site.
- `Resources/Native/` – sources of the native libraries used by the multimedia API.
- `Samples/` – sample applications with their own tests.

## Build and test

Pass the repository root (with a trailing slash) as `SolutionDir` so the projects can resolve `Melanchall.DryWetMidi.Native.targets`:

```
dotnet build DryWetMidi/Melanchall.DryWetMidi.csproj -f net9.0 /p:SolutionDir=$(pwd)/
dotnet test DryWetMidi.Tests/Melanchall.DryWetMidi.Tests.csproj /p:SolutionDir=$(pwd)/
```

The test project targets only `net11.0`; do not pass another `-f` value to it. Use `--filter` to run targeted tests before running the full suite.

## Code layout

- Use four spaces for C# indentation and put opening braces on separate lines.
- Keep the existing namespace, using-directive, and region conventions.
- Separate logical steps with blank lines. In particular:
    - Put a blank line after an `if`/`else` body before the next independent statement.
    - Put blank lines before and after loops, except at a containing block boundary.
    - Keep related declarations together, but separate setup, validation, processing, and return/completion steps.
    - In tests, separate setup, action, and verification blocks with blank lines.
    - Do not insert blank lines between an `if` body and its `else`, or between a `try` body and its `catch`/`finally`.
- Always put loop bodies in braces, including single-statement bodies. Follow surrounding code for single-statement `if` bodies; braces are not required just because a loop's braces are required.
- Put blank lines between properties, methods, and constructors.
- Always place nested classes at the top of their parent class, before other members.
- Put public members before internal and private implementation helpers; always put private methods after public methods.
- Do not put `catch` bodies or multiple independent statements on the same line.
- Constructor bodies must be multiline blocks, never expression-bodied. Keep other short expression-bodied members when they are genuinely easier to read.
- When a declaration or invocation is split into a multiline parameter/argument list, put each parameter/argument on its own line. Do not leave most parameters on one line with only the final parameter on the following line.
- Expand lambdas with several statements into readable multiline blocks.
- Avoid densely packed object initializers and chained operations.

## Identifiers

- Use descriptive identifiers that name the object or value, not shortened or decorative names. For example, use `expectedFile` and `synchronousTokensReader` instead of `expected` and `synchronous`.
- Include the object's role in boolean identifiers and event identifiers, such as `isGlobalEvent` and `noteOnEvent`.
- Do not use magic constants for operation states or other domain-specific values. Use enums or named constants that explain their meaning.
- Use a named type instead of a tuple with several fields when the values represent a distinct concept.

## Argument validation

- Use `ThrowIfArgument` at public API boundaries, not in private or internal helpers.
- Validate each public entry point before passing arguments to unchecked helpers, using the public parameter names in exceptions.
- Do not remove validation without moving it to the callers that own the public contract.

## Async code

- Keep synchronous APIs compatible. Name asynchronous counterparts with the `Async` suffix.
- Add async APIs for genuinely awaitable I/O, not solely to wrap CPU-bound operations in `Task.Run`. Leave CPU offloading to the caller.
- Use `ConfigureAwait(false)` for internal library awaits that do not require a caller synchronization context, including asynchronous disposal where applicable. Do not remove `ConfigureAwait(false)` merely because a particular test uses no synchronization context.
- It is not necessary to add an `await` solely to a method that returns a task.
- Keep cancellation cooperative. Check it while preparing a mutation, not halfway through a destructive commit.
- Async does not make mutable objects thread-safe.
- Do not refactor duplicated sync/async algorithms as part of a style-only change.

## XML documentation

- Use multiline `<summary>` comments, matching existing public APIs.
- Document parameters, return values, ownership, and relevant exception conditions. Document actual exceptions rather than adding every exception to every method.
- Document supported public behavior and contracts, not internal implementation details.
- Reuse the corresponding synchronous API's documentation when appropriate, but also document async-specific cancellation, disposed-object, overlapping-operation, and state failures when the implementation can actually produce them.
- When adding a local async summary alongside `inheritdoc`, scope inheritance to exclude the inherited summary so DocFX preserves the async-specific description. Use a path relative to the documentation tags, for example `path="/*[not(self::summary)]"` or `path="/exception"`.
- Put code examples in an `<example>` element: introduce each sample with a `<para>` ending in a colon, followed by `<code language="csharp">`.
- Use `OperationCanceledException` for cancellation contracts; do not promise the more specific `TaskCanceledException` for every canceled operation.

## Documentation articles

- Link methods with `xref` and their fully qualified method identifier; include the parameter signature to select an overload, or use the method's overload-group identifier ending in `*` when intended.
- Do not wrap paragraphs to a fixed width or break sentences across lines; long lines are fine.
- Decorate code-related text with backticks, including API link labels:
  ``[`MidiFile.ReadAsync`](xref:Melanchall.DryWetMidi.Core.MidiFile.ReadAsync*)``.
- End text introducing a code sample with a colon, not a period.
- Distinguish bulk async APIs, which complete an entire operation before returning the result, from lazy async APIs, which perform work as items or tokens are requested. Do not imply that asynchronous I/O alone makes a bulk API lazy.
- Do not update `Docs/obsolete/OBS*` articles to match the current API; they are kept for history only.
- Validate documentation with docfx 2.78.0 using `docfx Docs/docfx.json`. Inspect diagnostics for unresolved xrefs and other warnings, and inspect the rendered HTML for working links, readable examples, and correct API descriptions.

## Tests

- Keep existing synchronous assertions and dedicated asynchronous tests.
- For parity checks in existing synchronous tests, also exercise the asynchronous operation using `CancellationToken.None` and `Result` or `Wait`. Recreate mutable inputs and streams so both operations start from equivalent state.
- Remember that `Result` and `Wait` wrap task failures in `AggregateException`; preserve the original synchronous exception assertions.
- Prefer extending existing common assertion helpers so all their cases gain async coverage.
- Verify output, state changes, settings, and failure behavior, not just task completion.
- Do not add async calls for APIs without an async counterpart.
- For independent parameter values, use `[Test]` with NUnit `[Values(...)]` on the parameter; do not use `[TestCase]` to enumerate independent values. Use `[TestCase]` only when the values in each case are correlated and must stay together. When `[Values]` should cover every possible value of a parameter type, use bare `[Values]` instead of listing all values.
- Use `ClassicAssert` whenever it provides an equivalent assertion; use other assertion APIs only when `ClassicAssert` has no equivalent. Give every assertion an informative failure message.
- Use `MidiAsserts` for MIDI equality instead of manual comparisons or calling `Equals`, except when `Equals` itself is the behavior under test.
- Name tests after the scenario they exercise; do not use generic terms such as "Regression" in test names.
- Prefer adding tests to an existing fixture for the tested entity, using its partial files when appropriate. Name test fixtures after the entity or behavior they test; avoid vague labels such as "Regression".

## Pull requests

- Always open pull requests as drafts.
- If a pull request or issue from another (foreign) project is reviewed and that leads to a pull request in DryWetMIDI, do not mention the foreign issue or pull request in the DryWetMIDI pull request description, so that no link is created between DryWetMIDI and the other project.
