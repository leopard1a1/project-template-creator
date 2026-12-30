using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace ProjectTemplateCreator.Core
{
    [DataContract]
    public sealed class FolderSpec
    {
        [DataMember(Order = 1)] public string Path { get; set; }
        [DataMember(Order = 2)] public string Description { get; set; }
    }

    [DataContract]
    public sealed class FutureFolderSpec
    {
        [DataMember(Order = 1)] public string Path { get; set; }
        [DataMember(Order = 2)] public string Description { get; set; }
        [DataMember(Order = 3)] public string When { get; set; }
    }

    [DataContract]
    public sealed class StructureSpec
    {
        [DataMember(Order = 1)] public string Title { get; set; }
        [DataMember(Order = 2)] public string Intro { get; set; }
        [DataMember(Order = 3)] public List<FolderSpec> ActiveFolders { get; set; }
        [DataMember(Order = 4)] public string ReadmeDescription { get; set; }
        [DataMember(Order = 5)] public List<string> AdditionalNotes { get; set; }
        [DataMember(Order = 6)] public List<string> Conventions { get; set; }
        [DataMember(Order = 7)] public List<FutureFolderSpec> FutureFolders { get; set; }
        [DataMember(Order = 8)] public List<string> Maintenance { get; set; }
        [DataMember(Order = 9)] public bool GenerateDocument { get; set; }

        public static StructureSpec CreateEmpty()
        {
            StructureSpec value = new StructureSpec();
            value.Title = "";
            value.Intro = "";
            value.ActiveFolders = new List<FolderSpec>();
            value.ReadmeDescription = "";
            value.AdditionalNotes = new List<string>();
            value.Conventions = new List<string>();
            value.FutureFolders = new List<FutureFolderSpec>();
            value.Maintenance = new List<string>();
            value.GenerateDocument = true;
            return value;
        }
    }

    [DataContract]
    public sealed class VariableSpec
    {
        [DataMember(Order = 1)] public string Key { get; set; }
        [DataMember(Order = 2)] public string Label { get; set; }
        [DataMember(Order = 3)] public string DefaultValue { get; set; }
        [DataMember(Order = 4)] public bool Required { get; set; }
        [DataMember(Order = 5)] public bool FollowProjectName { get; set; }
    }

    [DataContract]
    public sealed class TemplateRecord
    {
        [DataMember(Order = 1)] public int SchemaVersion { get; set; }
        [DataMember(Order = 2)] public string Id { get; set; }
        [DataMember(Order = 3)] public string Name { get; set; }
        [DataMember(Order = 4)] public string CategoryId { get; set; }
        [DataMember(Order = 5)] public string Type { get; set; }
        [DataMember(Order = 6)] public string Description { get; set; }
        [DataMember(Order = 7)] public string Source { get; set; }
        [DataMember(Order = 8)] public string BuiltinKey { get; set; }
        [DataMember(Order = 9)] public string NamePattern { get; set; }
        [DataMember(Order = 10)] public bool AutoNameByDefault { get; set; }
        [DataMember(Order = 11)] public List<VariableSpec> Variables { get; set; }
        [DataMember(Order = 12)] public StructureSpec Structure { get; set; }
        [DataMember(Order = 13)] public List<string> EmptyDirectories { get; set; }
        [DataMember(Order = 14)] public string CreatedUtc { get; set; }
        [DataMember(Order = 15)] public string UpdatedUtc { get; set; }

        public static TemplateRecord CreateEmpty(string type)
        {
            TemplateRecord value = new TemplateRecord();
            value.SchemaVersion = TemplateConstants.SchemaVersion;
            value.Id = "";
            value.Name = "";
            value.CategoryId = "";
            value.Type = type;
            value.Description = "";
            value.Source = TemplateSources.Custom;
            value.BuiltinKey = "";
            value.NamePattern = "{{projectName}}";
            value.AutoNameByDefault = true;
            value.Variables = new List<VariableSpec>();
            value.Structure = type == TemplateTypes.Structure ? StructureSpec.CreateEmpty() : null;
            value.EmptyDirectories = new List<string>();
            value.CreatedUtc = "";
            value.UpdatedUtc = "";
            return value;
        }
    }

    [DataContract]
    public sealed class CategoryRecord
    {
        [DataMember(Order = 1)] public string Id { get; set; }
        [DataMember(Order = 2)] public string Name { get; set; }
        [DataMember(Order = 3)] public bool Builtin { get; set; }
        [DataMember(Order = 4)] public int Order { get; set; }
    }

    [DataContract]
    public sealed class AppSettings
    {
        [DataMember(Order = 1)] public string DefaultTemplateId { get; set; }
        [DataMember(Order = 2)] public string DefaultCategoryId { get; set; }
        [DataMember(Order = 3)] public string LastOutputDirectory { get; set; }
        [DataMember(Order = 4)] public bool OpenAfterCreate { get; set; }
        [DataMember(Order = 5)] public string DefaultOutputDirectory { get; set; }
        [DataMember(Order = 6)] public bool HasSeenCreateGuide { get; set; }
        [DataMember(Order = 7)] public List<string> RecentProjects { get; set; }
    }

    [DataContract]
    public sealed class LibraryState
    {
        [DataMember(Order = 1)] public int SchemaVersion { get; set; }
        [DataMember(Order = 2)] public List<CategoryRecord> Categories { get; set; }
        [DataMember(Order = 3)] public List<TemplateRecord> Templates { get; set; }
        [DataMember(Order = 4)] public AppSettings Settings { get; set; }
    }

    public static class TemplateTypes
    {
        public const string Structure = "structure";
        public const string Files = "files";

        public static string DisplayName(string type)
        {
            return type == Files ? "完整工程" : "文件夹结构";
        }
    }

    public static class TemplateSources
    {
        public const string Builtin = "builtin";
        public const string Custom = "custom";
    }

    public static class TemplateConstants
    {
        public const int SchemaVersion = 1;
        public const string DocumentFileName = "说明.md";
        public const string BeginMarker = "<!-- project-template-creator:begin -->";
        public const string EndMarker = "<!-- project-template-creator:end -->";
        public const string RootSuffix = "/（新工程改为项目名）";
        public const string DefaultTemplateId = "builtin.ai-app";
        public const string DefaultCategoryId = "cat.general";
        public const string OtherCategoryId = "cat.other";
        public static readonly string[] ReservedVariableKeys = new string[] { "projectName", "outputName", "date" };
    }

    public static class JsonCodec
    {
        public static string Serialize<T>(T value)
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream stream = new MemoryStream())
            {
                serializer.WriteObject(stream, value);
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        public static T Deserialize<T>(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException("json");
            }
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return (T)serializer.ReadObject(stream);
            }
        }
    }

    public static class TemplateNormalizer
    {
        public static string CleanLine(string value)
        {
            if (value == null)
            {
                return "";
            }
            return value.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        public static string RelativePath(string value)
        {
            if (value == null)
            {
                return "";
            }
            string path = value.Trim().Replace('\\', '/');
            while (path.IndexOf("//", StringComparison.Ordinal) >= 0)
            {
                path = path.Replace("//", "/");
            }
            return path.Trim('/');
        }

        public static string CleanBlock(string value)
        {
            return (value ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        }

        public static List<string> Lines(string value)
        {
            List<string> items = new List<string>();
            if (string.IsNullOrEmpty(value))
            {
                return items;
            }
            string[] raw = value.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < raw.Length; i++)
            {
                string line = CleanLine(raw[i]);
                if (line.Length > 0)
                {
                    items.Add(line);
                }
            }
            return items;
        }

        public static void Normalize(TemplateRecord template)
        {
            if (template == null)
            {
                return;
            }
            template.SchemaVersion = template.SchemaVersion <= 0 ? TemplateConstants.SchemaVersion : template.SchemaVersion;
            template.Id = CleanLine(template.Id);
            template.Name = CleanLine(template.Name);
            template.CategoryId = CleanLine(template.CategoryId);
            template.Type = CleanLine(template.Type);
            template.Description = CleanBlock(template.Description);
            template.Source = CleanLine(template.Source);
            template.BuiltinKey = CleanLine(template.BuiltinKey);
            template.NamePattern = CleanLine(template.NamePattern);
            if (template.NamePattern.Length == 0)
            {
                template.NamePattern = "{{projectName}}";
            }
            template.CreatedUtc = CleanLine(template.CreatedUtc);
            template.UpdatedUtc = CleanLine(template.UpdatedUtc);
            if (template.Variables == null)
            {
                template.Variables = new List<VariableSpec>();
            }
            for (int i = 0; i < template.Variables.Count; i++)
            {
                VariableSpec variable = template.Variables[i];
                if (variable == null)
                {
                    continue;
                }
                variable.Key = CleanLine(variable.Key);
                variable.Label = CleanLine(variable.Label);
                variable.DefaultValue = (variable.DefaultValue ?? "").Trim();
                if (variable.Label.Length == 0)
                {
                    variable.Label = variable.Key;
                }
            }
            if (template.EmptyDirectories == null)
            {
                template.EmptyDirectories = new List<string>();
            }
            for (int i = 0; i < template.EmptyDirectories.Count; i++)
            {
                template.EmptyDirectories[i] = RelativePath(template.EmptyDirectories[i]);
            }
            if (template.Structure != null)
            {
                StructureSpec structure = template.Structure;
                structure.Title = CleanLine(structure.Title);
                structure.Intro = CleanBlock(structure.Intro);
                structure.ReadmeDescription = CleanLine(structure.ReadmeDescription);
                structure.AdditionalNotes = Lines(string.Join("\n", (structure.AdditionalNotes ?? new List<string>()).ToArray()));
                structure.Conventions = Lines(string.Join("\n", (structure.Conventions ?? new List<string>()).ToArray()));
                structure.Maintenance = Lines(string.Join("\n", (structure.Maintenance ?? new List<string>()).ToArray()));
                if (structure.ActiveFolders == null) structure.ActiveFolders = new List<FolderSpec>();
                if (structure.FutureFolders == null) structure.FutureFolders = new List<FutureFolderSpec>();
                for (int i = 0; i < structure.ActiveFolders.Count; i++)
                {
                    FolderSpec folder = structure.ActiveFolders[i];
                    if (folder == null) continue;
                    folder.Path = RelativePath(folder.Path);
                    folder.Description = CleanLine(folder.Description);
                }
                for (int i = 0; i < structure.FutureFolders.Count; i++)
                {
                    FutureFolderSpec folder = structure.FutureFolders[i];
                    if (folder == null) continue;
                    folder.Path = RelativePath(folder.Path);
                    folder.Description = CleanLine(folder.Description);
                    folder.When = CleanLine(folder.When);
                }
            }
        }
    }
}
