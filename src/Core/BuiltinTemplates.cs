using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace ProjectTemplateCreator.Core
{
    public static class BuiltinTemplates
    {
        public const string AiAppId = "builtin.ai-app";
        public const string VideoId = "builtin.video";
        public const string BlankId = "builtin.blank";
        public const string CategoryVideo = "cat.video";
        public const string CategoryApp = "cat.app";
        public const string CategoryGeneral = "cat.general";
        public const string CategoryOther = "cat.other";
        public const string AiResourcePrefix = "ProjectTemplateCreator.Builtin.ai-app~";

        public static List<CategoryRecord> BuiltinCategories()
        {
            List<CategoryRecord> list = new List<CategoryRecord>();
            list.Add(Category(CategoryVideo, "视频创作", 1));
            list.Add(Category(CategoryApp, "应用开发", 2));
            list.Add(Category(CategoryGeneral, "资料整理", 3));
            list.Add(Category(CategoryOther, "未分类", 4));
            return list;
        }

        private static CategoryRecord Category(string id, string name, int order)
        {
            CategoryRecord c = new CategoryRecord();
            c.Id = id;
            c.Name = name;
            c.Builtin = true;
            c.Order = order;
            return c;
        }

        public static List<TemplateRecord> LoadAll()
        {
            List<TemplateRecord> list = new List<TemplateRecord>();
            list.Add(AiApp());
            list.Add(Video());
            list.Add(Blank());
            for (int i = 0; i < list.Count; i++) TemplateNormalizer.Normalize(list[i]);
            return list;
        }

        private static VariableSpec Variable(string key, string label, string defaultValue, bool required, bool follow)
        {
            VariableSpec v = new VariableSpec();
            v.Key = key;
            v.Label = label;
            v.DefaultValue = defaultValue;
            v.Required = required;
            v.FollowProjectName = follow;
            return v;
        }

        private static FolderSpec Folder(string path, string description)
        {
            FolderSpec f = new FolderSpec();
            f.Path = path;
            f.Description = description;
            return f;
        }

        private static FutureFolderSpec Future(string path, string description, string when)
        {
            FutureFolderSpec f = new FutureFolderSpec();
            f.Path = path;
            f.Description = description;
            f.When = when;
            return f;
        }

        private static TemplateRecord Base(string id, string name, string category, string type, string description)
        {
            TemplateRecord t = TemplateRecord.CreateEmpty(type);
            t.Id = id;
            t.Name = name;
            t.CategoryId = category;
            t.Type = type;
            t.Description = description;
            t.Source = TemplateSources.Builtin;
            t.BuiltinKey = id;
            t.NamePattern = "{{projectName}}";
            t.AutoNameByDefault = true;
            return t;
        }

        private static TemplateRecord AiApp()
        {
            TemplateRecord t = Base(AiAppId, "AI 应用工程", CategoryApp, TemplateTypes.Files,
                "从 AI 生成应用基本样板创建完整工程：包含各版本文档目录、项目约定、构建安装脚本、源码占位目录和项目配置。源码目录与占位变量会按输入改名和填写。");
            t.Variables.Add(Variable("appName", "应用英文标识", "MyApp", true, false));
            t.Variables.Add(Variable("displayName", "应用显示名称", "", true, true));
            t.EmptyDirectories.Add("各版本需求确认稿件");
            t.EmptyDirectories.Add("各版本产品需求文档_PRD");
            t.EmptyDirectories.Add("各版本PRD对应的开发计划");
            t.EmptyDirectories.Add("各版本页面结构与交互设计稿件");
            return t;
        }

        private static TemplateRecord Video()
        {
            TemplateRecord t = Base(VideoId, "视频工程", CategoryVideo, TemplateTypes.Structure,
                "创建视频工程的素材、音频、可编辑工程和成片目录，并生成说明。未来扩展目录只写入说明，不会预先创建。");
            t.NamePattern = "Video_{{date:yyyyMMdd}}_{{projectName}}";
            StructureSpec s = StructureSpec.CreateEmpty();
            s.Title = "视频工程说明";
            s.Intro = "本文件夹是视频工程的顶层目录样板，用来约定素材、音频、工程文件和成片各自放在哪里。它本身不是某个具体项目的成片目录。\n\n新建工程时，可以复制整个文件夹并改成项目名称，保留内部结构；以后也可以由模板程序自动创建。无论手工复制还是程序生成，目录结构和这份说明都保持一致。";
            s.ActiveFolders.Add(Folder("Img", "图片素材：用于画面的原始图片、设计图、贴图、图标、Logo、封面、字幕底板等。"));
            s.ActiveFolders.Add(Folder("Music", "音频素材：背景音乐、配乐、歌曲、配音或旁白、录音和音效。当前音频统一放在这里，规模变大后再考虑细分。"));
            s.ActiveFolders.Add(Folder("Object", "可编辑的工程文件和工程对象。**Premiere Pro（PR）生成的项目文件（`.prproj`）默认放这里**；也可放其他剪辑、合成、音频、图像或字幕软件的工程文件、项目预设和脚本，以及随工程生成的自动保存目录。这里保存制作工程，不放可直接播放的成片或原始媒体。"));
            s.ActiveFolders.Add(Folder("Video", "视频素材和成片：拍摄素材、录屏、动画片段、剪辑导出的成片及预览片。在尚未单独设置 `Export/` 前，导出视频也放在这里，建议用名称或子目录区分源素材和成片。"));
            s.ReadmeDescription = "本说明文件自身：记录结构、用途和使用规则；随每个工程保留在根目录。";
            s.AdditionalNotes.Add("在 PR 等工程软件中引用素材时，尽量从本模板规定的目录取用，并保持相对结构，避免移动工程后出现离线媒体。");
            s.AdditionalNotes.Add("`Object/` 中随工程产生的自动保存文件属于正常配套内容，不要误当作成片或临时垃圾清理。");
            s.AdditionalNotes.Add("工程文件只是引用 `Img/`、`Music/`、`Video/` 中的素材，不会把素材复制进工程文件。转移或备份工程时，请连同这些素材文件夹一起处理。");
            s.Conventions.Add("一个根文件夹对应一个视频工程，不把多个无关项目混在同一套目录里。");
            s.Conventions.Add("原始素材、工程文件和导出成片分开摆放，避免用“最终版”“最终版2”反复覆盖唯一原件。");
            s.Conventions.Add("建议在文件名或子目录中体现日期、版本或来源；需要重命名已被引用的素材时，优先在工程软件内处理或重新链接。");
            s.Conventions.Add("备份时备份整个工程根目录；可重新生成的缓存和代理文件应与需要长期保存的源素材分开看待。");
            s.Conventions.Add("外部音乐、字体、图片和视频等素材应保留来源与授权记录；涉及字体授权时不要随意分发字体文件。");
            s.Conventions.Add("不要在工程目录中保存密码、密钥等敏感凭据。");
            s.FutureFolders.Add(Future("Export", "成片、预览片、不同平台或版本的导出文件", "成片需要与源素材分开管理时"));
            s.FutureFolders.Add(Future("Audio", "音效、配音、录音等", "`Music/` 只保留音乐、音频素材变多需要细分时"));
            s.FutureFolders.Add(Future("Docs", "脚本、分镜、镜头表、字幕文本、素材来源与授权清单、修改记录", "项目需要文字资料和交付记录时"));
            s.FutureFolders.Add(Future("Fonts", "有明确授权的工程字体", "标题、字幕等需要随工程保存字体时"));
            s.FutureFolders.Add(Future("3D", "三维模型、材质、场景和三维工程文件", "项目包含三维制作时"));
            s.FutureFolders.Add(Future("Ref", "参考视频、参考图、需求说明和风格参考", "需要把参考资料与正式素材分开时"));
            s.FutureFolders.Add(Future("Cache", "可重新生成的渲染缓存、代理和临时文件", "缓存明显增大、需要与源素材隔离时；缓存可清理重建，不算核心备份"));
            s.Maintenance.Add("目前以“当前结构”和“当前文件夹和文件的作用”为准；扩展目录只有在实际创建后才成为模板的一部分。");
            s.Maintenance.Add("以后若新增、删除、重命名或调整当前文件夹，应同步更新本说明，保证目录实际结构和文字描述一致。");
            s.Maintenance.Add("随工程复制的 `说明.md` 可以作为该工程的目录约定；工程有特殊安排时，可以在工程内补充记录。");
            t.Structure = s;
            return t;
        }

        private static TemplateRecord Blank()
        {
            TemplateRecord t = Base(BlankId, "空白工程", CategoryGeneral, TemplateTypes.Structure,
                "只创建工程根目录，不预置文件夹或说明文档。可以从空白模板开始定义自己的文件夹结构。");
            t.NamePattern = "{{projectName}}";
            t.Structure = StructureSpec.CreateEmpty();
            t.Structure.Title = "工程说明";
            t.Structure.GenerateDocument = false;
            t.Structure.ReadmeDescription = "本说明文件自身。";
            return t;
        }

        public static void ExtractBuiltinContent(string dataDirectory, List<string> warnings)
        {
            string builtinRoot = Path.Combine(dataDirectory, "builtins");
            string targetRoot = Path.Combine(builtinRoot, AiAppId);
            try
            {
                if (Directory.Exists(targetRoot)) Directory.Delete(targetRoot, true);
                Directory.CreateDirectory(targetRoot);
                Assembly assembly = Assembly.GetExecutingAssembly();
                string[] names = assembly.GetManifestResourceNames();
                int extracted = 0;
                for (int i = 0; i < names.Length; i++)
                {
                    if (!names[i].StartsWith(AiResourcePrefix, StringComparison.Ordinal)) continue;
                    string relative = names[i].Substring(AiResourcePrefix.Length).Replace('\\', '/').TrimStart('/');
                    string pathError;
                    if (!PathRules.ValidateRelativePath(relative, out pathError))
                    {
                        warnings.Add("忽略无效的内置模板资源名称：" + relative);
                        continue;
                    }
                    string destination = Path.Combine(targetRoot, relative.Replace('/', Path.DirectorySeparatorChar));
                    if (!PathRules.IsSameOrInside(destination, targetRoot))
                    {
                        warnings.Add("忽略越界的内置模板资源：" + relative);
                        continue;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    using (Stream input = assembly.GetManifestResourceStream(names[i]))
                    using (FileStream output = File.Create(destination))
                    {
                        input.CopyTo(output);
                    }
                    extracted++;
                }
                if (extracted == 0)
                {
                    warnings.Add("没有找到内置 AI 应用工程模板文件，模板库中该模板的内容将为空。");
                }
                string[] emptyDirs = new string[]
                {
                    "各版本需求确认稿件", "各版本产品需求文档_PRD",
                    "各版本PRD对应的开发计划", "各版本页面结构与交互设计稿件"
                };
                for (int i = 0; i < emptyDirs.Length; i++) Directory.CreateDirectory(Path.Combine(targetRoot, emptyDirs[i]));
            }
            catch (Exception ex)
            {
                warnings.Add("释放内置模板内容失败：" + ex.Message);
            }
        }
    }
}
