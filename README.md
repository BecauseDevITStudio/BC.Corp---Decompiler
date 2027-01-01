<p align="center">
  <img src="./square-loop.svg" width="120" height="120" alt="BC.Corp Logo" />
</p>

<h1 align="center">BC.Corp</h1>

<p align="center">
  Multi-language decompiler and live code inspector written in C# using Visual Studio Code.
</p>

BC.Corp lets you open compiled binaries and archives, inspect their structure, and write or edit code directly inside the app during inspection. It scored **9.5 / 10** across its internal test suite and is ready for everyday static inspection.

## Supported Languages & Targets

| Target / Language | Status |
| --- | --- |
| Rust | Supported |
| Go | Supported |
| C++ | Supported |
| C# | Supported |
| Python | Supported |
| `.exe` / `.dll` / `ZIP` / Folders | Supported |

## Key Features

- **Live in-place code editing** — write, customize, or extend code directly inside BC.Corp while inspecting `ZIP` archives, `.exe` binaries, and any other opened target without switching to external editors.
- **Readable code inspection** — open compiled programs, inspect PE reports (`PE_Info.txt`), and browse generated `CSharp`, `Cpp_Headers`, and `Python_Stubs` trees.
- **Multi-language workflow** — analyze Rust, Go, C++, C#, and Python targets inside a single workspace.
- **Built-in navigation & actions** — filter by file or class name, search paths (`Go / Find`), filter by section (`All sections`), copy, dump, or save changes via `Save As`.
- **Static inspection hardening (latest patch)** — improved safety handling while parsing files statically without executing them.

## Test Results

BC.Corp scored **9.5 / 10** in internal testing on real targets:

- **WinLocker** — inspected and unpacked statically.
- **ShareX** — opened completely for full code reading.
- **Internal test suite** — scored **9.5 / 10**.

## Tech Stack

- **Language:** C#
- **IDE:** Visual Studio Code

## Roadmap

- [x] **In-place code editing** — write, customize, and extend code directly inside the decompiled view across `ZIP`, `.exe`, and other opened targets.
- [ ] **Deeper inspection tools** — continued improvements to code readability and navigation across supported languages.

## Safety Notice

Static inspection reads file structure without running the binary, so it does not replace OS-level isolation. Never execute screen lockers (such as WinLocker) or other untrusted binaries on your main system. Using an isolated virtual machine is also recommended until further developer approval and upcoming security patches.

## Screenshots

<img width="2560" height="1600" alt="2026-12-31_16-01-59" src="https://github.com" />
<img width="2560" height="1600" alt="2026-12-31_16-01-58" src="https://github.com" />
<img width="2560" height="1600" alt="2026-12-31_16-01-57" src="https://github.com" />
<img width="2560" height="1600" alt="2026-12-31_16-01-46" src="https://github.com" />
<img width="2560" height="1600" alt="2026-12-31_16-01-35" src="https://github.com" />
<img width="2560" height="1600" alt="2026-12-31_16-00-14" src="https://github.com" />
