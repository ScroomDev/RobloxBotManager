using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RBX_Alt_Manager.Classes
{
    internal sealed class ModernCard : Panel
    {
        public Color BorderColor { get; set; } = Color.FromArgb(48, 48, 58);
        public int CornerRadius { get; set; } = 12;

        public ModernCard()
        {
            DoubleBuffered = true;
            Padding = new Padding(16);
            Resize += (sender, args) => UpdateRegion();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedRectangle(new Rectangle(0, 0, Width - 1, Height - 1), CornerRadius))
            using (Pen pen = new Pen(BorderColor))
                e.Graphics.DrawPath(pen, path);
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath path = RoundedRectangle(new Rectangle(0, 0, Width, Height), CornerRadius))
                Region = new Region(path);
        }

        private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class ModernNavButton : Button
    {
        public bool Active { get; set; }

        public ModernNavButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Height = 42;
            TextAlign = ContentAlignment.MiddleLeft;
            Padding = new Padding(18, 0, 0, 0);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 9F);
        }
    }
}
