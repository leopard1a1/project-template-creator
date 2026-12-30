using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator
{
    internal static class AppIcons
    {
        private static readonly Dictionary<string, Image> cache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        public static Image Get(string key)
        {
            lock (cache)
            {
                Image existing;
                if (cache.TryGetValue(key, out existing)) return existing;
                try
                {
                    string resource = "ProjectTemplateCreator.icons." + key + ".png";
                    using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                    {
                        if (stream != null)
                        {
                            using (Image source = Image.FromStream(stream))
                            {
                                Bitmap copy = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
                                using (Graphics g = Graphics.FromImage(copy)) g.DrawImageUnscaled(source, 0, 0);
                                cache[key] = copy;
                                return copy;
                            }
                        }
                    }
                }
                catch { }
                return null;
            }
        }

        public static string TemplateIcon(TemplateRecord template)
        {
            if (template == null) return "tile_template";
            if (template.Id == BuiltinTemplates.AiAppId) return "tile_ai";
            if (template.Id == BuiltinTemplates.VideoId) return "tile_video";
            if (template.Type == TemplateTypes.Structure) return "tile_folder";
            return "tile_template";
        }
    }
}
