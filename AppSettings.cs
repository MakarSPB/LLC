using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace LinuxClipboard
{
    public class AppSettings
    {
        public bool IsEnabled { get; set; } = true;
        public bool AutoCopyOnSelect { get; set; } = true;
        public int DragThresholdPixels { get; set; } = 5;
        public bool PasteOnMiddleClick { get; set; } = true;

        // 1. Создание папки
        public bool EnableCreateFolder { get; set; } = true;
        public Keys FolderModifierKey { get; set; } = Keys.N;

        // 2. Создание .txt файла
        public bool EnableCreateTextFile { get; set; } = true;
        public Keys TextFileModifierKey { get; set; } = Keys.T;

        // 3. Вставка без форматирования
        public bool EnablePlainPaste { get; set; } = true;
        public Keys PlainPasteModifierKey { get; set; } = Keys.F;

        // 4. Чёрный список процессов (без .exe или с ним — обработаем оба варианта)
        public List<string> ExcludedProcesses { get; set; } = new List<string>
        {
            "blender",
            "photoshop",
            "cs2",
            "dota2"
        };

        private static string SettingsPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LinuxClipboard",
            "settings.json"
        );

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch { }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                string? dir = Path.GetDirectoryName(SettingsPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsPath, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить настройки: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public bool IsProcessExcluded(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName)) return false;
            string cleanName = processName.Replace(".exe", "", StringComparison.OrdinalIgnoreCase).Trim();
            return ExcludedProcesses.Any(p =>
                p.Replace(".exe", "", StringComparison.OrdinalIgnoreCase).Trim()
                 .Equals(cleanName, StringComparison.OrdinalIgnoreCase));
        }
    }
}
