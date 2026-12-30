using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator
{
    internal sealed class UiItem
    {
        public string Id;
        public string Text;
        public UiItem(string id, string text) { Id = id; Text = text; }
        public override string ToString() { return Text; }
    }

    internal sealed class PromptDialog : Form
    {
        private readonly TextBox box;

        private PromptDialog(string title, string label, string initial)
        {
            Text = title;
            Theme.StyleForm(this);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(430, 145);
            MaximizeBox = false;
            MinimizeBox = false;
            Label caption = new Label();
            caption.Text = label;
            caption.SetBounds(16, 14, 390, 24);
            box = new TextBox();
            box.Text = initial ?? "";
            box.SetBounds(16, 42, 398, 28);
            Button ok = new Button();
            ok.Text = "确定";
            ok.SetBounds(234, 92, 86, 32);
            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(328, 92, 86, 32);
            ok.Click += delegate
            {
                if (box.Text.Trim().Length == 0)
                {
                    MessageBox.Show(this, "内容不能为空。", title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };
            AcceptButton = ok;
            CancelButton = cancel;
            Controls.AddRange(new Control[] { caption, box, ok, cancel });
        }

        internal static string Ask(IWin32Window owner, string title, string label, string initial)
        {
            using (PromptDialog dialog = new PromptDialog(title, label, initial))
            {
                return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.box.Text.Trim() : null;
            }
        }
    }

    internal sealed class ImportDialog : Form
    {
        private readonly TextBox nameBox;
        private readonly TextBox descriptionBox;
        private readonly ComboBox categoryBox;
        private readonly CheckedListBox excludedList;
        public string TemplateName { get; private set; }
        public string TemplateDescription { get; private set; }
        public string CategoryId { get; private set; }
        public HashSet<string> IncludedExclusions { get; private set; }
        public string SourceDirectory { get; private set; }

        internal ImportDialog(LibraryService service, string sourceDirectory)
        {
            SourceDirectory = sourceDirectory;
            IncludedExclusions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Text = "从文件夹制作模板";
            Theme.StyleForm(this);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(700, 590);
            MinimizeBox = false;
            MaximizeBox = false;

            AddLabel("模板名称：", 16, 18);
            nameBox = new TextBox();
            nameBox.SetBounds(110, 14, 330, 28);
            nameBox.Text = new DirectoryInfo(sourceDirectory).Name;
            Controls.Add(nameBox);
            AddLabel("分类：", 460, 18);
            categoryBox = new ComboBox();
            categoryBox.DropDownStyle = ComboBoxStyle.DropDownList;
            categoryBox.SetBounds(510, 14, 170, 28);
            List<CategoryRecord> categories = service.Categories;
            for (int i = 0; i < categories.Count; i++)
                categoryBox.Items.Add(new UiItem(categories[i].Id, categories[i].Name));
            string defaultCategory = service.Settings.DefaultCategoryId;
            for (int i = 0; i < categoryBox.Items.Count; i++)
                if (((UiItem)categoryBox.Items[i]).Id == defaultCategory) categoryBox.SelectedIndex = i;
            if (categoryBox.SelectedIndex < 0 && categoryBox.Items.Count > 0) categoryBox.SelectedIndex = 0;
            Controls.Add(categoryBox);

            AddLabel("模板说明：", 16, 56);
            descriptionBox = new TextBox();
            descriptionBox.Multiline = true;
            descriptionBox.ScrollBars = ScrollBars.Vertical;
            descriptionBox.SetBounds(110, 52, 570, 62);
            descriptionBox.Text = "从文件夹“" + new DirectoryInfo(sourceDirectory).Name + "”导入的文件模板。";
            Controls.Add(descriptionBox);

            Label sourceLabel = new Label();
            sourceLabel.Text = "来源：" + sourceDirectory;
            sourceLabel.AutoEllipsis = true;
            sourceLabel.SetBounds(16, 124, 664, 24);
            Controls.Add(sourceLabel);

            Label hint = new Label();
            hint.Text = "以下是默认排除项。勾选表示仍要导入；勾选目录会包含整个子树。符号链接永不导入。";
            hint.SetBounds(16, 158, 664, 24);
            Controls.Add(hint);

            excludedList = new CheckedListBox();
            excludedList.SetBounds(16, 188, 664, 300);
            excludedList.CheckOnClick = true;
            List<FileEntry> scan = FileTreeUtility.ScanImport(sourceDirectory, new HashSet<string>());
            int hiddenLinks = 0;
            for (int i = 0; i < scan.Count; i++)
            {
                FileEntry entry = scan[i];
                if (entry.IsSymbolicLink) { hiddenLinks++; continue; }
                if (!entry.IsExcluded) continue;
                excludedList.Items.Add(new ExcludedUiItem(entry));
            }
            if (excludedList.Items.Count == 0)
            {
                excludedList.Items.Add("（没有默认排除项）");
                excludedList.Enabled = false;
            }
            Controls.Add(excludedList);
            Label note = new Label();
            note.SetBounds(16, 496, 664, 32);
            note.Text = "文件夹中的脚本只会被复制，不会在导入或生成时执行。" + (hiddenLinks > 0 ? " 已跳过 " + hiddenLinks + " 个符号链接。" : "");
            Controls.Add(note);

            Button ok = Theme.PrimaryButton("制作模板");
            ok.SetBounds(478, 538, 98, 34);
            Button cancel = Theme.SecondaryButton("取消");
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(586, 538, 90, 34);
            ok.Click += Ok_Click;
            AcceptButton = ok;
            CancelButton = cancel;
            Controls.AddRange(new Control[] { ok, cancel });
        }

        private void AddLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, 92, 24);
            Controls.Add(label);
        }

        private void Ok_Click(object sender, EventArgs e)
        {
            if (nameBox.Text.Trim().Length == 0)
            {
                MessageBox.Show(this, "请输入模板名称。", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (categoryBox.SelectedItem == null)
            {
                MessageBox.Show(this, "请选择分类。", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            TemplateName = nameBox.Text.Trim();
            TemplateDescription = descriptionBox.Text.Trim();
            CategoryId = ((UiItem)categoryBox.SelectedItem).Id;
            IncludedExclusions.Clear();
            if (excludedList.Enabled)
            {
                for (int i = 0; i < excludedList.Items.Count; i++)
                {
                    if (excludedList.GetItemChecked(i))
                    {
                        ExcludedUiItem item = excludedList.Items[i] as ExcludedUiItem;
                        if (item != null) IncludedExclusions.Add(item.Entry.RelativePath);
                    }
                }
            }
            DialogResult = DialogResult.OK;
            Close();
        }

        private sealed class ExcludedUiItem
        {
            public FileEntry Entry;
            public ExcludedUiItem(FileEntry entry) { Entry = entry; }
            public override string ToString()
            {
                return "[" + Entry.ExclusionReason + "] " + Entry.RelativePath + (Entry.IsDirectory ? "/" : "");
            }
        }
    }

    internal sealed class CategoryManagerForm : Form
    {
        private readonly LibraryService service;
        private readonly ListBox list;
        public bool Changed { get; private set; }

        internal CategoryManagerForm(LibraryService service)
        {
            this.service = service;
            Theme.StyleForm(this);
            Text = "管理分类";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 470);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Label title = Theme.Title("管理分类");
            title.Location = new Point(24, 20);
            Controls.Add(title);
            Label hint = Theme.Muted("分类用来整理模板，不影响生成的文件。内置分类不能改名或删除；删除分类前要先把其中的模板移到其他分类。");
            hint.SetBounds(26, 62, 468, 42);
            Controls.Add(hint);
            list = new ListBox();
            list.SetBounds(24, 112, 472, 250);
            list.Font = new Font("Microsoft YaHei UI", 10F);
            list.IntegralHeight = false;
            Controls.Add(list);
            RoundedButton add = Theme.PrimaryButton("新增分类");
            add.SetBounds(24, 378, 96, 34);
            add.Click += delegate
            {
                string name = PromptDialog.Ask(this, "新增分类", "分类名称：", "");
                if (name == null) return;
                try { service.AddCategory(name); Changed = true; Reload(); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "新增分类", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            RoundedButton rename = Theme.SecondaryButton("改名");
            rename.SetBounds(128, 378, 70, 34);
            rename.Click += delegate
            {
                CategoryRecord c = Selected();
                if (c == null) return;
                if (c.Builtin) { MessageBox.Show(this, "内置分类不能改名。", "内置分类", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                string name = PromptDialog.Ask(this, "分类改名", "新的分类名称：", c.Name);
                if (name == null) return;
                try { service.RenameCategory(c.Id, name); Changed = true; Reload(); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "分类改名", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            RoundedButton delete = Theme.SecondaryButton("删除");
            delete.Danger = true;
            delete.SetBounds(206, 378, 64, 34);
            delete.Click += delegate
            {
                CategoryRecord c = Selected();
                if (c == null) return;
                if (c.Builtin) { MessageBox.Show(this, "内置分类不能删除。", "内置分类", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                if (MessageBox.Show(this, "确定删除分类“" + c.Name + "”吗？分类里不能还有模板。", "删除分类", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try { service.DeleteCategory(c.Id); Changed = true; Reload(); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "删除分类", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            RoundedButton makeDefault = Theme.SecondaryButton("设为默认分类");
            makeDefault.SetBounds(278, 378, 120, 34);
            makeDefault.Click += delegate
            {
                CategoryRecord c = Selected();
                if (c == null) return;
                try { service.SetDefaultCategory(c.Id); Changed = true; MessageBox.Show(this, "以后新建或导入模板时，会预选“" + c.Name + "”。", "默认分类", MessageBoxButtons.OK, MessageBoxIcon.Information); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "设置默认分类", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            RoundedButton close = Theme.SecondaryButton("关闭");
            close.SetBounds(406, 378, 76, 34);
            close.DialogResult = DialogResult.OK;
            Controls.AddRange(new Control[] { add, rename, delete, makeDefault, close });
            AcceptButton = close;
            CancelButton = close;
            Reload();
        }

        private CategoryRecord Selected()
        {
            UiItem item = list.SelectedItem as UiItem;
            if (item == null) { MessageBox.Show(this, "请先选择一个分类。", Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return null; }
            return service.GetCategory(item.Id);
        }

        private void Reload()
        {
            list.Items.Clear();
            List<CategoryRecord> categories = service.Categories;
            for (int i = 0; i < categories.Count; i++)
            {
                string label = categories[i].Name + (categories[i].Builtin ? "   · 内置" : "");
                list.Items.Add(new UiItem(categories[i].Id, label));
            }
        }
    }
}
