using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Total Solutions Suite v1.7.0")]
[assembly: AssemblyDescription("All-in-One Windows Administration, Remote Viewers Manager, and Shared Printer / SMB2 Network Utility.")]
[assembly: AssemblyCompany("System Utilities")]
[assembly: AssemblyProduct("TotalSolutions")]
[assembly: AssemblyVersion("1.7.0.0")]
[assembly: AssemblyFileVersion("1.7.0.0")]

namespace TotalSolutionsSuite
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            if (!IsAdministrator())
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = Application.ExecutablePath,
                        UseShellExecute = true,
                        Verb = "runas"
                    };
                    Process.Start(psi);
                    return;
                }
                catch { }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
            {
                MessageBox.Show("Unexpected UI error:\n" + e.Exception.Message, "Total Solutions Suite Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                Exception ex = e.ExceptionObject as Exception;
                if (ex != null)
                    MessageBox.Show("Fatal error:\n" + ex.Message, "Total Solutions Suite Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.Run(new MainForm());
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }
    }

    public sealed class ThemePalette
    {
        public string Name;
        public bool IsDark;
        public Color Bg;
        public Color Card;
        public Color CardSelected;
        public Color Input;
        public Color Border;
        public Color Text;
        public Color SubText;
        public Color Btn1;
        public Color Btn2;
        public Color Btn3;
        public Color Danger;
        public Color LogBg;
        public Color LogText;

        public static ThemePalette Get(int index)
        {
            if (index == 1)
            {
                return new ThemePalette
                {
                    Name = "Nord Frost Dark",
                    IsDark = true,
                    Bg = Color.FromArgb(53, 59, 69),
                    Card = Color.FromArgb(63, 71, 84),
                    CardSelected = Color.FromArgb(74, 86, 104),
                    Input = Color.FromArgb(44, 50, 59),
                    Border = Color.FromArgb(82, 92, 108),
                    Text = Color.FromArgb(236, 239, 244),
                    SubText = Color.FromArgb(182, 193, 209),
                    Btn1 = Color.FromArgb(94, 129, 172),
                    Btn2 = Color.FromArgb(107, 144, 128),
                    Btn3 = Color.FromArgb(139, 109, 138),
                    Danger = Color.FromArgb(191, 97, 106),
                    LogBg = Color.FromArgb(42, 47, 55),
                    LogText = Color.FromArgb(229, 233, 240)
                };
            }
            if (index == 2)
            {
                return new ThemePalette
                {
                    Name = "Soft Slate Mist",
                    IsDark = false,
                    Bg = Color.FromArgb(207, 216, 225),
                    Card = Color.FromArgb(238, 242, 246),
                    CardSelected = Color.FromArgb(220, 232, 242),
                    Input = Color.FromArgb(248, 250, 252),
                    Border = Color.FromArgb(159, 176, 194),
                    Text = Color.FromArgb(15, 23, 42),
                    SubText = Color.FromArgb(71, 85, 105),
                    Btn1 = Color.FromArgb(47, 94, 109),
                    Btn2 = Color.FromArgb(66, 107, 89),
                    Btn3 = Color.FromArgb(97, 79, 114),
                    Danger = Color.FromArgb(185, 62, 62),
                    LogBg = Color.FromArgb(46, 54, 66),
                    LogText = Color.FromArgb(232, 236, 242)
                };
            }
            return new ThemePalette
            {
                Name = "Warm Paper & Sage",
                IsDark = false,
                Bg = Color.FromArgb(239, 236, 230),
                Card = Color.FromArgb(248, 246, 242),
                CardSelected = Color.FromArgb(232, 238, 235),
                Input = Color.FromArgb(253, 252, 250),
                Border = Color.FromArgb(214, 209, 199),
                Text = Color.FromArgb(44, 42, 38),
                SubText = Color.FromArgb(107, 102, 94),
                Btn1 = Color.FromArgb(74, 107, 98),
                Btn2 = Color.FromArgb(92, 111, 130),
                Btn3 = Color.FromArgb(156, 107, 59),
                Danger = Color.FromArgb(180, 68, 60),
                LogBg = Color.FromArgb(52, 56, 61),
                LogText = Color.FromArgb(232, 236, 239)
            };
        }
    }

    public interface ISuiteHost
    {
        bool IsBusy { get; set; }
        ThemePalette CurrentTheme { get; }
        void SetStatus(string text);
        void SetProgress(int value, bool marquee);
        void AppendLog(string text, Color color);
        void BeginRunLog();
        void FinishRunLog(string operationTag);
        Task<int> RunProcessAsync(string fileName, string arguments, bool silent = false, int timeoutMs = 300000);
        Task<string> RunProcessCaptureAsync(string fileName, string arguments, int timeoutMs = 30000);
        void SetRegDword(RegistryKey root, string subKeyPath, string name, int value);
    }

    public static class CryptoHelper
    {
        public static string ComputeVncDesHex(string password)
        {
            byte[] key = new byte[] { 0xE8, 0x4A, 0xD6, 0x60, 0xC4, 0x72, 0x1A, 0xE0 };
            byte[] padded = new byte[8];
            byte[] raw = Encoding.ASCII.GetBytes(password ?? "");
            Array.Copy(raw, padded, Math.Min(8, raw.Length));

            using (DESCryptoServiceProvider des = new DESCryptoServiceProvider())
            {
                des.Mode = CipherMode.ECB;
                des.Padding = PaddingMode.None;
                des.Key = key;
                using (ICryptoTransform enc = des.CreateEncryptor())
                {
                    byte[] encrypted = enc.TransformFinalBlock(padded, 0, 8);
                    StringBuilder hex = new StringBuilder(16);
                    foreach (byte b in encrypted)
                        hex.Append(b.ToString("X2"));
                    return hex.ToString();
                }
            }
        }
    }
}
