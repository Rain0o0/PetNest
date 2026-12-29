using System.Drawing;
using System.Drawing.Drawing2D;
using Forms = System.Windows.Forms;
using WinParams = System.Windows.SystemParameters;

namespace PetNest.Harbor;

public static partial class Chrome
{
    public static Forms.ContextMenuStrip Tray(Forms.ContextMenuStrip menu)
    {
        menu.Opening += (_, _) => RefreshTray(menu);
        menu.SizeChanged += (_, _) => UpdateTrayEdge(menu);
        menu.DpiChangedAfterParent += (_, _) => RefreshTray(menu);
        return menu;
    }

    // 沿用原生菜单项、快捷操作和动态文案；在通知图标接收菜单前一次性排好组，避免首开时跳动。
    public static Forms.ContextMenuStrip ReadyTray(Forms.ContextMenuStrip menu)
    {
        var items = menu.Items.OfType<Forms.ToolStripMenuItem>().ToArray();
        if (items.Length == 9 && menu.Items.Count == 10 && items[0].Text == "打开面板" &&
            items[1].Text == "开启鼠标穿透" && items[2].Text == "找回桌宠并关闭穿透" &&
            items[3].Text == "隐藏桌宠" && items[8].Text == "退出 PetNest")
        {
            var line = menu.Items.OfType<Forms.ToolStripSeparator>().Single();
            var chat=new Forms.ToolStripMenuItem("桌边聊天") { Name="desk.chat" };
            var resume=new Forms.ToolStripMenuItem("继续当前活动") { Name="desk.resume",Available=false };
            chat.Click+=(_,_)=>HarborPanel.TrayChat(HarborPanel.TrayAvatar());
            resume.Click+=(_,_)=>HarborPanel.ResumeHere(HarborPanel.TrayAvatar());
            menu.Opening+=(_,_)=>
            {
                var avatar=HarborPanel.TrayAvatar();
                chat.Text=avatar is {IsVisible:false}?"显示桌宠并聊天":"桌边聊天";
                resume.Available=HarborPanel.CanResumeHere(avatar);
            };
            menu.SuspendLayout();
            menu.Items.Clear();
            menu.Items.AddRange(new Forms.ToolStripItem[] {
                items[0], chat, resume, new Forms.ToolStripSeparator(),
                items[3], items[1], items[2], line,
                items[5], items[4], items[6], new Forms.ToolStripSeparator(),
                items[7], items[8] });
            menu.ResumeLayout();
        }
        RefreshTray(menu);
        return menu;
    }

    internal static void RefreshTray(Forms.ContextMenuStrip menu)
    {
        if (menu.IsDisposed) return;
        float ratio = Math.Max(1f, menu.DeviceDpi / 96f);
        ApplyTrayLayout(menu, Math.Max(ratio, menu.Font.Height / 20f), WinParams.HighContrast);
    }

    internal static void ApplyTrayLayout(Forms.ContextMenuStrip menu, float scale, bool highContrast)
    {
        if (highContrast)
        {
            menu.RenderMode = Forms.ToolStripRenderMode.System;
            menu.Region = null;
            menu.MinimumSize = Size.Empty;
            System.ComponentModel.TypeDescriptor.GetProperties(menu)[nameof(menu.Padding)]?.ResetValue(menu);
            menu.ShowImageMargin = true;
            menu.ResetBackColor();
            menu.ResetForeColor();
            foreach (Forms.ToolStripItem item in menu.Items)
            {
                item.ResetBackColor();
                item.ResetForeColor();
                item.AutoSize = true;
            }
            return;
        }
        if (menu.Renderer is TrayPainter old && old.Night == Dark && old.Scale == scale && old.Items == menu.Items.Count) return;
        var art = new TrayPainter(Dark, scale, menu.Items.Count);
        menu.SuspendLayout();
        menu.ShowCheckMargin = false;
        menu.ShowImageMargin = false;
        menu.ShowItemToolTips = false;
        menu.Renderer = art;
        menu.BackColor = art.Surface;
        menu.ForeColor = art.Ink;
        menu.Padding = new Forms.Padding(0, art.Px(5), 0, art.Px(5));
        int width = art.Px(208);
        menu.MinimumSize = new Size(width, 0);
        foreach (Forms.ToolStripItem item in menu.Items)
        {
            item.AutoSize = false;
            item.ForeColor = art.Ink;
            item.BackColor = art.Surface;
            item.Margin = Forms.Padding.Empty;
            item.Padding = Forms.Padding.Empty;
            int height = item is Forms.ToolStripSeparator ? 11 : item.Text == "打开面板" ? 45 : item.Text == "退出 PetNest" ? 38 : 34;
            item.Size = new Size(width, art.Px(height));
        }
        menu.ResumeLayout(true);
        UpdateTrayEdge(menu);
    }

