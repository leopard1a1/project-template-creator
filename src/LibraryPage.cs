using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator
{
    internal sealed class LibraryPage : UserControl
    {
        private readonly LibraryService service;
        private readonly TextBox searchBox;
        private readonly FlowLayoutPanel chipsPanel;
        private readonly FlowLayoutPanel cardsPanel;
        private readonly Label statusLabel;
        private readonly Label countLabel;
        private string categoryFilter = "";
        public event Action<string> TemplateUseRequested;
        public event Action DataChanged;

        internal IList<TemplateCard> Cards
        {
            get
            {
                List<TemplateCard> list = new List<TemplateCard>();
                foreach (Control c in cardsPanel.Controls) { TemplateCard card = c as TemplateCard; if (card != null) list.Add(card); }
                return list;
            }
        }

        internal LibraryPage(LibraryService service)
        {
            this.service = service;
            Dock = DockStyle.Fill;
            BackColor = Theme.Canvas;
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.Padding = new Padding(30, 22, 30, 18);
            root.BackColor = Theme.Canvas;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            Controls.Add(root);

            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            Label title = Theme.Title("模板库");
            title.Location = new Point(0, 0);
            Label subtitle = Theme.Muted("把常用工程结构保存成模板；新建时选一下就能用。内置模板可以先复制再修改。");
            subtitle.Location = new Point(2, 58);
            countLabel = Theme.Muted("");
            countLabel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            header.Controls.AddRange(new Control[] { title, subtitle, countLabel });
            header.Resize += delegate { countLabel.Location = new Point(Math.Max(0, header.Width - countLabel.Width), 8); };
            root.Controls.Add(header, 0, 0);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.WrapContents = false;
            actions.BackColor = Theme.Canvas;
            RoundedButton import = Theme.PrimaryButton("从文件夹制作模板");
            import.Width = 168;
            import.Height = 34;
            import.Click += Import_Click;
            RoundedButton create = Theme.SecondaryButton("新建文件夹结构模板");
            create.Width = 168;
            create.Height = 34;
            create.Click += NewStructure_Click;
            RoundedButton categories = Theme.SecondaryButton("管理分类");
            categories.Width = 108;
            categories.Height = 34;
            categories.Click += ManageCategories_Click;
            actions.Controls.AddRange(new Control[] { import, create, categories });
            root.Controls.Add(actions, 0, 1);

            Panel filters = new Panel();
            filters.Dock = DockStyle.Fill;
            filters.BackColor = Theme.Canvas;
            chipsPanel = new FlowLayoutPanel();
            chipsPanel.Dock = DockStyle.Fill;
            chipsPanel.WrapContents = false;
            chipsPanel.AutoScroll = true;
            chipsPanel.BackColor = Theme.Canvas;
            searchBox = new TextBox();
            searchBox.Width = 210;
            searchBox.ForeColor = Color.Gray;
            searchBox.Text = "搜索模板";
            searchBox.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            searchBox.Enter += delegate { if (searchBox.ForeColor == Color.Gray) { searchBox.Text = ""; searchBox.ForeColor = Theme.Text; } };
            searchBox.Leave += delegate { if (searchBox.Text.Trim().Length == 0) { searchBox.Text = "搜索模板"; searchBox.ForeColor = Color.Gray; } };
            searchBox.TextChanged += delegate { if (searchBox.ForeColor != Color.Gray) RefreshCards(); };
            filters.Controls.Add(chipsPanel);
            filters.Controls.Add(searchBox);
            filters.Resize += delegate { searchBox.Location = new Point(Math.Max(0, filters.Width - searchBox.Width - DpiScaling.S(this, 2)), DpiScaling.S(this, 6)); };
            root.Controls.Add(filters, 0, 2);

            cardsPanel = new FlowLayoutPanel();
            cardsPanel.Dock = DockStyle.Fill;
            cardsPanel.AutoScroll = true;
            cardsPanel.WrapContents = true;
            cardsPanel.BackColor = Theme.Canvas;
            cardsPanel.Padding = new Padding(0, 10, 0, 10);
            root.Controls.Add(cardsPanel, 0, 3);

            statusLabel = new Label();
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.ForeColor = Theme.AccentDark;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            root.Controls.Add(statusLabel, 0, 4);
        }

        internal void RefreshFromService()
        {
            BuildChips();
            RefreshCards();
        }

        private void BuildChips()
        {
            chipsPanel.SuspendLayout();
            chipsPanel.Controls.Clear();
            List<TemplateRecord> all = service.Templates;
            AddChip("", "全部 " + all.Count);
            List<CategoryRecord> categories = service.Categories;
            for (int i = 0; i < categories.Count; i++)
            {
                int count = 0;
                for (int t = 0; t < all.Count; t++) if (all[t].CategoryId == categories[i].Id) count++;
                if (count > 0) AddChip(categories[i].Id, categories[i].Name + " " + count);
            }
            chipsPanel.ResumeLayout();
        }

        private void AddChip(string id, string text)
        {
            RoundedButton chip = new RoundedButton();
            chip.Text = text;
            chip.Primary = categoryFilter == id;
            chip.Font = Theme.SmallFont;
            chip.Height = DpiScaling.S(this, 30);
            chip.Width = Math.Max(DpiScaling.S(this, 66), TextRenderer.MeasureText(text, Theme.SmallFont).Width + DpiScaling.S(this, 30));
            chip.Margin = new Padding(0, 0, DpiScaling.S(this, 8), 0);
            chip.Click += delegate { categoryFilter = id; BuildChips(); RefreshCards(); };
            chipsPanel.Controls.Add(chip);
        }

        private bool Matches(TemplateRecord t, string search)
        {
            if (categoryFilter.Length > 0 && t.CategoryId != categoryFilter) return false;
            if (search.Length == 0) return true;
            string haystack = t.Name + " " + t.Description + " " + service.CategoryName(t.CategoryId);
            return haystack.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void RefreshCards()
        {
            string search = searchBox.ForeColor == Color.Gray ? "" : searchBox.Text.Trim();
            cardsPanel.SuspendLayout();
            cardsPanel.Controls.Clear();
            List<TemplateRecord> all = service.Templates;
            int shown = 0;
            for (int i = 0; i < all.Count; i++)
            {
                TemplateRecord t = all[i];
                if (!Matches(t, search)) continue;
                TemplateCard card = new TemplateCard(service, t, this, service.Settings.DefaultTemplateId == t.Id);
                cardsPanel.Controls.Add(card);
                DpiScaling.ScaleNewControlTree(card);
                shown++;
            }
            if (shown == 0)
            {
                Label empty = Theme.Muted("没有找到模板。清空搜索或切换分类，也可以点上方“从文件夹制作模板”。");
                empty.AutoSize = true;
                empty.Margin = new Padding(4, 18, 0, 0);
                cardsPanel.Controls.Add(empty);
            }
            cardsPanel.ResumeLayout();
            countLabel.Text = "共 " + all.Count + " 个模板";
        }

        private void Changed(string message)
        {
            statusLabel.Text = message;
            RefreshFromService();
            if (DataChanged != null) DataChanged();
        }

        internal void UseTemplate(string id)
        {
            if (TemplateUseRequested != null) TemplateUseRequested(id);
        }

        internal void Duplicate(TemplateRecord template)
        {
            try
            {
                TemplateRecord copy = service.DuplicateTemplate(template.Id);
                Changed("已复制为“" + copy.Name + "”。现在可以编辑这个副本。");
                using (TemplateEditForm editor = new TemplateEditForm(service, copy, false))
                {
                    if (editor.ShowDialog(FindForm()) == DialogResult.OK) Changed("模板副本已保存。");
                }
            }
            catch (Exception ex) { ShowError("复制失败：" + ex.Message); }
        }

        internal void EditTemplate(TemplateRecord template)
        {
            if (service.IsBuiltin(template.Id))
            {
                Duplicate(template);
                return;
            }
            using (TemplateEditForm editor = new TemplateEditForm(service, template, false))
                if (editor.ShowDialog(FindForm()) == DialogResult.OK) Changed("模板“" + template.Name + "”已保存。");
        }

        internal void SetDefault(TemplateRecord template)
        {
            try { service.SetDefaultTemplate(template.Id); Changed("下次打开创建页时，会优先选择“" + template.Name + "”。"); }
            catch (Exception ex) { ShowError("设置失败：" + ex.Message); }
        }

        internal void OpenContent(TemplateRecord template)
        {
            if (template.Type != TemplateTypes.Files) { statusLabel.Text = "文件夹结构模板没有额外的内容文件夹，可以在“编辑”里修改目录。"; return; }
            if (service.IsBuiltin(template.Id)) { statusLabel.Text = "内置模板只读。先“复制后修改”，在副本里调整文件内容。"; return; }
            string content = service.GetContentDirectory(template);
            if (!Directory.Exists(content)) { statusLabel.Text = "内容文件夹不存在：" + content; return; }
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + content + "\"") { UseShellExecute = true });
                statusLabel.Text = "已打开模板内容文件夹。修改文件后，回到这里继续使用即可。";
            }
            catch (Exception ex) { ShowError("无法打开文件夹：" + ex.Message); }
        }

        internal void DeleteTemplate(TemplateRecord template)
        {
            if (service.IsBuiltin(template.Id)) { statusLabel.Text = "内置模板不能删除。"; return; }
            if (MessageBox.Show(FindForm(), "确定删除自定义模板“" + template.Name + "”吗？\r\n\r\n原始导入文件夹和已经创建的工程不会受影响，程序会在本机保留一份模板备份。",
                "删除模板", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try { service.DeleteCustomTemplate(template.Id); Changed("已删除模板“" + template.Name + "”，已创建的工程不受影响。"); }
                catch (Exception ex) { ShowError("删除失败：" + ex.Message); }
            }
        }

        private void NewStructure_Click(object sender, EventArgs e)
        {
            TemplateRecord draft = TemplateRecord.CreateEmpty(TemplateTypes.Structure);
            draft.Name = "我的文件夹模板";
            draft.CategoryId = service.Settings.DefaultCategoryId;
            draft.Description = "按自定义文件夹结构创建工程，可以附加说明文档。";
            draft.Structure.Title = "工程说明";
            draft.Structure.ReadmeDescription = "本说明记录目录用途和使用约定。";
            using (TemplateEditForm editor = new TemplateEditForm(service, draft, true))
                if (editor.ShowDialog(FindForm()) == DialogResult.OK) Changed("已创建文件夹结构模板。");
        }

        private void Import_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog folder = new FolderBrowserDialog();
            folder.Description = "选择一个已有的工程文件夹，把它做成模板";
            folder.ShowNewFolderButton = false;
            if (folder.ShowDialog(FindForm()) != DialogResult.OK) return;
            try
            {
                FileTreeUtility.ScanImport(folder.SelectedPath, new HashSet<string>());
                using (ImportDialog dialog = new ImportDialog(service, folder.SelectedPath))
                {
                    if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                    TemplateRecord record = service.ImportFileTemplate(dialog.TemplateName, dialog.CategoryId,
                        dialog.TemplateDescription, dialog.SourceDirectory, dialog.IncludedExclusions);
                    Changed("已把文件夹“" + new DirectoryInfo(dialog.SourceDirectory).Name + "”做成模板，可以直接使用。");
                }
            }
            catch (Exception ex) { ShowError("无法导入这个文件夹：" + ex.Message); }
        }

        private void ManageCategories_Click(object sender, EventArgs e)
        {
            using (CategoryManagerForm dialog = new CategoryManagerForm(service))
            {
                dialog.ShowDialog(FindForm());
                if (dialog.Changed)
                {
                    if (service.GetCategory(categoryFilter) == null) categoryFilter = "";
                    Changed("分类已更新。");
                }
            }
        }

        private void ShowError(string message)
        {
            statusLabel.ForeColor = Theme.Danger;
            statusLabel.Text = message;
            System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
            timer.Interval = 5000;
            timer.Tick += delegate { timer.Stop(); timer.Dispose(); if (statusLabel.Text == message) statusLabel.ForeColor = Theme.AccentDark; };
            timer.Start();
        }
    }

    internal sealed class TemplateCard : CardPanel
    {
        internal readonly TemplateRecord Template;
        internal readonly RoundedButton UseButton;
        internal readonly RoundedButton EditButton;
        internal readonly RoundedButton MoreButton;

        internal TemplateCard(LibraryService service, TemplateRecord template, LibraryPage page, bool isDefault)
        {
            Template = template;
            Width = 296;
            Height = 206;
            Padding = new Padding(18);
            Margin = new Padding(0, 0, 14, 14);
            PictureBox icon = new PictureBox();
            icon.Size = new Size(26, 26);
            icon.Location = new Point(18, 15);
            icon.SizeMode = PictureBoxSizeMode.Zoom;
            icon.BackColor = Color.Transparent;
            icon.Image = AppIcons.Get(AppIcons.TemplateIcon(template));
            Label title = new Label();
            title.Text = template.Name;
            title.Font = Theme.CardTitleFont;
            title.ForeColor = Theme.Text;
            title.AutoSize = false;
            title.AutoEllipsis = true;
            title.SetBounds(54, 16, 208, 25);
            Label meta = Theme.Muted(service.CategoryName(template.CategoryId) + " · " + TemplateTypes.DisplayName(template.Type));
            meta.AutoSize = false;
            meta.AutoEllipsis = true;
            meta.SetBounds(18, 42, 250, 22);
            Label desc = Theme.Muted(template.Description);
            desc.AutoSize = false;
            desc.AutoEllipsis = true;
            desc.SetBounds(18, 68, 266, 48);
            Label badges = new Label();
            badges.Text = (template.Source == TemplateSources.Builtin ? "内置 · 只读" : "我的模板") + (isDefault ? " · 默认" : "");
            badges.Font = Theme.SmallFont;
            badges.ForeColor = service.IsBuiltin(template.Id) ? Theme.MutedText : Theme.AccentDark;
            badges.AutoSize = true;
            badges.Location = new Point(18, 119);
            UseButton = new RoundedButton();
            UseButton.Text = "使用模板";
            UseButton.Primary = true;
            UseButton.Font = Theme.SmallFont;
            UseButton.SetBounds(18, 152, 82, 32);
            UseButton.Click += delegate { page.UseTemplate(template.Id); };
            EditButton = new RoundedButton();
            EditButton.Text = service.IsBuiltin(template.Id) ? "复制后修改" : "编辑";
            EditButton.Font = Theme.SmallFont;
            EditButton.SetBounds(106, 152, 96, 32);
            EditButton.Click += delegate
            {
                if (service.IsBuiltin(template.Id)) page.Duplicate(template);
                else page.EditTemplate(template);
            };
            MoreButton = new RoundedButton();
            MoreButton.Text = "更多";
            MoreButton.Font = Theme.SmallFont;
            MoreButton.SetBounds(208, 152, 76, 32);
            MoreButton.Click += delegate
            {
                ContextMenuStrip menu = new ContextMenuStrip();
                menu.Items.Add("设为默认模板", null, delegate { page.SetDefault(template); });
                if (!service.IsBuiltin(template.Id)) menu.Items.Add("复制模板", null, delegate { page.Duplicate(template); });
                if (template.Type == TemplateTypes.Files) menu.Items.Add("打开模板内容文件夹", null, delegate { page.OpenContent(template); });
                if (!service.IsBuiltin(template.Id))
                {
                    menu.Items.Add(new ToolStripSeparator());
                    menu.Items.Add("删除模板", null, delegate { page.DeleteTemplate(template); });
                }
                menu.Show(MoreButton, new Point(0, MoreButton.Height));
            };
            Controls.AddRange(new Control[] { icon, title, meta, desc, badges, UseButton, EditButton, MoreButton });
        }
    }
}
