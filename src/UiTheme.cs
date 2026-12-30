using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ProjectTemplateCreator
{
    internal static class Theme
    {
        public static readonly Color Canvas = Color.FromArgb(247, 248, 246);
        public static readonly Color Surface = Color.White;
        public static readonly Color Sidebar = Color.FromArgb(238, 241, 238);
        public static readonly Color Accent = Color.FromArgb(13, 148, 108);
        public static readonly Color AccentDark = Color.FromArgb(8, 116, 84);
        public static readonly Color AccentSoft = Color.FromArgb(226, 244, 236);
        public static readonly Color Text = Color.FromArgb(28, 38, 34);
        public static readonly Color MutedText = Color.FromArgb(104, 117, 111);
        public static readonly Color Border = Color.FromArgb(226, 232, 228);
        public static readonly Color Danger = Color.FromArgb(185, 55, 55);
        public static readonly Color CardSoft = Color.FromArgb(251, 252, 251);
        public static readonly Font BaseFont = new Font("Microsoft YaHei UI", 9.5F);
        public static readonly Font SmallFont = new Font("Microsoft YaHei UI", 8.5F);
        public static readonly Font TitleFont = new Font("Microsoft YaHei UI", 20F, FontStyle.Bold);
        public static readonly Font SectionFont = new Font("Microsoft YaHei UI", 11.5F, FontStyle.Bold);
        public static readonly Font CardTitleFont = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
        public static readonly Font IconFont = new Font("Segoe MDL2 Assets", 14F);
        public static readonly Font BigIconFont = new Font("Segoe MDL2 Assets", 19F);

        public static GraphicsPath RoundedPath(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Max(2, radius * 2);
            Rectangle arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Label Title(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = TitleFont;
            label.ForeColor = Text;
            label.AutoSize = true;
            return label;
        }

        public static Label Muted(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = BaseFont;
            label.ForeColor = MutedText;
            label.AutoSize = true;
            return label;
        }

        public static Label Wrap(string text, int width, Font font, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = font;
            label.ForeColor = color;
            label.AutoSize = false;
            label.Width = width;
            label.Height = TextRenderer.MeasureText(text, font, new Size(width, 1000), TextFormatFlags.WordBreak).Height + 4;
            return label;
        }

        public static RoundedButton PrimaryButton(string text)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.Primary = true;
            button.Width = 132;
            button.Height = 38;
            return button;
        }

        public static RoundedButton SecondaryButton(string text)
        {
            RoundedButton button = new RoundedButton();
            button.Text = text;
            button.Width = 132;
            button.Height = 36;
            return button;
        }

        public static void FitButton(RoundedButton button, int minimumWidth)
        {
            int textWidth = TextRenderer.MeasureText(button.Text ?? "", button.Font, new Size(2000, 2000),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
            button.Width = Math.Max(DpiScaling.S(button, minimumWidth), textWidth + DpiScaling.S(button, 30));
        }

        public static void StyleForm(Form form)
        {
            form.Font = BaseFont;
            form.BackColor = Canvas;
            form.ForeColor = Text;
            form.AutoScaleMode = AutoScaleMode.None;
            form.Load += delegate { DpiScaling.ScaleForm(form); };
        }
    }

    internal sealed class RoundedButton : Button
    {
        public bool Primary { get; set; }
        public bool Danger { get; set; }
        public bool Ghost { get; set; }
        public int Radius { get; set; }
        private bool hovered;
        private bool pressed;

        public RoundedButton()
        {
            Radius = 9;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Font = Theme.BaseFont;
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Canvas);
            Color fill;
            Color text;
            Color border;
            if (!Enabled)
            {
                fill = Primary ? Color.FromArgb(190, 210, 201) : Color.FromArgb(245, 247, 245);
                text = Color.FromArgb(145, 155, 150);
                border = Theme.Border;
            }
            else if (Primary)
            {
                fill = pressed ? Theme.AccentDark : hovered ? Color.FromArgb(10, 132, 95) : Theme.Accent;
                text = Color.White;
                border = fill;
            }
            else if (Danger)
            {
                fill = hovered ? Color.FromArgb(253, 241, 241) : Theme.Surface;
                text = Theme.Danger;
                border = Color.FromArgb(241, 205, 205);
            }
            else if (Ghost)
            {
                fill = hovered ? Color.FromArgb(236, 241, 238) : Color.Transparent;
                text = Theme.Text;
                border = Color.Transparent;
            }
            else
            {
                fill = hovered ? Color.FromArgb(241, 248, 244) : Theme.Surface;
                text = Theme.Text;
                border = Color.FromArgb(209, 220, 214);
            }
            if (fill == Color.Transparent) fill = Parent != null ? Parent.BackColor : Theme.Canvas;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedPath(bounds, Math.Max(2, DpiScaling.S(this, Radius))))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border, 1F))
            {
                g.FillPath(brush, path);
                if (!Ghost && border != Color.Transparent) g.DrawPath(pen, path);
            }
            int textInset = DpiScaling.S(this, 8);
            Rectangle textRect = new Rectangle(textInset, 0, Math.Max(0, Width - textInset * 2), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues)
            {
                int inset = DpiScaling.S(this, 4);
                Rectangle focus = new Rectangle(inset, inset, Math.Max(0, Width - inset * 2 - 1), Math.Max(0, Height - inset * 2 - 1));
                using (GraphicsPath focusPath = Theme.RoundedPath(focus, Math.Max(2, DpiScaling.S(this, Radius))))
                using (Pen focusPen = new Pen(Theme.Accent, 2F))
                    g.DrawPath(focusPen, focusPath);
            }
        }
    }

    internal class CardPanel : Panel
    {
        public int Radius { get; set; }
        public bool SoftBackground { get; set; }

        public CardPanel()
        {
            Radius = 16;
            BackColor = Theme.Surface;
            Padding = new Padding(22);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Canvas);
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedPath(bounds, Math.Max(2, DpiScaling.S(this, Radius))))
            using (SolidBrush brush = new SolidBrush(SoftBackground ? Theme.CardSoft : BackColor))
            using (Pen pen = new Pen(Theme.Border, 1F))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
        }
    }

    internal sealed class ToggleSwitch : Control
    {
        private bool isChecked;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public ToggleSwitch()
        {
            Size = new Size(46, 26);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.CheckButton;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Surface);
            Rectangle track = new Rectangle(0, 2, Width - 1, Height - 5);
            using (GraphicsPath path = Theme.RoundedPath(track, track.Height / 2))
            using (SolidBrush brush = new SolidBrush(Checked ? Theme.Accent : Color.FromArgb(205, 213, 209)))
                g.FillPath(brush, path);
            int diameter = Height - 6;
            int x = Checked ? Width - diameter - 3 : 3;
            using (SolidBrush thumb = new SolidBrush(Color.White))
                g.FillEllipse(thumb, x, 3, diameter, diameter);
            if (Focused)
            {
                ControlPaint.DrawFocusRectangle(g, new Rectangle(0, 0, Width - 1, Height - 1));
            }
        }

        protected override void OnClick(EventArgs e) { base.OnClick(e); Checked = !Checked; }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Checked = !Checked; e.Handled = true; }
        }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    }

    internal sealed class NavButton : Control
    {
        public string Glyph { get; set; }
        public string IconName { get; set; }
        public bool Active { get; set; }
        public bool Compact { get; set; }
        private bool hovered;

        public NavButton()
        {
            Height = 48;
            Width = 190;
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = new Font("Microsoft YaHei UI", 10.5F);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Sidebar);
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            if (Active || hovered)
            {
                using (GraphicsPath path = Theme.RoundedPath(bounds, DpiScaling.S(this, 12)))
                using (SolidBrush fill = new SolidBrush(Active ? Color.FromArgb(228, 232, 229) : Color.FromArgb(233, 238, 234)))
                    g.FillPath(fill, path);
            }
            Color color = Active ? Theme.Accent : Color.FromArgb(66, 79, 73);
            string key = (IconName ?? "nav_create") + (Active ? "_active" : "_normal");
            Image icon = AppIcons.Get(key);
            int iconLeft = DpiScaling.S(this, 16);
            int iconSize = DpiScaling.S(this, 26);
            int labelLeft = DpiScaling.S(this, 52);
            if (Compact)
            {
                iconLeft = (Width - iconSize) / 2;
                labelLeft = Width + 1;
            }
            if (icon != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(icon, new Rectangle(iconLeft, (Height - iconSize) / 2, iconSize, iconSize));
            }
            else
            {
                TextRenderer.DrawText(g, Glyph ?? "", Theme.IconFont, new Rectangle(iconLeft, 0, DpiScaling.S(this, 30), Height), color,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            }
            if (!Compact)
            {
                TextRenderer.DrawText(g, Text, Font, new Rectangle(labelLeft, 0, Width - labelLeft - DpiScaling.S(this, 10), Height), color,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            if (Active && !Compact)
            {
                using (SolidBrush dot = new SolidBrush(Theme.Accent))
                    g.FillEllipse(dot, Width - DpiScaling.S(this, 18), Height / 2 - DpiScaling.S(this, 3), DpiScaling.S(this, 6), DpiScaling.S(this, 6));
            }
            if (Focused && ShowFocusCues) { int inset = DpiScaling.S(this, 4); ControlPaint.DrawFocusRectangle(g, new Rectangle(inset, inset, Width - inset * 2 - 1, Height - inset * 2 - 1)); }
        }
    }

    internal sealed class TemplateTile : Control
    {
        public string TemplateId { get; set; }
        public string Description { get; set; }
        public string Meta { get; set; }
        public bool IsDefault { get; set; }
        public bool Selected { get; set; }
        public string Badge { get; set; }
        public string Glyph { get; set; }
        public string IconName { get; set; }
        private bool hovered;

        public int MeasureHeight(int width)
        {
            int s16 = DpiScaling.S(this, 16);
            int s36 = DpiScaling.S(this, 36);
            int s64 = DpiScaling.S(this, 64);
            int textWidth = Math.Max(DpiScaling.S(this, 120), width - s36);
            int titleWidth = Math.Max(DpiScaling.S(this, 80), width - s64 - DpiScaling.S(this, 38));
            int titleHeight = TextRenderer.MeasureText(Text ?? "", Theme.CardTitleFont,
                new Size(titleWidth, 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            int headerHeight = Math.Max(DpiScaling.S(this, 38), titleHeight);
            int metaHeight = TextRenderer.MeasureText(Meta ?? "", Theme.SmallFont,
                new Size(textWidth, 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            int descHeight = TextRenderer.MeasureText(Description ?? "", Theme.BaseFont,
                new Size(textWidth, 2000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            return s16 + headerHeight + DpiScaling.S(this, 10) + metaHeight + DpiScaling.S(this, 6) + descHeight + DpiScaling.S(this, 18);
        }

        public TemplateTile()
        {
            Width = 280;
            Height = 132;
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = Theme.BaseFont;
            Margin = new Padding(0, 0, 14, 14);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Canvas);
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            int s16 = DpiScaling.S(this, 16);
            int s18 = DpiScaling.S(this, 18);
            int s38 = DpiScaling.S(this, 38);
            int s64 = DpiScaling.S(this, 64);
            int s36 = DpiScaling.S(this, 36);
            int textWidth = Math.Max(DpiScaling.S(this, 120), Width - s36);
            int titleWidth = Math.Max(DpiScaling.S(this, 80), Width - s64 - DpiScaling.S(this, 38));
            int titleHeight = TextRenderer.MeasureText(Text ?? "", Theme.CardTitleFont,
                new Size(titleWidth, 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            int headerHeight = Math.Max(s38, titleHeight);
            int metaHeight = TextRenderer.MeasureText(Meta ?? "", Theme.SmallFont,
                new Size(textWidth, 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            using (GraphicsPath path = Theme.RoundedPath(bounds, DpiScaling.S(this, 14)))
            using (SolidBrush fill = new SolidBrush(Selected ? Color.FromArgb(244, 251, 247) : Theme.Surface))
            using (Pen pen = new Pen(Selected ? Theme.Accent : hovered ? Color.FromArgb(173, 198, 187) : Theme.Border, Selected ? 2F : 1F))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
            using (SolidBrush circle = new SolidBrush(Selected ? Theme.AccentSoft : Color.FromArgb(240, 244, 241)))
                g.FillEllipse(circle, s16, s16, s38, s38);
            Image icon = AppIcons.Get(IconName ?? "tile_folder");
            if (icon != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(icon, new Rectangle(s16 + DpiScaling.S(this, 10), s16 + DpiScaling.S(this, 10), DpiScaling.S(this, 24), DpiScaling.S(this, 24)));
            }
            else
            {
                TextRenderer.DrawText(g, Glyph ?? "\uE8B7", Theme.BigIconFont, new Rectangle(s16, s16, s38, s38), Theme.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            TextRenderer.DrawText(g, Text ?? "", Theme.CardTitleFont,
                new Rectangle(s64, s16 + (headerHeight - titleHeight) / 2, titleWidth, titleHeight), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            int metaTop = s16 + headerHeight + DpiScaling.S(this, 10);
            TextRenderer.DrawText(g, Meta ?? "", Theme.SmallFont, new Rectangle(s18, metaTop, textWidth, metaHeight), Theme.MutedText,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            int descTop = metaTop + metaHeight + DpiScaling.S(this, 6);
            int descHeight = Math.Max(0, Height - descTop - DpiScaling.S(this, 16));
            TextRenderer.DrawText(g, Description ?? "", Theme.BaseFont, new Rectangle(s18, descTop, textWidth, descHeight), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            if (Selected)
            {
                using (SolidBrush check = new SolidBrush(Theme.Accent))
                    g.FillEllipse(check, Width - DpiScaling.S(this, 27), s16, DpiScaling.S(this, 17), DpiScaling.S(this, 17));
                TextRenderer.DrawText(g, "✓", Theme.SmallFont, new Rectangle(Width - DpiScaling.S(this, 27), s16, DpiScaling.S(this, 17), DpiScaling.S(this, 17)), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
            if (Focused && ShowFocusCues) { int inset = DpiScaling.S(this, 4); ControlPaint.DrawFocusRectangle(g, new Rectangle(inset, inset, Width - inset * 2 - 1, Height - inset * 2 - 1)); }
        }
    }
}
