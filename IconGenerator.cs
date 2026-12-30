using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;

namespace LinuxClipboard
{
    public static class IconGenerator
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        public static Icon CreateTrayIcon(bool isEnabled)
        {
            using var bmp = new Bitmap(32, 32);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Цвет основы: яркий сине-голубой (активен) или серый (пауза)
            Color mainColor = isEnabled ? Color.FromArgb(0, 120, 215) : Color.FromArgb(120, 120, 120);
            Color clipColor = isEnabled ? Color.FromArgb(255, 185, 0) : Color.FromArgb(170, 170, 170);

            // 1. Основа планшета (буфера обмена)
            using (var brush = new SolidBrush(mainColor))
            {
                FillRoundedRectangle(g, brush, new Rectangle(4, 5, 24, 25), 5);
            }

            // 2. Белый лист внутри
            using (var paperBrush = new SolidBrush(Color.White))
            {
                FillRoundedRectangle(g, paperBrush, new Rectangle(7, 9, 18, 18), 2);
            }

            // 3. Верхний зажим планшета
            using (var clipBrush = new SolidBrush(clipColor))
            {
                FillRoundedRectangle(g, clipBrush, new Rectangle(11, 2, 10, 5), 2);
            }

            // 4. Символ терминала Linux ">_" на листе
            using (var pen = new Pen(mainColor, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                // Галочка ">"
                g.DrawLine(pen, 10, 14, 14, 17);
                g.DrawLine(pen, 14, 17, 10, 20);
                // Подчеркивание "_"
                g.DrawLine(pen, 16, 21, 21, 21);
            }

            IntPtr hIcon = bmp.GetHicon();
            Icon icon = (Icon)Icon.FromHandle(hIcon).Clone();
            DestroyIcon(hIcon);
            return icon;
        }

        // Сохраняет логотип в файл app.ico (для ярлыка и экзешника)
        public static void SaveIconToFile(string filePath)
        {
            using var icon = CreateTrayIcon(true);
            using var fs = new FileStream(filePath, FileMode.Create);
            icon.Save(fs);
        }

        private static void FillRoundedRectangle(Graphics g, Brush brush, Rectangle bounds, int radius)
        {
            using var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            g.FillPath(brush, path);
        }
    }
}
