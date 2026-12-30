using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace LinuxClipboard
{
    public class TrayApplicationContext : ApplicationContext
    {
        private NotifyIcon trayIcon;
        private ToolStripMenuItem toggleItem = null!;
        private AppSettings settings;
        private SettingsForm? settingsForm;

        private Point startPoint;
        private bool isDragging = false;

        private LowLevelMouseProc _proc;
        private IntPtr _hookID = IntPtr.Zero;

        public TrayApplicationContext()
        {
            settings = AppSettings.Load();

            trayIcon = new NotifyIcon()
            {
                Icon = IconGenerator.CreateTrayIcon(settings.IsEnabled),
                Text = GetTrayTooltip(),
                Visible = true,
                ContextMenuStrip = CreateContextMenu()
            };

            trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    var mi = typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);
                    mi?.Invoke(trayIcon, null);
                }
            };

            _proc = HookCallback;
            _hookID = SetHook(_proc);
        }

        private string GetTrayTooltip() => settings.IsEnabled ? "LLC — Linux-Like Clipboard (Активен)" : "LLC — Linux-Like Clipboard (Пауза)";

        private ContextMenuStrip CreateContextMenu()
        {
            var menu = new ContextMenuStrip();

            toggleItem = new ToolStripMenuItem("Включено") { Checked = settings.IsEnabled };
            toggleItem.Click += (s, e) =>
            {
                settings.IsEnabled = !settings.IsEnabled;
                toggleItem.Checked = settings.IsEnabled;
                trayIcon.Text = GetTrayTooltip();
                trayIcon.Icon = IconGenerator.CreateTrayIcon(settings.IsEnabled);
                settings.Save();
            };

            var settingsItem = new ToolStripMenuItem("Настройки...");
            settingsItem.Font = new Font(settingsItem.Font, FontStyle.Bold);
            settingsItem.Click += (s, e) => OpenSettings();

            var aboutItem = new ToolStripMenuItem("О программе");
            aboutItem.Click += (s, e) => ShowAbout();

            var exitItem = new ToolStripMenuItem("Закрыть программу");
            exitItem.Click += (s, e) =>
            {
                UnhookWindowsHookEx(_hookID);
                trayIcon.Visible = false;
                Application.Exit();
            };

            menu.Items.Add(toggleItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(settingsItem);
            menu.Items.Add(aboutItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            return menu;
        }

        private void OpenSettings()
        {
            if (settingsForm != null && !settingsForm.IsDisposed)
            {
                settingsForm.Activate();
                return;
            }

            settingsForm = new SettingsForm(settings);
            settingsForm.SettingsSaved += () =>
            {
                toggleItem.Checked = settings.IsEnabled;
                trayIcon.Text = GetTrayTooltip();
                trayIcon.Icon = IconGenerator.CreateTrayIcon(settings.IsEnabled);
            };
            settingsForm.Show();
        }

        private void ShowAbout()
        {
            using var aboutForm = new AboutForm(settings);
            aboutForm.ShowDialog();
        }

        private bool IsForegroundProcessExcluded()
        {
            try
            {
                IntPtr hwnd = GetForegroundWindow();
                if (hwnd == IntPtr.Zero) return false;

                GetWindowThreadProcessId(hwnd, out uint processId);
                if (processId == 0) return false;

                using Process proc = Process.GetProcessById((int)processId);
                return settings.IsProcessExcluded(proc.ProcessName);
            }
            catch
            {
                return false;
            }
        }

        private IntPtr SetHook(LowLevelMouseProc proc)
        {
            using Process curProcess = Process.GetCurrentProcess();
            using ProcessModule curModule = curProcess.MainModule!;
            return SetWindowsHookEx(WH_MOUSE_LL, proc, GetModuleHandle(curModule.ModuleName), 0);
        }

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && settings.IsEnabled)
            {
                // Проверяем чёрный список только при начале выделения или клике колёсиком
                if (wParam == (IntPtr)WM_LBUTTONDOWN || wParam == (IntPtr)WM_MBUTTONDOWN)
                {
                    if (IsForegroundProcessExcluded())
                    {
                        isDragging = false;
                        return CallNextHookEx(_hookID, nCode, wParam, lParam);
                    }
                }

                MSLLHOOKSTRUCT hookStruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

                // 1. Выделение -> Копирование
                if (settings.AutoCopyOnSelect)
                {
                    if (wParam == (IntPtr)WM_LBUTTONDOWN)
                    {
                        startPoint = new Point(hookStruct.pt.x, hookStruct.pt.y);
                        isDragging = true;
                    }
                    else if (wParam == (IntPtr)WM_LBUTTONUP && isDragging)
                    {
                        isDragging = false;
                        int dx = Math.Abs(hookStruct.pt.x - startPoint.X);
                        int dy = Math.Abs(hookStruct.pt.y - startPoint.Y);

                        if (dx > settings.DragThresholdPixels || dy > settings.DragThresholdPixels)
                        {
                            ThreadPool.QueueUserWorkItem(_ =>
                            {
                                Thread.Sleep(60);
                                SendCtrlKey(0x43); // 0x43 = клавиша 'C'
                            });
                        }
                    }
                }


                // 2. Клик колёсиком -> Спецфункции или Обычная вставка
                if (wParam == (IntPtr)WM_MBUTTONDOWN)
                {
                    bool isFolderKey = settings.EnableCreateFolder && IsKeyDown(settings.FolderModifierKey);
                    bool isTxtKey = settings.EnableCreateTextFile && IsKeyDown(settings.TextFileModifierKey);
                    bool isPlainKey = settings.EnablePlainPaste && IsKeyDown(settings.PlainPasteModifierKey);

                    if (isFolderKey)
                    {
                        SynchronizationContext.Current?.Post(_ => CreateFolderFromClipboard(), null);
                        return (IntPtr)1;
                    }
                    else if (isTxtKey)
                    {
                        SynchronizationContext.Current?.Post(_ => CreateTextFileFromClipboard(), null);
                        return (IntPtr)1;
                    }
                    else if (isPlainKey)
                    {
                        SynchronizationContext.Current?.Post(_ => PastePlainText(), null);
                        return (IntPtr)1;
                    }
                    else if (settings.PasteOnMiddleClick)
                    {
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            mouse_event(MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
                            Thread.Sleep(30);
                            SendKeys.SendWait("^v");
                        });
                        return (IntPtr)1;
                    }
                }
            }
            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        private bool IsKeyDown(Keys key) => (GetAsyncKeyState((int)key) & 0x8000) != 0;

        private void PastePlainText()
        {
            try
            {
                if (!Clipboard.ContainsText()) return;

                // Перезаписываем буфер обмена как чистый текст без HTML/RTF форматирования
                string plainText = Clipboard.GetText(TextDataFormat.UnicodeText);
                Clipboard.SetText(plainText, TextDataFormat.UnicodeText);

                ThreadPool.QueueUserWorkItem(_ =>
                {
                    mouse_event(MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
                    Thread.Sleep(30);
                    SendKeys.SendWait("^v");
                });
            }
            catch (Exception ex)
            {
                ShowNotification($"Ошибка вставки: {ex.Message}");
            }
        }

        private void CreateFolderFromClipboard()
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    ShowNotification("Буфер обмена не содержит текст.");
                    return;
                }

                string folderName = SanitizeFileName(Clipboard.GetText().Trim());
                if (string.IsNullOrWhiteSpace(folderName))
                {
                    ShowNotification("Имя папки пустое или некорректное.");
                    return;
                }

                string targetPath = GetActiveExplorerPath();
                if (string.IsNullOrEmpty(targetPath))
                {
                    ShowNotification("Откройте папку в Проводнике или перейдите на Рабочий стол.");
                    return;
                }

                string fullPath = Path.Combine(targetPath, folderName);
                if (!Directory.Exists(fullPath))
                {
                    Directory.CreateDirectory(fullPath);
                    ShowNotification($"Создана папка: {folderName}");
                }
                else
                {
                    ShowNotification($"Папка «{folderName}» уже существует.");
                }
            }
            catch (Exception ex)
            {
                ShowNotification($"Ошибка: {ex.Message}");
            }
        }

        private void CreateTextFileFromClipboard()
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    ShowNotification("Буфер обмена не содержит текст.");
                    return;
                }

                string content = Clipboard.GetText();
                if (string.IsNullOrWhiteSpace(content))
                {
                    ShowNotification("Буфер обмена пуст.");
                    return;
                }

                string targetPath = GetActiveExplorerPath();
                if (string.IsNullOrEmpty(targetPath))
                {
                    ShowNotification("Откройте папку в Проводнике или перейдите на Рабочий стол.");
                    return;
                }

                // Первая непустая строка становится именем файла (до 50 символов)
                string firstLine = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
                string fileName = SanitizeFileName(firstLine);
                if (fileName.Length > 50) fileName = fileName.Substring(0, 50).Trim();
                if (string.IsNullOrWhiteSpace(fileName)) fileName = "Заметка";

                string fullPath = Path.Combine(targetPath, fileName + ".txt");
                int counter = 1;
                while (File.Exists(fullPath))
                {
                    fullPath = Path.Combine(targetPath, $"{fileName} ({counter++}).txt");
                }

                File.WriteAllText(fullPath, content, Encoding.UTF8);
                ShowNotification($"Создан файл: {Path.GetFileName(fullPath)}");
            }
            catch (Exception ex)
            {
                ShowNotification($"Ошибка создания файла: {ex.Message}");
            }
        }

        private string SanitizeFileName(string name) => Regex.Replace(name, @"[\\/:*?""<>|]", "").Trim();

        private string GetActiveExplorerPath()
        {
            IntPtr hwnd = GetForegroundWindow();
            var className = new StringBuilder(256);
            GetClassName(hwnd, className, className.Capacity);
            string cls = className.ToString();

            if (cls == "Progman" || cls == "WorkerW")
                return Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

            if (cls == "CabinetWClass")
            {
                Type? shellType = Type.GetTypeFromProgID("Shell.Application");
                if (shellType != null)
                {
                    dynamic? shell = Activator.CreateInstance(shellType);
                    if (shell != null)
                    {
                        foreach (dynamic window in shell.Windows())
                        {
                            if ((IntPtr)window.HWND == hwnd)
                                return window.Document.Folder.Self.Path;
                        }
                    }
                }
            }
            return string.Empty;
        }

        private void ShowNotification(string message) =>
            trayIcon.ShowBalloonTip(2000, "LLC", message, ToolTipIcon.Info);

        // --- WinAPI Импорты ---
        private const int WH_MOUSE_LL = 14;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
        private static void SendCtrlKey(byte keyCode)
        {
            const byte VK_CONTROL = 0x11;
            const uint KEYEVENTF_KEYUP = 0x0002;

            keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
            keybd_event(keyCode, 0, 0, UIntPtr.Zero);
            Thread.Sleep(25);
            keybd_event(keyCode, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, int dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    }
}