    static void UpdateTrayEdge(Forms.ContextMenuStrip menu)
    {
        if (menu.Renderer is not TrayPainter art || menu.Width < 28 || menu.Height < 28 || WinParams.HighContrast) return;
        using var path = art.Rounded(new Rectangle(0, 0, menu.Width, menu.Height), 11);
        menu.Region = new Region(path);
    }

    sealed class TrayPainter(bool dark, float scale, int items) : Forms.ToolStripRenderer
    {
        internal bool Night => dark;
        internal float Scale => scale;
        internal int Items => items;
        internal int Px(float dip) => (int)MathF.Round(dip * scale);
        static Color C(int code) => Color.FromArgb(255, Color.FromArgb(code));
        internal Color Surface => C(dark ? 0x1C292F : 0xFFFFFF);
        internal Color Ink => C(dark ? 0xE5F2EE : 0x18383C);
        Color Edge => C(dark ? 0x486066 : 0xC6D7D2);
        Color Line => C(dark ? 0x35494F : 0xDFE9E4);
        Color Accent => C(dark ? 0x85E1C5 : 0x176F64);
        Color Secondary => C(dark ? 0xABC1C2 : 0x506F70);
        Color Hover => C(dark ? 0x264845 : 0xE2F2EB);
        Color Danger => C(dark ? 0xFFB3A7 : 0xA53630);
        Color Warning => C(dark ? 0x503335 : 0xFCECE8);

