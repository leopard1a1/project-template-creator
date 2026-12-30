# 项目开发约定（AI 生成应用样板）

本文件是项目级约定。开始开发前先阅读 `README.md`、`project.config.json` 和本文件。

## 1. 完成定义（必须全部满足）

1. `project.config.json` 已填写真实配置，不含 `__...__` 占位符。
2. `scripts/build.ps1`（或配置的 `buildScript`）已按项目技术栈实现，产出与 `distDir` / `exeName` 一致的 exe；签名等步骤由构建脚本负责。
3. 如配置了 `testScript`，自动测试通过；未配置时应明确说明没有自动测试。
4. 在普通权限的 PowerShell 中运行：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\release-local.ps1
   ```

   全部步骤通过，最后显示“本地安装验收通过”。
5. 由用户通过桌面或项目根目录快捷方式启动安装副本，确认版本号、图标/托盘以及核心功能。
6. 交付说明中写明：安装路径、文件版本、SHA-256、测试与验收结果；未完成或无法验证的项如实说明。

## 2. Low 完整性规则（必须遵守）

- DSH 工作区或带完整性隔离的目录中构建出的 exe 可能带 Windows Low 完整性标签。**不要直接运行 `dist` 里的 exe 作为最终验收**：托盘图标、通知区域、快捷方式启动行为、写入普通用户目录等都可能失败。
- 最终运行位置固定为 `<installRoot>\<installSubdir>\<exeName>`（模板默认 `installRoot` 为 `D:\Works`，即 `D:\Works\<installSubdir>\<exeName>`），由 `scripts\install-local.ps1` 复制并更新快捷方式。
- 验收只认安装副本和指向它的快捷方式；不能只看 `dist`、只跑单元测试，或只看脚本输出而不做人工确认。
- 不要通过关闭 UIPI、修改系统安全策略、降低系统安全设置来绕过限制。
- 如果在 DSH 沙箱内执行 `release-local.ps1` 时出现安装目录写入被拒、无法读取完整性标签、或无法确认安装副本不是 Low：**不要跳过校验、不要假称通过**。应在 DSH 中申请完整权限重试，或明确请用户在普通 PowerShell 中运行同一命令。
- 不要在 DSH 沙箱内用 `-Run` 或直接启动安装副本代替人工验收；最终由用户通过快捷方式启动。

## 3. 固定流程

需求 → 需求确认稿 → PRD → 开发计划 → 页面/交互设计（如需要）→ 开发 → 自动测试 → `scripts\release-local.ps1` → 用户通过快捷方式验收 → 用户确认后再发布（Git / Release）。

新增功能或需求变更先记录并请用户确认；不要擅自增加用户未要求的功能。

## 4. 发布约定

- 只有用户明确要求时才执行 `git commit`、`git tag`、`git push` 或 GitHub Release。
- 不提交 exe、安装目录、证书、私钥、PFX、`.lnk`、测试产物和本机状态文件；按 `.gitignore` 排除。
- Release 附件只上传构建产物和校验文件，绝不上传私钥或本机签名信息。
- 发布前确认版本号一致，并以用户指定的标签/版本为准。

## 5. 目录与配置约定

- `project.config.json` 是应用名称、exe、安装目录、快捷方式与脚本的唯一配置来源；改配置时同步更新 `README.md` 里的说明。
- `scripts\build.ps1` 只负责构建（以及签名），不要在其中启动 exe 作为验收。
- `scripts\release-local.ps1` 是收尾总入口，不要绕过它只手动复制文件后宣称完成。
- 源码、资源、测试目录按所选技术栈组织；构建产物输出到 `distDir`，不要提交到 Git。
