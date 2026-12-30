using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectTemplateCreator.Core
{
    public sealed class LibraryService
    {
        private readonly List<TemplateRecord> builtinTemplates;
        private LibraryState state;
        private List<CategoryRecord> categories;

        public string DataDirectory { get; private set; }
        public string LibraryPath { get; private set; }
        public string BackupsDirectory { get; private set; }
        public string TemplatesDirectory { get; private set; }
        public List<string> Warnings { get; private set; }
        public LibraryState State { get { return state; } }
        public AppSettings Settings { get { return state.Settings; } }
        public List<CategoryRecord> Categories { get { return new List<CategoryRecord>(categories); } }
        public List<TemplateRecord> Templates
        {
            get
            {
                List<TemplateRecord> result = new List<TemplateRecord>();
                for (int i = 0; i < builtinTemplates.Count; i++) result.Add(Clone(builtinTemplates[i]));
                for (int i = 0; i < state.Templates.Count; i++) result.Add(Clone(state.Templates[i]));
                return result;
            }
        }

        public LibraryService(string dataDirectory)
        {
            DataDirectory = string.IsNullOrEmpty(dataDirectory)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ProjectTemplateCreator")
                : Path.GetFullPath(dataDirectory);
            LibraryPath = Path.Combine(DataDirectory, "library.json");
            BackupsDirectory = Path.Combine(DataDirectory, "backups");
            TemplatesDirectory = Path.Combine(DataDirectory, "templates");
            Warnings = new List<string>();
            Directory.CreateDirectory(DataDirectory);
            Directory.CreateDirectory(BackupsDirectory);
            Directory.CreateDirectory(TemplatesDirectory);
            BuiltinTemplates.ExtractBuiltinContent(DataDirectory, Warnings);
            builtinTemplates = BuiltinTemplates.LoadAll();
            state = LoadState();
            categories = BuildCategories();
        }

        private LibraryState LoadState()
        {
            LibraryState empty = CreateDefaultState();
            if (!File.Exists(LibraryPath)) return empty;
            try
            {
                string json = File.ReadAllText(LibraryPath, Encoding.UTF8);
                LibraryState loaded = JsonCodec.Deserialize<LibraryState>(json);
                if (loaded == null) throw new InvalidDataException("模板库文件为空。");
                if (loaded.SchemaVersion > TemplateConstants.SchemaVersion) throw new InvalidDataException("模板库版本比当前程序支持的新。");
                loaded.SchemaVersion = TemplateConstants.SchemaVersion;
                if (loaded.Categories == null) loaded.Categories = new List<CategoryRecord>();
                if (loaded.Templates == null) loaded.Templates = new List<TemplateRecord>();
                if (loaded.Settings == null) loaded.Settings = empty.Settings;
                for (int i = 0; i < loaded.Templates.Count; i++)
                {
                    TemplateNormalizer.Normalize(loaded.Templates[i]);
                    if (!string.Equals(loaded.Templates[i].Source, TemplateSources.Custom, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("自定义模板记录来源不是 custom。");
                }
                for (int i = 0; i < loaded.Categories.Count; i++)
                {
                    CategoryRecord c = loaded.Categories[i];
                    c.Builtin = false;
                    c.Name = TemplateNormalizer.CleanLine(c.Name);
                }
                loaded.Settings.DefaultTemplateId = TemplateNormalizer.CleanLine(loaded.Settings.DefaultTemplateId);
                loaded.Settings.DefaultCategoryId = TemplateNormalizer.CleanLine(loaded.Settings.DefaultCategoryId);
                loaded.Settings.LastOutputDirectory = TemplateNormalizer.CleanLine(loaded.Settings.LastOutputDirectory);
                loaded.Settings.DefaultOutputDirectory = TemplateNormalizer.CleanLine(loaded.Settings.DefaultOutputDirectory);
                if (loaded.Settings.RecentProjects == null) loaded.Settings.RecentProjects = new List<string>();
                List<string> cleanedRecent = new List<string>();
                for (int i = 0; i < loaded.Settings.RecentProjects.Count; i++)
                {
                    string item = (loaded.Settings.RecentProjects[i] ?? "").Trim();
                    if (item.Length > 0 && !cleanedRecent.Contains(item)) cleanedRecent.Add(item);
                    if (cleanedRecent.Count >= 5) break;
                }
                loaded.Settings.RecentProjects = cleanedRecent;
                return loaded;
            }
            catch (Exception ex)
            {
                Warnings.Add("读取模板库失败，原文件已另存备份：" + ex.Message);
                try
                {
                    string backup = Path.Combine(BackupsDirectory, "corrupt-library-" + Stamp() + ".json");
                    File.Copy(LibraryPath, backup, true);
                }
                catch
                {
                }
                return empty;
            }
        }

        private LibraryState CreateDefaultState()
        {
            LibraryState value = new LibraryState();
            value.SchemaVersion = TemplateConstants.SchemaVersion;
            value.Categories = new List<CategoryRecord>();
            value.Templates = new List<TemplateRecord>();
            value.Settings = new AppSettings();
            value.Settings.DefaultTemplateId = TemplateConstants.DefaultTemplateId;
            value.Settings.DefaultCategoryId = TemplateConstants.DefaultCategoryId;
            value.Settings.LastOutputDirectory = "";
            value.Settings.DefaultOutputDirectory = "";
            value.Settings.OpenAfterCreate = true;
            value.Settings.HasSeenCreateGuide = false;
            value.Settings.RecentProjects = new List<string>();
            return value;
        }

        private List<CategoryRecord> BuildCategories()
        {
            List<CategoryRecord> all = BuiltinTemplates.BuiltinCategories();
            if (state.Categories != null)
            {
                state.Categories.Sort(delegate(CategoryRecord a, CategoryRecord b) { return a.Order.CompareTo(b.Order); });
                for (int i = 0; i < state.Categories.Count; i++)
                {
                    CategoryRecord c = state.Categories[i];
                    c.Builtin = false;
                    c.Order = 100 + i;
                    all.Add(c);
                }
            }
            return all;
        }

        private void RefreshDerived()
        {
            categories = BuildCategories();
            if (GetTemplate(state.Settings.DefaultTemplateId) == null)
                state.Settings.DefaultTemplateId = TemplateConstants.DefaultTemplateId;
            if (GetCategory(state.Settings.DefaultCategoryId) == null)
                state.Settings.DefaultCategoryId = TemplateConstants.DefaultCategoryId;
        }

        public TemplateRecord GetTemplate(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < builtinTemplates.Count; i++)
                if (string.Equals(builtinTemplates[i].Id, id, StringComparison.OrdinalIgnoreCase)) return Clone(builtinTemplates[i]);
            for (int i = 0; i < state.Templates.Count; i++)
                if (string.Equals(state.Templates[i].Id, id, StringComparison.OrdinalIgnoreCase)) return Clone(state.Templates[i]);
            return null;
        }

        public CategoryRecord GetCategory(string id)
        {
            for (int i = 0; i < categories.Count; i++)
                if (string.Equals(categories[i].Id, id, StringComparison.OrdinalIgnoreCase)) return categories[i];
            return null;
        }

        public string CategoryName(string id)
        {
            CategoryRecord c = GetCategory(id);
            return c == null ? "未分类" : c.Name;
        }

        public bool IsBuiltin(string templateId)
        {
            for (int i = 0; i < builtinTemplates.Count; i++)
                if (string.Equals(builtinTemplates[i].Id, templateId, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public string GetContentDirectory(TemplateRecord template)
        {
            if (template == null || template.Type != TemplateTypes.Files) return "";
            if (IsBuiltin(template.Id)) return Path.Combine(DataDirectory, "builtins", template.Id);
            return Path.Combine(TemplatesDirectory, template.Id, "content");
        }

        public List<string> ValidateTemplate(TemplateRecord template)
        {
            RefreshDerived();
            return TemplateValidator.Validate(template, categories);
        }

        public TemplateRecord CreateStructureTemplate(TemplateRecord draft)
        {
            if (draft == null) throw new ArgumentNullException("draft");
            TemplateRecord record = Clone(draft);
            record.Type = TemplateTypes.Structure;
            record.Id = NewId();
            record.Source = TemplateSources.Custom;
            record.BuiltinKey = "";
            record.CreatedUtc = Now();
            record.UpdatedUtc = record.CreatedUtc;
            if (record.Structure == null) record.Structure = StructureSpec.CreateEmpty();
            record.Structure.GenerateDocument = draft.Structure != null && draft.Structure.GenerateDocument;
            ValidateAndThrow(record);
            state.Templates.Add(record);
            Save();
            return Clone(record);
        }

        public TemplateRecord UpdateCustomTemplate(TemplateRecord changed)
        {
            if (changed == null) throw new ArgumentNullException("changed");
            int index = FindCustomIndex(changed.Id);
            if (index < 0) throw new InvalidOperationException("只能修改自定义模板。");
            TemplateRecord record = Clone(changed);
            record.Source = TemplateSources.Custom;
            record.Type = state.Templates[index].Type;
            if (record.Type == TemplateTypes.Structure && record.Structure == null) throw new InvalidOperationException("结构模板缺少结构定义。");
            if (record.Type == TemplateTypes.Files) record.Structure = null;
            record.BuiltinKey = "";
            record.CreatedUtc = state.Templates[index].CreatedUtc;
            record.UpdatedUtc = Now();
            ValidateAndThrow(record);
            state.Templates[index] = record;
            Save();
            return Clone(record);
        }

        public TemplateRecord DuplicateTemplate(string sourceId)
        {
            TemplateRecord source = GetTemplate(sourceId);
            if (source == null) throw new InvalidOperationException("要复制的模板不存在。");
            TemplateRecord copy = Clone(source);
            copy.Id = NewId();
            copy.Source = TemplateSources.Custom;
            copy.BuiltinKey = "";
            copy.Name = source.Name + " - 副本";
            if (copy.Name.Length > 80) copy.Name = source.Name.Substring(0, Math.Min(source.Name.Length, 74)) + " - 副本";
            copy.CreatedUtc = Now();
            copy.UpdatedUtc = copy.CreatedUtc;
            ValidateAndThrow(copy);
            string contentTarget = Path.Combine(TemplatesDirectory, copy.Id, "content");
            if (copy.Type == TemplateTypes.Files)
            {
                string sourceDir = GetContentDirectory(source);
                if (string.IsNullOrEmpty(sourceDir) || !Directory.Exists(sourceDir))
                    throw new InvalidOperationException("源模板内容目录不存在：" + sourceDir);
                FileTreeUtility.CopySnapshot(sourceDir, contentTarget);
            }
            state.Templates.Add(copy);
            try
            {
                Save();
            }
            catch
            {
                state.Templates.Remove(copy);
                try { FileTreeUtility.SafeDeleteOwned(contentTarget, TemplatesDirectory); } catch { }
                throw;
            }
            return Clone(copy);
        }

        public TemplateRecord ImportFileTemplate(string name, string categoryId, string description,
            string sourceDirectory, HashSet<string> includedExclusions)
        {
            string source = Path.GetFullPath((sourceDirectory ?? "").Trim());
            if (!Directory.Exists(source)) throw new InvalidOperationException("导入目录不存在：" + source);
            if (PathRules.IsSameOrInside(source, DataDirectory))
                throw new InvalidOperationException("不能从模板库自己的数据目录导入模板。");
            TemplateRecord record = TemplateRecord.CreateEmpty(TemplateTypes.Files);
            record.Id = NewId();
            record.Name = TemplateNormalizer.CleanLine(name);
            record.CategoryId = categoryId;
            record.Description = TemplateNormalizer.CleanBlock(description);
            record.Source = TemplateSources.Custom;
            record.BuiltinKey = "";
            record.NamePattern = "{{projectName}}";
            record.CreatedUtc = Now();
            record.UpdatedUtc = record.CreatedUtc;
            ValidateAndThrow(record);
            string ownedRoot = Path.Combine(TemplatesDirectory, record.Id);
            string content = Path.Combine(ownedRoot, "content");
            try
            {
                TemplateImporter.CopyImport(source, content, includedExclusions);
            }
            catch
            {
                try { if (Directory.Exists(ownedRoot)) FileTreeUtility.SafeDeleteOwned(ownedRoot, TemplatesDirectory); } catch { }
                throw;
            }
            state.Templates.Add(record);
            try
            {
                Save();
            }
            catch
            {
                state.Templates.Remove(record);
                try { if (Directory.Exists(ownedRoot)) FileTreeUtility.SafeDeleteOwned(ownedRoot, TemplatesDirectory); } catch { }
                throw;
            }
            return Clone(record);
        }

        public void DeleteCustomTemplate(string id)
        {
            int index = FindCustomIndex(id);
            if (index < 0) throw new InvalidOperationException("只能删除自定义模板。");
            TemplateRecord record = state.Templates[index];
            string contentDir = GetContentDirectory(record);
            string backupDir = Path.Combine(BackupsDirectory, "deleted-" + record.Id + "-" + Stamp());
            if (record.Type == TemplateTypes.Files && Directory.Exists(contentDir))
            {
                FileTreeUtility.CopySnapshot(contentDir, backupDir);
            }
            state.Templates.RemoveAt(index);
            if (state.Settings.DefaultTemplateId == record.Id)
                state.Settings.DefaultTemplateId = TemplateConstants.DefaultTemplateId;
            Save();
            if (record.Type == TemplateTypes.Files)
            {
                string ownedRoot = Path.Combine(TemplatesDirectory, record.Id);
                if (Directory.Exists(ownedRoot)) FileTreeUtility.SafeDeleteOwned(ownedRoot, TemplatesDirectory);
            }
        }

        public void SetDefaultTemplate(string templateId)
        {
            if (GetTemplate(templateId) == null) throw new InvalidOperationException("模板不存在。");
            state.Settings.DefaultTemplateId = templateId;
            Save();
        }

        public void SetDefaultCategory(string categoryId)
        {
            if (GetCategory(categoryId) == null) throw new InvalidOperationException("分类不存在。");
            state.Settings.DefaultCategoryId = categoryId;
            Save();
        }

        public CategoryRecord AddCategory(string name)
        {
            string cleaned = TemplateNormalizer.CleanLine(name);
            ValidateCategoryName(cleaned, "");
            CategoryRecord c = new CategoryRecord();
            c.Id = "cat-" + Guid.NewGuid().ToString("N");
            c.Name = cleaned;
            c.Builtin = false;
            int max = 100;
            for (int i = 0; i < state.Categories.Count; i++) max = Math.Max(max, state.Categories[i].Order);
            c.Order = max + 1;
            state.Categories.Add(c);
            Save();
            return c;
        }

        public void RenameCategory(string id, string newName)
        {
            if (GetCategory(id) == null) throw new InvalidOperationException("分类不存在。");
            if (IsBuiltinCategory(id)) throw new InvalidOperationException("内置分类不能改名。");
            string cleaned = TemplateNormalizer.CleanLine(newName);
            ValidateCategoryName(cleaned, id);
            for (int i = 0; i < state.Categories.Count; i++)
                if (state.Categories[i].Id == id) { state.Categories[i].Name = cleaned; break; }
            Save();
        }

        public void DeleteCategory(string id)
        {
            if (IsBuiltinCategory(id)) throw new InvalidOperationException("内置分类不能删除。");
            int index = -1;
            for (int i = 0; i < state.Categories.Count; i++)
                if (state.Categories[i].Id == id) { index = i; break; }
            if (index < 0) throw new InvalidOperationException("分类不存在。");
            List<TemplateRecord> templates = Templates;
            for (int i = 0; i < templates.Count; i++)
                if (templates[i].CategoryId == id)
                    throw new InvalidOperationException("该分类仍有模板。请先把这些模板移到其他分类。");
            state.Categories.RemoveAt(index);
            if (state.Settings.DefaultCategoryId == id) state.Settings.DefaultCategoryId = TemplateConstants.DefaultCategoryId;
            Save();
        }

        private bool IsBuiltinCategory(string id)
        {
            List<CategoryRecord> builtin = BuiltinTemplates.BuiltinCategories();
            for (int i = 0; i < builtin.Count; i++) if (builtin[i].Id == id) return true;
            return false;
        }

        private void ValidateCategoryName(string name, string exceptId)
        {
            if (string.IsNullOrEmpty(name)) throw new InvalidOperationException("分类名称不能为空。");
            if (name.Length > 30) throw new InvalidOperationException("分类名称最多 30 个字符。");
            if (name.IndexOf('/') >= 0 || name.IndexOf('\\') >= 0)
                throw new InvalidOperationException("分类名称不能包含斜杠。");
            for (int i = 0; i < categories.Count; i++)
            {
                if (categories[i].Id != exceptId && string.Equals(categories[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("已存在同名分类：" + name);
            }
        }

        public void UpdateSettings(AppSettings settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            if (GetTemplate(settings.DefaultTemplateId) == null) throw new InvalidOperationException("默认模板不存在。");
            if (GetCategory(settings.DefaultCategoryId) == null) throw new InvalidOperationException("默认分类不存在。");
            string directory = (settings.DefaultOutputDirectory ?? "").Trim();
            if (directory.Length > 0 && !Directory.Exists(directory))
                throw new InvalidOperationException("默认保存位置不存在：" + directory);
            state.Settings.DefaultTemplateId = settings.DefaultTemplateId;
            state.Settings.DefaultCategoryId = settings.DefaultCategoryId;
            state.Settings.DefaultOutputDirectory = directory;
            state.Settings.OpenAfterCreate = settings.OpenAfterCreate;
            Save();
        }

        public void RememberLastOutputDirectory(string directory)
        {
            state.Settings.LastOutputDirectory = directory ?? "";
            Save();
        }

        public void RememberCreatedProject(string projectPath, string parentDirectory)
        {
            state.Settings.LastOutputDirectory = parentDirectory ?? "";
            if (state.Settings.RecentProjects == null) state.Settings.RecentProjects = new List<string>();
            string cleaned = (projectPath ?? "").Trim();
            if (cleaned.Length > 0)
            {
                for (int i = state.Settings.RecentProjects.Count - 1; i >= 0; i--)
                    if (string.Equals(state.Settings.RecentProjects[i], cleaned, StringComparison.OrdinalIgnoreCase))
                        state.Settings.RecentProjects.RemoveAt(i);
                state.Settings.RecentProjects.Insert(0, cleaned);
                while (state.Settings.RecentProjects.Count > 5)
                    state.Settings.RecentProjects.RemoveAt(state.Settings.RecentProjects.Count - 1);
            }
            Save();
        }

        public void SetCreateGuideSeen(bool seen)
        {
            state.Settings.HasSeenCreateGuide = seen;
            Save();
        }

        public bool Save()
        {
            ValidateAll();
            Directory.CreateDirectory(DataDirectory);
            Directory.CreateDirectory(BackupsDirectory);
            state.SchemaVersion = TemplateConstants.SchemaVersion;
            if (File.Exists(LibraryPath))
            {
                string backup = Path.Combine(BackupsDirectory, "library-" + Stamp() + ".json");
                File.Copy(LibraryPath, backup, true);
            }
            AtomicFile.WriteAllText(LibraryPath, JsonCodec.Serialize(state));
            return true;
        }

        private void ValidateAll()
        {
            RefreshDerived();
            for (int i = 0; i < state.Templates.Count; i++)
            {
                List<string> errors = TemplateValidator.Validate(state.Templates[i], categories);
                if (errors.Count > 0) throw new InvalidOperationException("模板无效：" + string.Join("；", errors.ToArray()));
            }
        }

        private void ValidateAndThrow(TemplateRecord record)
        {
            List<string> errors = ValidateTemplate(record);
            if (errors.Count > 0) throw new InvalidOperationException("模板无效：" + string.Join("；", errors.ToArray()));
        }

        private int FindCustomIndex(string id)
        {
            for (int i = 0; i < state.Templates.Count; i++)
                if (string.Equals(state.Templates[i].Id, id, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        public static string NewId() { return "tpl-" + Guid.NewGuid().ToString("N"); }
        public static string Now() { return DateTime.UtcNow.ToString("o"); }
        private static string Stamp() { return DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6); }

        public static TemplateRecord Clone(TemplateRecord source)
        {
            if (source == null) return null;
            TemplateRecord copy = JsonCodec.Deserialize<TemplateRecord>(JsonCodec.Serialize(source));
            TemplateNormalizer.Normalize(copy);
            return copy;
        }
    }

    public static class AtomicFile
    {
        public static void WriteAllText(string path, string content)
        {
            string directory = Path.GetDirectoryName(path);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, content, new UTF8Encoding(false));
                FileReplacement.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp)) { try { File.Delete(temp); } catch { } }
            }
        }
    }
}
