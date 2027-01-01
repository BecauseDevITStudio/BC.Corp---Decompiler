<p align="center">
  <img src="./square-loop.svg" width="120" height="120" alt="BC.Corp Logo" />
</p>

<h1 align="center">BC.Corp</h1>

<p align="center">
  .NET C# decompiler, native PE static inspector, and live code editor written in C# using Visual Studio Code.
</p>

BC.Corp lets you open compiled binaries, source files, folders, and archives, inspect their structure statically, and edit opened code directly inside the app.

## Supported Languages & Targets

| Target / Language | Mode |
| --- | --- |
| C# (`.NET` `.exe` / `.dll`) | Full decompilation via `ICSharpCode.Decompiler` |
| Native PE (`.exe` / `.dll` / `.pyd`) | PE headers, sections, referenced DLLs, and ASCII strings (`PE_Headers.txt`, `Referenced_DLLs.txt`, `ASCII_Strings.txt`) |
| Rust / Go / C++ / Python source files | Direct text viewing, syntax highlighting, and in-place editing |
| `ZIP` / Archives / Folders | Static extraction and workspace browsing |
| UI Languages: English (`EN`) & Russian (`RU`) | Supported |

## Key Features

- **Live in-place code editing** — edit opened files and decompiled views directly inside BC.Corp with `Save` (`Ctrl+S`) and local edit persistence.
- **AutoSave & tabbed workspace** — toggle `AutoSave: ON` in the toolbar, track `Saved edits` in the status bar, and switch between `PE_Info.txt`, `PE_Headers.txt`, and code tabs.
- **Bilingual interface** — switch between English (`EN`) and Russian (`RU`) directly from the top toolbar.
- **Direct PE inspection without fake stubs** — inspects `.NET` assemblies into `CSharp` trees and reads real headers, sections, referenced DLL names, and ASCII strings for native PE binaries.
- **Built-in navigation & actions** — filter by file or class name, search paths (`Go / Find`), filter by section (`All sections`, `C#`, `C++`, `Python`, `Rust`, `Go`, `Info`), and copy code.
- **Static inspection without execution** — reads file structure statically without launching inspected binaries.

## Source Code & License

Full source code (`Program.cs`, `mini_studio.csproj`, `bc_corp.ico`, and `square-loop.svg`) is published openly in this repository under the **MIT License** (`LICENSE`), so anyone can inspect how the app works or build the `.exe` locally.

## How to Run

### Option 1: Ready-to-use `.exe` (recommended)

Source files (`Program.cs`, `mini_studio.csproj`, `bc_corp.ico`) are not needed for this option.

1. Open the **Releases** tab on GitHub and select the latest release.
2. Download the `.exe` asset.
3. Launch the `.exe` and open a file, archive, or folder.

### Option 2: Build from source (optional)

1. Download the repository ZIP (and extract its contents) or download `Program.cs`, `mini_studio.csproj`, and optionally `bc_corp.ico`.
2. Open the folder in Visual Studio Code and run `dotnet run`.

## Tech Stack

- **Language:** C# (`.NET 10`, Windows Forms)
- **Decompiler Engine:** `ICSharpCode.Decompiler`
- **IDE:** Visual Studio Code

## Roadmap

- [x] **In-place code editing** — edit opened files and decompiled views directly inside the workspace.
- [x] **Direct native PE reports** — replaced placeholder stubs with `PE_Headers.txt`, `Referenced_DLLs.txt`, and `ASCII_Strings.txt`.
- [ ] **Deeper inspection tools** — continued improvements to code readability and navigation.

## Safety Notice

Static inspection reads file structure without running the binary, so it does not replace OS-level isolation. Never execute screen lockers (such as WinLocker) or other untrusted binaries on your main system. Using an isolated virtual machine is recommended when inspecting untrusted files.

## Screenshots

<img width="2560" height="1600" alt="2027-01-01_16-53-03" src="https://github.com/user-attachments/assets/42ddf675-2bd5-441b-9ce3-d880c0c76a74" />
<img width="2560" height="1600" alt="2027-01-01_16-52-47" src="https://github.com/user-attachments/assets/4354c0a8-bc41-4689-8d4b-6643bcea5e3b" />
<img width="2560" height="1600" alt="2027-01-01_16-52-26" src="https://github.com/user-attachments/assets/8cf3cd11-08b7-4159-8156-dc0ae5efac3b" />
<img width="2560" height="1600" alt="2027-01-01_16-51-33" src="https://github.com/user-attachments/assets/6dbe87b7-af31-4e41-81bb-87357876c928" />
<img width="2560" height="1600" alt="2027-01-01_16-51-15" src="https://github.com/user-attachments/assets/cb3320ff-6c43-4189-a830-d8557f4384bd" />