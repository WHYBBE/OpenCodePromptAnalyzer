# OpenCode Prompt Analyzer

A WPF desktop tool for browsing, analyzing, and translating the prompt files used by [opencode](https://github.com/anomalyco/opencode).

> Built with [OpenCode](https://opencode.ai) / [GLM 5.1](https://bigmodel.cn) Vibe Coding. Thanks to Zhoumo API.

![Preview](docs/preview.png)

## Features

- **Prompt File Browser** — View all session and agent prompt files with syntax highlighting and character/line statistics
- **Provider Mapping** — Visualize the provider-to-prompt mapping rules defined in `system.ts`
- **Agent Config** — Inspect agent definitions, modes, and permissions
- **Change Timeline** — Browse git commit history for prompt file changes with before/after diff view and file-level filtering
- **LLM Translation** — Translate prompt files via any OpenAI-compatible `/chat/completions` endpoint with SSE streaming, side-by-side compare view
- **i18n** — UI available in English and Chinese
- **Theme** — System / Dark / Light mode with Fluent design

## Requirements

- .NET 10 SDK
- Windows 10+
- A local clone of the [opencode](https://github.com/anomalyco/opencode) repository (must be a git repo with `packages/opencode/` structure)
- An OpenAI-compatible API endpoint (for translation features)

## Getting Started

```bash
git clone https://github.com/0x574859/PromptAnalyzer.git
cd PromptAnalyzer
dotnet run
```

On first launch, you will be prompted to select the opencode repository directory. The path is saved to `%AppData%\PromptAnalyzer\config.json` and can be changed later in **Settings**.

## Configuration

All settings are persisted in `%AppData%\PromptAnalyzer\config.json`:

| Field | Description |
|-------|-------------|
| `Endpoint` | OpenAI-compatible API base URL |
| `ApiKey` | API key for translation |
| `Model` | Model name (e.g. `gpt-4o-mini`) |
| `TargetLanguage` | Translation target language |
| `UiLanguage` | UI language (`EN` / `ZH`) |
| `Theme` | Appearance (`System` / `Dark` / `Light`) |
| `TimeZone` | Timezone ID for commit dates |
| `OpenCodePath` | Root directory of the opencode repository |

## Project Structure

```
PromptAnalyzer/
├── MainWindow.xaml / .cs     Main UI layout and event handlers
├── RepoPickerDialog.xaml     Repository path selection dialog
├── App.xaml                  Fluent theme + style overrides
├── Models/
│   ├── LlmConfig.cs          Config model
│   └── GitCommit.cs          Commit model with timezone support
├── Services/
│   ├── GitService.cs         Single-call git log parsing
│   ├── PromptLoader.cs       Prompt file discovery and loading
│   ├── LlmService.cs         SSE streaming translation
│   ├── I18N.cs               EN/ZH string tables
│   └── ConfigService.cs      JSON config persistence
└── LICENSE                   MIT License
```

## License

This project is licensed under the [MIT License](LICENSE).

Copyright (c) 2026 0x574859
