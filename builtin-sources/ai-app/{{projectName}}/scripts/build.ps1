# 构建脚本模板（必须按项目实际技术栈实现）。
#
# 约定：
#   - 在项目根目录执行，可使用 $PSScriptRoot 定位 scripts 目录。
#   - 最终可执行文件必须输出到 project.config.json 的 distDir 目录下，文件名等于 exeName。
#   - 如需代码签名，也在本脚本内完成；失败时以非零退出码结束。
#   - 不要在本脚本内直接启动 dist 中的 exe 作为验收。
$ErrorActionPreference = 'Stop'
throw '构建脚本尚未实现：请按项目实际构建方式改写 scripts\build.ps1，并确保产出与 project.config.json 的 distDir / exeName 一致。'
