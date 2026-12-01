using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class DesktopIndicator : ApplicationContext
{
    private const string ExplorerKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer";
    private const string DesktopsKey = ExplorerKey + @"\VirtualDesktops";
    private static readonly string SessionDesktopsKey = ExplorerKey + @"\SessionInfo\" +
        Process.GetCurrentProcess().SessionId + @"\VirtualDesktops";

    private readonly ContextMenuStrip menu = new ContextMenuStrip();
    private readonly NotifyIcon tray = new NotifyIcon();
    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    private Icon icon;
    private int displayedNumber = -1;

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    [STAThread]
    private static void Main()
    {
        bool firstInstance;
        using (var instance = new Mutex(true, @"Local\DesktopIndicator", out firstInstance))
        {
            if (!firstInstance)
                return;

            Application.EnableVisualStyles();
            using (var app = new DesktopIndicator())
                Application.Run(app);
        }
    }

    private DesktopIndicator()
    {
        menu.Items.Add("Exit", null, (sender, args) => ExitThread());
        tray.ContextMenuStrip = menu;
        RefreshDesktop(null, EventArgs.Empty);
        tray.Visible = true;
        timer.Interval = 250;
        timer.Tick += RefreshDesktop;
        timer.Start();
    }

    private void RefreshDesktop(object sender, EventArgs args)
    {
        int number = ReadDesktopNumber();
        if (number == displayedNumber)
            return;

        string label = number == 0 ? "?" : number.ToString(CultureInfo.InvariantCulture);
        Icon next = DrawIcon(label);
        tray.Icon = next;
        tray.Text = number == 0 ? "Desktop Indicator · Desktop unavailable" : "Desktop Indicator · Desktop " + label;
        if (icon != null)
            icon.Dispose();
        icon = next;
        displayedNumber = number;
    }

    private static int ReadDesktopNumber()
    {
        using (var desktops = Registry.CurrentUser.OpenSubKey(DesktopsKey))
        {
            if (desktops == null)
                return 1;

            byte[] ids = desktops.GetValue("VirtualDesktopIDs") as byte[];
            if (ids == null || ids.Length == 0)
                return 1;

            byte[] current = desktops.GetValue("CurrentVirtualDesktop") as byte[];
            if (current == null)
            {
                using (var session = Registry.CurrentUser.OpenSubKey(SessionDesktopsKey))
                    current = session == null ? null : session.GetValue("CurrentVirtualDesktop") as byte[];
            }

            return FindDesktopNumber(ids, current);
        }
    }

    private static int FindDesktopNumber(byte[] ids, byte[] current)
    {
        const int guidSize = 16;
        if (ids.Length == guidSize || current == null)
            return 1;
        if (ids.Length % guidSize != 0 || current.Length != guidSize)
            return 0;

        Guid currentId = new Guid(current);
        var id = new byte[guidSize];
        for (int offset = 0; offset < ids.Length; offset += guidSize)
        {
            Buffer.BlockCopy(ids, offset, id, 0, guidSize);
            if (new Guid(id) == currentId)
                return offset / guidSize + 1;
        }

        return 0;
    }

    private static Icon DrawIcon(string label)
    {
        using (var bitmap = new Bitmap(32, 32))
        using (var graphics = Graphics.FromImage(bitmap))
        using (var background = new SolidBrush(Color.FromArgb(22, 52, 94)))
        using (var font = new Font("Segoe UI", 26, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var format = new StringFormat(StringFormat.GenericTypographic))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.FillRectangle(Brushes.White, 0, 0, 32, 32);
            graphics.FillRectangle(background, 2, 2, 28, 28);
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;
            float width = graphics.MeasureString(label, font, 1000, format).Width;
            float scale = Math.Min(1, 26 / width);
            graphics.TranslateTransform(16, 15);
            graphics.ScaleTransform(scale, Math.Max(scale, 0.7f));
            graphics.DrawString(label, font, Brushes.White, 0, 0, format);

            IntPtr handle = bitmap.GetHicon();
            try
            {
                using (var borrowed = Icon.FromHandle(handle))
                    return (Icon)borrowed.Clone();
            }
            finally
            {
                DestroyIcon(handle);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            tray.Dispose();
            menu.Dispose();
            if (icon != null)
                icon.Dispose();
        }
        base.Dispose(disposing);
    }
}
