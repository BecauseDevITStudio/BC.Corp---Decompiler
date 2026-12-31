<p align="center">
  <img src="./square-loop.svg" width="120" height="120" alt="BC.Corp Logo" />
</p>

# BC.Corp

BC.Corp is a multi-language decompiler written entirely in C# using Visual Studio Code. It has passed its full test suite, stands shoulder to shoulder with established decompilers, and is ready for everyday use.

## Supported Languages

| Language | Status |
| --- | --- |
| Rust | Supported |
| Go | Supported |
| C++ | Supported |
| C# | Supported |
| Python | Supported |

## Key Features

- **Readable code inspection** — open compiled programs and examine how their logic is structured.
- **Multi-language workflow** — analyze Rust, Go, C++, C#, and Python targets inside a single tool.
- **Clear program understanding** — trace how components fit together without switching between separate utilities.
- **Production-ready stability** — verified across real-world binaries and internal test runs.

## Test Results

BC.Corp has passed all internal tests and demonstrated reliable results on real targets:

- **WinLocker** — inspected and unpacked successfully.
- **ShareX** — opened completely for full code reading.
- **Internal test suite** — passed all checks and ready for active work.

## Tech Stack

- **Language:** C#
- **IDE:** Visual Studio Code

## Roadmap

- [ ] **In-place code editing** — modify code directly inside the decompiled view without exporting to external editors.
- [ ] **Deeper inspection tools** — continued improvements to code readability and navigation across supported languages.

## Safety Notice

When inspecting unknown or potentially harmful samples (such as screen lockers like WinLocker), keep analysis strictly static and avoid executing them on your main system.
