using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator
{
    internal sealed class CreatePage : UserControl
    {
        private readonly LibraryService service;
        private readonly Panel viewport;
        private readonly Panel content;
        private readonly CardPanel guideCard;
        private readonly CardPanel templateCard;
        private readonly FlowLayoutPanel tilesPanel;
        private readonly FlowLayoutPanel filterPanel;
        private readonly TextBox templateSearchBox;
        private readonly ComboBox templateCategoryBox;
        private readonly CardPanel formCard;
        private readonly Label folderOutputLabel;
        private readonly TextBox projectNameBox;
        private readonly TextBox outputNameBox;
        private readonly TextBox locationBox;
        private readonly Label autoStateLabel;
        private readonly LinkLabel advancedLink;
        private readonly Panel advancedPanel;
        private readonly CardPanel variablesCard;
        private readonly Label variablesTitle;
        private readonly CardPanel previewCard;
        private readonly Label previewSummary;
        private readonly TextBox previewTree;
        private readonly LinkLabel previewLink;
        private readonly Button createButton;
        private readonly Label errorLabel;
        private readonly CardPanel successCard;
        private readonly Label successPathLabel;
        private Label safeHint;
        private readonly CardPanel recentCard;
        private readonly FlowLayoutPanel recentList;
        private readonly Timer previewTimer;
        private readonly Dictionary<string, TextBox> variableBoxes = new Dictionary<string, TextBox>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> manualVariables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private TemplateRecord currentTemplate;
        private string currentTemplateId = "";
        private bool loading;
        private bool updatingOutput;
        private bool autoName;
        private bool formTouched;
        private bool advancedOpen;
        private bool previewOpen;
        private bool hasGuide = true;
        private bool hasVariables;
        private bool hasRecent;
        private bool showSuccess;
        private string successPath = "";

        internal TemplateRecord CurrentTemplate { get { return currentTemplate; } }
        internal string CurrentTemplateId { get { return currentTemplateId; } }
        internal TextBox ProjectNameInput { get { return projectNameBox; } }
        internal TextBox OutputNameInput { get { return outputNameBox; } }
        internal TextBox LocationInput { get { return locationBox; } }
        internal ComboBox TemplateSelector { get { return null; } }
        internal Dictionary<string, TextBox> VariableInputs { get { return variableBoxes; } }
        internal IList<TemplateTile> Tiles
        {
            get
            {
                List<TemplateTile> list = new List<TemplateTile>();
                foreach (Control c in tilesPanel.Controls) { TemplateTile t = c as TemplateTile; if (t != null) list.Add(t); }
                return list;
            }
        }
        internal bool SuccessVisible { get { return successCard.Visible; } }
        internal LinkLabel PreviewToggleControl { get { return previewLink; } }
        internal TextBox PreviewTreeControl { get { return previewTree; } }
        internal Button CreateActionControl { get { return createButton; } }
        internal Control FormSectionControl { get { return formCard; } }
        internal Control PreviewSectionControl { get { return previewCard; } }

        internal CreatePage(LibraryService service)
        {
            this.service = service;
            Dock = DockStyle.Fill;
            BackColor = Theme.Canvas;
            viewport = new Panel();
            viewport.Dock = DockStyle.Fill;
            viewport.AutoScroll = true;
            viewport.BackColor = Theme.Canvas;
            Controls.Add(viewport);
            content = new Panel();
            content.BackColor = Theme.Canvas;
            content.Location = new Point(32, 24);
            viewport.Controls.Add(content);
            viewport.Resize += delegate { LayoutPage(); };

            Label title = Theme.Title("创建工程");
            title.Location = new Point(0, 0);
            content.Controls.Add(title);
            Label subtitle = Theme.Muted("选一个模板，起个名字。其他设置可以直接用默认值，需要时再展开。");
            subtitle.Location = new Point(2, 58);
            content.Controls.Add(subtitle);

            guideCard = NewCard();
            Label guideTitle = new Label();
            guideTitle.Text = "第一次使用？不用先学模板设置";
            guideTitle.Font = Theme.CardTitleFont;
            guideTitle.ForeColor = Theme.Text;
            guideTitle.AutoSize = true;
            guideTitle.Location = new Point(20, 15);
            Label guideText = Theme.Muted("选择想创建的工程类型，填写项目名字和保存位置，就能创建。带 * 的才是必填项。");
            guideText.Location = new Point(20, 39);
            RoundedButton dismiss = new RoundedButton();
            dismiss.Text = "知道了";
            dismiss.Ghost = true;
            dismiss.Height = 30;
            Theme.FitButton(dismiss, 82);
            dismiss.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            dismiss.Click += delegate { hasGuide = false; guideCard.Visible = false; try { service.SetCreateGuideSeen(true); } catch { } LayoutPage(); };
            guideCard.Controls.AddRange(new Control[] { guideTitle, guideText, dismiss });
            guideCard.Resize += delegate { dismiss.Left = guideCard.Width - dismiss.Width - S(18); };

            templateCard = NewCard();
            Label templateTitle = new Label();
            templateTitle.Text = "① 想创建什么？";
            templateTitle.Font = Theme.SectionFont;
            templateTitle.ForeColor = Theme.AccentDark;
            templateTitle.AutoSize = true;
            templateTitle.Location = new Point(20, 17);
            templateCard.Controls.Add(templateTitle);
            filterPanel = new FlowLayoutPanel();
            filterPanel.AutoSize = true;
            filterPanel.WrapContents = false;
            filterPanel.BackColor = Theme.Surface;
            filterPanel.Location = new Point(240, 12);
            templateSearchBox = new TextBox();
            templateSearchBox.Width = 180;
            templateSearchBox.ForeColor = Color.Gray;
            templateSearchBox.Text = "搜索模板";
            templateSearchBox.Enter += delegate { if (templateSearchBox.ForeColor == Color.Gray) { templateSearchBox.Text = ""; templateSearchBox.ForeColor = Theme.Text; } };
            templateSearchBox.Leave += delegate { if (templateSearchBox.Text.Trim().Length == 0) { templateSearchBox.Text = "搜索模板"; templateSearchBox.ForeColor = Color.Gray; } };
            templateSearchBox.TextChanged += delegate { if (templateSearchBox.ForeColor != Color.Gray) RebuildTiles(); };
            templateCategoryBox = new ComboBox();
            templateCategoryBox.DropDownStyle = ComboBoxStyle.DropDownList;
            templateCategoryBox.Width = 135;
            templateCategoryBox.SelectedIndexChanged += delegate { if (!loading) RebuildTiles(); };
            filterPanel.Controls.Add(templateSearchBox);
            filterPanel.Controls.Add(templateCategoryBox);
            templateCard.Controls.Add(filterPanel);
            filterPanel.Visible = false;
            tilesPanel = new FlowLayoutPanel();
            tilesPanel.BackColor = Theme.Surface;
            tilesPanel.WrapContents = true;
            tilesPanel.AutoSize = false;
            templateCard.Controls.Add(tilesPanel);

            formCard = NewCard();
            Label formTitle = new Label();
            formTitle.Text = "② 填写工程信息";
            formTitle.Font = Theme.SectionFont;
            formTitle.ForeColor = Theme.AccentDark;
            formTitle.AutoSize = true;
            formTitle.Location = new Point(20, 17);
            formCard.Controls.Add(formTitle);
            Label nameLabel = FieldLabel("项目名字 *");
            nameLabel.Name = "ProjectNameLabel";
            nameLabel.Location = new Point(20, 62);
            formCard.Controls.Add(nameLabel);
            projectNameBox = new TextBox();
            projectNameBox.Font = new Font("Microsoft YaHei UI", 10.5F);
            projectNameBox.Name = "ProjectNameInput";
            projectNameBox.Location = new Point(20, 102);
            formCard.Controls.Add(projectNameBox);
            folderOutputLabel = Theme.Muted("");
            formCard.Controls.Add(folderOutputLabel);
            advancedLink = new LinkLabel();
            advancedLink.Text = "自定义文件夹名称";
            advancedLink.AutoSize = true;
            advancedLink.LinkColor = Theme.AccentDark;
            advancedLink.ActiveLinkColor = Theme.AccentDark;
            formCard.Controls.Add(advancedLink);
            advancedPanel = new Panel();
            advancedPanel.BackColor = Theme.Surface;
            outputNameBox = new TextBox();
            autoStateLabel = Theme.Muted("");
            RoundedButton restore = new RoundedButton();
            restore.Text = "恢复默认名称";
            restore.Size = new Size(118, 30);
            Label nameHelp = Theme.Muted("自动名称会根据项目名字和模板规则生成；直接修改上方名称会改为手动名称。");
            advancedPanel.Controls.AddRange(new Control[] { outputNameBox, restore, autoStateLabel, nameHelp });
            formCard.Controls.Add(advancedPanel);
            advancedPanel.Visible = false;
            advancedLink.LinkClicked += delegate { ToggleAdvancedName(); };
            restore.Click += delegate { autoName = true; ApplyDefaultName(); formTouched = true; SchedulePreview(); };
            labelLocation = FieldLabel("保存位置 *");
            labelLocation.Name = "LocationLabel";
            labelLocation.Location = new Point(20, 178);
            formCard.Controls.Add(labelLocation);
            locationBox = new TextBox();
            locationBox.Name = "LocationInput";
            formCard.Controls.Add(locationBox);
            RoundedButton browse = Theme.SecondaryButton("浏览…");
            browse.Width = 76;
            browse.Click += Browse_Click;
            formCard.Controls.Add(browse);
            Label locationHelp = Theme.Muted("程序会在所选位置中新建一个工程文件夹，不会覆盖已有文件夹。");
            formCard.Controls.Add(locationHelp);
            Label[] keep = new Label[] { locationHelp };
            formCard.Resize += delegate
            {
                int w = formCard.ClientSize.Width - S(40);
                projectNameBox.Width = w;
                projectNameBox.Height = S(30);
                folderOutputLabel.Location = new Point(S(22), S(140));
                advancedLink.Location = new Point(Math.Max(S(22), folderOutputLabel.Right + S(16)), S(140));
                advancedPanel.SetBounds(S(20), S(166), Math.Max(0, w - S(40)), S(92));
                outputNameBox.SetBounds(0, 0, Math.Max(100, w - S(40) - S(132)), S(28));
                restore.SetBounds(Math.Max(S(132), w - S(40) - S(122)), 0, S(122), S(30));
                autoStateLabel.Location = new Point(S(2), S(36));
                nameHelp.Location = new Point(S(2), S(60));
                int locationTop = advancedOpen ? S(304) : S(218);
                locationBox.SetBounds(S(20), locationTop, Math.Max(100, w - S(86)), S(30));
                browse.SetBounds(formCard.ClientSize.Width - S(96), locationTop - S(1), S(76), S(30));
                locationHelp.Location = new Point(S(22), locationTop + S(42));
            };
            projectNameBox.TextChanged += ProjectName_Changed;
            outputNameBox.TextChanged += OutputName_Changed;
            locationBox.TextChanged += delegate { if (!loading) { formTouched = true; SchedulePreview(); } };
            formCard.Resize += delegate { };

            variablesCard = NewCard();
            variablesTitle = new Label();
            variablesTitle.Text = "这个模板还需要你填写";
            variablesTitle.Font = Theme.SectionFont;
            variablesTitle.ForeColor = Theme.AccentDark;
            variablesTitle.AutoSize = true;
            variablesTitle.Location = new Point(20, 17);
            variablesCard.Controls.Add(variablesTitle);
            variablesCard.Visible = false;

            previewCard = NewCard();
            Label previewTitle = new Label();
            previewTitle.Text = "将要创建";
            previewTitle.Font = Theme.SectionFont;
            previewTitle.ForeColor = Theme.AccentDark;
            previewTitle.AutoSize = true;
            previewTitle.Location = new Point(20, 16);
            previewCard.Controls.Add(previewTitle);
            previewSummary = new Label();
            previewSummary.AutoSize = false;
            previewSummary.ForeColor = Theme.Text;
            previewSummary.Location = new Point(20, 46);
            previewCard.Controls.Add(previewSummary);
            previewLink = new LinkLabel();
            previewLink.Text = "查看文件清单";
            previewLink.AutoSize = false;
            previewLink.Size = new Size(130, 24);
            previewLink.LinkColor = Theme.AccentDark;
            previewCard.Controls.Add(previewLink);
            previewTree = new TextBox();
            previewTree.Multiline = true;
            previewTree.ReadOnly = true;
            previewTree.ScrollBars = ScrollBars.Both;
            previewTree.WordWrap = false;
            previewTree.BackColor = Theme.CardSoft;
            previewTree.Font = new Font("Consolas", 9F);
            previewTree.BorderStyle = BorderStyle.FixedSingle;
            previewCard.Controls.Add(previewTree);
            previewLink.LinkClicked += delegate { TogglePreview(); };
            errorLabel = new Label();
            errorLabel.AutoSize = false;
            errorLabel.ForeColor = Theme.Danger;
            errorLabel.BackColor = Theme.Canvas;
            errorLabel.Font = Theme.BaseFont;
            createButton = Theme.PrimaryButton("创建工程");
            createButton.Width = 146;
            createButton.Height = 42;
            createButton.Click += Create_Click;
            safeHint = Theme.Muted("创建前会检查名称和路径；失败不会留下半成品工程。");
            safeHint.AutoSize = false;
            content.Controls.AddRange(new Control[] { errorLabel, createButton, safeHint });

            successCard = new CardPanel();
            successCard.BackColor = Theme.AccentSoft;
            successCard.Visible = false;
            Label successTitle = new Label();
            successTitle.Text = "工程已创建";
            successTitle.Font = Theme.SectionFont;
            successTitle.ForeColor = Theme.AccentDark;
            successTitle.AutoSize = true;
            successTitle.Location = new Point(20, 15);
            successPathLabel = new Label();
            successPathLabel.AutoEllipsis = true;
            successPathLabel.ForeColor = Theme.Text;
            successPathLabel.Location = new Point(20, 43);
            RoundedButton open = Theme.PrimaryButton("打开工程");
            open.Size = new Size(98, 32);
            RoundedButton again = Theme.SecondaryButton("再创建一个");
            again.Size = new Size(108, 32);
            RoundedButton copy = Theme.SecondaryButton("复制路径");
            copy.Size = new Size(90, 32);
            open.Click += delegate { OpenFolder(successPath); };
            again.Click += delegate { ResetInputs(); };
            copy.Click += delegate { try { Clipboard.SetText(successPath); errorLabel.Text = "路径已复制。"; } catch { } };
            successCard.Controls.AddRange(new Control[] { successTitle, successPathLabel, open, again, copy });
            successCard.Resize += delegate
            {
                successPathLabel.Width = successCard.ClientSize.Width - S(40);
                open.Location = new Point(S(20), S(72));
                again.Location = new Point(S(126), S(72));
                copy.Location = new Point(S(242), S(72));
            };

            recentCard = NewCard();
            Label recentTitle = new Label();
            recentTitle.Text = "最近创建";
            recentTitle.Font = Theme.SectionFont;
            recentTitle.ForeColor = Theme.AccentDark;
            recentTitle.AutoSize = true;
            recentTitle.Location = new Point(20, 16);
            recentCard.Controls.Add(recentTitle);
            recentList = new FlowLayoutPanel();
            recentList.FlowDirection = FlowDirection.TopDown;
            recentList.WrapContents = false;
            recentList.BackColor = Theme.Surface;
            recentCard.Controls.Add(recentList);
            recentCard.Resize += delegate { recentList.SetBounds(S(20), S(48), recentCard.ClientSize.Width - S(40), recentCard.ClientSize.Height - S(56)); };

            content.Controls.AddRange(new Control[] { guideCard, templateCard, formCard, variablesCard, previewCard, successCard, recentCard });
            previewTimer = new Timer();
            previewTimer.Interval = 220;
            previewTimer.Tick += delegate { previewTimer.Stop(); UpdatePreview(); };
            RefreshFromService(null);
        }

        private Label labelLocation;
        private Label labelName;

        private void reflowForm(Label nameLabel, Label locationLabel, Label locationHelp)
        {
            labelName = nameLabel;
            int y = advancedOpen ? 240 : 158;
            locationLabel.Location = new Point(20, y);
            if (advancedOpen)
            {
                locationLabel.Location = new Point(20, 240);
                locationHelp.Location = new Point(22, formCard.ClientSize.Height - 68);
            }
        }

        private static Label FieldLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = Theme.CardTitleFont;
            label.ForeColor = Theme.Text;
            label.AutoSize = true;
            return label;
        }

        private static CardPanel NewCard()
        {
            CardPanel card = new CardPanel();
            card.Width = 820;
            card.Height = 180;
            return card;
        }

        private int S(int logical)
        {
            return DpiScaling.S(this, logical);
        }

        private static string GlyphFor(TemplateRecord t)
        {
            if (t.Id == BuiltinTemplates.VideoId) return "\uE714";
            if (t.Id == BuiltinTemplates.AiAppId) return "\uE943";
            return "\uE8B7";
        }

        public void RefreshFromService(string preferredId)
        {
            bool oldLoading = loading;
            loading = true;
            hasGuide = !service.Settings.HasSeenCreateGuide;
            guideCard.Visible = hasGuide;
            List<CategoryRecord> categories = service.Categories;
            string selectedCategory = templateCategoryBox.SelectedItem == null ? "" : ((UiItem)templateCategoryBox.SelectedItem).Id;
            templateCategoryBox.Items.Clear();
            templateCategoryBox.Items.Add(new UiItem("", "全部分类"));
            for (int i = 0; i < categories.Count; i++) templateCategoryBox.Items.Add(new UiItem(categories[i].Id, categories[i].Name));
            int catIndex = 0;
            for (int i = 0; i < templateCategoryBox.Items.Count; i++) if (((UiItem)templateCategoryBox.Items[i]).Id == selectedCategory) catIndex = i;
            templateCategoryBox.SelectedIndex = catIndex;
            loading = oldLoading;
            List<TemplateRecord> all = service.Templates;
            filterPanel.Visible = all.Count > 6;
            string desired = preferredId ?? (currentTemplate != null ? currentTemplateId : service.Settings.DefaultTemplateId);
            TemplateRecord selected = service.GetTemplate(desired);
            if (selected == null) selected = service.GetTemplate(service.Settings.DefaultTemplateId);
            if (selected == null && all.Count > 0) selected = all[0];
            if (selected != null)
            {
                bool reset = preferredId != null || currentTemplate == null || currentTemplateId != selected.Id;
                currentTemplate = selected;
                currentTemplateId = selected.Id;
                LoadTemplate(selected, reset);
            }
            if (locationBox.Text.Trim().Length == 0)
            {
                loading = true;
                locationBox.Text = StartingLocation();
                loading = false;
            }
            RebuildTiles();
            RefreshRecent();
            UpdatePreview();
            LayoutPage();
        }

        internal void SelectTemplate(string templateId)
        {
            TemplateRecord t = service.GetTemplate(templateId);
            if (t == null) return;
            currentTemplate = t;
            currentTemplateId = t.Id;
            LoadTemplate(t, true);
            RebuildTiles();
            successCard.Visible = false;
            LayoutPage();
        }

        internal void ScrollToTop()
        {
            viewport.AutoScrollPosition = new Point(0, 0);
        }

        internal void TogglePreview()
        {
            previewOpen = !previewOpen;
            previewTree.Visible = previewOpen;
            previewLink.Text = previewOpen ? "收起文件清单" : "查看文件清单";
            LayoutPage();
        }

        internal void ToggleAdvancedName()
        {
            advancedOpen = !advancedOpen;
            advancedPanel.Visible = advancedOpen;
            advancedLink.Text = advancedOpen ? "收起自定义名称" : "自定义文件夹名称";
            LayoutPage();
        }

        internal void ScrollPreviewIntoView()
        {
            viewport.AutoScrollPosition = new Point(0, previewCard.Top);
        }

        internal void ScrollActionIntoView()
        {
            viewport.AutoScrollPosition = new Point(0, createButton.Top);
        }

        internal void ScrollFormIntoView()
        {
            viewport.AutoScrollPosition = new Point(0, formCard.Top);
        }

        internal void RefreshAfterLibraryChange()
        {
            if (currentTemplate == null) { RefreshFromService(null); return; }
            TemplateRecord t = service.GetTemplate(currentTemplateId);
            if (t == null)
            {
                currentTemplate = null;
                currentTemplateId = "";
                RefreshFromService(null);
            }
            else
            {
                currentTemplate = t;
                LoadTemplate(t, true);
                RebuildTiles();
                UpdatePreview();
                LayoutPage();
            }
        }

        private void RebuildTiles()
        {
            tilesPanel.SuspendLayout();
            tilesPanel.Controls.Clear();
            List<TemplateRecord> all = service.Templates;
            string search = templateSearchBox.ForeColor == Color.Gray ? "" : templateSearchBox.Text.Trim();
            string category = templateCategoryBox.SelectedItem == null ? "" : ((UiItem)templateCategoryBox.SelectedItem).Id;
            int shown = 0;
            for (int i = 0; i < all.Count; i++)
            {
                TemplateRecord t = all[i];
                if (category.Length > 0 && t.CategoryId != category) continue;
                if (search.Length > 0 && (t.Name + " " + t.Description).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                TemplateTile tile = new TemplateTile();
                tile.TemplateId = t.Id;
                tile.Text = t.Name;
                tile.Description = TileDescription(t);
                tile.Meta = (service.Settings.DefaultTemplateId == t.Id ? "默认 · " : "") + service.CategoryName(t.CategoryId) + " · " + TemplateTypes.DisplayName(t.Type) + " · " + (t.Source == TemplateSources.Builtin ? "内置" : "我的模板");
                tile.IsDefault = service.Settings.DefaultTemplateId == t.Id;
                tile.Selected = currentTemplateId == t.Id;
                tile.IconName = AppIcons.TemplateIcon(t);
                tile.AccessibleName = "模板：" + t.Name;
                tile.Click += delegate { ChooseTile(t.Id); };
                tilesPanel.Controls.Add(tile);
                shown++;
            }
            if (shown == 0)
            {
                Label none = Theme.Muted("没有符合条件的模板。可以清空搜索，或到模板库导入自己的模板。");
                none.Margin = new Padding(6, 16, 0, 0);
                tilesPanel.Controls.Add(none);
            }
            tilesPanel.ResumeLayout();
            LayoutPage();
        }

        private void ChooseTile(string id)
        {
            if (id == currentTemplateId) return;
            if (formTouched && MessageBox.Show(this, "切换模板会清空当前填写的项目名字和模板变量。继续切换吗？", "切换模板",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            SelectTemplate(id);
        }

        private static string TileDescription(TemplateRecord t)
        {
            if (t.Id == BuiltinTemplates.AiAppId) return "生成 AI 应用的源码、脚本和版本文档。";
            if (t.Id == BuiltinTemplates.VideoId) return "生成素材、音频、工程和成片目录。";
            if (t.Id == BuiltinTemplates.BlankId) return "只创建空工程文件夹，内容自己安排。";
            return (t.Description ?? "").Trim();
        }

        private void LoadTemplate(TemplateRecord t, bool resetInputs)
        {
            loading = true;
            currentTemplate = t;
            currentTemplateId = t.Id;
            autoName = t.AutoNameByDefault;
            if (resetInputs)
            {
                projectNameBox.Text = "";
                errorLabel.Text = "";
                showSuccess = false;
                successCard.Visible = false;
                successPath = "";
                formTouched = false;
                advancedOpen = false;
                advancedPanel.Visible = false;
                advancedLink.Text = "自定义文件夹名称";
                previewOpen = false;
                previewTree.Visible = false;
                previewLink.Text = "查看文件清单";
                manualVariables.Clear();
                variableBoxes.Clear();
                variablesCard.Controls.Clear();
                variablesCard.Controls.Add(variablesTitle);
                int rows = 0;
                for (int i = 0; i < t.Variables.Count; i++)
                {
                    VariableSpec v = t.Variables[i];
                    int y = S(52) + i * S(68);
                    Label label = FieldLabel(v.Label + (v.Required ? " *" : ""));
                    label.Location = new Point(S(20), y);
                    TextBox box = new TextBox();
                    box.SetBounds(S(270), y, S(480), S(28));
                    box.Tag = v;
                    box.AccessibleName = v.Label;
                    box.Text = TemplateValueResolver.InitialValue(v, "", "", DateTime.Now);
                    box.TextChanged += Variable_Changed;
                    Label hint = Theme.Muted(HintFor(v));
                    hint.AutoSize = false;
                    hint.Tag = "hint";
                    hint.SetBounds(S(272), y + S(28), S(420), S(36));
                    variablesCard.Controls.AddRange(new Control[] { label, box, hint });
                    variableBoxes[v.Key] = box;
                    rows++;
                }
                hasVariables = rows > 0;
                variablesCard.Visible = hasVariables;
                variablesTitle.Text = "这个模板还需要你填写（" + rows + " 项）";
                variablesCard.Height = S(58) + rows * S(68);
            }
            loading = false;
            if (autoName) ApplyDefaultName();
            else
            {
                outputNameBox.Text = "";
                folderOutputLabel.Text = "将创建的文件夹名称：（未设置）";
                autoStateLabel.Text = "当前：手动名称";
            }
            UpdatePreview();
        }

        private static string HintFor(VariableSpec v)
        {
            if (v.Key == "appName") return "用于程序标识，建议用英文字母；默认 MyApp。";
            if (v.Key == "displayName") return "显示给用户的名字；默认跟随项目名字。";
            return "模板中可替换的内容，保留默认值即可；需要时再修改。";
        }

        private string StartingLocation()
        {
            if (!string.IsNullOrEmpty(service.Settings.DefaultOutputDirectory) && Directory.Exists(service.Settings.DefaultOutputDirectory))
                return service.Settings.DefaultOutputDirectory;
            if (!string.IsNullOrEmpty(service.Settings.LastOutputDirectory) && Directory.Exists(service.Settings.LastOutputDirectory))
                return service.Settings.LastOutputDirectory;
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return Path.Combine(docs, "工程模板");
        }

        private void ApplyDefaultName()
        {
            if (currentTemplate == null) return;
            string error;
            string name = NamePatternRenderer.Render(currentTemplate.NamePattern, projectNameBox.Text.Trim(), DateTime.Now, out error);
            updatingOutput = true;
            outputNameBox.Text = name;
            updatingOutput = false;
            if (!string.IsNullOrEmpty(error)) errorLabel.Text = "默认名称规则无效：" + error;
            autoStateLabel.Text = autoName ? "当前：自动名称" : "当前：手动名称";
            folderOutputLabel.Text = "将创建的文件夹名称：" + (name.Length > 0 ? name : "（未设置）");
            UpdateAdvancedLinkPosition();
        }

        private void UpdateAdvancedLinkPosition()
        {
            advancedLink.Left = Math.Min(formCard.ClientSize.Width - S(150), Math.Max(S(22), folderOutputLabel.Right + S(14)));
        }

        private void ProjectName_Changed(object sender, EventArgs e)
        {
            if (loading) return;
            formTouched = true;
            loading = true;
            if (autoName) ApplyDefaultName();
            if (currentTemplate != null)
            {
                for (int i = 0; i < currentTemplate.Variables.Count; i++)
                {
                    VariableSpec v = currentTemplate.Variables[i];
                    if (manualVariables.Contains(v.Key)) continue;
                    TextBox box;
                    if (variableBoxes.TryGetValue(v.Key, out box))
                        box.Text = TemplateValueResolver.InitialValue(v, projectNameBox.Text, outputNameBox.Text, DateTime.Now);
                }
            }
            loading = false;
            if (!autoName)
            {
                autoStateLabel.Text = "当前：手动名称";
                folderOutputLabel.Text = "将创建的文件夹名称：" + (outputNameBox.Text.Trim().Length > 0 ? outputNameBox.Text.Trim() : "（未设置）");
                UpdateAdvancedLinkPosition();
            }
            SchedulePreview();
        }

        private void OutputName_Changed(object sender, EventArgs e)
        {
            if (loading || updatingOutput) return;
            autoName = false;
            autoStateLabel.Text = "当前：手动名称";
            folderOutputLabel.Text = "将创建的文件夹名称：" + (outputNameBox.Text.Trim().Length > 0 ? outputNameBox.Text.Trim() : "（未设置）");
            UpdateAdvancedLinkPosition();
            formTouched = true;
            SchedulePreview();
        }

        private void Variable_Changed(object sender, EventArgs e)
        {
            if (loading) return;
            TextBox box = sender as TextBox;
            VariableSpec v = box == null ? null : box.Tag as VariableSpec;
            if (v != null) manualVariables.Add(v.Key);
            formTouched = true;
            SchedulePreview();
        }

        private void Browse_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog dialog = new FolderBrowserDialog();
            dialog.Description = "选择工程保存位置";
            dialog.ShowNewFolderButton = true;
            if (Directory.Exists(locationBox.Text)) dialog.SelectedPath = locationBox.Text;
            if (dialog.ShowDialog(this) == DialogResult.OK) locationBox.Text = dialog.SelectedPath;
        }

        private GenerationRequest BuildRequest()
        {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, TextBox> pair in variableBoxes) values[pair.Key] = pair.Value.Text;
            GenerationRequest request = new GenerationRequest();
            request.Template = currentTemplate;
            request.ParentDirectory = locationBox.Text.Trim();
            request.ProjectName = projectNameBox.Text.Trim();
            request.OutputName = outputNameBox.Text.Trim();
            request.Variables = values;
            request.Date = DateTime.Now;
            request.ContentDirectory = service.GetContentDirectory(currentTemplate);
            return request;
        }

        private void SchedulePreview()
        {
            if (loading) return;
            previewTimer.Stop();
            previewTimer.Start();
        }

        private void UpdatePreview()
        {
            if (currentTemplate == null)
            {
                previewSummary.Text = "请选择一个模板。";
                previewTree.Text = "";
                return;
            }
            string suggested = StartingLocation();
            if (!Directory.Exists(locationBox.Text.Trim()) &&
                string.Equals(locationBox.Text.Trim(), suggested, StringComparison.OrdinalIgnoreCase))
            {
                previewSummary.Text = "将把工程保存在 " + suggested + "；首次创建时会自动建立这个保存文件夹。实际文件清单会在创建前再次检查。";
                previewTree.Text = "";
                return;
            }
            GenerationRequest request = BuildRequest();
            ProjectGenerationResult preview = ProjectGenerator.Preview(request);
            if (!preview.Success)
            {
                previewSummary.Text = "还不能创建：" + preview.Error;
                previewTree.Text = "";
                return;
            }
            string summary = "在 " + preview.TargetRoot + " 创建 " + preview.DirectoryCount + " 个文件夹、" +
                preview.FileCount + " 个文件";
            if (preview.SubstitutionCount > 0) summary += "，填写 " + preview.SubstitutionCount + " 处模板内容";
            previewSummary.Text = summary + "。";
            previewTree.Text = string.Join("\r\n", preview.Lines.ToArray());
            LayoutPage();
        }

        private void Create_Click(object sender, EventArgs e)
        {
            if (currentTemplate == null) { ShowError("请先选择一个模板。"); return; }
            GenerationRequest request = BuildRequest();
            try
            {
                if (string.Equals(request.ParentDirectory, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "工程模板"), StringComparison.OrdinalIgnoreCase)
                    && !Directory.Exists(request.ParentDirectory))
                {
                    Directory.CreateDirectory(request.ParentDirectory);
                    request.ParentDirectory = Directory.Exists(request.ParentDirectory) ? request.ParentDirectory : request.ParentDirectory;
                }
            }
            catch (Exception ex)
            {
                ShowError("无法创建默认保存位置：" + ex.Message + "。请点“浏览”换一个位置。");
                return;
            }
            request.ParentDirectory = locationBox.Text.Trim();
            ProjectGenerationResult result = ProjectGenerator.Create(request);
            if (!result.Success) { ShowError(result.Error); UpdatePreview(); return; }
            successPath = result.TargetRoot;
            successPathLabel.Text = successPath;
            showSuccess = true;
            successCard.Visible = true;
            errorLabel.Text = "";
            formTouched = false;
            try
            {
                service.RememberCreatedProject(result.TargetRoot, Path.GetDirectoryName(result.TargetRoot));
                RefreshRecent();
            }
            catch (Exception ex) { ShowError("工程已创建，但保存最近记录失败：" + ex.Message); }
            LayoutPage();
            try { viewport.ScrollControlIntoView(successCard); } catch { }
            if (service.Settings.OpenAfterCreate) OpenFolder(successPath);
        }

        private void ShowError(string message)
        {
            errorLabel.Text = message;
            LayoutPage();
        }

        private void ResetInputs()
        {
            if (currentTemplate == null) return;
            LoadTemplate(currentTemplate, true);
            projectNameBox.Focus();
            LayoutPage();
            viewport.AutoScrollPosition = new Point(0, 0);
        }

        private void OpenFolder(string path)
        {
            try { Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"") { UseShellExecute = true }); }
            catch (Exception ex) { ShowError("无法打开文件夹：" + ex.Message); }
        }

        private void RefreshRecent()
        {
            recentList.Controls.Clear();
            List<string> recent = service.Settings.RecentProjects ?? new List<string>();
            int shown = 0;
            for (int i = 0; i < recent.Count && shown < 5; i++)
            {
                string path = recent[i];
                if (!Directory.Exists(path)) continue;
                Panel row = new Panel();
                row.Width = Math.Max(S(400), recentList.ClientSize.Width - S(20));
                row.Height = S(36);
                row.BackColor = Theme.Surface;
                Label name = new Label();
                name.Text = Path.GetFileName(path);
                name.Font = Theme.CardTitleFont;
                name.ForeColor = Theme.Text;
                name.AutoSize = false;
                name.SetBounds(0, S(6), S(210), S(24));
                name.AutoEllipsis = true;
                Label dir = Theme.Muted(path);
                dir.AutoEllipsis = true;
                dir.SetBounds(S(220), S(8), row.Width - S(300), S(22));
                LinkLabel open = new LinkLabel();
                open.Text = "打开";
                open.AutoSize = true;
                open.LinkColor = Theme.AccentDark;
                open.SetBounds(row.Width - S(66), S(7), S(60), S(22));
                open.LinkClicked += delegate { OpenFolder(path); };
                row.Controls.AddRange(new Control[] { name, dir, open });
                recentList.Controls.Add(row);
                shown++;
            }
            hasRecent = shown > 0;
            recentCard.Visible = hasRecent;
        }

        private void LayoutPage()
        {
            int width = Math.Max(S(380), viewport.ClientSize.Width - S(48));
            content.SuspendLayout();
            content.Width = width;
            content.Left = Math.Max(S(16), (viewport.ClientSize.Width - width) / 2);
            if (hasGuide)
            {
                guideCard.SetBounds(0, S(94), width, S(78));
                guideCard.Controls[2].Left = width - S(94);
            }
            int y = hasGuide ? S(186) : S(94);
            tilesPanel.SetBounds(S(20), S(54), width - S(40), S(146));
            int available = Math.Max(S(400), width - S(40));
            int columns = available >= S(900) ? 3 : available >= S(600) ? 2 : 1;
            int tileMargin = S(14);
            int tileWidth = Math.Max(S(200), (available - columns * tileMargin) / columns);
            int tileHeight = S(132);
            foreach (Control tile in tilesPanel.Controls)
                if (tile is TemplateTile)
                {
                    tile.Width = tileWidth;
                    tileHeight = Math.Max(tileHeight, ((TemplateTile)tile).MeasureHeight(tileWidth));
                    tile.Margin = new Padding(0, 0, tileMargin, tileMargin);
                }
            foreach (Control tile in tilesPanel.Controls)
                if (tile is TemplateTile) tile.Height = tileHeight;
            int tileRows = Math.Max(1, (tilesPanel.Controls.Count + columns - 1) / columns);
            int tilesHeight = tileRows * (tileHeight + tileMargin);
            tilesPanel.Height = tilesHeight;
            templateCard.SetBounds(0, y, width, S(74) + tilesHeight);
            filterPanel.Left = Math.Max(S(240), width - filterPanel.PreferredSize.Width - S(20));
            y += templateCard.Height + S(20);
            int formHeight = advancedOpen ? S(388) : S(306);
            formCard.SetBounds(0, y, width, formHeight);
            if (!advancedOpen) labelLocation.Top = S(178);
            else labelLocation.Top = S(264);
            formCard.Invalidate();
            y += formHeight + S(20);
            if (hasVariables)
            {
                variablesCard.SetBounds(0, y, width, Math.Max(S(110), variablesCard.Height));
                foreach (Control c in variablesCard.Controls)
                {
                    TextBox box = c as TextBox;
                    if (box != null) box.Width = Math.Max(S(180), width - S(310));
                    Label label = c as Label;
                    if (label != null && "hint".Equals(label.Tag))
                    {
                        label.Width = Math.Max(S(140), width - S(314));
                        label.Height = S(36);
                    }
                }
                y += variablesCard.Height + S(20);
            }
            previewSummary.Width = width - S(40);
            int summaryHeight = TextRenderer.MeasureText(string.IsNullOrEmpty(previewSummary.Text) ? " " : previewSummary.Text,
                previewSummary.Font, new Size(width - S(40), 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + S(4);
            summaryHeight = Math.Max(S(24), summaryHeight);
            previewSummary.Height = summaryHeight;
            int previewLinkTop = S(46) + summaryHeight + S(6);
            previewLink.Location = new Point(S(20), previewLinkTop);
            int previewTreeTop = previewLinkTop + S(28);
            previewTree.SetBounds(S(20), previewTreeTop, width - S(40), S(178));
            int previewHeight = previewOpen ? previewTreeTop + S(178) + S(16) : previewTreeTop + S(14);
            previewCard.SetBounds(0, y, width, previewHeight);
            y += previewHeight + S(20);
            if (!string.IsNullOrEmpty(errorLabel.Text))
            {
                int errorHeight = TextRenderer.MeasureText(errorLabel.Text, errorLabel.Font, new Size(width - S(40), 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + S(4);
                errorLabel.SetBounds(S(20), y, width - S(40), errorHeight);
                y += errorHeight + S(8);
            }
            else errorLabel.SetBounds(0, 0, 0, 0);
            createButton.Location = new Point(S(20), y);
            y += createButton.Height + S(10);
            int hintHeight = TextRenderer.MeasureText(safeHint.Text, safeHint.Font, new Size(width - S(40), 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + S(4);
            safeHint.SetBounds(S(22), y, width - S(40), hintHeight);
            y += hintHeight + S(20);
            if (showSuccess)
            {
                successCard.SetBounds(0, y, width, S(118));
                y += S(134);
            }
            if (hasRecent)
            {
                int recentHeight = S(58) + Math.Max(1, recentList.Controls.Count) * S(38);
                recentCard.SetBounds(0, y, width, recentHeight);
                recentList.SetBounds(S(20), S(48), width - S(40), recentHeight - S(56));
                for (int i = 0; i < recentList.Controls.Count; i++) recentList.Controls[i].Width = Math.Max(S(400), width - S(62));
                y += recentHeight + S(16);
            }
            content.Height = y + S(20);
            viewport.AutoScrollMinSize = new Size(0, content.Bottom + S(20));
            content.ResumeLayout();
        }
    }
}
