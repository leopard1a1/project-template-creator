using System;
using System.Windows.Forms;
using ProjectTemplateCreator.Core;

namespace ProjectTemplateCreator
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show("发生未处理的错误：" + e.Exception.Message, "工程模板创建器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            try
            {
                LibraryService service = new LibraryService("");
                Application.Run(new MainForm(service));
            }
            catch (Exception ex)
            {
                MessageBox.Show("程序无法启动：" + ex.Message, "工程模板创建器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
