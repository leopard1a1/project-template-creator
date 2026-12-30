# {{displayName}}

> 项目说明模板：请把占位符替换为实际内容；`{{displayName}}` 应与 `project.config.json` 的 `displayName` 一致。

## 项目简介

（待填写：用途、主要功能、技术栈、面向用户）

## 目录说明

- 源码与资源目录：按实际技术栈创建（例如 `src/`、`assets/`）。
- `scripts\build.ps1`：项目实际构建脚本，产出 `dist\<exeName>`；需要时在此完成签名。
- `scripts\release-local.ps1`：一条命令完成构建 → 测试 → 安装 → 校验。
- `project.config.json`：应用名、exe 名、安装目录、快捷方式与脚本配置。
- `tests\`：自动化测试（如项目需要）。

## 构建与验收

1. 填写 `project.config.json`，确保没有 `__...__` 占位符。
2. 实现 `scripts\build.ps1`，使最终 exe 输出到 `distDir\exeName`。
3. 在普通 PowerShell 中运行：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\release-local.ps1
   ```

4. 脚本通过后，由用户通过桌面或项目根目录的快捷方式启动安装副本。安装位置：

   ```text
   D:\Works\<installSubdir>\<exeName>
   ```

   安装根目录由 `project.config.json` 的 `installRoot` 指定（模板默认 `D:\Works`），每个项目使用独立的 `installSubdir` 文件夹。

5. 不要直接运行 `dist` 中的 exe 来验收托盘、通知区域、用户目录写入或快捷方式；它们可能带 Low 完整性标签。

详细约定见 `AGENTS.md`。
