# OpenCode 提示词分析器

一个 WPF 桌面工具，用于浏览、分析和翻译 [opencode](https://github.com/anomalyco/opencode) 使用的提示词文件。

> 使用 [OpenCode](https://opencode.ai) / [GLM 5.1](https://bigmodel.cn) Vibe Coding 而成，感谢 Zhoumo API。

![预览](docs/preview-zh.png)

## 功能

- **提示词文件浏览器** — 查看所有 session 和 agent 提示词文件，支持语法高亮和字符/行数统计
- **供应商映射** — 可视化 `system.ts` 中定义的供应商到提示词的映射规则
- **Agent 配置** — 检查 agent 定义、模式和权限
- **变更时间线** — 浏览提示词文件的 git 提交历史，支持变更前后对比和文件级筛选
- **LLM 翻译** — 通过任何 OpenAI 兼容的 `/chat/completions` 端点翻译提示词文件，支持 SSE 流式输出和并排对比视图
- **国际化** — 界面支持英文和中文
- **主题** — 系统 / 暗色 / 亮色模式，Fluent 设计风格

## 系统要求

- .NET 10 SDK
- Windows 10+
- [opencode](https://github.com/anomalyco/opencode) 仓库的本地克隆（必须是包含 `packages/opencode/` 目录结构的 git 仓库）
- OpenAI 兼容的 API 端点（用于翻译功能）

## 快速开始

```bash
git clone https://github.com/0x574859/PromptAnalyzer.git
cd PromptAnalyzer
dotnet run
```

首次启动时，会提示选择 opencode 仓库目录。路径保存在 `%AppData%\PromptAnalyzer\config.json` 中，后续可在 **设置** 中修改。

## 配置

所有设置持久化在 `%AppData%\PromptAnalyzer\config.json` 中：

| 字段 | 说明 |
|------|------|
| `Endpoint` | OpenAI 兼容的 API 基础 URL |
| `ApiKey` | 翻译用的 API 密钥 |
| `Model` | 模型名称（如 `gpt-4o-mini`） |
| `TargetLanguage` | 翻译目标语言 |
| `UiLanguage` | 界面语言（`EN` / `ZH`） |
| `Theme` | 外观主题（`System` / `Dark` / `Light`） |
| `TimeZone` | 提交日期的时区 ID |
| `OpenCodePath` | opencode 仓库根目录 |

## 项目结构

```
PromptAnalyzer/
├── MainWindow.xaml / .cs     主界面布局和事件处理
├── RepoPickerDialog.xaml     仓库路径选择对话框
├── App.xaml                  Fluent 主题 + 样式覆盖
├── Models/
│   ├── LlmConfig.cs          配置模型
│   └── GitCommit.cs          带时区支持的提交模型
├── Services/
│   ├── GitService.cs          单次调用 git log 解析
│   ├── PromptLoader.cs       提示词文件发现和加载
│   ├── LlmService.cs         SSE 流式翻译
│   ├── I18N.cs               中英文字符串表
│   └── ConfigService.cs      JSON 配置持久化
└── LICENSE                   MIT 许可证
```

## 许可证

本项目基于 [MIT 许可证](LICENSE) 开源。

Copyright (c) 2026 0x574859
