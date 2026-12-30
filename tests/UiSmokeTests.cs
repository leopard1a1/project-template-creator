using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator.Tests
{
    internal static class UiSmokeTests
    {
        private static int passed;
        private static int failed;

        private static void Check(bool condition, string name)
        {
            if (condition) { passed++; Console.WriteLine("[通过] " + name); }
            else { failed++; Console.WriteLine("[失败] " + name); }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            string screenDir = args.Length > 0 ? args[0] : Path.Combine(Path.GetDirectoryName(typeof(UiSmokeTests).Assembly.Location), "ui-screens");
            Directory.CreateDirectory(screenDir);
            string work = Path.Combine(Path.GetDirectoryName(typeof(UiSmokeTests).Assembly.Location), "ui-work-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(work);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                string projectParent = Path.Combine(work, "projects");
                Directory.CreateDirectory(projectParent);
                LibraryService service = new LibraryService(Path.Combine(work, "data"));
                service.UpdateSettings(new AppSettings
                {
                    DefaultTemplateId = TemplateConstants.DefaultTemplateId,
                    DefaultCategoryId = TemplateConstants.DefaultCategoryId,
                    DefaultOutputDirectory = projectParent,
                    OpenAfterCreate = false,
                    LastOutputDirectory = ""
                });
                using (MainForm form = new MainForm(service))
                {
                    form.Show();
                    Application.DoEvents();
                    Check(form.Text == "工程模板创建器 1.0.1", "窗口标题更新为 1.0.1");
                    Check(form.CurrentPage == 0 && form.CreatePageView.Visible, "启动进入创建工程页");
                    Check(CountControls<NavButton>(form) == 4, "侧边导航包含四个入口");
                    CreatePage create = form.CreatePageView;
                    Check(create.CurrentTemplateId == BuiltinTemplates.AiAppId, "默认选中 AI 应用工程");
                    Check(create.Tiles.Count == 3, "创建页显示三张内置模板卡片");
                    bool tilesFit = true;
                    foreach (TemplateTile tile in create.Tiles) if (tile.Height < tile.MeasureHeight(tile.Width)) tilesFit = false;
                    Check(tilesFit, "模板卡片高度至少等于完整说明所需高度");
                    Check(create.LocationInput.Text == projectParent, "创建页预填默认保存位置");
                    Check(form.Tray != null && form.Tray.Visible, "托盘控制器已创建");
                    create.LocationInput.Text = "D:\\DemoProjects";
                    create.ProjectNameInput.Text = "DemoApp";
                    Thread.Sleep(260);
                    Application.DoEvents();
                    Capture(form, Path.Combine(screenDir, "ui-docs-create-overview.png"));
                    form.Size = new Size(1122, 650);
                    create.ScrollFormIntoView();
                    Application.DoEvents();
                    Capture(form, Path.Combine(screenDir, "ui-docs-create-form.png"));
                    form.Size = new Size(1122, 756);
                    create.ScrollToTop();
                    create.ProjectNameInput.Text = "";
                    create.LocationInput.Text = projectParent;
                    Application.DoEvents();
                    Label projectLabel = (Label)create.FormSectionControl.Controls.Find("ProjectNameLabel", true)[0];
                    Label locationLabel = (Label)create.FormSectionControl.Controls.Find("LocationLabel", true)[0];
                    TextBox projectInput = (TextBox)create.FormSectionControl.Controls.Find("ProjectNameInput", true)[0];
                    TextBox locationInput = (TextBox)create.FormSectionControl.Controls.Find("LocationInput", true)[0];
                    Check(projectLabel.Left == locationLabel.Left && projectLabel.Left == projectInput.Left && locationLabel.Left == locationInput.Left, "项目名字与保存位置标签和输入框左对齐");
                    Check(projectInput.Top - projectLabel.Bottom >= 8 && locationInput.Top - locationLabel.Bottom >= 8,
                        "字段标签与下方输入框有明确间距（项目=" + (projectInput.Top - projectLabel.Bottom) + "，位置=" + (locationInput.Top - locationLabel.Bottom) + "）");
                    int beforeLocationTop = locationInput.Top;
                    create.ToggleAdvancedName();
                    Application.DoEvents();
                    Check(locationInput.Top > beforeLocationTop && locationInput.Top - locationLabel.Bottom >= 8,
                        "展开高级名称后保存位置整体下移且保持间距（间距=" + (locationInput.Top - locationLabel.Bottom) + "）");
                    create.ToggleAdvancedName();
                    create.ScrollToTop();
                    Application.DoEvents();

                    Capture(form, Path.Combine(screenDir, "ui-create-guide.png"));
                    Button dismiss = FindButton(form, "知道了");
                    if (dismiss != null) { dismiss.PerformClick(); Application.DoEvents(); }
                    Check(service.Settings.HasSeenCreateGuide, "关闭新手提示后保存本机状态");

                    create.ProjectNameInput.Text = "UiDemo";
                    Application.DoEvents();
                    Check(create.OutputNameInput.Text == "UiDemo", "默认工程名称直接使用项目名字");
                    Check(create.VariableInputs.ContainsKey("appName") && create.VariableInputs["appName"].Text == "MyApp", "appName 默认 MyApp");
                    Check(create.VariableInputs.ContainsKey("displayName") && create.VariableInputs["displayName"].Text == "UiDemo", "displayName 默认跟随项目名字");
                    create.VariableInputs["appName"].Text = "UiDemoApp";
                    create.LocationInput.Text = projectParent;
                    Thread.Sleep(350);
                    Application.DoEvents();
                    Capture(form, Path.Combine(screenDir, "ui-create-ai.png"));
                    create.TogglePreview();
                    Application.DoEvents();
                    Check(create.PreviewTreeControl.Top >= create.PreviewToggleControl.Bottom + 4, "展开预览时文件清单不会遮挡“收起文件清单”");
                    create.ScrollPreviewIntoView();
                    Application.DoEvents();
                    Capture(form, Path.Combine(screenDir, "ui-preview.png"));
                    create.TogglePreview();
                    create.ScrollToTop();
                    Application.DoEvents();
                    Button createButton = FindButton(form, "创建工程");
                    Check(createButton != null, "创建按钮可见");
                    if (createButton != null) { createButton.PerformClick(); Application.DoEvents(); }
                    string generated = Path.Combine(projectParent, "UiDemo");
                    Check(Directory.Exists(generated), "通过引导界面创建 AI 工程");
                    Check(create.SuccessVisible, "创建后显示成功卡片");
                    Check(File.Exists(Path.Combine(generated, "UiDemo", "project.config.json")), "生成源码占位目录已改名");
                    Check(File.ReadAllText(Path.Combine(generated, "UiDemo", "project.config.json"), Encoding.UTF8).Contains("UiDemoApp"), "界面填写的 appName 生效");
                    Check(service.Settings.RecentProjects.Contains(generated), "创建后记录最近工程");

                    create.SelectTemplate(BuiltinTemplates.VideoId);
                    create.ProjectNameInput.Text = "旅行";
                    Thread.Sleep(350);
                    Application.DoEvents();
                    string prefix = "Video_" + DateTime.Now.ToString("yyyyMMdd") + "_旅行";
                    Check(create.OutputNameInput.Text == prefix, "视频模板保持 Video_日期_项目名字 规则");
                    Capture(form, Path.Combine(screenDir, "ui-create-video.png"));
                    create.OutputNameInput.Text = "手动名称";
                    create.ProjectNameInput.Text = "另一个名字";
                    Application.DoEvents();
                    Check(create.OutputNameInput.Text == "手动名称", "手动工程名称不会被后续项目名字覆盖");

                    form.Navigate(1);
                    Application.DoEvents();
                    Check(form.CurrentPage == 1 && form.LibraryPageView.Visible, "导航进入模板库");
                    Check(form.LibraryPageView.Cards.Count == 3, "模板库以卡片展示三个内置模板");
                    bool libraryFits = true;
                    foreach (TemplateCard libraryCard in form.LibraryPageView.Cards) if (!libraryCard.ContentFits) libraryFits = false;
                    Check(libraryFits, "模板库卡片的完整说明和操作按钮均在卡片内");
                    Capture(form, Path.Combine(screenDir, "ui-library.png"));
                    TemplateCard aiCard = null;
                    foreach (TemplateCard card in form.LibraryPageView.Cards)
                        if (card.Template.Id == BuiltinTemplates.AiAppId) aiCard = card;
                    Check(aiCard != null && aiCard.UseButton.Text == "使用模板", "卡片有主要操作“使用模板”");
                    if (aiCard != null) { aiCard.UseButton.PerformClick(); Application.DoEvents(); }
                    Check(form.CurrentPage == 0 && create.CurrentTemplateId == BuiltinTemplates.AiAppId, "从模板库选择模板返回创建页");

                    form.Navigate(2);
                    Application.DoEvents();
                    Check(form.CurrentPage == 2, "导航进入使用说明");
                    Capture(form, Path.Combine(screenDir, "ui-help.png"));
                    form.Navigate(3);
                    Application.DoEvents();
                    SettingsPage settings = form.SettingsPageView;
                    Check(settings.Visible && settings.TemplateInput.Items.Count == 3, "设置页显示默认模板列表");
                    settings.GuideToggle.Checked = true;
                    Button save = FindButton(settings, "保存设置");
                    if (save != null) { save.PerformClick(); Application.DoEvents(); }
                    Check(!service.Settings.HasSeenCreateGuide, "设置页可重新开启新手提示");
                    settings.LocationInput.Text = "D:\\DemoProjects";
                    Application.DoEvents();
                    Capture(form, Path.Combine(screenDir, "ui-settings.png"));
                    form.Navigate(0);
                    Check(form.FormBorderStyle == FormBorderStyle.Sizable && form.MaximumSize == Size.Empty, "主窗口可自由从边缘和四角缩放");
                    int fullSidebar = form.SidebarWidth;
                    form.Size = new Size(900, 560);
                    Application.DoEvents();
                    Check(form.SidebarWidth < fullSidebar, "窗口变窄时侧边导航自动折叠");
                    create.ScrollActionIntoView();
                    Application.DoEvents();
                    Check(create.Controls.Count == 1 && create.CreateActionControl.Parent != create, "创建按钮位于创建页内容流而不是悬浮栏");
                    Check(create.CreateActionControl.Top >= create.PreviewSectionControl.Bottom, "创建按钮位于预览之后，不覆盖字段或预览");
                    Check(create.CreateActionControl.Right <= create.CreateActionControl.Parent.ClientSize.Width, "窄窗口下创建按钮不超出页面");
                    Capture(form, Path.Combine(screenDir, "ui-create-small.png"));
                }
                Application.DoEvents();
                DpiScaling.ScaleOverride = 1.5F;
                try
                {
                    LibraryService hdService = new LibraryService(Path.Combine(work, "hidpi-data"));
                    using (MainForm hd = new MainForm(hdService))
                    {
                        hd.Show();
                        Application.DoEvents();
                        Check(hd.CreatePageView.Tiles.Count >= 3, "150% 缩放下三张模板卡片仍然存在");
                        Check(hd.CreatePageView.ProjectNameInput.Visible, "150% 缩放下项目名字输入框可见");
                        Button hdCreate = FindButton(hd, "创建工程");
                        Check(hdCreate != null && hdCreate.Visible && hdCreate.Parent != null && hdCreate.Right <= hdCreate.Parent.ClientSize.Width, "150% 缩放下创建按钮在内容流内且不超出页面");
                        Capture(hd, Path.Combine(screenDir, "ui-create-150.png"));
                        hd.Navigate(1);
                        Application.DoEvents();
                        Check(hd.LibraryPageView.Cards.Count >= 3, "150% 缩放下模板库卡片仍然生成");
                        Capture(hd, Path.Combine(screenDir, "ui-library-150.png"));
                    }
                }
                finally { DpiScaling.ScaleOverride = 0F; }
                Application.DoEvents();
                TemplateRecord draft = TemplateRecord.CreateEmpty(TemplateTypes.Structure);
                draft.Name = "界面新建模板";
                draft.CategoryId = service.Settings.DefaultCategoryId;
                draft.Description = "界面冒烟创建的结构模板";
                draft.Structure.Title = "界面说明";
                draft.Structure.ReadmeDescription = "说明自身";
                using (TemplateEditForm editor = new TemplateEditForm(service, draft, true))
                {
                    editor.Show();
                    Application.DoEvents();
                    Capture(editor, Path.Combine(screenDir, "ui-template-editor.png"));
                    Button save = FindButton(editor, "保存模板");
                    if (save != null) { save.PerformClick(); Application.DoEvents(); }
                    Check(editor.Saved, "模板编辑器保存成功");
                }
                Check(service.Templates.Count == 4, "新建结构模板加入模板库");
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("[失败] 界面冒烟异常：" + ex);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
            Console.WriteLine("界面冒烟测试：" + passed + " 通过，" + failed + " 失败。");
            return failed == 0 ? 0 : 1;
        }

        private static int CountControls<T>(Control root) where T : Control
        {
            int count = root is T ? 1 : 0;
            foreach (Control child in root.Controls) count += CountControls<T>(child);
            return count;
        }

        private static Button FindButton(Control root, string text)
        {
            Button button = root as Button;
            if (button != null && button.Text == text) return button;
            foreach (Control child in root.Controls)
            {
                Button found = FindButton(child, text);
                if (found != null) return found;
            }
            return null;
        }

        private static void Capture(Form form, string path)
        {
            form.Refresh();
            Application.DoEvents();
            using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
                bitmap.Save(path, ImageFormat.Png);
            }
        }
    }
}
