# AI 生成应用基本样板（已加入开发与验收规范）

本样板用于从零创建由 AI 生成、可安装、可验证的 Windows 应用。原有的需求、PRD、开发计划、设计稿流程和目录保持不变；本次新增的是项目级开发约定和“构建 → 测试 → 安装 → 校验”的自动化收尾脚本。

## 目录结构

| 路径 | 用途 |
| --- | --- |
| `各版本需求确认稿件\` | 原有：需求确认稿 |
| `各版本产品需求文档_PRD\` | 原有：各版本 PRD |
| `各版本PRD对应的开发计划\` | 原有：各版本开发计划 |
| `各版本页面结构与交互设计稿件\` | 原有：页面结构与交互设计稿 |
| `{{projectName}}\` | 应用源码与工程目录；创建新应用时重命名为实际项目名 |
| `{{projectName}}\AGENTS.md` | 项目级开发约定：完成定义、Low 完整性规则、发布规则 |
| `{{projectName}}\project.config.json` | 应用名、exe 名、安装目录、快捷方式、构建/测试脚本配置 |
| `{{projectName}}\scripts\build.ps1` | 构建脚本占位；必须按项目技术栈改写 |
| `{{projectName}}\scripts\release-local.ps1` | 一条命令完成构建 → 测试 → 安装 → 校验 |
| `{{projectName}}\scripts\install-local.ps1` | 复制构建产物到 `installRoot` 下的项目安装目录并更新快捷方式 |
| `{{projectName}}\scripts\create-shortcut.ps1` | 创建项目根目录与桌面快捷方式，指向安装副本 |
| `{{projectName}}\scripts\verify-local-setup.ps1` | 校验安装副本、哈希、完整性标签、签名与快捷方式 |
| `{{projectName}}\scripts\common.ps1` | 公共函数：配置校验、路径、SHA-256、完整性标签读取 |
| `AGENTS.md`（根目录） | 让 AI 进入样板后先阅读项目级约定 |
| `PRD要求.txt`、`(替换为项目描述) 需求完善提示词.txt` | 原有：需求与 PRD 流程提示，未改动 |

## 为什么需要这套流程

在 DSH 工作区等带完整性隔离的目录中构建出的 exe 可能带 Windows **Low 完整性标签**。从这种 exe 启动的进程会被 Windows 限制，例如：系统托盘图标注册被拒绝、通知区域 API 返回拒绝访问、无法写入普通用户目录等。换语言或换 IDE 不能解决，因为标签来自文件所在目录，而不是编译器。

因此固定规则是：**源码和构建可以留在工作区，最终运行的 exe 必须安装到普通目录**。默认安装位置为：

```text
D:\Works\<installSubdir>\<exeName>
```

`installRoot` 默认为 `D:\Works`，每个项目使用自己的 `installSubdir` 作为独立安装文件夹（例如 `installRoot=D:\Works`、`installSubdir=MyApp` 时安装到 `D:\Works\MyApp`）。由 `install-local.ps1` 复制并创建快捷方式；`verify-local-setup.ps1` 校验安装副本不带 Low 标签且与构建产物哈希一致。

## 新建应用步骤

1. 复制整个样板文件夹到新的项目位置。
2. 把 `{{projectName}}` 重命名为实际项目名。
3. 编辑项目目录下的 `project.config.json`，替换所有 `__...__` 占位符：
   - `appName`：应用英文标识。
   - `displayName`：显示名称（窗口标题、快捷方式描述等）。
   - `exeName`：最终生成的 exe 文件名，含 `.exe`。
   - `distDir`：构建输出目录，相对项目根目录，默认 `dist`。
   - `installRoot`：安装根目录，默认 `D:\Works`；每个项目安装到其下的 `installSubdir` 文件夹。
   - `installSubdir`：`installRoot` 下的项目安装文件夹名（默认与 `appName` 相同），例如 `installRoot=D:\Works`、`installSubdir=MyApp` 时安装到 `D:\Works\MyApp`。不要与源码项目目录相同或重叠。
   - `shortcutName`：快捷方式名称，不含 `.lnk`。
   - `createProjectShortcut` / `createDesktopShortcut`：是否在项目根目录、桌面创建快捷方式。
   - `requireValidSignature`：是否要求 exe 的 Authenticode 签名状态为 `Valid`。签名逻辑放在项目自己的 `build.ps1` 中。
   - `buildScript` / `buildArgs`：构建脚本路径（PowerShell 脚本）和传给它的参数数组。
   - `testScript`：自动测试脚本路径（PowerShell 脚本）；没有自动测试时填 `""`。
4. 按项目技术栈实现 `scripts\build.ps1`：把最终 exe 输出到 `distDir\exeName`；需要签名时也在这一步完成；失败时返回非零退出码。
5. 如有自动测试，编写 `tests\run-tests.ps1` 并把 `testScript` 设为 `tests/run-tests.ps1`。
6. 告诉 AI：“先阅读项目根目录 `AGENTS.md` 以及源码目录中的 `AGENTS.md`、`README.md`、`project.config.json`，按约定开发和验收。”
7. 收尾时，在**普通 PowerShell**中执行：

   ```powershell
   cd <项目源码目录>
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\release-local.ps1
   ```

   看到“本地安装验收通过”后，由用户通过桌面或项目根目录的快捷方式启动安装副本，确认版本号、图标/托盘和核心功能。
8. 可选参数：`-SkipBuild`、`-SkipTests`、`-SkipInstall`、`-SkipVerify` 用于局部重跑；正式交付不要跳过任何一步。`-Run` 会启动安装副本，建议只在普通 PowerShell 中使用。

## 不同技术栈的适配

脚本不绑定语言或框架。无论用 C#、C++、Java、Python、Go、Rust 还是 Electron，只需要让项目的 `build.ps1` 把最终可执行文件输出到 `distDir\exeName`：

- **C# / WinForms / WPF**：调用 `csc.exe`、`msbuild` 或 `dotnet publish`，把单文件 exe 放到 `dist`。
- **Java + IDEA**：`jpackage` 生成 app-image 或 exe，把启动 exe 和运行时文件一起输出到 `dist`；`distDir` 中的全部内容都会复制到安装目录。
- **Python**：PyInstaller 等工具输出 exe 到 `dist`。
- **C++ / Go / Rust**：编译产物直接输出 exe 到 `dist`。

安装脚本会复制 `distDir` 下的全部内容（包含依赖文件），并以 exe 的 SHA-256 与构建产物比对。

## DSH 沙箱与普通 PowerShell

- 由 DSH 会话运行 `release-local.ps1` 时，如果沙箱拒绝写入安装目录（默认 `D:\Works\<installSubdir>`）或拒绝读取完整性标签，脚本会报错并以非零退出码结束。此时应在 DSH 中申请完整权限重试，或由用户在普通 PowerShell 中运行同一命令；**不要跳过校验或假称通过**。
- 不建议在 DSH 沙箱内使用 `-Run` 或直接启动安装副本作为验收，因为启动的子进程可能仍继承低完整性。托盘图标、快捷方式和核心交互请由用户通过快捷方式实际确认。
- 最终运行和验收始终以安装副本及其快捷方式为准，不以 `dist` 中的 exe 为准。

## 原有流程

- 各版本需求确认稿写入 `各版本需求确认稿件\`。
- 各版本 PRD 写入 `各版本产品需求文档_PRD\`，要求参见原有 `PRD要求.txt`。
- 各版本开发计划写入 `各版本PRD对应的开发计划\`。
- 各版本页面结构与交互设计稿写入 `各版本页面结构与交互设计稿件\`。
- 需求完善提示词与 PRD 要求保持原样，未做修改。

## 设计原则

- 新增文件不覆盖、不改动原有文件夹和提示词文件。
- 安装到 `installRoot`（默认 `D:\Works`）下的项目文件夹，不写系统目录，不修改系统安全策略；若 `D:\Works` 不存在会自动创建，权限不足时可调整 `installRoot` 或授予写入权限。
- 脚本可重复执行；同名但指向其它程序的快捷方式不会被覆盖，而是报告冲突。
- 安装目录不能与源码项目目录相同或互相包含；不会写入已存在且没有本样板安装标记的非空目录。复制后校验 SHA-256；安装副本若被检测为 Low 完整性标签则直接报错。
- 不自动执行 git 提交、打标签、推送或发布，这些动作需要用户明确要求。
