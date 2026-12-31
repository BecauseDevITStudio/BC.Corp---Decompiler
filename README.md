<img width="2560" height="1600" alt="2026-12-31_16-01-59" src="https://github.com/user-attachments/assets/724a607b-f9d4-43dc-a4fd-e87a2bebb7f9" />
<img width="2560" height="1600" alt="2026-12-31_16-01-58" src="https://github.com/user-attachments/assets/f77334de-bf24-4e31-b392-f4ea588ef9f2" />
<img width="2560" height="1600" alt="2026-12-31_16-01-57" src="https://github.com/user-attachments/assets/f514bb15-fddf-4c9d-94b7-cc3ead957c20" />
<img width="2560" height="1600" alt="2026-12-31_16-01-46" src="https://github.com/user-attachments/assets/79d9de0e-05ec-4b55-86fa-6ebe939b9b06" />
<img width="2560" height="1600" alt="2026-12-31_16-01-35" src="https://github.com/user-attachments/assets/8fe93339-2ea1-47d1-bc61-152448af15cf" />
<img width="2560" height="1600" alt="2026-12-31_16-00-14" src="https://github.com/user-attachments/assets/e08b5195-6f34-4441-b889-7d91e2e9656e" />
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
