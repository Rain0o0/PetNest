using PetNest.Harbor;
using Forms = System.Windows.Forms;
using Gdi = System.Drawing;

namespace Harbor.Check;

internal sealed partial class Screen
{
    // 在相同的隐藏菜单句柄上依次改变绘制比例与对比度，不调整用户系统设置。
    void TraySizes()
    {
        using var tray = new OffscreenTray();
        Chrome.Tray(tray);
        foreach (var label in TrayLabels(true))
        {
            if (tray.Items.Count == 6) tray.Items.Add(new Forms.ToolStripSeparator());
            tray.Items.Add(label);
        }
        Chrome.ReadyTray(tray);
        tray.Prepare();
        var rows = tray.Items.OfType<Forms.ToolStripMenuItem>().ToArray();
        Require(rows.Length==11 && rows[1].Name=="desk.chat" && rows[2].Name=="desk.resume" && !rows[2].Available &&
            rows[3].Text=="隐藏桌宠" && rows[6].Text=="调整外观和大小","tray groups");
        rows[1].Text="桌边聊天";
        rows[2].Available=true;
        rows[4].Text="关闭鼠标穿透";
        Chrome.ApplyTrayLayout(tray, 1, true);
        Require(tray.RenderMode == Forms.ToolStripRenderMode.System && tray.Region == null && rows.All(r => r.AutoSize), "system contrast");
        int checks = 0;
        foreach (var scale in new[] { 1f, 1.25f, 1.5f, 2f, 1f })
        {
            Chrome.ApplyTrayLayout(tray, scale, false);
            tray.PerformLayout();
            tray.Size = tray.GetPreferredSize(Gdi.Size.Empty);
            tray.PerformLayout();
            rows[1].Select();
            using var buffer = new Gdi.Bitmap(tray.Width, tray.Height);
            tray.DrawToBitmap(buffer, tray.ClientRectangle);
            Require(!tray.Visible && tray.Region != null, "unexpected tray state");
            if(checks==0) buffer.Save(System.IO.Path.Combine(folder,"tray.png"),Gdi.Imaging.ImageFormat.Png);
            foreach (var row in rows)
            {
                bool head = row == rows[0];
                using var font = new Gdi.Font("Microsoft YaHei UI", (head ? 14.5f : 13.5f) * scale,
                    head ? Gdi.FontStyle.Bold : Gdi.FontStyle.Regular, Gdi.GraphicsUnit.Pixel);
                var size = Forms.TextRenderer.MeasureText(row.Text, font, Gdi.Size.Empty,
                    Forms.TextFormatFlags.NoPrefix | Forms.TextFormatFlags.NoPadding | Forms.TextFormatFlags.SingleLine);
                int space = row.Width - (int)Math.Round((head ? 115 : 52) * scale);
                Require(space >= size.Width && size.Height <= row.Height && tray.ClientRectangle.Contains(row.Bounds) &&
                    tray.GetItemAt(row.Bounds.Left + row.Width/2, row.Bounds.Top + row.Height/2) == row,
                    $"tray scale={scale} {row.Text}: text={size} space={space} row={row.Bounds} tray={tray.ClientSize}");
                checks++;
            }
        }
        Console.WriteLine($"TRAY scale=100/125/150/200/100% contrast=system/restored rows={checks}/55 visible={tray.Visible}");
    }
}
