using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectTemplateCreator.Core
{
    public static class TemplateImporter
    {
        public static void CopyImport(string sourceDirectory, string destinationDirectory, HashSet<string> includedExclusions)
        {
            string source = Path.GetFullPath(sourceDirectory);
            DirectoryInfo rootInfo = new DirectoryInfo(source);
            if (FileTreeUtility.IsReparsePoint(rootInfo)) throw new InvalidOperationException("导入目录不能是符号链接。");
            List<FileEntry> entries = FileTreeUtility.ScanImport(source, includedExclusions);
            int files = 0;
            long totalBytes = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                FileEntry entry = entries[i];
                if (entry.IsExcluded) continue;
                if (entry.IsSymbolicLink) continue;
                if (!entry.IsDirectory)
                {
                    files++;
                    totalBytes += entry.Length;
                    if (files > 20000) throw new InvalidOperationException("模板文件数量超过 20000 个，请缩小导入目录。");
                    if (totalBytes > 1024L * 1024L * 1024L) throw new InvalidOperationException("模板内容超过 1 GB，请缩小导入目录。");
                }
            }
            if (!Directory.Exists(destinationDirectory)) Directory.CreateDirectory(destinationDirectory);
            for (int i = 0; i < entries.Count; i++)
            {
                FileEntry entry = entries[i];
                if (entry.IsExcluded) continue;
                string target = Path.Combine(destinationDirectory, entry.RelativePath.Replace('/', Path.DirectorySeparatorChar));
                if (!PathRules.IsSameOrInside(target, destinationDirectory))
                    throw new InvalidOperationException("拒绝越界的导入路径：" + entry.RelativePath);
                if (entry.IsDirectory)
                {
                    Directory.CreateDirectory(target);
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(entry.FullPath, target, false);
                }
            }
        }
    }
}
