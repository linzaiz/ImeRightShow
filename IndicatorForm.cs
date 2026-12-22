using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ImeRightShow
{
    internal sealed class IndicatorForm : Form
    {
        private const int WsExToolWindow = 0x00000080;
        private const int WsExNoActivate = 0x08000000;

        private readonly AppSettings settings;
        private readonly ToolTip toolTip;
        private ImeStatus status;
        private Screen targetScreen;
        private bool mouseDown;
        private bool dragging;
        private Point mouseDownScreen;
        private Point mouseDownLocation;

        internal IndicatorForm(AppSettings settings)
        {
            this.settings = settings;
            targetScreen = Screen.PrimaryScreen ?? Screen.AllScreens[0];
            status = new ImeStatus(ImeDisplayKind.Unknown, "?", "正在读取输入法状态", 0, null);

            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            ClientSize = new Size(58, 30);
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.FromArgb(32, 32, 32);
            Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold, GraphicsUnit.Point);
            DoubleBuffered = true;

            toolTip = new ToolTip();
            toolTip.SetToolTip(this, "左键拖动，右键打开菜单");

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw,
                true);
        }

        internal event EventHandler? PositionCommitted;

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= WsExToolWindow | WsExNoActivate;
                return parameters;
            }
        }

        internal void SetStatus(ImeStatus newStatus)
        {
            status = newStatus;
            string tip = newStatus.Description + "\n左键拖动，右键打开菜单";
            if (toolTip.GetToolTip(this) != tip)
            {
                toolTip.SetToolTip(this, tip);
            }

            Invalidate();
        }

        internal void SetTargetScreen(Screen screen, bool clearCustomPosition)
        {
            targetScreen = screen;
            if (clearCustomPosition)
            {
                settings.TargetScreenDevice = screen.DeviceName;
                settings.CustomX = null;
                settings.CustomY = null;
                settings.Save();
            }

            MoveToPreferredPosition();
        }

        internal void MoveToPreferredPosition()
        {
            Rectangle area = targetScreen.WorkingArea;
            int x;
            int y;

            if (settings.CustomX.HasValue && settings.CustomY.HasValue)
            {
                x = area.Left + settings.CustomX.Value;
                y = area.Top + settings.CustomY.Value;
            }
            else
            {
                x = area.Right - Width - ScaleValue(10);
                y = area.Bottom - Height - ScaleValue(8);
            }

            x = Math.Max(area.Left, Math.Min(x, area.Right - Width));
            y = Math.Max(area.Top, Math.Min(y, area.Bottom - Height));
            Location = new Point(x, y);
        }

        internal void EnsureVisibleAfterDisplayChange()
        {
            Screen current = Screen.FromHandle(Handle);
            if (!string.Equals(targetScreen.DeviceName, current.DeviceName, StringComparison.Ordinal))
            {
                targetScreen = current;
            }

            MoveToPreferredPosition();
        }

        internal void KeepAboveTaskbarIfNeeded()
        {
            if (IsDisposed || !Visible || dragging || !IsHandleCreated)
            {
                return;
            }

            if (IsOverTaskbar(Bounds))
            {
                NativeMethods.BringToTopMostWithoutActivation(Handle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Color background;
            switch (status.Kind)
            {
                case ImeDisplayKind.ChineseNative:
                    background = Color.FromArgb(0, 103, 192);
                    break;
                case ImeDisplayKind.ChineseEnglishMode:
                    background = Color.FromArgb(0, 135, 155);
                    break;
                case ImeDisplayKind.EnglishMode:
                    background = Color.FromArgb(48, 48, 48);
                    break;
                case ImeDisplayKind.JapaneseNative:
                case ImeDisplayKind.KoreanNative:
                    background = Color.FromArgb(0, 120, 100);
                    break;
                case ImeDisplayKind.Unknown:
                    background = Color.FromArgb(110, 80, 20);
                    break;
                default:
                    background = Color.FromArgb(80, 80, 80);
                    break;
            }

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = CreateRoundedRectangle(bounds, ScaleValue(6)))
            using (var brush = new SolidBrush(background))
            {
                graphics.FillPath(brush, path);
            }

            TextRenderer.DrawText(
                graphics,
                status.Text,
                Font,
                ClientRectangle,
                Color.White,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.NoPadding);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button == MouseButtons.Left)
            {
                mouseDown = true;
                dragging = false;
                mouseDownScreen = Cursor.Position;
                mouseDownLocation = Location;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (!mouseDown || e.Button != MouseButtons.Left)
            {
                return;
            }

            int deltaX = Cursor.Position.X - mouseDownScreen.X;
            int deltaY = Cursor.Position.Y - mouseDownScreen.Y;
            if (!dragging && (Math.Abs(deltaX) >= SystemInformation.DragSize.Width ||
                              Math.Abs(deltaY) >= SystemInformation.DragSize.Height))
            {
                dragging = true;
            }

            if (dragging)
            {
                Location = new Point(mouseDownLocation.X + deltaX, mouseDownLocation.Y + deltaY);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button == MouseButtons.Left)
            {
                if (dragging)
                {
                    Screen droppedScreen = Screen.FromPoint(Cursor.Position);
                    targetScreen = droppedScreen;
                    Rectangle area = droppedScreen.WorkingArea;
                    settings.TargetScreenDevice = droppedScreen.DeviceName;
                    settings.CustomX = Location.X - area.Left;
                    settings.CustomY = Location.Y - area.Top;
                    settings.Save();
                    PositionCommitted?.Invoke(this, EventArgs.Empty);
                }

                mouseDown = false;
                dragging = false;
                KeepAboveTaskbarIfNeeded();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);

            if (e.Button == MouseButtons.Left)
            {
                settings.CustomX = null;
                settings.CustomY = null;
                settings.Save();
                MoveToPreferredPosition();
            }
        }

        private static bool IsOverTaskbar(Rectangle indicatorBounds)
        {
            if (WindowIntersects(NativeMethods.FindWindow("Shell_TrayWnd", null), indicatorBounds))
            {
                return true;
            }

            IntPtr secondary = IntPtr.Zero;
            while (true)
            {
                secondary = NativeMethods.FindWindowEx(
                    IntPtr.Zero,
                    secondary,
                    "Shell_SecondaryTrayWnd",
                    null);
                if (secondary == IntPtr.Zero)
                {
                    break;
                }

                if (WindowIntersects(secondary, indicatorBounds))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool WindowIntersects(IntPtr hWnd, Rectangle indicatorBounds)
        {
            if (hWnd == IntPtr.Zero || !NativeMethods.IsWindowVisible(hWnd))
            {
                return false;
            }

            if (!NativeMethods.GetWindowRect(hWnd, out NativeMethods.NativeRect rect))
            {
                return false;
            }

            var taskbarBounds = new Rectangle(
                rect.Left,
                rect.Top,
                Math.Max(0, rect.Right - rect.Left),
                Math.Max(0, rect.Bottom - rect.Top));
            return !taskbarBounds.IsEmpty && taskbarBounds.IntersectsWith(indicatorBounds);
        }

        private int ScaleValue(int value)
        {
            return (int)Math.Round(value * (DeviceDpi / 96.0));
        }

        private static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
        {
            int diameter = Math.Max(1, radius * 2);
            var path = new GraphicsPath();
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
