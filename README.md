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
| UI Languages: English (`EN`) & Russian (`RU`) | Supported |

## Key Features

- **Live in-place code editing** — write, customize, or extend code directly inside BC.Corp while inspecting `ZIP` archives, `.exe` binaries, and any other opened target without switching to external editors.
- **AutoSave & tabbed workspace** — toggle `AutoSave: ON` in the toolbar, track `Saved edits` in the status bar, and switch between `PE_Info.txt` and opened code tabs.
- **Bilingual interface** — switch between English (`EN`) and Russian (`RU`) directly from the top toolbar.
- **Readable code inspection** — open compiled programs, inspect PE reports (`PE_Info.txt`), and browse generated `CSharp`, `Cpp_Headers`, and `Python_Stubs` trees.
- **Multi-language workflow** — analyze Rust, Go, C++, C#, and Python targets inside a single workspace.
- **Built-in navigation & actions** — filter by file or class name, search paths (`Go / Find`), filter by section (`All sections`, `C#`, `C++`, `Python`, `Info`), copy, dump, or save changes via `Save` / `Save As`.
- **Static inspection hardening (latest patch)** — improved safety handling while parsing files statically without executing them.

## How to Run

### Option 1: Ready-to-use `.exe` (recommended)

Source files (`Program.cs`, `mini_studio.csproj`, `bc_corp.ico`) are not needed for this option.

1. Open the **Releases** tab on GitHub and select **BC.Corp Decompiler v2.0.0**.
2. Download the `.exe` asset.
3. Launch the `.exe` and open a file, archive, or folder.

### Option 2: Build from source (optional)

1. Download the repository ZIP (and extract its contents) or download `Program.cs`, `mini_studio.csproj`, and optionally `bc_corp.ico`.
2. Open the folder in Visual Studio Code and run `dotnet run`.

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

<img width="2560" height="1600" alt="2027-01-01_16-53-03" src="https://github.com/user-attachments/assets/42ddf675-2bd5-441b-9ce3-d880c0c76a74" />
<img width="2560" height="1600" alt="2027-01-01_16-52-47" src="https://github.com/user-attachments/assets/4354c0a8-bc41-4689-8d4b-6643bcea5e3b" />
<img width="2560" height="1600" alt="2027-01-01_16-52-26" src="https://github.com/user-attachments/assets/8cf3cd11-08b7-4159-8156-dc0ae5efac3b" />
<img width="2560" height="1600" alt="2027-01-01_16-51-33" src="https://github.com/user-attachments/assets/6dbe87b7-af31-4e41-81bb-87357876c928" />
<img width="2560" height="1600" alt="2027-01-01_16-51-15" src="https://github.com/user-attachments/assets/cb3320ff-6c43-4189-a830-d8557f4384bd" />
