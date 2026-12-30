using System;
using System.Threading;
using System.Windows.Forms;

namespace LinuxClipboard
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            using Mutex mutex = new Mutex(true, "LinuxClipboardSingleInstanceMutex", out bool createdNew);
            if (!createdNew) return;

            try
            {
                ApplicationConfiguration.Initialize();
                Application.Run(new TrayApplicationContext());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка запуска: {ex.Message}", "LLC", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
