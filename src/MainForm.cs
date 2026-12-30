using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator
{
    internal sealed class MainForm : Form
    {
        private readonly LibraryService service;
        private readonly Panel contentHost;
        private readonly CreatePage createPage;
        private readonly LibraryPage libraryPage;
        private readonly HelpPage helpPage;
        private readonly SettingsPage settingsPage;
        private readonly List<NavButton> navButtons = new List<NavButton>();
        private readonly Icon frameIcon;
        private TrayIconController tray;
        private Panel sidebarPanel;
        private Panel brandPanel;
        private PictureBox brandMark;
        private Label brandName;
        private Label brandSub;
        private FlowLayoutPanel navPanel;
        private Panel sidebarFooter;
        private bool compactSidebar;

        internal TrayIconController Tray { get { return tray; } }
        internal CreatePage CreatePageView { get { return createPage; } }
        internal LibraryPage LibraryPageView { get { return libraryPage; } }
        internal SettingsPage SettingsPageView { get { return settingsPage; } }
        internal int CurrentPage { get; private set; }
        internal int SidebarWidth { get { return sidebarPanel == null ? 0 : sidebarPanel.Width; } }

        internal MainForm(LibraryService service)
        {
            this.service = service;
            Version version = Assembly.GetExecutingAssembly().GetName().Version;
            Text = "工程模板创建器 " + version.Major + "." + version.Minor + "." + version.Build;
            frameIcon = AppIcon.Load();
            Icon = frameIcon;
            Theme.StyleForm(this);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1100, 700);
            MinimumSize = new Size(840, 480);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximumSize = Size.Empty;
            BackColor = Theme.Canvas;

            sidebarPanel = new Panel();
            sidebarPanel.Dock = DockStyle.Left;
            sidebarPanel.Width = 236;
            sidebarPanel.BackColor = Theme.Sidebar;
            Controls.Add(sidebarPanel);
            contentHost = new Panel();
            contentHost.Dock = DockStyle.Fill;
            contentHost.BackColor = Theme.Canvas;
            Controls.Add(contentHost);
            contentHost.BringToFront();

            brandPanel = new Panel();
            brandPanel.BackColor = Theme.Sidebar;
            brandPanel.SetBounds(14, 18, 208, 52);
            brandMark = new PictureBox();
            brandMark.Size = new Size(34, 34);
            brandMark.Location = new Point(0, 4);
            brandMark.BackColor = Color.Transparent;
            brandMark.SizeMode = PictureBoxSizeMode.Zoom;
            brandMark.Image = AppIcons.Get("app");
            brandName = new Label();
            brandName.Text = "工程模板创建器";
            brandName.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            brandName.ForeColor = Theme.Text;
            brandName.AutoSize = true;
            brandName.Location = new Point(44, 2);
            brandSub = Theme.Muted("本地模板工作台");
            brandSub.Location = new Point(45, 25);
            brandPanel.Controls.AddRange(new Control[] { brandMark, brandName, brandSub });
            sidebarPanel.Controls.Add(brandPanel);

            navPanel = new FlowLayoutPanel();
            navPanel.FlowDirection = FlowDirection.TopDown;
            navPanel.WrapContents = false;
            navPanel.BackColor = Theme.Sidebar;
            navPanel.SetBounds(13, 92, 212, 260);
            AddNav(navPanel, "创建工程", "nav_create");
            AddNav(navPanel, "模板库", "nav_library");
            AddNav(navPanel, "使用说明", "nav_help");
            AddNav(navPanel, "设置", "nav_settings");
            sidebarPanel.Controls.Add(navPanel);

            sidebarFooter = new Panel();
            sidebarFooter.BackColor = Theme.Sidebar;
            sidebarFooter.Dock = DockStyle.Bottom;
            sidebarFooter.Height = 82;
            Label local = new Label();
            local.Text = "●  本地离线";
            local.Font = Theme.SmallFont;
            local.ForeColor = Theme.AccentDark;
            local.AutoSize = true;
            local.Location = new Point(2, 0);
            Label privacy = Theme.Muted("数据仅保存在本机");
            privacy.Font = Theme.SmallFont;
            privacy.Location = new Point(2, 20);
            Label ver = Theme.Muted("版本 " + version.Major + "." + version.Minor + "." + version.Build);
            ver.Font = Theme.SmallFont;
            ver.Location = new Point(2, 38);
            sidebarFooter.Controls.AddRange(new Control[] { local, privacy, ver });
            sidebarPanel.Controls.Add(sidebarFooter);
            sidebarFooter.BringToFront();

            createPage = new CreatePage(service);
            libraryPage = new LibraryPage(service);
            helpPage = new HelpPage();
            settingsPage = new SettingsPage(service);
            AddPage(createPage);
            AddPage(libraryPage);
            AddPage(helpPage);
            AddPage(settingsPage);

            libraryPage.TemplateUseRequested += delegate(string id)
            {
                createPage.SelectTemplate(id);
                Navigate(0);
            };
            libraryPage.DataChanged += delegate
            {
                createPage.RefreshAfterLibraryChange();
                settingsPage.RefreshFromService();
            };
            settingsPage.SettingsSaved += delegate
            {
                createPage.RefreshFromService(createPage.CurrentTemplateId);
                libraryPage.RefreshFromService();
            };
            settingsPage.Visible = false;
            helpPage.Visible = false;
            libraryPage.Visible = false;
            createPage.Visible = true;
            Navigate(0);
            Resize += delegate { ApplyShellLayout(); };
            Load += delegate { ApplyShellLayout(); };
        }

        private void ApplyShellLayout()
        {
            if (sidebarPanel == null) return;
            bool compact = ClientSize.Width < DpiScaling.S(this, 980);
            sidebarPanel.Width = compact ? DpiScaling.S(this, 76) : DpiScaling.S(this, 236);
            if (compact != compactSidebar || compact)
            {
                compactSidebar = compact;
                brandPanel.SetBounds(DpiScaling.S(this, compact ? 6 : 14), DpiScaling.S(this, 18),
                    sidebarPanel.Width - DpiScaling.S(this, compact ? 12 : 28), DpiScaling.S(this, 52));
                brandMark.Left = compact ? Math.Max(0, (brandPanel.ClientSize.Width - brandMark.Width) / 2) : 0;
                brandMark.Top = DpiScaling.S(this, 4);
                brandName.Visible = !compact;
                brandSub.Visible = !compact;
                navPanel.SetBounds(DpiScaling.S(this, compact ? 6 : 13), DpiScaling.S(this, 92),
                    compact ? sidebarPanel.Width - DpiScaling.S(this, 12) : DpiScaling.S(this, 212), DpiScaling.S(this, 260));
                for (int i = 0; i < navButtons.Count; i++)
                {
                    navButtons[i].Compact = compact;
                    navButtons[i].Width = compact ? DpiScaling.S(this, 64) : DpiScaling.S(this, 204);
                    navButtons[i].Invalidate();
                }
                sidebarFooter.Visible = !compact;
            }
        }

        private void AddNav(FlowLayoutPanel nav, string text, string iconName)
        {
            NavButton button = new NavButton();
            button.Text = text;
            button.IconName = iconName;
            button.Width = 204;
            button.Margin = new Padding(0, 0, 0, 8);
            button.AccessibleName = "导航：" + text;
            int index = navButtons.Count;
            button.Click += delegate { Navigate(index); };
            navButtons.Add(button);
            nav.Controls.Add(button);
        }

        private void AddPage(Control page)
        {
            page.Dock = DockStyle.Fill;
            contentHost.Controls.Add(page);
        }

        internal void Navigate(int index)
        {
            if (index < 0 || index >= navButtons.Count) return;
            bool changedPage = CurrentPage != index;
            if (index == 1) libraryPage.RefreshFromService();
            if (index == 3) settingsPage.RefreshFromService();
            CurrentPage = index;
            createPage.Visible = index == 0;
            libraryPage.Visible = index == 1;
            helpPage.Visible = index == 2;
            settingsPage.Visible = index == 3;
            for (int i = 0; i < navButtons.Count; i++)
            {
                navButtons[i].Active = i == index;
                navButtons[i].Invalidate();
            }
            if (index == 0 && changedPage) createPage.ScrollToTop();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (tray == null)
            {
                try
                {
                    tray = new TrayIconController(this, "工程模板创建器", AppIcon.Load());
                    tray.Show();
                }
                catch (Exception ex)
                {
                    tray = null;
                    MessageBox.Show(this, "系统托盘图标初始化失败：" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (tray != null)
            {
                try { tray.Dispose(); } catch { }
                tray = null;
            }
        }
    }
}
