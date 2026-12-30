using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectTemplateCreator.Core
{
    public sealed class GenerationRequest
    {
        public TemplateRecord Template { get; set; }
        public string ParentDirectory { get; set; }
        public string ProjectName { get; set; }
        public string OutputName { get; set; }
        public Dictionary<string, string> Variables { get; set; }
        public DateTime Date { get; set; }
        public string ContentDirectory { get; set; }

        public GenerationRequest()
        {
            Variables = new Dictionary<string, string>(StringComparer.Ordinal);
            Date = DateTime.Now;
        }
    }

    public sealed class PlanEntry
    {
        public string RelativePath;
        public bool IsDirectory;
        public string SourcePath;
        public string GeneratedContent;
        public string SourceRelativePath;
    }

    public sealed class GenerationPlan
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public string ParentDirectory { get; set; }
        public string TargetRoot { get; set; }
        public TemplateValues Values { get; set; }
        public List<PlanEntry> Entries { get; set; }
        public int FileCount { get; set; }
        public int DirectoryCount { get; set; }
        public int SubstitutionCount { get; set; }

        public GenerationPlan()
        {
            Entries = new List<PlanEntry>();
        }
    }

    public sealed class ProjectGenerationResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public string TargetRoot { get; set; }
        public int FileCount { get; set; }
        public int DirectoryCount { get; set; }
        public int SubstitutionCount { get; set; }
        public List<string> Lines { get; set; }
        public ProjectGenerationResult() { Lines = new List<string>(); }
    }

    public static class ProjectGenerator
    {
        public static GenerationPlan Plan(GenerationRequest request)
        {
            GenerationPlan plan = new GenerationPlan();
            if (request == null || request.Template == null) { plan.Error = "未选择模板。"; return plan; }
            TemplateRecord template = request.Template;
            List<string> errors = TemplateValidator.Validate(template, null);
            if (errors.Count > 0) { plan.Error = "模板无效：" + string.Join("；", errors.ToArray()); return plan; }
            string parent;
            try { parent = Path.GetFullPath((request.ParentDirectory ?? "").Trim()); }
            catch (Exception ex) { plan.Error = "保存位置无效：" + ex.Message; return plan; }
            if (parent.Length == 0 || !Directory.Exists(parent))
            {
                plan.Error = "保存位置不存在或不是文件夹：" + parent;
                return plan;
            }
            plan.ParentDirectory = parent;
            string output = (request.OutputName ?? "").Trim();
            string nameError;
            if (!PathRules.IsValidSegment(output, out nameError))
            {
                plan.Error = string.IsNullOrEmpty(output) ? "工程名称不能为空。" : "工程名称无效：" + nameError;
                return plan;
            }
            string target = Path.Combine(parent, output);
            plan.TargetRoot = target;
            if (Directory.Exists(target) || File.Exists(target))
            {
                plan.Error = "目标已存在，程序不会覆盖或合并：" + target;
                return plan;
            }
            DirectoryInfo parentInfo = new DirectoryInfo(parent);
            if (FileTreeUtility.IsReparsePoint(parentInfo))
            {
                // A junction as a normal destination is allowed; only template content links are rejected.
            }
            string contentRoot = request.ContentDirectory ?? "";
            if (template.Type == TemplateTypes.Files)
            {
                if (string.IsNullOrEmpty(contentRoot) || !Directory.Exists(contentRoot))
                {
                    plan.Error = "模板内容目录不存在：" + contentRoot;
                    return plan;
                }
                contentRoot = Path.GetFullPath(contentRoot);
                if (PathRules.IsSameOrInside(parent, contentRoot))
                {
                    plan.Error = "保存位置不能是模板内容目录或其子目录。";
                    return plan;
                }
            }
            DateTime date = request.Date == default(DateTime) ? DateTime.Now : request.Date;
            TemplateValues values = TemplateValueResolver.Resolve(template, request.ProjectName, output, request.Variables, date);
            if (values.Errors.Count > 0)
            {
                plan.Error = string.Join("；", values.Errors.ToArray());
                return plan;
            }
            plan.Values = values;
            try
            {
                if (template.Type == TemplateTypes.Structure)
                {
                    BuildStructurePlan(plan, template, target);
                }
                else
                {
                    BuildFilePlan(plan, template, contentRoot, target, values);
                }
            }
            catch (Exception ex)
            {
                plan.Error = ex.Message;
                return plan;
            }
            if (!string.IsNullOrEmpty(plan.Error))
            {
                plan.Entries.Clear();
                return plan;
            }
            plan.Success = true;
            return plan;
        }

        private static void BuildStructurePlan(GenerationPlan plan, TemplateRecord template, string target)
        {
            StructureSpec structure = template.Structure;
            if (structure.ActiveFolders != null)
            {
                for (int i = 0; i < structure.ActiveFolders.Count; i++)
                {
                    FolderSpec folder = structure.ActiveFolders[i];
                    string path = TemplateNormalizer.RelativePath(folder.Path);
                    AddDirectoryEntry(plan, path, target);
                }
            }
            if (structure.GenerateDocument)
            {
                PlanEntry doc = new PlanEntry();
                doc.RelativePath = TemplateConstants.DocumentFileName;
                doc.IsDirectory = false;
                doc.GeneratedContent = StructureDocumentRenderer.Render(template);
                AddEntry(plan, doc, target);
            }
        }

        private static void AddDirectoryEntry(GenerationPlan plan, string path, string target)
        {
            PlanEntry entry = new PlanEntry();
            entry.RelativePath = path;
            entry.IsDirectory = true;
            AddEntry(plan, entry, target);
        }

        private static void AddEntry(GenerationPlan plan, PlanEntry entry, string target)
        {
            string pathError;
            if (!PathRules.ValidateRelativePath(entry.RelativePath, out pathError))
                throw new InvalidOperationException("生成路径无效：" + pathError);
            string finalPath = Path.Combine(target, entry.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            if (finalPath.Length > 245)
                throw new InvalidOperationException("生成路径过长：" + entry.RelativePath + "。请缩短工程名称、变量值或保存位置。");
            for (int i = 0; i < plan.Entries.Count; i++)
            {
                PlanEntry existing = plan.Entries[i];
                if (string.Equals(existing.RelativePath, entry.RelativePath, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("多个模板项生成了相同路径：" + entry.RelativePath + "（Windows 不区分大小写）。");
                if (!existing.IsDirectory && entry.RelativePath.StartsWith(existing.RelativePath + "/", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("文件与目录发生路径冲突：" + existing.RelativePath);
                if (!entry.IsDirectory && existing.RelativePath.StartsWith(entry.RelativePath + "/", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("文件与目录发生路径冲突：" + entry.RelativePath);
            }
            plan.Entries.Add(entry);
            if (entry.IsDirectory) plan.DirectoryCount++;
            else plan.FileCount++;
        }

        private static void BuildFilePlan(GenerationPlan plan, TemplateRecord template, string contentRoot, string target, TemplateValues values)
        {
            List<PlanEntry> sourceEntries = new List<PlanEntry>();
            CollectSource(contentRoot, contentRoot, sourceEntries, 0);
            for (int i = 0; i < sourceEntries.Count; i++)
            {
                PlanEntry source = sourceEntries[i];
                string rendered = FileTreeUtility.ReplaceDeclaredTokens(source.SourceRelativePath, values);
                string[] parts = rendered.Split('/');
                for (int p = 0; p < parts.Length; p++)
                {
                    string segmentError;
                    if (!PathRules.IsValidSegment(parts[p], out segmentError))
                        throw new InvalidOperationException("变量替换后的路径“" + rendered + "”无效：" + segmentError);
                }
                source.RelativePath = rendered;
                AddEntry(plan, source, target);
            }
        }

        private static void CollectSource(string contentRoot, string directory, List<PlanEntry> entries, int depth)
        {
            if (depth > 64) throw new InvalidOperationException("模板内容目录层级过深（超过 64 层）。");
            foreach (string child in Directory.GetDirectories(directory))
            {
                DirectoryInfo info = new DirectoryInfo(child);
                if (FileTreeUtility.IsReparsePoint(info)) throw new InvalidOperationException("模板内容中不允许符号链接：" + info.FullName);
                PlanEntry entry = new PlanEntry();
                entry.IsDirectory = true;
                entry.SourcePath = child;
                entry.SourceRelativePath = FileTreeUtility.Relative(contentRoot, child);
                entries.Add(entry);
                CollectSource(contentRoot, child, entries, depth + 1);
            }
            foreach (string file in Directory.GetFiles(directory))
            {
                FileInfo info = new FileInfo(file);
                if (FileTreeUtility.IsReparsePoint(info)) throw new InvalidOperationException("模板内容中不允许符号链接：" + info.FullName);
                PlanEntry entry = new PlanEntry();
                entry.IsDirectory = false;
                entry.SourcePath = file;
                entry.SourceRelativePath = FileTreeUtility.Relative(contentRoot, file);
                entries.Add(entry);
            }
        }

        public static ProjectGenerationResult Create(GenerationRequest request)
        {
            ProjectGenerationResult result = new ProjectGenerationResult();
            GenerationPlan plan = Plan(request);
            if (!plan.Success)
            {
                result.Error = plan.Error;
                return result;
            }
            string staging = Path.Combine(plan.ParentDirectory, ".ptg-" + Guid.NewGuid().ToString("N").Substring(0, 10));
            bool stagingCreated = false;
            try
            {
                if (Directory.Exists(plan.TargetRoot) || File.Exists(plan.TargetRoot))
                    throw new IOException("目标已存在，程序不会覆盖或合并：" + plan.TargetRoot);
                Directory.CreateDirectory(staging);
                stagingCreated = true;
                for (int i = 0; i < plan.Entries.Count; i++)
                {
                    PlanEntry entry = plan.Entries[i];
                    string destination = Path.Combine(staging, entry.RelativePath.Replace('/', Path.DirectorySeparatorChar));
                    if (!PathRules.IsSameOrInside(destination, staging))
                        throw new InvalidOperationException("拒绝在目标目录之外写入：" + entry.RelativePath);
                    if (entry.IsDirectory)
                    {
                        Directory.CreateDirectory(destination);
                    }
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(destination));
                        if (entry.GeneratedContent != null)
                        {
                            File.WriteAllText(destination, entry.GeneratedContent, new UTF8Encoding(false));
                        }
                        else if (request.Template.Type == TemplateTypes.Files)
                        {
                            result.SubstitutionCount += CopyFileWithSubstitution(entry.SourcePath, destination, plan.Values);
                        }
                        else
                        {
                            File.Copy(entry.SourcePath, destination, false);
                        }
                    }
                }
                Directory.Move(staging, plan.TargetRoot);
                stagingCreated = false;
                result.Success = true;
                result.TargetRoot = plan.TargetRoot;
                result.FileCount = plan.FileCount;
                result.DirectoryCount = plan.DirectoryCount;
                result.Lines = DescribeEntries(plan, 1000);
                return result;
            }
            catch (Exception ex)
            {
                result.Error = "创建失败，未留下半成品工程：" + ex.Message;
                result.TargetRoot = plan.TargetRoot;
                return result;
            }
            finally
            {
                if (stagingCreated && Directory.Exists(staging))
                {
                    try { Directory.Delete(staging, true); } catch { }
                }
            }
        }

        public static ProjectGenerationResult Preview(GenerationRequest request)
        {
            ProjectGenerationResult result = new ProjectGenerationResult();
            GenerationPlan plan = Plan(request);
            if (!plan.Success)
            {
                result.Error = plan.Error;
                return result;
            }
            result.Success = true;
            result.TargetRoot = plan.TargetRoot;
            result.FileCount = plan.FileCount;
            result.DirectoryCount = plan.DirectoryCount;
            result.Lines = DescribeEntries(plan, 400);
            if (request.Template.Type == TemplateTypes.Files)
            {
                for (int i = 0; i < plan.Entries.Count; i++)
                {
                    PlanEntry entry = plan.Entries[i];
                    if (entry.IsDirectory) continue;
                    result.SubstitutionCount += CountSubstitutions(entry, plan.Values);
                }
            }
            return result;
        }

        private static List<string> DescribeEntries(GenerationPlan plan, int max)
        {
            List<string> lines = new List<string>();
            for (int i = 0; i < plan.Entries.Count && i < max; i++)
            {
                PlanEntry entry = plan.Entries[i];
                lines.Add(entry.RelativePath + (entry.IsDirectory ? "/" : ""));
            }
            if (plan.Entries.Count > max) lines.Add("… 其余 " + (plan.Entries.Count - max) + " 项");
            return lines;
        }

        private static int CopyFileWithSubstitution(string source, string destination, TemplateValues values)
        {
            byte[] bytes = File.ReadAllBytes(source);
            if (!FileTreeUtility.IsTextPath(source)) { File.WriteAllBytes(destination, bytes); return 0; }
            string text;
            Encoding encoding;
            byte[] preamble;
            if (!FileTreeUtility.TryReadText(bytes, out text, out encoding, out preamble))
            {
                File.WriteAllBytes(destination, bytes);
                return 0;
            }
            int replacements = 0;
            string replaced = ReplaceWithCount(text, values, out replacements);
            byte[] output = FileTreeUtility.EncodeText(replaced, encoding, preamble);
            File.WriteAllBytes(destination, output);
            return replacements;
        }

        private static int CountSubstitutions(PlanEntry entry, TemplateValues values)
        {
            if (entry.IsDirectory || entry.GeneratedContent != null) return 0;
            int count;
            string path = entry.SourcePath;
            if (!FileTreeUtility.IsTextPath(path)) return 0;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                string text;
                Encoding encoding;
                byte[] preamble;
                if (!FileTreeUtility.TryReadText(bytes, out text, out encoding, out preamble)) return 0;
                ReplaceWithCount(text, values, out count);
            }
            catch { return 0; }
            return count;
        }

        public static string ReplaceWithCount(string text, TemplateValues values, out int count)
        {
            string result = text;
            count = 0;
            foreach (KeyValuePair<string, string> pair in values.Values)
            {
                string token = "{{" + pair.Key + "}}";
                int occurrences = 0;
                int index = 0;
                while ((index = result.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
                {
                    occurrences++;
                    index += token.Length;
                }
                if (occurrences > 0)
                {
                    result = result.Replace(token, pair.Value ?? "");
                    count += occurrences;
                }
            }
            return result;
        }
    }
}
