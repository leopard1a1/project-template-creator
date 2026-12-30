using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator
{
    internal sealed class SettingsPage : UserControl
    {
        private readonly LibraryService service;
        private readonly FlowLayoutPanel root;
        private readonly ComboBox templateBox;
        private readonly TextBox locationBox;
        private readonly ToggleSwitch openToggle;
        private readonly ToggleSwitch guideToggle;
        private readonly Label statusLabel;
        private CardPanel firstCard;
        private CardPanel secondCard;
        public event Action SettingsSaved;

        internal ComboBox TemplateInput { get { return templateBox; } }
        internal TextBox LocationInput { get { return locationBox; } }
        internal ToggleSwitch OpenToggle { get { return openToggle; } }
        internal ToggleSwitch GuideToggle { get { return guideToggle; } }

        internal SettingsPage(LibraryService service)
        {
            this.service = service;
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
            Label title = Theme.Title("设置");
            title.AutoSize = true;
            title.Margin = new Padding(0, 0, 0, 4);
            root.Controls.Add(title);
            Label subtitle = Theme.Muted("这些是下次启动时使用的默认值。模板自己的名称规则和变量默认值在“模板库”的编辑里修改。");
            subtitle.AutoSize = true;
            subtitle.Margin = new Padding(2, 0, 0, 16);
            root.Controls.Add(subtitle);

            firstCard = new CardPanel();
            firstCard.Width = 840;
            firstCard.Height = 222;
            firstCard.Margin = new Padding(0, 0, 0, 14);
            root.Controls.Add(firstCard);
            AddRowTitle(firstCard, 22, "启动时默认使用的模板", "打开创建页时，会先选中这个模板；你仍然可以在创建页临时切换。");
            templateBox = new ComboBox();
            templateBox.DropDownStyle = ComboBoxStyle.DropDownList;
            templateBox.SetBounds(500, 24, 300, 28);
            templateBox.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            templateBox.AccessibleName = "默认模板";
            firstCard.Controls.Add(templateBox);
            AddRowTitle(firstCard, 104, "默认保存位置", "新工程默认放在这里，之后仍可在创建页选择其他位置。留空则回到“文档\\工程模板”或上次使用的位置。");
            locationBox = new TextBox();
            locationBox.SetBounds(22, 162, 700, 28);
            locationBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            locationBox.AccessibleName = "默认保存位置";
            firstCard.Controls.Add(locationBox);
            RoundedButton browse = Theme.SecondaryButton("浏览…");
            browse.Size = new Size(76, 30);
            browse.SetBounds(734, 161, 76, 30);
            browse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            browse.Click += delegate
            {
                FolderBrowserDialog dialog = new FolderBrowserDialog();
                dialog.Description = "选择默认保存位置";
                if (Directory.Exists(locationBox.Text)) dialog.SelectedPath = locationBox.Text;
                if (dialog.ShowDialog(FindForm()) == DialogResult.OK) locationBox.Text = dialog.SelectedPath;
            };
            firstCard.Controls.Add(browse);

            secondCard = new CardPanel();
            secondCard.Width = 840;
            secondCard.Height = 186;
            secondCard.Margin = new Padding(0, 0, 0, 14);
            root.Controls.Add(secondCard);
            AddRowTitle(secondCard, 22, "创建成功后自动打开工程", "关闭时，创建完成后只显示成功提示和“打开工程”按钮。");
            openToggle = new ToggleSwitch();
            openToggle.Location = new Point(772, 24);
            openToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            openToggle.AccessibleName = "创建成功后自动打开工程";
            secondCard.Controls.Add(openToggle);
            AddRowTitle(secondCard, 100, "显示新手提示", "在创建页顶部显示简短的入门卡片；熟悉之后可以关闭。");
            guideToggle = new ToggleSwitch();
            guideToggle.Location = new Point(772, 102);
            guideToggle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            guideToggle.AccessibleName = "显示新手提示";
            secondCard.Controls.Add(guideToggle);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Width = 840;
            buttons.Height = 44;
            buttons.BackColor = Theme.Canvas;
            buttons.Margin = new Padding(0, 2, 0, 8);
            RoundedButton save = Theme.PrimaryButton("保存设置");
            save.Width = 112;
            save.Click += delegate { SaveSettings(false); };
            RoundedButton restore = Theme.SecondaryButton("恢复默认设置");
            restore.Width = 132;
            restore.Click += delegate { SaveSettings(true); };
            RoundedButton openData = Theme.SecondaryButton("打开本机数据文件夹");
            openData.Width = 172;
            openData.Click += delegate
            {
                Directory.CreateDirectory(service.DataDirectory);
                Process folder = new Process();
                ProcessStartInfo psi = new ProcessStartInfo("explorer.exe", "\"" + service.DataDirectory + "\"");
                psi.UseShellExecute = true;
                Process.Start(psi);
            };
            buttons.Controls.AddRange(new Control[] { save, restore, openData });
            root.Controls.Add(buttons);
            statusLabel = Theme.Muted("");
            statusLabel.AutoSize = true;
            statusLabel.Margin = new Padding(2, 2, 0, 0);
            root.Controls.Add(statusLabel);
            root.Resize += delegate { ResizeCards(); };
            RefreshFromService();
            ResizeCards();
        }

        private static void AddRowTitle(CardPanel card, int y, string title, string description)
        {
            Label heading = new Label();
            heading.Text = title;
            heading.Font = Theme.CardTitleFont;
            heading.ForeColor = Theme.Text;
            heading.AutoSize = true;
            heading.Location = new Point(22, y);
            Label desc = Theme.Muted(description);
            desc.SetBounds(22, y + 26, 480, 38);
            desc.AutoEllipsis = true;
            card.Controls.Add(heading);
            card.Controls.Add(desc);
        }

        internal void RefreshFromService()
        {
            templateBox.Items.Clear();
            List<TemplateRecord> templates = service.Templates;
            int selected = -1;
            for (int i = 0; i < templates.Count; i++)
            {
                TemplateRecord t = templates[i];
                templateBox.Items.Add(new UiItem(t.Id, t.Name + " · " + TemplateTypes.DisplayName(t.Type) + (t.Source == TemplateSources.Builtin ? " · 内置" : " · 我的")));
                if (t.Id == service.Settings.DefaultTemplateId) selected = i;
            }
            if (selected < 0 && templateBox.Items.Count > 0) selected = 0;
            templateBox.SelectedIndex = selected;
            locationBox.Text = service.Settings.DefaultOutputDirectory ?? "";
            openToggle.Checked = service.Settings.OpenAfterCreate;
            guideToggle.Checked = !service.Settings.HasSeenCreateGuide;
            statusLabel.ForeColor = Theme.MutedText;
            statusLabel.Text = "";
        }

        private void ResizeCards()
        {
            int width = Math.Max(700, root.ClientSize.Width - 80);
            firstCard.Width = width;
            secondCard.Width = width;
            if (root.Controls.Count > 5) root.Controls[5].Width = width;
            if (root.Controls.Count > 4) root.Controls[4].Width = width;
        }

        private void SaveSettings(bool restoreDefaults)
        {
            if (restoreDefaults)
            {
                if (MessageBox.Show(FindForm(), "恢复默认设置会重新选择“AI 应用工程”，清空默认保存位置，并重新开启自动打开和新手提示。\r\n\r\n最近工程记录和模板库不会被删除。继续吗？",
                    "恢复默认设置", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                service.UpdateSettings(new AppSettings
                {
                    DefaultTemplateId = TemplateConstants.DefaultTemplateId,
                    DefaultCategoryId = TemplateConstants.DefaultCategoryId,
                    DefaultOutputDirectory = "",
                    OpenAfterCreate = true,
                    LastOutputDirectory = service.Settings.LastOutputDirectory
                });
                service.SetCreateGuideSeen(false);
                RefreshFromService();
                statusLabel.ForeColor = Theme.AccentDark;
                statusLabel.Text = "已恢复默认设置。";
                if (SettingsSaved != null) SettingsSaved();
                return;
            }
            if (templateBox.SelectedItem == null) { ShowError("请选择默认模板。"); return; }
            try
            {
                AppSettings settings = new AppSettings();
                settings.DefaultTemplateId = ((UiItem)templateBox.SelectedItem).Id;
                settings.DefaultCategoryId = service.Settings.DefaultCategoryId;
                settings.DefaultOutputDirectory = locationBox.Text.Trim();
                settings.OpenAfterCreate = openToggle.Checked;
                settings.LastOutputDirectory = service.Settings.LastOutputDirectory;
                service.UpdateSettings(settings);
                service.SetCreateGuideSeen(!guideToggle.Checked);
                statusLabel.ForeColor = Theme.AccentDark;
                statusLabel.Text = "设置已保存，下次启动时生效。";
                if (SettingsSaved != null) SettingsSaved();
            }
            catch (Exception ex) { ShowError(ex.Message); }
        }

        private void ShowError(string message)
        {
            statusLabel.ForeColor = Theme.Danger;
            statusLabel.Text = message;
        }
    }
}
