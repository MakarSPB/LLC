using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace LinuxClipboard
{
    public class AboutForm : Form
    {
        public AboutForm(AppSettings settings)
        {
            Text = "О программе — LinuxClipboard";
            Size = new Size(420, 310);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Icon = IconGenerator.CreateTrayIcon(true);

            // Иконка приложения слева
            var picIcon = new PictureBox
            {
                Location = new Point(20, 20),
                Size = new Size(48, 48),
                SizeMode = PictureBoxSizeMode.StretchImage,
                Image = IconGenerator.CreateTrayIcon(true).ToBitmap()
            };

            // Название и версия
            var lblTitle = new Label
            {
                Text = "LinuxClipboard v1.2",
                Font = new Font(Font.FontFamily, 12, FontStyle.Bold),
                Location = new Point(80, 20),
                AutoSize = true
            };

            var lblSubtitle = new Label
            {
                Text = "Буфер обмена в стиле Linux для Windows",
                ForeColor = Color.DimGray,
                Location = new Point(82, 45),
                AutoSize = true
            };

            // Описание горячих клавиш
            var lblDesc = new Label
            {
                Text = "Возможности:\n" +
                       "• Выделение мышью — автоматическое копирование\n" +
                       "• Клик колёсиком — вставка текста\n" +
                       $"• {settings.FolderModifierKey} + СКМ — создать папку в Проводнике\n" +
                       $"• {settings.TextFileModifierKey} + СКМ — создать .txt файл в Проводнике\n" +
                       $"• {settings.PlainPasteModifierKey} + СКМ — вставить без форматирования",
                Location = new Point(20, 85),
                Size = new Size(370, 115)
            };

            // Кликабельная ссылка на GitHub
            var lblAuthor = new Label
            {
                Text = "Автор (MakarSPB):",
                Location = new Point(20, 208),
                AutoSize = true
            };

            var linkGitHub = new LinkLabel
            {
                Text = "github.com/makarspb",
                Location = new Point(135, 208),
                AutoSize = true
            };
            linkGitHub.LinkClicked += (s, e) =>
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://github.com",
                    UseShellExecute = true
                });
            };

            // Кнопка ОК
            var btnOk = new Button
            {
                Text = "ОК",
                Location = new Point(310, 232),
                Width = 80,
                Height = 28
            };
            btnOk.Click += (s, e) => Close();

            Controls.AddRange(new Control[]
            {
                picIcon, lblTitle, lblSubtitle,
                lblDesc, lblAuthor, linkGitHub, btnOk
            });
        }
    }
}
