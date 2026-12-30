# 样板使用约定（给 AI 与会话）

本目录是“AI 生成应用基本样板”。新建应用时，复制整个样板文件夹，然后把 `{{projectName}}` 重命名为实际项目名，并填写其中的配置。

## 开始开发前必须阅读
- 源码项目是包含 `project.config.json` 的目录（模板中为 `{{projectName}}`）。
- 先读源码项目下的 `AGENTS.md`、`README.md`、`project.config.json`，再开始开发。
- 原有需求、PRD、开发计划、页面结构与交互设计稿的流程和目录保持不变：各版本文件仍写入对应文件夹。

## 完成定义
- 任何代码改动后，必须遵循源码项目 `AGENTS.md` 的收尾流程，并通过 `scripts\release-local.ps1` 完成：构建 → 测试 → 安装到 `D:\Works\<installSubdir>`（`installRoot` 默认 `D:\Works`）→ 校验。
- 严禁把 `dist` 目录中可能带 Low 完整性标签的 exe 直接运行来充当最终验收；最终验收以安装副本和桌面/项目根目录快捷方式为准。
- 如果 DSH 沙箱阻止写入安装目录或读取完整性标签，应如实报告并申请完整权限，或请用户在普通 PowerShell 中执行同一命令；不能跳过校验或假称通过。
- 只有用户明确要求时才执行 git commit、tag、push 或 GitHub Release；不提交 exe、安装副本、证书、私钥、PFX、`.lnk` 与本机状态文件。
