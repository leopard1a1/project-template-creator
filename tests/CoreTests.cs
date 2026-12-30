using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator.Tests
{
    internal static class CoreTests
    {
        private static int passed;
        private static int failed;
        private static string work;

        private static int Main()
        {
            work = Path.Combine(Path.GetDirectoryName(typeof(CoreTests).Assembly.Location), "core-work-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(work);
            try
            {
                Run("名称规则", NameRules);
                Run("内置模板库与资源", BuiltinLibrary);
                Run("视频工程生成", VideoGeneration);
                Run("AI 应用工程生成", AiGeneration);
                Run("项目名字与工程名称分离", ProjectAndOutputName);
                Run("必填变量", RequiredVariable);
                Run("目标已存在不覆盖", ExistingTarget);
                Run("路径冲突与路径跳出", PathConflicts);
                Run("结构模板校验", StructureValidation);
                Run("导入排除与变量替换", ImportAndRender);
                Run("二进制与编码保留", BinaryAndEncoding);
                Run("复制、默认模板和只读内置", DuplicateAndDefault);
                Run("分类管理和删除保护", Categories);
                Run("删除模板的备份与原目录保护", DeleteProtection);
                Run("新手提示、默认分类与最近工程", LocalPreferences);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("[失败] 测试运行异常：" + ex);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
            Console.WriteLine("核心测试：" + passed + " 通过，" + failed + " 失败。");
            return failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try { test(); Console.WriteLine("[通过] " + name); }
            catch (Exception ex) { failed++; Console.WriteLine("[失败] " + name + "：" + ex); }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
            passed++;
        }

        private static void Equal(string expected, string actual, string message)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
                throw new Exception(message + "；期望“" + expected + "”，实际“" + actual + "”");
            passed++;
        }

        private static void Throws(Action action, string message)
        {
            try { action(); }
            catch { passed++; return; }
            throw new Exception(message);
        }

        private static string Folder(string name)
        {
            string path = Path.Combine(work, name);
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
            return path;
        }

        private static LibraryService NewService(string name)
        {
            return new LibraryService(Path.Combine(work, "data-" + name));
        }

        private static void NameRules()
        {
            string error;
            DateTime date = new DateTime(2026, 12, 30);
            Equal("Video_20261230_旅行", NamePatternRenderer.Render("Video_{{date:yyyyMMdd}}_{{projectName}}", "旅行", date, out error), "默认视频名称");
            Equal("Video_20261230", NamePatternRenderer.Render("Video_{{date:yyyyMMdd}}_{{projectName}}", "", date, out error), "空项目名字");
            Equal("报告", NamePatternRenderer.Render("{{projectName}}", "报告", date, out error), "直接使用项目名字");
            List<NamePatternRenderer.NameToken> ignored;
            Assert(!NamePatternRenderer.TryParse("{{unknown}}", out ignored, out error), "未知名称变量应被拒绝");
        }

        private static void BuiltinLibrary()
        {
            LibraryService service = NewService("builtin");
            List<TemplateRecord> all = service.Templates;
            Assert(all.Count == 3, "应包含三个内置模板");
            Assert(service.GetTemplate(BuiltinTemplates.VideoId) != null, "缺少视频工程");
            Assert(service.GetTemplate(BuiltinTemplates.AiAppId) != null, "缺少 AI 应用工程");
            Assert(service.GetTemplate(BuiltinTemplates.BlankId) != null, "缺少空白工程");
            TemplateRecord ai = service.GetTemplate(BuiltinTemplates.AiAppId);
            Assert(Directory.Exists(service.GetContentDirectory(ai)), "AI 模板内容目录未释放");
            Assert(File.Exists(Path.Combine(service.GetContentDirectory(ai), "project.config.json")) == false, "项目配置不应在根目录");
            Assert(File.Exists(Path.Combine(service.GetContentDirectory(ai), "{{projectName}}", "project.config.json")), "占位源码目录或配置缺失");
            Assert(Directory.Exists(Path.Combine(service.GetContentDirectory(ai), "各版本需求确认稿件")), "空版本目录未释放");
            Equal("builtin.ai-app", service.Settings.DefaultTemplateId, "默认模板");
            Assert(service.Categories.Count == 4, "默认应有四个分类");
        }

        private static GenerationRequest Request(LibraryService service, TemplateRecord t, string output, string project)
        {
            GenerationRequest r = new GenerationRequest();
            r.Template = t;
            r.ParentDirectory = Folder("out-" + Guid.NewGuid().ToString("N").Substring(0, 6));
            r.OutputName = output;
            r.ProjectName = project;
            r.ContentDirectory = service.GetContentDirectory(t);
            r.Date = new DateTime(2026, 12, 30);
            return r;
        }

        private static void VideoGeneration()
        {
            LibraryService service = NewService("video");
            TemplateRecord video = service.GetTemplate(BuiltinTemplates.VideoId);
            GenerationRequest request = Request(service, video, "Video_20261230_旅行", "旅行");
            ProjectGenerationResult result = ProjectGenerator.Create(request);
            Assert(result.Success, "视频生成失败：" + result.Error);
            foreach (string name in new string[] { "Img", "Music", "Object", "Video" })
                Assert(Directory.Exists(Path.Combine(result.TargetRoot, name)), "缺少目录 " + name);
            Assert(File.Exists(Path.Combine(result.TargetRoot, "说明.md")), "缺少说明文档");
            Assert(!Directory.Exists(Path.Combine(result.TargetRoot, "Export")), "未来扩展目录不应被创建");
            string doc = File.ReadAllText(Path.Combine(result.TargetRoot, "说明.md"), Encoding.UTF8);
            Assert(doc.Contains("以后可能用到的扩展（当前不创建）"), "说明缺少未来扩展说明");
            Assert(doc.Contains("Img/"), "说明缺少目录表");
            string error;
            Equal("Video_20261230", NamePatternRenderer.Render(video.NamePattern, "", request.Date, out error), "视频空项目名字");
        }

        private static void AiGeneration()
        {
            LibraryService service = NewService("ai");
            TemplateRecord ai = service.GetTemplate(BuiltinTemplates.AiAppId);
            GenerationRequest request = Request(service, ai, "SampleApp", "SampleApp");
            request.Variables["appName"] = "SampleApp";
            ProjectGenerationResult result = ProjectGenerator.Create(request);
            Assert(result.Success, "AI 生成失败：" + result.Error);
            string root = result.TargetRoot;
            Assert(Directory.Exists(Path.Combine(root, "SampleApp")), "源码占位目录未改名");
            Assert(File.Exists(Path.Combine(root, "SampleApp", "project.config.json")), "配置文件未生成");
            Assert(!Directory.Exists(Path.Combine(root, "{{projectName}}")), "原始占位目录仍存在");
            Assert(Directory.Exists(Path.Combine(root, "各版本PRD对应的开发计划")), "空目录未保留");
            string config = File.ReadAllText(Path.Combine(root, "SampleApp", "project.config.json"), Encoding.UTF8);
            Assert(config.Contains("\"appName\": \"SampleApp\""), "appName 未替换");
            Assert(config.Contains("\"displayName\": \"SampleApp\""), "displayName 未跟随项目名字");
            Assert(!config.Contains("{{"), "配置中残留未替换变量");
            string readme = File.ReadAllText(Path.Combine(root, "README.md"), Encoding.UTF8);
            Assert(!readme.Contains("Object(Object替换为项目名)"), "README 旧占位未替换");
            Assert(result.SubstitutionCount > 0, "应记录替换数量");
            Assert(Directory.GetFiles(root, "*", SearchOption.AllDirectories).Length >= 12, "AI 工程文件数量不足");
            foreach (string generatedFile in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                if (!FileTreeUtility.IsTextPath(generatedFile)) continue;
                string generatedText = File.ReadAllText(generatedFile, Encoding.UTF8);
                assertNoDeclaredTokens(generatedText, generatedFile);
            }
        }

        private static void assertNoDeclaredTokens(string text, string file)
        {
            foreach (string token in new string[] { "{{appName}}", "{{displayName}}", "{{projectName}}", "{{outputName}}" })
                if (text.Contains(token)) throw new Exception("生成文件残留变量 " + token + "：" + file);
            passed++;
        }

        private static void ProjectAndOutputName()
        {
            LibraryService service = NewService("names");
            TemplateRecord ai = service.GetTemplate(BuiltinTemplates.AiAppId);
            GenerationRequest request = Request(service, ai, "2026_最终工程", "内部项目名");
            request.Variables["appName"] = "Inner";
            request.Variables["displayName"] = "内部项目名";
            ProjectGenerationResult result = ProjectGenerator.Create(request);
            Assert(result.Success, result.Error);
            Assert(Directory.Exists(Path.Combine(result.TargetRoot, "内部项目名")), "占位目录应使用项目名字");
            Assert(Path.GetFileName(result.TargetRoot) == "2026_最终工程", "工程根目录应使用手动工程名称");
        }

        private static void RequiredVariable()
        {
            LibraryService service = NewService("required");
            TemplateRecord ai = service.GetTemplate(BuiltinTemplates.AiAppId);
            GenerationRequest request = Request(service, ai, "App", "App");
            request.Variables["appName"] = "";
            ProjectGenerationResult result = ProjectGenerator.Create(request);
            Assert(!result.Success && result.Error.Contains("应用英文标识"), "缺少必填变量应被拒绝");
            Assert(!Directory.Exists(Path.Combine(request.ParentDirectory, "App")), "失败时不应创建工程");
        }

        private static void ExistingTarget()
        {
            LibraryService service = NewService("existing");
            TemplateRecord blank = service.GetTemplate(BuiltinTemplates.BlankId);
            GenerationRequest request = Request(service, blank, "已存在", "已存在");
            string target = Path.Combine(request.ParentDirectory, request.OutputName);
            Directory.CreateDirectory(target);
            File.WriteAllText(Path.Combine(target, "keep.txt"), "keep");
            ProjectGenerationResult result = ProjectGenerator.Create(request);
            Assert(!result.Success && result.Error.Contains("目标已存在"), "应拒绝覆盖已有目录");
            Equal("keep", File.ReadAllText(Path.Combine(target, "keep.txt")), "已有内容必须保持不变");
        }

        private static void PathConflicts()
        {
            LibraryService service = NewService("paths");
            string source = Folder("path-source");
            File.WriteAllText(Path.Combine(source, "{{first}}.txt"), "a");
            File.WriteAllText(Path.Combine(source, "{{second}}.txt"), "b");
            TemplateRecord record = service.ImportFileTemplate("路径模板", BuiltinTemplates.CategoryOther,
                "路径测试", source, new HashSet<string>());
            record.Variables.Add(Variable("first", "第一", "x", true, false));
            record.Variables.Add(Variable("second", "第二", "y", true, false));
            service.UpdateCustomTemplate(record);
            GenerationRequest request = Request(service, service.GetTemplate(record.Id), "冲突", "p");
            request.Variables["first"] = "same";
            request.Variables["second"] = "same";
            ProjectGenerationResult conflict = ProjectGenerator.Preview(request);
            Assert(!conflict.Success && conflict.Error.Contains("相同路径"), "应检测变量导致的路径冲突");
            request.OutputName = "合法";
            request.Variables["first"] = "../escape";
            request.Variables["second"] = "ok";
            ProjectGenerationResult escape = ProjectGenerator.Preview(request);
            Assert(!escape.Success, "应拒绝路径跳出");
        }

        private static void StructureValidation()
        {
            TemplateRecord draft = TemplateRecord.CreateEmpty(TemplateTypes.Structure);
            draft.Name = "测试";
            draft.CategoryId = BuiltinTemplates.CategoryOther;
            draft.Description = "测试";
            draft.Structure = StructureSpec.CreateEmpty();
            draft.Structure.Title = "测试";
            draft.Structure.ReadmeDescription = "说明";
            FolderSpec child = new FolderSpec();
            child.Path = "A/B";
            child.Description = "缺少上级";
            draft.Structure.ActiveFolders.Add(child);
            LibraryService service = NewService("structure-validate");
            List<string> errors = TemplateValidator.Validate(draft, service.Categories);
            Assert(errors.Count > 0, "缺少上级目录应校验失败");
        }

        private static VariableSpec Variable(string key, string label, string value, bool required, bool follow)
        {
            VariableSpec v = new VariableSpec();
            v.Key = key; v.Label = label; v.DefaultValue = value; v.Required = required; v.FollowProjectName = follow;
            return v;
        }

        private static void ImportAndRender()
        {
            LibraryService service = NewService("import");
            string source = Folder("import-source");
            Directory.CreateDirectory(Path.Combine(source, "empty"));
            Directory.CreateDirectory(Path.Combine(source, "nested"));
            File.WriteAllText(Path.Combine(source, "nested", "readme-{{title}}.md"), "标题：{{title}}\r\n", new UTF8Encoding(false));
            Directory.CreateDirectory(Path.Combine(source, ".git"));
            File.WriteAllText(Path.Combine(source, ".git", "config"), "secret");
            File.WriteAllText(Path.Combine(source, "signing.key"), "secret");
            File.WriteAllText(Path.Combine(source, "keep.txt"), "keep");
            TemplateRecord record = service.ImportFileTemplate("导入模板", BuiltinTemplates.CategoryOther,
                "导入测试", source, new HashSet<string>());
            string content = service.GetContentDirectory(record);
            Assert(!Directory.Exists(Path.Combine(content, ".git")), ".git 应默认排除");
            Assert(!File.Exists(Path.Combine(content, "signing.key")), "密钥应默认排除");
            Assert(Directory.Exists(Path.Combine(content, "empty")), "空目录应导入");
            Assert(File.Exists(Path.Combine(content, "keep.txt")), "普通文件应导入");
            Assert(File.Exists(Path.Combine(source, "signing.key")), "导入不能删除原文件");
            record.Variables.Add(Variable("title", "标题", "默认标题", true, false));
            service.UpdateCustomTemplate(record);
            GenerationRequest request = Request(service, service.GetTemplate(record.Id), "报告工程", "报告");
            request.Variables["title"] = "年度报告";
            ProjectGenerationResult result = ProjectGenerator.Create(request);
            Assert(result.Success, "导入模板生成失败：" + result.Error);
            Assert(File.Exists(Path.Combine(result.TargetRoot, "nested", "readme-年度报告.md")), "路径变量未替换");
            Equal("标题：年度报告\r\n", File.ReadAllText(Path.Combine(result.TargetRoot, "nested", "readme-年度报告.md"), Encoding.UTF8), "文本变量未替换");
            Assert(Directory.Exists(Path.Combine(result.TargetRoot, "empty")), "生成时应保留空目录");

            string includedSource = Folder("import-included");
            Directory.CreateDirectory(Path.Combine(includedSource, ".git"));
            File.WriteAllText(Path.Combine(includedSource, ".git", "keep.txt"), "included");
            TemplateRecord included = service.ImportFileTemplate("包含排除项", BuiltinTemplates.CategoryOther,
                "包含测试", includedSource, new HashSet<string>(new string[] { ".git" }));
            Assert(File.Exists(Path.Combine(service.GetContentDirectory(included), ".git", "keep.txt")), "用户明确勾选的排除目录应导入");
        }

        private static void BinaryAndEncoding()
        {
            LibraryService service = NewService("encoding");
            string source = Folder("encoding-source");
            byte[] binary = new byte[] { 0, 1, 2, 255, 254, 13, 10, 65 };
            File.WriteAllBytes(Path.Combine(source, "data.txt"), binary);
            byte[] bom = new byte[] { 0xEF, 0xBB, 0xBF };
            byte[] body = Encoding.UTF8.GetBytes("编码 {{title}}");
            byte[] utf8 = new byte[bom.Length + body.Length];
            Buffer.BlockCopy(bom, 0, utf8, 0, bom.Length);
            Buffer.BlockCopy(body, 0, utf8, bom.Length, body.Length);
            File.WriteAllBytes(Path.Combine(source, "utf8.md"), utf8);
            byte[] utf16Body = Encoding.Unicode.GetBytes("十六进制 {{title}}");
            byte[] utf16 = new byte[2 + utf16Body.Length];
            utf16[0] = 0xFF; utf16[1] = 0xFE;
            Buffer.BlockCopy(utf16Body, 0, utf16, 2, utf16Body.Length);
            File.WriteAllBytes(Path.Combine(source, "utf16.txt"), utf16);
            TemplateRecord record = service.ImportFileTemplate("编码模板", BuiltinTemplates.CategoryOther, "编码测试", source, new HashSet<string>());
            record.Variables.Add(Variable("title", "标题", "值", true, false));
            service.UpdateCustomTemplate(record);
            GenerationRequest request = Request(service, service.GetTemplate(record.Id), "编码测试", "编码测试");
            request.Variables["title"] = "结果";
            ProjectGenerationResult result = ProjectGenerator.Create(request);
            Assert(result.Success, result.Error);
            byte[] actualBinary = File.ReadAllBytes(Path.Combine(result.TargetRoot, "data.txt"));
            Assert(actualBinary.Length == binary.Length, "二进制长度改变");
            for (int i = 0; i < binary.Length; i++) Assert(actualBinary[i] == binary[i], "二进制内容改变");
            byte[] actualUtf8 = File.ReadAllBytes(Path.Combine(result.TargetRoot, "utf8.md"));
            Assert(actualUtf8[0] == 0xEF && actualUtf8[1] == 0xBB && actualUtf8[2] == 0xBF, "UTF-8 BOM 丢失");
            Equal("编码 结果", Encoding.UTF8.GetString(actualUtf8, 3, actualUtf8.Length - 3), "UTF-8 内容错误");
            byte[] actualUtf16 = File.ReadAllBytes(Path.Combine(result.TargetRoot, "utf16.txt"));
            Assert(actualUtf16[0] == 0xFF && actualUtf16[1] == 0xFE, "UTF-16 BOM 丢失");
            Equal("十六进制 结果", Encoding.Unicode.GetString(actualUtf16, 2, actualUtf16.Length - 2), "UTF-16 内容错误");
        }

        private static void DuplicateAndDefault()
        {
            LibraryService service = NewService("duplicate");
            TemplateRecord copy = service.DuplicateTemplate(BuiltinTemplates.AiAppId);
            Assert(service.GetTemplate(copy.Id) != null, "复制的模板不存在");
            Assert(copy.Source == TemplateSources.Custom, "复制品应为自定义模板");
            Assert(Directory.Exists(Path.Combine(service.GetContentDirectory(copy), "各版本需求确认稿件")), "复制时应包含空目录");
            Throws(delegate { service.UpdateCustomTemplate(service.GetTemplate(BuiltinTemplates.VideoId)); }, "内置模板不能直接编辑");
            service.SetDefaultTemplate(copy.Id);
            Equal(copy.Id, service.Settings.DefaultTemplateId, "设为默认失败");
            Throws(delegate { service.DeleteCustomTemplate(BuiltinTemplates.AiAppId); }, "内置模板不能删除");
        }

        private static void Categories()
        {
            LibraryService service = NewService("categories");
            CategoryRecord category = service.AddCategory("我的分类");
            Assert(service.GetCategory(category.Id) != null, "新增分类失败");
            service.RenameCategory(category.Id, "新名字");
            Equal("新名字", service.GetCategory(category.Id).Name, "分类改名失败");
            Throws(delegate { service.AddCategory("新名字"); }, "分类名称应唯一");
            Throws(delegate { service.DeleteCategory(BuiltinTemplates.CategoryVideo); }, "内置分类不能删除");
            TemplateRecord draft = TemplateRecord.CreateEmpty(TemplateTypes.Structure);
            draft.Name = "分类模板"; draft.CategoryId = category.Id; draft.Description = "测试";
            draft.Structure = StructureSpec.CreateEmpty(); draft.Structure.GenerateDocument = false;
            TemplateRecord record = service.CreateStructureTemplate(draft);
            Throws(delegate { service.DeleteCategory(category.Id); }, "有模板的分类不能删除");
            TemplateRecord changed = service.GetTemplate(record.Id);
            changed.CategoryId = BuiltinTemplates.CategoryOther;
            service.UpdateCustomTemplate(changed);
            service.DeleteCategory(category.Id);
            Assert(service.GetCategory(category.Id) == null, "空分类应可删除");
        }

        private static void DeleteProtection()
        {
            LibraryService service = NewService("delete");
            TemplateRecord copy = service.DuplicateTemplate(BuiltinTemplates.AiAppId);
            service.DeleteCustomTemplate(copy.Id);
            Assert(service.GetTemplate(copy.Id) == null, "模板应从库中删除");
            string backups = Path.Combine(service.DataDirectory, "backups");
            Assert(Directory.GetDirectories(backups, "deleted-" + copy.Id + "-*").Length == 1, "删除时应保留备份");
            Assert(service.GetTemplate(BuiltinTemplates.AiAppId) != null, "删除副本不能影响内置模板");
        }

        private static void LocalPreferences()
        {
            string dataName = "preferences-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            string dataDir = Path.Combine(work, "data-" + dataName);
            LibraryService service = new LibraryService(dataDir);
            CategoryRecord custom = service.AddCategory("偏好分类");
            service.SetDefaultCategory(custom.Id);
            service.SetCreateGuideSeen(true);
            string project = Folder("recent-" + Guid.NewGuid().ToString("N").Substring(0, 6));
            service.RememberCreatedProject(project, work);
            LibraryService reopened = new LibraryService(dataDir);
            Equal(custom.Id, reopened.Settings.DefaultCategoryId, "默认分类应持久化");
            Assert(reopened.Settings.HasSeenCreateGuide, "新手提示关闭状态应持久化");
            Assert(reopened.Settings.RecentProjects.Count == 1 && reopened.Settings.RecentProjects[0] == project, "最近工程应持久化");
        }
    }
}
