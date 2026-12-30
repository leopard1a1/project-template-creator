using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ProjectTemplateCreator
{
    internal static class DpiScaling
    {
        internal static float ScaleOverride { get; set; }
        private static readonly HashSet<Form> scaledForms = new HashSet<Form>();

        public static float Factor(Control control)
        {
            if (ScaleOverride > 0F) return ScaleOverride;
            try
            {
                if (!control.IsHandleCreated) return 1F;
                float value = control.DeviceDpi / 96F;
                return value < 1F ? 1F : value;
            }
            catch
            {
                return 1F;
            }
        }

        public static int S(Control control, int logical)
        {
            return (int)Math.Round(logical * Factor(control));
        }

        public static void ScaleNewControlTree(Control root)
        {
            if (root == null) return;
            float f = Factor(root);
            if (Math.Abs(f - 1F) < 0.01F) return;
            ScaleOne(root, f, true);
            foreach (Control child in root.Controls) ScaleRecursive(child, f);
        }

        public static void ScaleForm(Form form)
        {
            if (form == null || scaledForms.Contains(form)) return;
            scaledForms.Add(form);
            form.FormClosed += delegate { scaledForms.Remove(form); };
            float f = Factor(form);
            if (Math.Abs(f - 1F) < 0.01F) return;
            form.SuspendLayout();
            form.ClientSize = new Size((int)Math.Round(form.ClientSize.Width * f), (int)Math.Round(form.ClientSize.Height * f));
            if (!form.MinimumSize.IsEmpty)
                form.MinimumSize = new Size((int)Math.Round(form.MinimumSize.Width * f), (int)Math.Round(form.MinimumSize.Height * f));
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            if (form.MinimumSize.Width > work.Width || form.MinimumSize.Height > work.Height)
                form.MinimumSize = new Size(Math.Min(form.MinimumSize.Width, work.Width), Math.Min(form.MinimumSize.Height, work.Height));
            if (form.Width > work.Width || form.Height > work.Height)
                form.Size = new Size(Math.Min(form.Width, work.Width), Math.Min(form.Height, work.Height));
            foreach (Control child in form.Controls) ScaleRecursive(child, f);
            if (ScaleOverride > 0F) ScaleFonts(form, f);
            form.ResumeLayout(true);
        }

        private static void ScaleFonts(Control root, float f)
        {
            List<KeyValuePair<Control, Font>> originals = new List<KeyValuePair<Control, Font>>();
            CollectFonts(root, originals);
            Dictionary<Font, Font> scaled = new Dictionary<Font, Font>(new ReferenceComparer<Font>());
            for (int i = 0; i < originals.Count; i++)
            {
                Control control = originals[i].Key;
                Font old = originals[i].Value;
                if (old == null) continue;
                Font replacement;
                if (!scaled.TryGetValue(old, out replacement))
                {
                    replacement = new Font(old.FontFamily, old.SizeInPoints * f, old.Style, GraphicsUnit.Point);
                    scaled[old] = replacement;
                }
                control.Font = replacement;
            }
        }

        private static void CollectFonts(Control control, List<KeyValuePair<Control, Font>> result)
        {
            result.Add(new KeyValuePair<Control, Font>(control, control.Font));
            foreach (Control child in control.Controls) CollectFonts(child, result);
        }

        private sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
        {
            public bool Equals(T x, T y) { return ReferenceEquals(x, y); }
            public int GetHashCode(T obj) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj); }
        }

        private static void ScaleRecursive(Control control, float f)
        {
            control.SuspendLayout();
            ScaleOne(control, f, false);
            foreach (Control child in control.Controls) ScaleRecursive(child, f);
            control.ResumeLayout(true);
        }

        private static void ScaleOne(Control control, float f, bool root)
        {
            bool docked = control.Dock != DockStyle.None;
            if (!control.AutoSize)
            {
                if (!docked)
                {
                    control.Location = new Point((int)Math.Round(control.Left * f), (int)Math.Round(control.Top * f));
                    control.Size = new Size((int)Math.Round(control.Width * f), (int)Math.Round(control.Height * f));
                }
                else if (control.Dock == DockStyle.Left || control.Dock == DockStyle.Right)
                {
                    control.Width = (int)Math.Round(control.Width * f);
                }
                else if (control.Dock == DockStyle.Top || control.Dock == DockStyle.Bottom)
                {
                    control.Height = (int)Math.Round(control.Height * f);
                }
            }
            else if (!docked)
            {
                control.Location = new Point((int)Math.Round(control.Left * f), (int)Math.Round(control.Top * f));
            }
            Padding padding = control.Padding;
            if (padding != Padding.Empty)
                control.Padding = new Padding((int)Math.Round(padding.Left * f), (int)Math.Round(padding.Top * f),
                    (int)Math.Round(padding.Right * f), (int)Math.Round(padding.Bottom * f));
            Padding margin = control.Margin;
            if (margin != Padding.Empty)
                control.Margin = new Padding((int)Math.Round(margin.Left * f), (int)Math.Round(margin.Top * f),
                    (int)Math.Round(margin.Right * f), (int)Math.Round(margin.Bottom * f));
            TableLayoutPanel table = control as TableLayoutPanel;
            if (table != null)
            {
                foreach (ColumnStyle style in table.ColumnStyles)
                    if (style.SizeType == SizeType.Absolute) style.Width = (float)Math.Round(style.Width * f);
                foreach (RowStyle style in table.RowStyles)
                    if (style.SizeType == SizeType.Absolute) style.Height = (float)Math.Round(style.Height * f);
            }
        }
    }
}
