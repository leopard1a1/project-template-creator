using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ProjectTemplateCreator.Core
{
    public static class FileReplacement
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileEx(string existingFileName, string newFileName, uint flags);

        public static void Move(string source, string destination)
        {
            const uint replace = 0x1;
            const uint writeThrough = 0x8;
            if (!MoveFileEx(source, destination, replace | writeThrough))
                throw new IOException("无法替换文件：" + new Win32Exception(Marshal.GetLastWin32Error()).Message);
        }
    }

    public sealed class FileEntry
    {
        public string RelativePath;
        public string FullPath;
        public bool IsDirectory;
        public long Length;
        public string ExclusionReason;
        public bool IsSymbolicLink;
        public bool IsExcluded { get { return ExclusionReason.Length > 0; } }
    }

    public static class FileTreeUtility
    {
        private static readonly HashSet<string> TextExtensions = NewSet(new string[]
        {
            ".md", ".txt", ".json", ".ps1", ".psm1", ".yml", ".yaml", ".xml", ".config", ".jsonc",
            ".gitignore", ".gitattributes", ".editorconfig", ".cmd", ".bat", ".sh", ".js", ".jsx",
            ".ts", ".tsx", ".css", ".html", ".htm", ".cs", ".csproj", ".sln", ".java", ".kt",
            ".py", ".go", ".rs", ".c", ".h", ".cpp", ".hpp", ".ini", ".toml", ".csv", ".svg"
        });
        private static readonly HashSet<string> ExtensionlessTextNames = NewSet(new string[]
        {
            "license", "licence", "readme", "changelog", "makefile", "dockerfile",
            ".gitignore", ".gitattributes", ".editorconfig"
        });
        private static readonly HashSet<string> BuildDirectories = NewSet(new string[]
        {
            "bin", "obj", "dist", "out", "node_modules", "testresults", "packages", "__pycache__", ".pytest_cache"
        });
        private static readonly HashSet<string> IdeDirectories = NewSet(new string[]
        {
            ".git", ".vs", ".idea", ".vscode"
        });
        private static readonly HashSet<string> SensitiveExtensions = NewSet(new string[]
        {
            ".pfx", ".p12", ".snk", ".key", ".pem", ".cer", ".crt"
        });

        private static HashSet<string> NewSet(string[] items)
        {
            return new HashSet<string>(items, StringComparer.OrdinalIgnoreCase);
        }

        public static bool IsReparsePoint(FileSystemInfo info)
        {
            return (info.Attributes & FileAttributes.ReparsePoint) != 0;
        }

        public static List<FileEntry> ScanImport(string sourceRoot, HashSet<string> includedExclusions)
        {
            string root = Path.GetFullPath(sourceRoot);
            List<FileEntry> entries = new List<FileEntry>();
            ScanDirectory(root, root, entries, includedExclusions, 0);
            return entries;
        }

        private static void ScanDirectory(string root, string directory, List<FileEntry> entries,
            HashSet<string> includedExclusions, int depth)
        {
            if (depth > 64) throw new InvalidOperationException("模板目录层级过深（超过 64 层）。");
            DirectoryInfo info = new DirectoryInfo(directory);
            if (info.Parent == null && false) return;
            foreach (DirectoryInfo child in info.GetDirectories())
            {
                string relative = Relative(root, child.FullName);
                FileEntry entry = NewEntry(root, child, relative, true);
                if (IsReparsePoint(child))
                {
                    entry.ExclusionReason = "符号链接";
                    entry.IsSymbolicLink = true;
                    entries.Add(entry);
                    continue;
                }
                string reason = DefaultDirectoryExclusion(child.Name);
                if (reason.Length > 0 && !IsIncluded(relative, includedExclusions))
                {
                    entry.ExclusionReason = reason;
                    entries.Add(entry);
                    continue;
                }
                entries.Add(entry);
                ScanDirectory(root, child.FullName, entries, includedExclusions, depth + 1);
            }
            foreach (FileInfo child in info.GetFiles())
            {
                string relative = Relative(root, child.FullName);
                FileEntry entry = NewEntry(root, child, relative, false);
                if (IsReparsePoint(child))
                {
                    entry.ExclusionReason = "符号链接";
                    entry.IsSymbolicLink = true;
                }
                else if (SensitiveExtensions.Contains(Path.GetExtension(child.Name)) && !IsIncluded(relative, includedExclusions))
                {
                    entry.ExclusionReason = "可能的私钥或签名材料";
                }
                entries.Add(entry);
            }
        }

        private static FileEntry NewEntry(string root, FileSystemInfo info, string relative, bool directory)
        {
            FileEntry entry = new FileEntry();
            entry.RelativePath = relative;
            entry.FullPath = info.FullName;
            entry.IsDirectory = directory;
            entry.Length = directory ? 0 : ((FileInfo)info).Length;
            entry.ExclusionReason = "";
            entry.IsSymbolicLink = false;
            return entry;
        }

        private static string DefaultDirectoryExclusion(string name)
        {
            if (IdeDirectories.Contains(name)) return name == ".git" ? "Git 元数据" : "IDE 元数据";
            if (BuildDirectories.Contains(name)) return "构建或缓存目录";
            return "";
        }

        private static bool IsIncluded(string relative, HashSet<string> included)
        {
            if (included == null) return false;
            foreach (string item in included)
            {
                string normalized = TemplateNormalizer.RelativePath(item);
                if (string.Equals(normalized, relative, StringComparison.OrdinalIgnoreCase)) return true;
                if (relative.StartsWith(normalized + "/", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public static string Relative(string root, string fullPath)
        {
            string r = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string f = Path.GetFullPath(fullPath);
            if (!f.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("路径不在模板根目录内：" + fullPath);
            return f.Substring(r.Length + 1).Replace('\\', '/');
        }

        public static void CopySnapshot(string sourceRoot, string destinationRoot)
        {
            if (!Directory.Exists(sourceRoot)) throw new DirectoryNotFoundException("模板内容目录不存在：" + sourceRoot);
            if (Directory.Exists(destinationRoot) || File.Exists(destinationRoot))
                throw new IOException("目标模板目录已存在：" + destinationRoot);
            Directory.CreateDirectory(destinationRoot);
            CopySnapshotContents(sourceRoot, destinationRoot, 0, new List<long>(new long[] { 0 }));
        }

        private static void CopySnapshotContents(string source, string destination, int depth, List<long> counter)
        {
            if (depth > 64) throw new InvalidOperationException("模板目录层级过深。");
            foreach (string directory in Directory.GetDirectories(source))
            {
                DirectoryInfo info = new DirectoryInfo(directory);
                if (IsReparsePoint(info)) throw new InvalidOperationException("模板中不允许符号链接：" + directory);
                string target = Path.Combine(destination, info.Name);
                Directory.CreateDirectory(target);
                CopySnapshotContents(directory, target, depth + 1, counter);
            }
            foreach (string file in Directory.GetFiles(source))
            {
                FileInfo info = new FileInfo(file);
                if (IsReparsePoint(info)) throw new InvalidOperationException("模板中不允许符号链接：" + file);
                counter[0]++;
                if (counter[0] > 100000) throw new InvalidOperationException("模板文件数量过多。");
                File.Copy(file, Path.Combine(destination, info.Name), false);
            }
        }

        public static void SafeDeleteOwned(string target, string ownedRoot)
        {
            if (!Directory.Exists(target) && !File.Exists(target)) return;
            string root = Path.GetFullPath(ownedRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string path = Path.GetFullPath(target);
            if (!PathRules.IsSameOrInside(path, root) || string.Equals(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("拒绝删除模板库之外或模板库根目录：" + target);
            if (Directory.Exists(path)) Directory.Delete(path, true);
            else File.Delete(path);
        }

        public static bool IsTextPath(string path)
        {
            string extension = Path.GetExtension(path);
            if (!string.IsNullOrEmpty(extension) && TextExtensions.Contains(extension)) return true;
            string name = Path.GetFileName(path);
            if (string.IsNullOrEmpty(extension) && ExtensionlessTextNames.Contains(name)) return true;
            return false;
        }

        public static bool TryReadText(byte[] bytes, out string text, out Encoding encoding, out byte[] preamble)
        {
            text = null;
            encoding = null;
            preamble = new byte[0];
            if (bytes == null) return false;
            try
            {
                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                {
                    encoding = new UTF8Encoding(false, true);
                    preamble = new byte[] { 0xEF, 0xBB, 0xBF };
                    text = encoding.GetString(bytes, 3, bytes.Length - 3);
                    return true;
                }
                if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                {
                    encoding = new UnicodeEncoding(false, false, true);
                    preamble = new byte[] { 0xFF, 0xFE };
                    text = encoding.GetString(bytes, 2, bytes.Length - 2);
                    return true;
                }
                if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                {
                    encoding = new UnicodeEncoding(true, false, true);
                    preamble = new byte[] { 0xFE, 0xFF };
                    text = encoding.GetString(bytes, 2, bytes.Length - 2);
                    return true;
                }
                for (int i = 0; i < bytes.Length; i++) if (bytes[i] == 0) return false;
                encoding = new UTF8Encoding(false, true);
                text = encoding.GetString(bytes);
                return true;
            }
            catch
            {
                text = null;
                encoding = null;
                preamble = new byte[0];
                return false;
            }
        }

        public static byte[] EncodeText(string text, Encoding encoding, byte[] preamble)
        {
            byte[] body = encoding.GetBytes(text);
            if (preamble == null || preamble.Length == 0) return body;
            byte[] result = new byte[preamble.Length + body.Length];
            Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
            Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
            return result;
        }

        public static string ReplaceDeclaredTokens(string text, TemplateValues values)
        {
            string result = text;
            foreach (KeyValuePair<string, string> pair in values.Values)
            {
                result = result.Replace("{{" + pair.Key + "}}", pair.Value ?? "");
            }
            return result;
        }
    }
}
