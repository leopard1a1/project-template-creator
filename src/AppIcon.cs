using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace ProjectTemplateCreator
{
    internal static class AppIcon
    {
        private const string ResourceName = "ProjectTemplateCreator.app.ico";

        public static Icon Load()
        {
            try
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
                {
                    if (stream != null) return new Icon(stream);
                }
            }
            catch { }
            try
            {
                Icon associated = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (associated != null) return associated;
            }
            catch { }
            return (Icon)SystemIcons.Application.Clone();
        }
    }
}
