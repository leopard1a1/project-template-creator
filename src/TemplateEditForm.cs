using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator
{
    internal sealed class TemplateEditForm : Form
    {
        private readonly LibraryService service;
        private readonly TemplateRecord original;
        private readonly bool isNew;
        private TextBox nameBox;
        private ComboBox categoryBox;
        private TextBox descriptionBox;
        private TextBox patternBox;
        private CheckBox autoNameCheck;
        private CheckBox generateDocCheck;
        private TextBox titleBox;
        private TextBox introBox;
        private TextBox notesBox;
        private TextBox conventionsBox;
        private TextBox maintenanceBox;
        private TextBox readmeBox;
        private DataGridView activeGrid;
        private DataGridView futureGrid;
        private DataGridView variablesGrid;

        public bool Saved { get; private set; }

        internal TemplateEditForm(LibraryService service, TemplateRecord record, bool isNew)
        {
            this.service = service;
            this.isNew = isNew;
            original = LibraryService.Clone(record);
            Text = isNew ? "新建结构模板" : "编辑模板 - " + original.Name;
            Theme.StyleForm(this);
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(940, 720);
            MinimumSize = new Size(820, 560);
            ShowInTaskbar = false;

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 52;
            footer.BackColor = Theme.Canvas;
            Button save = Theme.PrimaryButton("保存模板");
            save.SetBounds(730, 10, 92, 32);
            Button cancel = Theme.SecondaryButton("取消");
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(832, 10, 92, 32);
            save.Click += Save_Click;
            footer.Controls.AddRange(new Control[] { save, cancel });
            footer.Resize += delegate
            {
                int gap = DpiScaling.S(this, 8);
                cancel.Left = Math.Max(DpiScaling.S(this, 106), footer.ClientSize.Width - cancel.Width - gap);
                save.Left = Math.Max(DpiScaling.S(this, 8), cancel.Left - save.Width - gap);
            };
            AcceptButton = save;
            CancelButton = cancel;

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            TabPage basicPage = new TabPage("基本信息");
            BuildBasicPage(basicPage);
            tabs.TabPages.Add(basicPage);
            if (original.Type == TemplateTypes.Structure)
            {
                TabPage page = new TabPage("生成内容");
                BuildStructurePage(page);
                tabs.TabPages.Add(page);
            }
            else
            {
                TabPage page = new TabPage("高级：替换变量");
                BuildVariablesPage(page);
                tabs.TabPages.Add(page);
            }
            tabs.Dock = DockStyle.Fill;
            footer.Dock = DockStyle.Fill;
            TableLayoutPanel shell = new TableLayoutPanel();
            shell.Dock = DockStyle.Fill;
            shell.ColumnCount = 1;
            shell.RowCount = 2;
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            shell.Controls.Add(tabs, 0, 0);
            shell.Controls.Add(footer, 0, 1);
            Controls.Add(shell);
        }

        private void BuildBasicPage(TabPage page)
        {
            FlowLayoutPanel flow = FlowPanel();
            page.Controls.Add(flow);
            nameBox = new TextBox();
            nameBox.Text = original.Name;
            AddField(flow, "模板名称（必填）：", nameBox, 26);

            categoryBox = new ComboBox();
            categoryBox.DropDownStyle = ComboBoxStyle.DropDownList;
            List<CategoryRecord> categories = service.Categories;
            for (int i = 0; i < categories.Count; i++)
                categoryBox.Items.Add(new UiItem(categories[i].Id, categories[i].Name));
            for (int i = 0; i < categoryBox.Items.Count; i++)
                if (((UiItem)categoryBox.Items[i]).Id == original.CategoryId)
                    categoryBox.SelectedIndex = i;
            if (categoryBox.SelectedIndex < 0 && categoryBox.Items.Count > 0) categoryBox.SelectedIndex = 0;
            AddField(flow, "分类：", categoryBox, 26);

            descriptionBox = new TextBox();
            descriptionBox.Multiline = true;
            descriptionBox.ScrollBars = ScrollBars.Vertical;
            descriptionBox.Text = original.Description;
            AddField(flow, "模板说明（必填，显示在创建页）：", descriptionBox, 96);

            patternBox = new TextBox();
            patternBox.Text = original.NamePattern;
            AddField(flow, "默认工程名称规则：", patternBox, 26);

            autoNameCheck = new CheckBox();
            autoNameCheck.Text = "默认启用自动生成工程名称";
            autoNameCheck.Checked = original.AutoNameByDefault;
            autoNameCheck.AutoSize = true;
            flow.Controls.Add(autoNameCheck);

            Label hint = new Label();
            hint.Text = "名称规则支持 {{projectName}} 和 {{date:yyyyMMdd}}；例如 {{date:yyyyMMdd}}_{{projectName}}。\r\n工程名称生成后仍可由用户修改或清空；变量为空时会省略相邻分隔符。\r\n\r\n" +
                (original.Type == TemplateTypes.Structure
                    ? "文件夹结构模板在程序内定义空文件夹和说明文档，不复制文件。"
                    : "内容文件保存在模板库的独立副本中，无需填写变量也能直接使用。\r\n" +
                      "只有需要定制文件正文或名称里的可替换内容时，才展开“高级：替换变量”。");
            hint.AutoSize = true;
            hint.MaximumSize = new Size(820, 0);
            hint.ForeColor = Color.FromArgb(75, 85, 99);
            hint.Margin = new Padding(3, 12, 3, 3);
            flow.Controls.Add(hint);
        }

        private void BuildStructurePage(TabPage page)
        {
            FlowLayoutPanel flow = FlowPanel();
            page.Controls.Add(flow);
            StructureSpec s = original.Structure ?? StructureSpec.CreateEmpty();
            generateDocCheck = new CheckBox();
            generateDocCheck.Text = "生成说明文档（说明.md）";
            generateDocCheck.Checked = s.GenerateDocument;
            generateDocCheck.AutoSize = true;
            flow.Controls.Add(generateDocCheck);

            titleBox = new TextBox();
            titleBox.Text = s.Title;
            AddField(flow, "说明文档标题：", titleBox, 26);
            introBox = new TextBox();
            introBox.Multiline = true;
            introBox.ScrollBars = ScrollBars.Vertical;
            introBox.Text = s.Intro;
            AddField(flow, "简介（可多段）：", introBox, 80);

            activeGrid = CreateGrid(new string[] { "相对路径", "用途描述（必填）" }, new int[] { 220, 600 }, 150);
            for (int i = 0; i < s.ActiveFolders.Count; i++)
                activeGrid.Rows.Add(s.ActiveFolders[i].Path, s.ActiveFolders[i].Description);
            AddField(flow, "当前文件夹（会创建；上级目录也要列出）：", activeGrid, 150);

            readmeBox = new TextBox();
            readmeBox.Text = s.ReadmeDescription;
            AddField(flow, "说明文件自身的用途：", readmeBox, 26);

            notesBox = new TextBox();
            notesBox.Multiline = true;
            notesBox.ScrollBars = ScrollBars.Vertical;
            notesBox.Text = string.Join("\r\n", (s.AdditionalNotes ?? new List<string>()).ToArray());
            AddField(flow, "补充约定（每行一条）：", notesBox, 64);

            conventionsBox = new TextBox();
            conventionsBox.Multiline = true;
            conventionsBox.ScrollBars = ScrollBars.Vertical;
            conventionsBox.Text = string.Join("\r\n", (s.Conventions ?? new List<string>()).ToArray());
            AddField(flow, "使用和整理约定（每行一条）：", conventionsBox, 90);

            futureGrid = CreateGrid(new string[] { "可选目录", "以后适合放什么", "何时添加" }, new int[] { 180, 380, 260 }, 140);
            for (int i = 0; i < s.FutureFolders.Count; i++)
                futureGrid.Rows.Add(s.FutureFolders[i].Path, s.FutureFolders[i].Description, s.FutureFolders[i].When);
            AddField(flow, "未来扩展目录（只写入说明，不创建）：", futureGrid, 140);

            maintenanceBox = new TextBox();
            maintenanceBox.Multiline = true;
            maintenanceBox.ScrollBars = ScrollBars.Vertical;
            maintenanceBox.Text = string.Join("\r\n", (s.Maintenance ?? new List<string>()).ToArray());
            AddField(flow, "维护约定（每行一条）：", maintenanceBox, 80);
        }

        private void BuildVariablesPage(TabPage page)
        {
            FlowLayoutPanel flow = FlowPanel();
            page.Controls.Add(flow);
            Label hint = new Label();
            hint.Text = "普通使用不需要设置这里。需要定制模板时，可在文件正文或路径写变量，例如 {{变量名}}。\r\n" +
                "变量键只能使用英文字母、数字和下划线且以字母开头。项目名字 {{projectName}}、最终工程名称 {{outputName}} 和日期 {{date}} 是内置变量，不需要也不能在这里重复声明。\r\n“跟随项目名字”的变量在用户未手动修改时自动取项目名字；默认值也可以填写 {{projectName}}。";
            hint.AutoSize = true;
            hint.MaximumSize = new Size(840, 0);
            hint.ForeColor = Color.FromArgb(75, 85, 99);
            flow.Controls.Add(hint);
            variablesGrid = new DataGridView();
            variablesGrid.Dock = DockStyle.None;
            variablesGrid.Width = 840;
            variablesGrid.Height = 420;
            variablesGrid.AllowUserToAddRows = true;
            variablesGrid.AllowUserToDeleteRows = true;
            variablesGrid.RowHeadersVisible = false;
            variablesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            variablesGrid.BackgroundColor = Color.White;
            variablesGrid.Columns.Add("Key", "变量键");
            variablesGrid.Columns.Add("Label", "显示标签");
            variablesGrid.Columns.Add("Default", "默认值");
            DataGridViewCheckBoxColumn required = new DataGridViewCheckBoxColumn();
            required.Name = "Required";
            required.HeaderText = "必填";
            variablesGrid.Columns.Add(required);
            DataGridViewCheckBoxColumn follow = new DataGridViewCheckBoxColumn();
            follow.Name = "Follow";
            follow.HeaderText = "跟随项目名字";
            variablesGrid.Columns.Add(follow);
            original.Variables = original.Variables ?? new List<VariableSpec>();
            for (int i = 0; i < original.Variables.Count; i++)
            {
                VariableSpec v = original.Variables[i];
                variablesGrid.Rows.Add(v.Key, v.Label, v.DefaultValue, v.Required, v.FollowProjectName);
            }
            flow.Controls.Add(variablesGrid);
        }

        private static FlowLayoutPanel FlowPanel()
        {
            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.FlowDirection = FlowDirection.TopDown;
            flow.WrapContents = false;
            flow.AutoScroll = true;
            flow.Padding = new Padding(14);
            flow.BackColor = Theme.Surface;
            return flow;
        }

        private static void AddField(FlowLayoutPanel flow, string labelText, Control control, int height)
        {
            Label label = new Label();
            label.Text = labelText;
            label.AutoSize = true;
            label.Margin = new Padding(3, 10, 3, 3);
            flow.Controls.Add(label);
            control.Width = 840;
            control.Height = height;
            control.Margin = new Padding(3, 0, 3, 4);
            flow.Controls.Add(control);
        }

        private static DataGridView CreateGrid(string[] headers, int[] widths, int height)
        {
            DataGridView grid = new DataGridView();
            grid.Width = 840;
            grid.Height = height;
            grid.AllowUserToAddRows = true;
            grid.AllowUserToDeleteRows = true;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Color.White;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            for (int i = 0; i < headers.Length; i++)
            {
                DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
                column.HeaderText = headers[i];
                column.Name = "C" + i;
                column.Width = widths[i];
                grid.Columns.Add(column);
            }
            return grid;
        }

        private void Save_Click(object sender, EventArgs e)
        {
            try
            {
                TemplateRecord record = LibraryService.Clone(original);
                record.Name = nameBox.Text.Trim();
                record.CategoryId = categoryBox.SelectedItem == null ? "" : ((UiItem)categoryBox.SelectedItem).Id;
                record.Description = descriptionBox.Text.Trim();
                record.NamePattern = patternBox.Text.Trim();
                record.AutoNameByDefault = autoNameCheck.Checked;
                record.Source = TemplateSources.Custom;
                record.BuiltinKey = "";
                if (record.Type == TemplateTypes.Structure)
                {
                    StructureSpec s = record.Structure ?? StructureSpec.CreateEmpty();
                    s.GenerateDocument = generateDocCheck.Checked;
                    s.Title = titleBox.Text.Trim();
                    s.Intro = introBox.Text;
                    s.ReadmeDescription = readmeBox.Text.Trim();
                    s.ActiveFolders = ReadFolders(activeGrid);
                    s.FutureFolders = ReadFutures(futureGrid);
                    s.AdditionalNotes = TemplateNormalizer.Lines(notesBox.Text);
                    s.Conventions = TemplateNormalizer.Lines(conventionsBox.Text);
                    s.Maintenance = TemplateNormalizer.Lines(maintenanceBox.Text);
                    record.Structure = s;
                }
                else
                {
                    record.Variables = ReadVariables(variablesGrid);
                    record.Structure = null;
                }
                TemplateNormalizer.Normalize(record);
                List<string> errors = service.ValidateTemplate(record);
                if (errors.Count > 0)
                {
                    MessageBox.Show(this, string.Join("\r\n", errors.ToArray()), "模板校验未通过", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (isNew) service.CreateStructureTemplate(record);
                else service.UpdateCustomTemplate(record);
                Saved = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static List<FolderSpec> ReadFolders(DataGridView grid)
        {
            List<FolderSpec> list = new List<FolderSpec>();
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                DataGridViewRow row = grid.Rows[i];
                if (row.IsNewRow) continue;
                string path = Cell(row, 0);
                string description = Cell(row, 1);
                if (path.Length == 0 && description.Length == 0) continue;
                FolderSpec folder = new FolderSpec();
                folder.Path = path;
                folder.Description = description;
                list.Add(folder);
            }
            return list;
        }

        private static List<FutureFolderSpec> ReadFutures(DataGridView grid)
        {
            List<FutureFolderSpec> list = new List<FutureFolderSpec>();
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                DataGridViewRow row = grid.Rows[i];
                if (row.IsNewRow) continue;
                string path = Cell(row, 0);
                string description = Cell(row, 1);
                string when = Cell(row, 2);
                if (path.Length == 0 && description.Length == 0 && when.Length == 0) continue;
                FutureFolderSpec folder = new FutureFolderSpec();
                folder.Path = path;
                folder.Description = description;
                folder.When = when;
                list.Add(folder);
            }
            return list;
        }

        private static List<VariableSpec> ReadVariables(DataGridView grid)
        {
            List<VariableSpec> list = new List<VariableSpec>();
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                DataGridViewRow row = grid.Rows[i];
                if (row.IsNewRow) continue;
                string key = Cell(row, 0);
                string label = Cell(row, 1);
                string defaultValue = Cell(row, 2);
                if (key.Length == 0 && label.Length == 0 && defaultValue.Length == 0) continue;
                VariableSpec v = new VariableSpec();
                v.Key = key;
                v.Label = label;
                v.DefaultValue = defaultValue;
                v.Required = row.Cells[3].Value is bool && (bool)row.Cells[3].Value;
                v.FollowProjectName = row.Cells[4].Value is bool && (bool)row.Cells[4].Value;
                list.Add(v);
            }
            return list;
        }

        private static string Cell(DataGridViewRow row, int index)
        {
            object value = row.Cells[index].Value;
            return value == null ? "" : value.ToString().Trim();
        }
    }
}
