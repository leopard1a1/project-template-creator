using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ProjectTemplateCreator.Core
{
    public static class PathRules
    {
        private static readonly string[] ReservedNames = new string[]
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        public static bool IsValidSegment(string segment, out string error)
        {
            error = "";
            if (string.IsNullOrEmpty(segment))
            {
                error = "名称不能为空。";
                return false;
            }
            if (segment == "." || segment == "..")
            {
                error = "名称不能是 . 或 ..。";
                return false;
            }
            if (segment.Length > 255)
            {
                error = "名称过长（最多 255 个字符）。";
                return false;
            }
            if (segment[segment.Length - 1] == '.' || segment[segment.Length - 1] == ' ')
            {
                error = "名称不能以点或空格结尾。";
                return false;
            }
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < segment.Length; i++)
            {
                char c = segment[i];
                if (c < 32 || c == 127)
                {
                    error = "名称不能包含控制字符。";
                    return false;
                }
                if (Array.IndexOf(invalid, c) >= 0 || c == '\\' || c == '/')
                {
                    error = "名称不能包含 / \\ : * ? \" < > | 等非法文件名字符。";
                    return false;
                }
            }
            string first = segment;
            int dot = first.IndexOf('.');
            if (dot >= 0) first = first.Substring(0, dot);
            first = first.TrimEnd(' ');
            for (int i = 0; i < ReservedNames.Length; i++)
            {
                if (string.Equals(first, ReservedNames[i], StringComparison.OrdinalIgnoreCase))
                {
                    error = "名称不能使用 Windows 保留设备名（如 CON、NUL、COM1）。";
                    return false;
                }
            }
            return true;
        }

        public static bool ValidateRelativePath(string path, out string error)
        {
            error = "";
            if (string.IsNullOrEmpty(path))
            {
                error = "相对路径不能为空。";
                return false;
            }
            if (path.IndexOf(':') >= 0)
            {
                error = "路径不能包含盘符或冒号：" + path;
                return false;
            }
            string[] parts = path.Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                string partError;
                if (!IsValidSegment(parts[i], out partError))
                {
                    error = "路径“" + path + "”无效：" + partError;
                    return false;
                }
            }
            return true;
        }

        public static bool IsSameOrInside(string candidate, string root)
        {
            string c = Path.GetFullPath(candidate).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string r = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (c.Length == 0 || r.Length == 0) return false;
            if (string.Equals(c, r, StringComparison.OrdinalIgnoreCase)) return true;
            return c.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static class NamePatternRenderer
    {
        public static bool TryParse(string pattern, out List<NameToken> tokens, out string error)
        {
            tokens = new List<NameToken>();
            error = "";
            string value = pattern ?? "";
            int index = 0;
            while (index < value.Length)
            {
                int open = value.IndexOf("{{", index, StringComparison.Ordinal);
                if (open < 0)
                {
                    tokens.Add(NameToken.Literal(value.Substring(index)));
                    break;
                }
                int close = value.IndexOf("}}", open + 2, StringComparison.Ordinal);
                if (close < 0)
                {
                    error = "默认名称规则中存在没有结束的 {{。";
                    return false;
                }
                if (open > index)
                {
                    tokens.Add(NameToken.Literal(value.Substring(index, open - index)));
                }
                string name = value.Substring(open + 2, close - open - 2).Trim();
                if (name.StartsWith("date:", StringComparison.Ordinal))
                {
                    string format = name.Substring(5);
                    if (format.Length == 0)
                    {
                        error = "日期变量必须提供格式，例如 {{date:yyyyMMdd}}。";
                        return false;
                    }
                    try
                    {
                        DateTime.Now.ToString(format, CultureInfo.InvariantCulture);
                    }
                    catch
                    {
                        error = "日期格式无效：" + format;
                        return false;
                    }
                    tokens.Add(NameToken.Date(format));
                }
                else if (name == "projectName")
                {
                    tokens.Add(NameToken.Variable("projectName"));
                }
                else
                {
                    error = "默认名称规则只支持 {{projectName}} 和 {{date:格式}}，不支持：" + name;
                    return false;
                }
                index = close + 2;
            }
            return true;
        }

        public static string Render(string pattern, string projectName, DateTime date, out string error)
        {
            List<NameToken> tokens;
            if (!TryParse(pattern, out tokens, out error))
            {
                return "";
            }
            StringBuilder builder = new StringBuilder();
            bool previousOmitted = false;
            for (int i = 0; i < tokens.Count; i++)
            {
                NameToken token = tokens[i];
                if (token.IsLiteral)
                {
                    string literal = token.Text;
                    if (previousOmitted) literal = literal.TrimStart('_', '-', ' ');
                    builder.Append(literal);
                    if (literal.Length > 0) previousOmitted = false;
                    continue;
                }
                string value;
                if (token.DateFormat != null)
                {
                    value = date.ToString(token.DateFormat, CultureInfo.InvariantCulture);
                }
                else
                {
                    value = projectName ?? "";
                }
                if (value.Length == 0)
                {
                    TrimTrailingSeparators(builder);
                    previousOmitted = true;
                }
                else
                {
                    builder.Append(value);
                    previousOmitted = false;
                }
            }
            string result = builder.ToString().Trim('_', '-', ' ');
            return result;
        }

        private static void TrimTrailingSeparators(StringBuilder builder)
        {
            while (builder.Length > 0)
            {
                char c = builder[builder.Length - 1];
                if (c == '_' || c == '-' || c == ' ') builder.Length--;
                else break;
            }
        }

        public sealed class NameToken
        {
            public bool IsLiteral;
            public string Text;
            public string DateFormat;

            public static NameToken Literal(string text)
            {
                NameToken token = new NameToken();
                token.IsLiteral = true;
                token.Text = text;
                token.DateFormat = null;
                return token;
            }

            public static NameToken Variable(string name)
            {
                NameToken token = new NameToken();
                token.IsLiteral = false;
                token.Text = name;
                token.DateFormat = null;
                return token;
            }

            public static NameToken Date(string format)
            {
                NameToken token = new NameToken();
                token.IsLiteral = false;
                token.Text = "date";
                token.DateFormat = format;
                return token;
            }
        }
    }

    public sealed class TemplatePreview
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public List<string> Lines { get; set; }
        public int FileCount { get; set; }
        public int DirectoryCount { get; set; }
        public int SubstitutionCount { get; set; }

        public TemplatePreview()
        {
            Lines = new List<string>();
        }
    }

    public static class TemplateValidator
    {
        public static List<string> Validate(TemplateRecord template, List<CategoryRecord> categories)
        {
            List<string> errors = new List<string>();
            if (template == null)
            {
                errors.Add("模板为空。");
                return errors;
            }
            if (template.SchemaVersion > TemplateConstants.SchemaVersion)
            {
                errors.Add("模板格式版本比当前程序支持的新。");
            }
            if (string.IsNullOrEmpty(template.Name)) errors.Add("模板名称不能为空。");
            else if (template.Name.Length > 80) errors.Add("模板名称过长（最多 80 个字符）。");
            if (template.Name.IndexOfAny(new char[] { '/', '\\', '\n', '\r' }) >= 0)
                errors.Add("模板名称不能包含斜杠或换行。");
            if (string.IsNullOrEmpty(template.CategoryId)) errors.Add("模板必须属于一个分类。");
            else if (categories != null)
            {
                bool found = false;
                for (int i = 0; i < categories.Count; i++)
                {
                    if (categories[i].Id == template.CategoryId) { found = true; break; }
                }
                if (!found) errors.Add("模板所属分类不存在。");
            }
            if (template.Type != TemplateTypes.Structure && template.Type != TemplateTypes.Files)
                errors.Add("模板类型无效。");
            if (string.IsNullOrEmpty(template.Description)) errors.Add("模板说明不能为空。");
            else if (template.Description.Length > 2000) errors.Add("模板说明过长（最多 2000 个字符）。");
            List<NamePatternRenderer.NameToken> nameTokens;
            string nameError;
            if (!NamePatternRenderer.TryParse(template.NamePattern, out nameTokens, out nameError))
                errors.Add(nameError);
            if (template.Variables != null)
            {
                Dictionary<string, bool> seen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < template.Variables.Count; i++)
                {
                    VariableSpec variable = template.Variables[i];
                    string label = "变量第 " + (i + 1) + " 项";
                    if (variable == null) { errors.Add(label + "为空。"); continue; }
                    if (!Regex.IsMatch(variable.Key ?? "", "^[A-Za-z][A-Za-z0-9_]*$"))
                        errors.Add(label + "的键必须以英文字母开头，只含字母、数字和下划线。");
                    bool reserved = false;
                    for (int r = 0; r < TemplateConstants.ReservedVariableKeys.Length; r++)
                    {
                        if (string.Equals(variable.Key, TemplateConstants.ReservedVariableKeys[r], StringComparison.OrdinalIgnoreCase))
                            reserved = true;
                    }
                    if (reserved) errors.Add("变量键不能使用保留名称：" + variable.Key);
                    if (string.IsNullOrEmpty(variable.Label)) errors.Add(label + "缺少显示标签。");
                    if (seen.ContainsKey(variable.Key ?? "")) errors.Add("变量键重复：" + variable.Key);
                    else seen[variable.Key ?? ""] = true;
                }
            }
            if (template.Type == TemplateTypes.Structure)
            {
                if (template.Structure == null)
                {
                    errors.Add("结构模板缺少结构定义。");
                    return errors;
                }
                StructureSpec structure = template.Structure;
                if (structure.GenerateDocument)
                {
                    if (string.IsNullOrEmpty(structure.Title)) errors.Add("说明文档标题不能为空。");
                    if (string.IsNullOrEmpty(structure.ReadmeDescription)) errors.Add("说明文件自身用途不能为空。");
                }
                Dictionary<string, bool> folders = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                if (structure.ActiveFolders != null)
                {
                    for (int i = 0; i < structure.ActiveFolders.Count; i++)
                    {
                        FolderSpec folder = structure.ActiveFolders[i];
                        string label = "当前文件夹第 " + (i + 1) + " 项";
                        if (folder == null) { errors.Add(label + "为空。"); continue; }
                        ValidateTemplatePath(folder.Path, label, errors);
                        if (string.IsNullOrEmpty(folder.Description)) errors.Add(label + "（" + folder.Path + "）缺少用途描述。");
                        if (folders.ContainsKey(folder.Path ?? "")) errors.Add("当前文件夹重复：" + folder.Path);
                        else folders[folder.Path ?? ""] = true;
                        if (string.Equals(folder.Path, TemplateConstants.DocumentFileName, StringComparison.OrdinalIgnoreCase))
                            errors.Add("文件夹路径不能使用说明文件名：" + TemplateConstants.DocumentFileName);
                    }
                    for (int i = 0; i < structure.ActiveFolders.Count; i++)
                    {
                        FolderSpec folder = structure.ActiveFolders[i];
                        if (folder == null || string.IsNullOrEmpty(folder.Path)) continue;
                        int slash = folder.Path.LastIndexOf('/');
                        if (slash > 0)
                        {
                            string parent = folder.Path.Substring(0, slash);
                            if (!folders.ContainsKey(parent))
                                errors.Add("多级文件夹必须同时列出其上级目录：" + folder.Path + " 缺少 " + parent + "。");
                        }
                    }
                }
                if (structure.FutureFolders != null)
                {
                    Dictionary<string, bool> futureSeen = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < structure.FutureFolders.Count; i++)
                    {
                        FutureFolderSpec future = structure.FutureFolders[i];
                        string label = "未来扩展目录第 " + (i + 1) + " 项";
                        if (future == null) { errors.Add(label + "为空。"); continue; }
                        ValidateTemplatePath(future.Path, label, errors);
                        if (string.IsNullOrEmpty(future.Description)) errors.Add(label + "缺少用途描述。");
                        if (string.IsNullOrEmpty(future.When)) errors.Add(label + "缺少何时添加的说明。");
                        if (futureSeen.ContainsKey(future.Path ?? "")) errors.Add("未来扩展目录重复：" + future.Path);
                        else futureSeen[future.Path ?? ""] = true;
                        if (folders.ContainsKey(future.Path ?? "")) errors.Add("未来扩展目录与当前文件夹重名：" + future.Path);
                    }
                }
            }
            else if (template.Type == TemplateTypes.Files)
            {
                if (template.Structure != null) errors.Add("文件模板不应包含结构模板定义。");
            }
            return errors;
        }

        private static void ValidateTemplatePath(string path, string label, List<string> errors)
        {
            string error;
            if (!PathRules.ValidateRelativePath(path, out error))
            {
                errors.Add(label + "：" + error);
            }
            else if ((path ?? "").Length > 220)
            {
                errors.Add(label + "的路径过长。");
            }
        }
    }

    public sealed class TemplateValues
    {
        public Dictionary<string, string> Values { get; private set; }
        public List<string> Errors { get; private set; }

        public TemplateValues()
        {
            Values = new Dictionary<string, string>(StringComparer.Ordinal);
            Errors = new List<string>();
        }

        public string Get(string key)
        {
            string value;
            return Values.TryGetValue(key, out value) ? value : "";
        }
    }

    public static class TemplateValueResolver
    {
        public static TemplateValues Resolve(TemplateRecord template, string projectName, string outputName,
            Dictionary<string, string> supplied, DateTime date)
        {
            TemplateValues result = new TemplateValues();
            string rawProject = (projectName ?? "").Trim();
            string rawOutput = (outputName ?? "").Trim();
            TemplateValues baseValues = new TemplateValues();
            baseValues.Values["projectName"] = rawProject;
            baseValues.Values["outputName"] = rawOutput;
            baseValues.Values["date"] = date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            if (template.Variables != null)
            {
                for (int i = 0; i < template.Variables.Count; i++)
                {
                    VariableSpec variable = template.Variables[i];
                    if (variable == null || string.IsNullOrEmpty(variable.Key)) continue;
                    string value = null;
                    if (supplied != null) supplied.TryGetValue(variable.Key, out value);
                    if (value == null)
                    {
                        if (variable.FollowProjectName) value = rawProject;
                        else value = ExpandDefault(variable.DefaultValue, baseValues);
                    }
                    else
                    {
                        value = (value ?? "").Trim();
                    }
                    if (variable.Required && value.Length == 0)
                        result.Errors.Add("“" + (string.IsNullOrEmpty(variable.Label) ? variable.Key : variable.Label) + "”不能为空。");
                    result.Values[variable.Key] = value;
                }
            }
            foreach (KeyValuePair<string, string> pair in baseValues.Values)
            {
                result.Values[pair.Key] = pair.Value;
            }
            return result;
        }

        public static string InitialValue(VariableSpec variable, string projectName, string outputName, DateTime date)
        {
            if (variable.FollowProjectName) return (projectName ?? "").Trim();
            TemplateValues baseValues = new TemplateValues();
            baseValues.Values["projectName"] = (projectName ?? "").Trim();
            baseValues.Values["outputName"] = (outputName ?? "").Trim();
            baseValues.Values["date"] = date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            return ExpandDefault(variable.DefaultValue, baseValues);
        }

        private static string ExpandDefault(string value, TemplateValues baseValues)
        {
            string result = value ?? "";
            foreach (KeyValuePair<string, string> pair in baseValues.Values)
            {
                result = result.Replace("{{" + pair.Key + "}}", pair.Value);
            }
            return result.Trim();
        }
    }

    public static class StructureDocumentRenderer
    {
        private const string FutureIntro = "下面只是以后按需扩展的方向。**它们当前不存在，也不是生成新工程时必须创建的目录**；只有项目确实需要时再添加，并同步更新本说明。";

        public static string Render(TemplateRecord template)
        {
            StructureSpec structure = template.Structure ?? StructureSpec.CreateEmpty();
            StringBuilder sb = new StringBuilder();
            sb.Append(TemplateConstants.BeginMarker).Append('\n');
            sb.Append("# ").Append(structure.Title).Append("\n");
            string intro = TemplateNormalizer.CleanBlock(structure.Intro);
            if (intro.Length > 0) sb.Append('\n').Append(intro).Append('\n');
            sb.Append("\n## 当前结构\n\n```text\n");
            sb.Append(RenderTree(template.Name, structure.ActiveFolders));
            sb.Append("\n```\n\n## 当前文件夹和文件的作用\n\n");
            sb.Append("| 名称 | 作用与放置内容 |\n| --- | --- |\n");
            if (structure.ActiveFolders != null)
            {
                for (int i = 0; i < structure.ActiveFolders.Count; i++)
                {
                    FolderSpec folder = structure.ActiveFolders[i];
                    sb.Append("| `").Append(folder.Path).Append("/` | ").Append(EscapeCell(folder.Description)).Append(" |\n");
                }
            }
            sb.Append("| `").Append(TemplateConstants.DocumentFileName).Append("` | ").Append(EscapeCell(structure.ReadmeDescription)).Append(" |\n");
            if (structure.AdditionalNotes != null && structure.AdditionalNotes.Count > 0)
            {
                sb.Append("\n补充约定：\n\n");
                for (int i = 0; i < structure.AdditionalNotes.Count; i++)
                    sb.Append("- ").Append(structure.AdditionalNotes[i]).Append('\n');
            }
            sb.Append("\n## 使用和整理约定\n\n");
            AppendBullets(sb, structure.Conventions);
            sb.Append("\n## 以后可能用到的扩展（当前不创建）\n\n");
            sb.Append(FutureIntro).Append("\n\n| 可选目录 | 以后适合放什么 | 何时添加 |\n| --- | --- | --- |\n");
            if (structure.FutureFolders != null)
            {
                for (int i = 0; i < structure.FutureFolders.Count; i++)
                {
                    FutureFolderSpec future = structure.FutureFolders[i];
                    sb.Append("| `").Append(future.Path).Append("/` | ").Append(EscapeCell(future.Description)).Append(" | ").Append(EscapeCell(future.When)).Append(" |\n");
                }
            }
            sb.Append("\n## 维护约定\n\n");
            AppendBullets(sb, structure.Maintenance);
            sb.Append('\n').Append(TemplateConstants.EndMarker).Append('\n');
            return sb.ToString();
        }

        private static void AppendBullets(StringBuilder sb, List<string> items)
        {
            if (items == null) return;
            for (int i = 0; i < items.Count; i++) sb.Append("- ").Append(items[i]).Append('\n');
        }

        public static string RenderTree(string templateName, List<FolderSpec> folders)
        {
            TreeNode root = new TreeNode();
            root.Name = templateName;
            root.IsFolder = true;
            if (folders != null)
            {
                for (int i = 0; i < folders.Count; i++)
                {
                    FolderSpec folder = folders[i];
                    if (folder == null || string.IsNullOrEmpty(folder.Path)) continue;
                    string[] parts = TemplateNormalizer.RelativePath(folder.Path).Split('/');
                    TreeNode parent = root;
                    for (int p = 0; p < parts.Length; p++)
                    {
                        TreeNode child = parent.FindChild(parts[p]);
                        if (child == null)
                        {
                            child = new TreeNode();
                            child.Name = parts[p];
                            child.IsFolder = true;
                            parent.Children.Add(child);
                        }
                        parent = child;
                    }
                }
            }
            TreeNode readme = new TreeNode();
            readme.Name = TemplateConstants.DocumentFileName;
            readme.IsFolder = false;
            root.Children.Add(readme);
            StringBuilder sb = new StringBuilder();
            sb.Append(templateName).Append(TemplateConstants.RootSuffix);
            AppendChildren(root.Children, "", sb);
            return sb.ToString();
        }

        private static void AppendChildren(List<TreeNode> children, string prefix, StringBuilder sb)
        {
            for (int i = 0; i < children.Count; i++)
            {
                TreeNode node = children[i];
                bool last = i == children.Count - 1;
                sb.Append('\n').Append(prefix).Append(last ? "└─ " : "├─ ").Append(node.Name);
                if (node.IsFolder) sb.Append('/');
                AppendChildren(node.Children, prefix + (last ? "   " : "│  "), sb);
            }
        }

        private static string EscapeCell(string value)
        {
            return (value ?? "").Replace("\\", "\\\\").Replace("|", "\\|").Replace("\r\n", "<br>").Replace("\n", "<br>");
        }

        private sealed class TreeNode
        {
            public string Name;
            public bool IsFolder;
            public List<TreeNode> Children = new List<TreeNode>();
            public TreeNode FindChild(string name)
            {
                for (int i = 0; i < Children.Count; i++)
                    if (string.Equals(Children[i].Name, name, StringComparison.OrdinalIgnoreCase)) return Children[i];
                return null;
            }
        }
    }
}
