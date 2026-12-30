using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LinuxClipboard
{
    public class SettingsForm : Form
    {
        private AppSettings _settings;
        public event Action? SettingsSaved;

        private CheckBox chkAutoCopy;
        private NumericUpDown numThreshold;
        private CheckBox chkMiddlePaste;

        private CheckBox chkCreateFolder;
        private ComboBox cmbFolderKey;

        private CheckBox chkCreateTxt;
        private ComboBox cmbTxtKey;

        private CheckBox chkPlainPaste;
        private ComboBox cmbPlainKey;

        private TextBox txtExclusions;
        private CheckBox chkAutoStart;

        private const string RegistryRunPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRegistryName = "LinuxClipboard";

        public SettingsForm(AppSettings settings)
        {
            _settings = settings;

            Text = "Настройки — LinuxClipboard";
            Size = new Size(460, 490);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Icon = IconGenerator.CreateTrayIcon(true);

            // 1. Автокопирование
            chkAutoCopy = new CheckBox
            {
                Text = "Копировать текст автоматически при выделении мышью",
                Location = new Point(20, 15),
                AutoSize = true,
                Checked = _settings.AutoCopyOnSelect
            };

            var lblThreshold = new Label
            {
                Text = "Минимальный сдвиг мыши для копирования (пикс.):",
                Location = new Point(40, 42),
                AutoSize = true
            };

            numThreshold = new NumericUpDown
            {
                Location = new Point(355, 40),
                Width = 60,
                Minimum = 1,
                Maximum = 50,
                Value = Math.Clamp(_settings.DragThresholdPixels, 1, 50)
            };

            // 2. Вставка колёсиком
            chkMiddlePaste = new CheckBox
            {
                Text = "Вставлять текст по нажатию на колёсико мыши (СКМ)",
                Location = new Point(20, 75),
                AutoSize = true,
                Checked = _settings.PasteOnMiddleClick
            };

            // 3. Спецфункции (Клавиша + СКМ)
            var grpActions = new GroupBox
            {
                Text = "Спецдействия (зажать клавишу + клик колёсиком)",
                Location = new Point(20, 110),
                Size = new Size(400, 125)
            };

            chkCreateFolder = new CheckBox
            {
                Text = "Создать папку из буфера:",
                Location = new Point(15, 25),
                AutoSize = true,
                Checked = _settings.EnableCreateFolder
            };
            cmbFolderKey = CreateKeyComboBox(new Point(290, 22), _settings.FolderModifierKey);

            chkCreateTxt = new CheckBox
            {
                Text = "Создать .txt файл из буфера:",
                Location = new Point(15, 57),
                AutoSize = true,
                Checked = _settings.EnableCreateTextFile
            };
            cmbTxtKey = CreateKeyComboBox(new Point(290, 54), _settings.TextFileModifierKey);

            chkPlainPaste = new CheckBox
            {
                Text = "Вставить без форматирования:",
                Location = new Point(15, 89),
                AutoSize = true,
                Checked = _settings.EnablePlainPaste
            };
            cmbPlainKey = CreateKeyComboBox(new Point(290, 86), _settings.PlainPasteModifierKey);

            grpActions.Controls.AddRange(new Control[]
            {
                chkCreateFolder, cmbFolderKey,
                chkCreateTxt, cmbTxtKey,
                chkPlainPaste, cmbPlainKey
            });
            // 4. Чёрный список программ
            var lblExclusions = new Label
            {
                Text = "Чёрный список программ (по одному имени процесса на строку):",
                Location = new Point(20, 248),
                AutoSize = true
            };

            txtExclusions = new TextBox
            {
                Location = new Point(20, 270),
                Size = new Size(400, 90),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Text = string.Join(Environment.NewLine, _settings.ExcludedProcesses)
            };

            // 5. Автозапуск
            chkAutoStart = new CheckBox
            {
                Text = "Запускать LinuxClipboard вместе с Windows",
                Location = new Point(20, 372),
                AutoSize = true,
                Checked = IsAutoStartEnabled()
            };

            // Кнопки Сохранить / Отмена
            var btnSave = new Button
            {
                Text = "Сохранить",
                Location = new Point(240, 410),
                Width = 90,
                Height = 30
            };
            btnSave.Click += SaveAndClose;

            var btnCancel = new Button
            {
                Text = "Отмена",
                Location = new Point(340, 410),
                Width = 80,
                Height = 30
            };
            btnCancel.Click += (s, e) => Close();

            Controls.AddRange(new Control[]
            {
                chkAutoCopy, lblThreshold, numThreshold,
                chkMiddlePaste,
                grpActions,
                lblExclusions, txtExclusions,
                chkAutoStart,
                btnSave, btnCancel
            });
        }

        private ComboBox CreateKeyComboBox(Point location, Keys selectedKey)
        {
            var cmb = new ComboBox
            {
                Location = location,
                Width = 95,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            for (Keys k = Keys.A; k <= Keys.Z; k++) cmb.Items.Add(k);
            for (Keys k = Keys.F1; k <= Keys.F12; k++) cmb.Items.Add(k);
            cmb.SelectedItem = selectedKey;
            return cmb;
        }

        private void SaveAndClose(object? sender, EventArgs e)
        {
            _settings.AutoCopyOnSelect = chkAutoCopy.Checked;
            _settings.DragThresholdPixels = (int)numThreshold.Value;
            _settings.PasteOnMiddleClick = chkMiddlePaste.Checked;

            _settings.EnableCreateFolder = chkCreateFolder.Checked;
            if (cmbFolderKey.SelectedItem is Keys folderKey) _settings.FolderModifierKey = folderKey;

            _settings.EnableCreateTextFile = chkCreateTxt.Checked;
            if (cmbTxtKey.SelectedItem is Keys txtKey) _settings.TextFileModifierKey = txtKey;

            _settings.EnablePlainPaste = chkPlainPaste.Checked;
            if (cmbPlainKey.SelectedItem is Keys plainKey) _settings.PlainPasteModifierKey = plainKey;

            // Разбираем чёрный список построчно
            _settings.ExcludedProcesses = txtExclusions.Text
                .Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            _settings.Save();
            SetAutoStart(chkAutoStart.Checked);

            SettingsSaved?.Invoke();
            Close();
        }

        private bool IsAutoStartEnabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryRunPath, false);
            return key?.GetValue(AppRegistryName) != null;
        }

        private void SetAutoStart(bool enable)
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryRunPath, true);
            if (key == null) return;

            if (enable)
            {
                string exePath = Environment.ProcessPath ?? Application.ExecutablePath;
                key.SetValue(AppRegistryName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(AppRegistryName, false);
            }
        }
    }
}