        internal GraphicsPath Rounded(Rectangle rect, int radius)
        {
            int diameter = Math.Min(Math.Min(rect.Width, rect.Height), Px(radius * 2));
            var path = new GraphicsPath();
            path.AddArc(rect.Left, rect.Top, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Top, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e) => e.Graphics.Clear(Surface);

        protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
        {
            var rect = e.ToolStrip.ClientRectangle;
            if (rect.Width < 3 || rect.Height < 3) return;
            using var path = Rounded(new Rectangle(0, 0, rect.Width - 1, rect.Height - 1), 11);
            using var pen = new Pen(Edge, Math.Max(1, scale));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawPath(pen, path);
        }

        protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using var pen = new Pen(Line, Math.Max(1, Px(1)));
            e.Graphics.DrawLine(pen, Px(10), y, e.Item.Width - Px(10), y);
        }

        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            using var brush = new SolidBrush(e.Item.Text == "退出 PetNest" ? Warning : Hover);
            int top = e.Item.Text == "打开面板" ? Px(4) : 1;
            int bottom = e.Item.Text == "退出 PetNest" ? Px(4) : 1;
            using var path = Rounded(new Rectangle(Px(5), top, e.Item.Width - Px(10), e.Item.Height - top - bottom), 7);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.FillPath(brush, path);
        }

        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
        {
            var row = e.Item;
            string text = row.Text ?? "";
            bool head = text == "打开面板", exit = text == "退出 PetNest";
            Color ink = !row.Enabled ? Secondary : row.Selected ? exit ? Danger : Accent : Ink;
            var icon = exit && row.Selected ? Danger : row.Selected || text == "关闭鼠标穿透" ? Accent : Secondary;
            int offset = head ? Px(2) : exit ? -Px(2) : 0;
            Glyph(e.Graphics, text, Px(22), row.Height / 2 + offset, icon);
            using var font = new Font("Microsoft YaHei UI", (head ? 14.5f : 13.5f) * scale, head ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            const Forms.TextFormatFlags flags = Forms.TextFormatFlags.NoPrefix | Forms.TextFormatFlags.SingleLine |
                Forms.TextFormatFlags.NoPadding | Forms.TextFormatFlags.VerticalCenter | Forms.TextFormatFlags.EndEllipsis;
            var bounds = new Rectangle(Px(42), offset, row.Width - Px(head ? 115 : 52), row.Height);
            Forms.TextRenderer.DrawText(e.Graphics, text, font, bounds, ink, flags);
            if(text=="桌边聊天")
            {
                using var hint=new Font("Microsoft YaHei UI",11.5f*scale,FontStyle.Regular,GraphicsUnit.Pixel);
                Forms.TextRenderer.DrawText(e.Graphics,"中键",hint,new Rectangle(0,0,row.Width-Px(16),row.Height),Secondary,flags|Forms.TextFormatFlags.Right);
            }
            if (!head) return;
            using var brand = new Font("Segoe UI", 12.5f * scale, FontStyle.Bold, GraphicsUnit.Pixel);
            var right = new Rectangle(0, offset, row.Width - Px(16), row.Height);
            Forms.TextRenderer.DrawText(e.Graphics, "PetNest", brand, right, Secondary, flags | Forms.TextFormatFlags.Right);
        }

        // 使用同一笔宽绘制小尺寸线性图标，跟随显示器缩放，不依赖额外符号字体或位图文件。
        void Glyph(Graphics g, string text, int x, int y, Color ink)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(x, y);
            g.ScaleTransform(scale, scale);
            using var pen = new Pen(ink, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            void Line(float a, float b, float c, float d) => g.DrawLine(pen,a,b,c,d);
            void Circle(float r) => g.DrawEllipse(pen,-r,-r,r*2,r*2);
            switch (text)
            {
                case "打开面板":
                    using (var fill = new SolidBrush(Accent)) g.FillEllipse(fill,-12,-12,24,24);
                    pen.Color = dark ? Surface : Color.White;
                    g.DrawRectangle(pen,-6,-5,12,10);
                    Line(-2,-4,-2,4); Line(1,-1,3,-1);
                    break;
                case "桌边聊天": case "显示桌宠并聊天":
                    g.DrawLines(pen,new PointF[]{new(-7,-5),new(7,-5),new(7,4),new(-1,4),new(-5,7),new(-5,4),new(-7,4),new(-7,-5)});
                    Line(-3,-1,3,-1);
                    break;
                case "继续当前活动":
                    Circle(7);
                    g.DrawPolygon(pen,new Point[]{new(-2,-3),new(3,0),new(-2,3)});
                    break;
                case "隐藏桌宠": case "显示桌宠":
                    g.DrawBezier(pen,-8,0,-4,-7,4,-7,8,0);
                    g.DrawBezier(pen,-8,0,-4,7,4,7,8,0);
                    Circle(2.3f);
                    if (text == "隐藏桌宠") Line(-6,-7,6,7);
                    break;
                case "开启鼠标穿透": case "关闭鼠标穿透":
                    g.DrawLines(pen,new PointF[]{new(-6,-7),new(-2,6),new(0,1),new(6,-1),new(-6,-7)});
                    Line(1,2,5,7);
                    break;
                case "找回桌宠并关闭穿透":
                    Circle(5.5f); Circle(1.6f);
                    Line(-8,0,-5,0); Line(5,0,8,0); Line(0,-8,0,-5); Line(0,5,0,8);
                    break;
                case "调整外观和大小":
                    Line(-7,-4,-5,-4); Line(-1,-4,7,-4); Line(-7,4,1,4); Line(5,4,7,4);
                    g.DrawEllipse(pen,-5,-6,4,4); g.DrawEllipse(pen,1,2,4,4);
                    break;
                case "语音与主动":
                    g.DrawPolygon(pen,new Point[] {new(-7,-2),new(-4,-2),new(0,-6),new(0,6),new(-4,2),new(-7,2)});
                    g.DrawArc(pen,0,-4,7,8,-52,104); g.DrawArc(pen,0,-7,14,14,-48,96);
                    break;
                case "存档与诊断":
                    g.DrawRectangle(pen,-7,-6,14,4); g.DrawLines(pen,new Point[]{new(-6,-2),new(-6,6),new(6,6),new(6,-2)});
                    Line(-2,1,2,1);
                    break;
                case "重启 PetNest…":
                    g.DrawArc(pen,-6,-6,12,12,-139,294); Line(-5,-7,-5,-3); Line(-5,-3,-1,-3);
                    break;
                case "退出 PetNest":
                    g.DrawArc(pen,-6,-5,12,12,-55,290); Line(0,-7,0,0);
                    break;
            }
            g.Restore(state);
        }
    }
}
