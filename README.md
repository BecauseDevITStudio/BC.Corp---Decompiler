<p align="center">
  <img src="./square-loop.svg" width="120" height="120" alt="BC.Corp Logo" />
</p>

<h1 align="center">BC.Corp</h1>

<p align="center">
  Multi-language decompiler and live code inspector written in C# using Visual Studio Code.
</p>

BC.Corp lets you open compiled binaries and archives, inspect their structure, and write or edit code directly inside the app during inspection. It has passed its internal test suite and is ready for everyday use.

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

- [x] **In-place code editing** — write, customize, and extend code directly inside the decompiled view across `ZIP`, `.exe`, and other opened targets.
- [ ] **Deeper inspection tools** — continued improvements to code readability and navigation across supported languages.

## Safety Notice

When inspecting unknown or potentially harmful samples (such as screen lockers like WinLocker), keep analysis strictly static and avoid executing them on your main system.

## Screenshots

<img width="2560" height="1600" alt="2026-12-31_16-01-59" src="https://github.com/user-attachments/assets/724a607b-f9d4-43dc-a4fd-e87a2bebb7f9" />
<img width="2560" height="1600" alt="2026-12-31_16-01-58" src="https://github.com/user-attachments/assets/f77334de-bf24-4e31-b392-f4ea588ef9f2" />
<img width="2560" height="1600" alt="2026-12-31_16-01-57" src="https://github.com/user-attachments/assets/f514bb15-fddf-4c9d-94b7-cc3ead957c20" />
<img width="2560" height="1600" alt="2026-12-31_16-01-46" src="https://github.com/user-attachments/assets/79d9de0e-05ec-4b55-86fa-6ebe939b9b06" />
<img width="2560" height="1600" alt="2026-12-31_16-01-35" src="https://github.com/user-attachments/assets/8fe93339-2ea1-47d1-bc61-152448af15cf" />
<img width="2560" height="1600" alt="2026-12-31_16-00-14" src="https://github.com/user-attachments/assets/e08b5195-6f34-4441-b889-7d91e2e9656e" />
