using System;
using System.Drawing;
using System.Windows.Forms;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator
{
    internal sealed class HelpPage : UserControl
    {
        private readonly FlowLayoutPanel root;

        internal HelpPage()
        {
            Dock = DockStyle.Fill;
            BackColor = Theme.Canvas;
            root = new FlowLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.FlowDirection = FlowDirection.TopDown;
            root.WrapContents = false;
            root.AutoScroll = true;
            root.Padding = new Padding(32, 24, 32, 24);
            root.BackColor = Theme.Canvas;
            Controls.Add(root);
            Label title = Theme.Title("使用说明");
            title.AutoSize = true;
            title.Margin = new Padding(0, 0, 0, 4);
            root.Controls.Add(title);
            Label subtitle = Theme.Muted("遇到不确定的选项时看这里。日常创建只需要选模板、填名字和保存位置。");
            subtitle.AutoSize = true;
            subtitle.Margin = new Padding(2, 0, 0, 16);
            root.Controls.Add(subtitle);
            AddSection("三步创建第一个工程",
                "1. 在“创建工程”里选一张模板卡片。\r\n" +
                "2. 填写项目名字。保存位置已经预填“文档\\工程模板”，可以直接用，也可以点“浏览”换位置。\r\n" +
                "3. 需要填写的内容都有 * 标记；其他内容保留默认值即可。点击“创建工程”，成功后可以直接打开文件夹。\r\n\r\n" +
                "如果只想改文件夹名称，展开“自定义文件夹名称”即可。直接修改会切换为手动名称；点“恢复默认名称”可以重新按模板规则生成。");
            AddSection("模板和分类有什么区别",
                "模板决定“会生成什么”：哪些文件夹、哪些文件，以及文件里的内容。\r\n" +
                "分类只是整理模板用的标签，例如“视频创作”“应用开发”，不会改变生成结果。\r\n\r\n" +
                "本程序有两类模板：\r\n" +
                "· 文件夹结构：创建一组空文件夹，并可附带一份说明文档。\r\n" +
                "· 完整工程：复制一套已有文件，例如 AI 应用样板的脚本、配置和文档，并把名称等占位内容替换成你填写的内容。\r\n\r\n" +
                "内置模板是只读的。想修改时，在“模板库”点“复制后修改”，改动只影响你的副本。");
            AddSection("项目名字、工程名称和保存位置",
                "“项目名字”是你这次输入的名称。“工程名称”是最终新建的文件夹名称。\r\n" +
                "视频工程默认会在工程名称前加 Video_日期_；AI 应用工程默认直接使用项目名字。\r\n" +
                "“保存位置”是放新工程文件夹的父文件夹，程序不会覆盖里面已有的同名文件夹。\r\n" +
                "第一次使用预填的“文档\\工程模板”会在你第一次点创建时自动建立。以后也可以到“设置”修改默认保存位置。");
            AddSection("如何把自己的文件夹做成模板",
                "打开“模板库”，点“从文件夹制作模板”，按向导选择文件夹、确认会复制哪些内容、再填写名称和分类。\r\n\r\n" +
                "默认会跳过 Git、IDE 缓存、构建输出和常见的密钥或签名材料，避免把不必要的文件或敏感文件带进模板。向导第二步可以展开查看并勾选仍要导入的项目；符号链接始终不会导入。\r\n" +
                "原始文件夹只读。导入后得到的是模板库里的独立副本，之后原文件夹变化不会自动覆盖它。");
            AddSection("模板里的可替换内容",
                "完整工程类型的模板可以在文件内容或名称里使用变量，例如把 {{projectName}} 替换成项目名字。程序内置 {{projectName}}（项目名字）、{{outputName}}（最终工程名称）和 {{date}}（当天日期）。\r\n\r\n" +
                "普通创建不需要写这些符号。只有需要进一步定制模板时，才在模板编辑器里添加或修改自己的变量；每个变量都可以设置给用户看的标签、说明和默认值。\r\n" +
                "二进制文件和无法识别编码的文件会按原字节复制，不会乱改内容。");
            AddSection("创建失败或误删模板怎么办",
                "目标文件夹已存在、名称为空、必填内容没填、路径过长或包含不允许的字符时，程序会拒绝创建并说明原因，不会覆盖或合并原文件夹。\r\n" +
                "创建过程先在临时位置完成，中间失败不会留下半成品工程。\r\n\r\n" +
                "删除自定义模板只删除模板库里的副本。程序会先在数据目录的 backups 中留下备份，不动原始导入文件夹和已经创建的工程。内置模板不能删除。");
            AddSection("数据在哪里，是否会上传",
                "所有模板、分类、默认设置和最近工程记录都只保存在本机：%LOCALAPPDATA%\\ProjectTemplateCreator。\r\n" +
                "程序离线运行，不上传模板、文件名或工程内容。签名私钥保存在当前 Windows 用户的证书存储中，不在项目、模板库或数据文件夹里。\r\n" +
                "想备份模板库时，复制这个数据文件夹即可；不要把它当成生成工程的备份。");
            AddSection("托盘图标和启动方式",
                "为了让托盘图标在 Windows 中正常工作，请使用桌面或项目目录的“工程模板创建器”快捷方式启动。\r\n" +
                "快捷方式指向 %LOCALAPPDATA%\\Programs\\ProjectTemplateCreator 下的安装副本。不要直接用开发工作区 dist 文件夹里的 exe 验证托盘，因为那里的文件可能被开发环境标记为低完整性，系统会拒绝它注册托盘。\r\n" +
                "Windows 11 可能把新程序图标收进任务栏右下角的 ^ 隐藏区，可把它拖到可见区域，或在“设置 → 个性化 → 任务栏 → 其他系统托盘图标”中打开显示。");
            root.Resize += delegate { ResizeCards(); };
            ResizeCards();
        }

        private void AddSection(string heading, string body)
        {
            CardPanel card = new CardPanel();
            card.Width = 820;
            Label h = new Label();
            h.Text = heading;
            h.Font = Theme.SectionFont;
            h.ForeColor = Theme.AccentDark;
            h.AutoSize = true;
            h.Location = new Point(22, 18);
            Label text = Theme.Wrap(body, 760, Theme.BaseFont, Theme.Text);
            text.Location = new Point(22, 50);
            card.Controls.Add(h);
            card.Controls.Add(text);
            card.Height = text.Bottom + 22;
            card.Margin = new Padding(0, 0, 0, 14);
            root.Controls.Add(card);
        }

        private void ResizeCards()
        {
            foreach (Control c in root.Controls)
            {
                CardPanel card = c as CardPanel;
                if (card == null) continue;
                int margin = DpiScaling.S(this, 48);
                card.Width = Math.Max(DpiScaling.S(this, 700), root.ClientSize.Width - DpiScaling.S(this, 80));
                foreach (Control child in card.Controls)
                {
                    Label label = child as Label;
                    if (label != null && label.Top >= 50)
                    {
                        int newHeight = TextRenderer.MeasureText(label.Text, label.Font, new Size(Math.Max(DpiScaling.S(this, 300), card.Width - margin), 2000), TextFormatFlags.WordBreak).Height + DpiScaling.S(this, 6);
                        label.Width = Math.Max(DpiScaling.S(this, 300), card.Width - margin);
                        label.Height = newHeight;
                    }
                }
                card.Height = Math.Max(DpiScaling.S(this, 90), card.Controls[card.Controls.Count - 1].Bottom + DpiScaling.S(this, 22));
            }
        }
    }
}
