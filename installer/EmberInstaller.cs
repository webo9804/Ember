using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Ember")]
[assembly: AssemblyDescription("Open-source Discord Phoenix plugin and appearance installer (EUPL-1.2)")]
[assembly: AssemblyCompany("BoBo")]
[assembly: AssemblyProduct("Ember for Discord Phoenix")]
[assembly: AssemblyCopyright("Copyright (c) 2026 BoBo")]
[assembly: AssemblyVersion("2.4.0.0")]
[assembly: AssemblyFileVersion("2.4.0.0")]
[assembly: AssemblyInformationalVersion("2.4.0")]
[assembly: ComVisible(false)]

namespace EmberInstaller
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);

        [STAThread]
        private static int Main(string[] args)
        {
            ServicePointManager.SecurityProtocol =
                (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)12288; // TLS 1.3 where OS/.NET supports it
            }
            catch { }
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.DefaultConnectionLimit = 16;
            ServicePointManager.UseNagleAlgorithm = false;

            if (args != null && args.Length > 0 &&
                string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                try { AttachConsole(-1); } catch { }
                return SelfTest.Run();
            }

            if (args != null && args.Length > 0 &&
                string.Equals(args[0], "--install-cli", StringComparison.OrdinalIgnoreCase))
            {
                try { AttachConsole(-1); } catch { }
                try
                {
                    var installs = CoreEngine.DetectInstalls();
                    if (installs.Count == 0)
                    {
                        Console.Error.WriteLine("No Discord Phoenix installation found.");
                        return 2;
                    }
                    var target = installs[0];
                    bool repair = false;
                    bool withTheme = true;
                    bool keepSignature = true;
                    UiLang cliLang = UiLang.ZhTW;
                    for (int i = 1; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], "--repair", StringComparison.OrdinalIgnoreCase))
                        {
                            repair = true;
                        }
                        else if (string.Equals(args[i], "--with-theme", StringComparison.OrdinalIgnoreCase))
                        {
                            withTheme = true;
                        }
                        else if (string.Equals(args[i], "--no-theme", StringComparison.OrdinalIgnoreCase))
                        {
                            withTheme = false;
                        }
                        else if (string.Equals(args[i], "--with-auto-guard", StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(args[i], "--launcher-mode", StringComparison.OrdinalIgnoreCase))
                        {
                            keepSignature = true;
                        }
                        else if (string.Equals(args[i], "--patch-mode", StringComparison.OrdinalIgnoreCase))
                        {
                            keepSignature = false;
                        }
                        else if (string.Equals(args[i], "--en", StringComparison.OrdinalIgnoreCase))
                        {
                            cliLang = UiLang.En;
                        }
                        else if (string.Equals(args[i], "--zh", StringComparison.OrdinalIgnoreCase))
                        {
                            cliLang = UiLang.ZhTW;
                        }
                    }
                    if (CoreEngine.IsDiscordRunning(target))
                    {
                        Console.WriteLine("Closing running Discord...");
                        CoreEngine.CloseDiscordProcesses(target);
                    }
                    CoreEngine.Install(target, ThemeImportChoice.Empty(), withTheme, repair, cliLang, delegate(int pct, string msg)
                    {
                        Console.WriteLine("[{0}%] {1}", pct, msg);
                    }, keepSignature);
                    Console.WriteLine("INSTALL_CLI_OK APP=" + target.AppDir + " MODE=" + (keepSignature ? "launcher" : "patch") + " PATCHED=" + PePatcher.IsPatched(target.ExePath));
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("INSTALL_CLI_FAIL: " + ex);
                    return 1;
                }
            }

            if (args != null && args.Length > 0 &&
                string.Equals(args[0], "--uninstall-cli", StringComparison.OrdinalIgnoreCase))
            {
                try { AttachConsole(-1); } catch { }
                try
                {
                    UiLang cliLang = UiLang.ZhTW;
                    for (int i = 1; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], "--en", StringComparison.OrdinalIgnoreCase)) cliLang = UiLang.En;
                        else if (string.Equals(args[i], "--zh", StringComparison.OrdinalIgnoreCase)) cliLang = UiLang.ZhTW;
                    }
                    var installs = CoreEngine.DetectInstalls();
                    if (installs.Count == 0)
                    {
                        if (CoreEngine.HasAnyRemnant(null))
                        {
                            CoreEngine.Uninstall(null, cliLang, delegate(int pct, string msg)
                            {
                                Console.WriteLine("[{0}%] {1}", pct, msg);
                            });
                            Console.WriteLine("UNINSTALL_CLI_OK PATCHED=False REMNANTS_CLEANED=True");
                            return 0;
                        }
                        Console.Error.WriteLine("No Discord Phoenix installation found.");
                        return 2;
                    }
                    var target = installs[0];
                    if (CoreEngine.IsDiscordRunning(target))
                    {
                        CoreEngine.CloseDiscordProcesses(target);
                    }
                    CoreEngine.Uninstall(target, cliLang, delegate(int pct, string msg)
                    {
                        Console.WriteLine("[{0}%] {1}", pct, msg);
                    });
                    Console.WriteLine("UNINSTALL_CLI_OK PATCHED=" + PePatcher.IsPatched(target.ExePath) + " REMNANT=" + CoreEngine.HasAnyRemnant(target));
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("UNINSTALL_CLI_FAIL: " + ex);
                    return 1;
                }
            }

            bool isLauncherSelf = false;
            try
            {
                string selfFile = Path.GetFileName(Assembly.GetExecutingAssembly().Location ?? "");
                isLauncherSelf = string.Equals(selfFile, "EmberLauncher.exe", StringComparison.OrdinalIgnoreCase);
            }
            catch { }

            if ((args != null && args.Length > 0 &&
                 (string.Equals(args[0], "--launch-discord", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(args[0], "--wait-pid", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(args[0], "--no-runtime", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(args[0], "--gate-only", StringComparison.OrdinalIgnoreCase))) ||
                (isLauncherSelf &&
                 (args == null || args.Length == 0 ||
                  string.Equals(args[0], "--", StringComparison.Ordinal) ||
                  !args[0].StartsWith("--", StringComparison.Ordinal))))
            {
                string savedPath = null;
                int waitPid = 0;
                bool minimized = false;
                bool noRuntime = false;
                bool noLaunch = false;
                var forwarded = new List<string>();
                bool passthrough = false;
                for (int i = 0; args != null && i < args.Length; i++)
                {
                    string a = args[i];
                    if (passthrough)
                    {
                        forwarded.Add(a);
                        continue;
                    }
                    if (string.Equals(a, "--", StringComparison.Ordinal))
                    {
                        passthrough = true;
                    }
                    else if (string.Equals(a, "--launch-discord", StringComparison.OrdinalIgnoreCase))
                    {
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                        {
                            savedPath = args[++i];
                        }
                    }
                    else if (string.Equals(a, "--wait-pid", StringComparison.OrdinalIgnoreCase))
                    {
                        if (i + 1 < args.Length) int.TryParse(args[++i], out waitPid);
                    }
                    else if (string.Equals(a, "--no-runtime", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(a, "--gate-only", StringComparison.OrdinalIgnoreCase))
                    {
                        noRuntime = true;
                    }
                    else if (string.Equals(a, "--start-minimized", StringComparison.OrdinalIgnoreCase))
                    {
                        minimized = true;
                    }
                    else if (string.Equals(a, "--no-launch-test", StringComparison.OrdinalIgnoreCase))
                    {
                        noLaunch = true;
                    }
                    else
                    {
                        forwarded.Add(a);
                    }
                }
                return CoreEngine.RunAutoLaunch(savedPath, minimized, noLaunch, waitPid, noRuntime, forwarded.ToArray());
            }

            if (args != null && args.Length > 0 &&
                string.Equals(args[0], "--sync-on-boot", StringComparison.OrdinalIgnoreCase))
            {
                string savedPath = (args.Length > 1 && !args[1].StartsWith("--", StringComparison.Ordinal)) ? args[1] : null;
                bool noLaunch = false;
                for (int i = 1; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--no-launch-test", StringComparison.OrdinalIgnoreCase)) noLaunch = true;
                }
                return CoreEngine.RunBootSync(savedPath, noLaunch);
            }

            if (args != null && args.Length > 0 &&
                string.Equals(args[0], "--diagnose-cli", StringComparison.OrdinalIgnoreCase))
            {
                try { AttachConsole(-1); } catch { }
                var installs = CoreEngine.DetectInstalls();
                var target = installs.Count > 0 ? installs[0] : null;
                bool hasFixable;
                Console.WriteLine(CoreEngine.BuildDiagnosticsReport(target, UiLang.ZhTW, out hasFixable));
                Console.WriteLine("DIAG_HAS_FIXABLE=" + hasFixable);
                return 0;
            }

            if (args != null && args.Length > 0 &&
                string.Equals(args[0], "--optimize-cli", StringComparison.OrdinalIgnoreCase))
            {
                try { AttachConsole(-1); } catch { }
                try
                {
                    var installs = CoreEngine.DetectInstalls();
                    if (installs.Count == 0)
                    {
                        Console.Error.WriteLine("No Discord Phoenix installation found.");
                        return 2;
                    }
                    bool dryRun = false;
                    for (int i = 1; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], "--dry-run", StringComparison.OrdinalIgnoreCase)) dryRun = true;
                    }
                    string summary = CoreEngine.OptimizeDiscordPerformance(installs[0], UiLang.ZhTW, dryRun, delegate(int pct, string msg)
                    {
                        Console.WriteLine("[{0}%] {1}", pct, msg);
                    });
                    Console.WriteLine(summary);
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("OPTIMIZE_CLI_FAIL: " + ex);
                    return 1;
                }
            }

            if (args != null && args.Length > 1 &&
                string.Equals(args[0], "--render-preview", StringComparison.OrdinalIgnoreCase))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                return SelfTest.RenderPreview(args[1]);
            }

            // 單實例保護：避免開拓者不小心連點開啟兩個 Ember 視窗同時修改 Discord.exe 喔
            bool createdNew;
            using (var uiMutex = new Mutex(true, "Local\\EmberInstallerUi", out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        IntPtr existing = FindWindow(null, "Ember");
                        if (existing != IntPtr.Zero)
                        {
                            ShowWindow(existing, 9); // SW_RESTORE
                            SetForegroundWindow(existing);
                        }
                    }
                    catch { }
                    return 0;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // 直接進入主視窗，不再多跳一層語言選擇視窗，操作更直覺喔
                Application.Run(new InstallerForm(UiLang.ZhTW));
                return 0;
            }
        }
    }

    internal enum UiLang
    {
        ZhTW,
        En
    }

    internal enum ThemeImportKind
    {
        None,
        ImageFile,
        ThemeCssFile
    }

    internal sealed class ThemeImportChoice
    {
        public ThemeImportKind Kind;
        public string FilePath;
        public string AccentHex;
        public int DimPercent;
        public int PanelPercent;

        public static ThemeImportChoice Empty()
        {
            return new ThemeImportChoice
            {
                Kind = ThemeImportKind.None,
                FilePath = null,
                AccentHex = "#f97316",
                DimPercent = 48,
                PanelPercent = 38
            };
        }
    }

    internal sealed class DiscordInstall
    {
        public string AppDir;       // Folder holding Discord.exe + discord_media.exe
        public string SavedPath;    // Channel root (e.g. Local\Discord) or AppDir
        public string SunbirdHome;  // Exact <data_dir>\sunbird path
        public string ExePath;
        public string IconPath;
        public string Version;
        public string DisplayName;

        public override string ToString()
        {
            return DisplayName;
        }
    }

    internal sealed class PresetPlugin
    {
        public string name { get; set; }
        public string source { get; set; }
        public string zh { get; set; }
        public string en { get; set; }
    }

    internal sealed class JsPluginEntry
    {
        public string file { get; set; }
        public string zh { get; set; }
        public string en { get; set; }
    }

    internal sealed class PluginPreset
    {
        public int schema { get; set; }
        public List<PresetPlugin> wasmPlugins { get; set; }
        public List<JsPluginEntry> jsPlugins { get; set; }
    }

    internal static class Crc32
    {
        private static readonly uint[] Table = BuildTable();

        private static uint[] BuildTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                {
                    c = ((c & 1) != 0) ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
                }
                table[i] = c;
            }
            return table;
        }

        public static uint Compute(byte[] bytes)
        {
            return Compute(bytes, 0, bytes.Length);
        }

        public static uint ComputeFile(string path)
        {
            uint crc = 0xFFFFFFFFu;
            byte[] buf = new byte[65536];
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536))
            {
                int read;
                while ((read = fs.Read(buf, 0, buf.Length)) > 0)
                {
                    for (int i = 0; i < read; i++)
                    {
                        crc = Table[(crc ^ buf[i]) & 0xFFu] ^ (crc >> 8);
                    }
                }
            }
            return crc ^ 0xFFFFFFFFu;
        }

        public static uint Compute(byte[] bytes, int offset, int length)
        {
            uint crc = 0xFFFFFFFFu;
            int end = offset + length;
            for (int i = offset; i < end; i++)
            {
                crc = Table[(crc ^ bytes[i]) & 0xFF] ^ (crc >> 8);
            }
            return crc ^ 0xFFFFFFFFu;
        }
    }

    internal static class PePatcher
    {
        public const string SectionName = ".sbimp";
        public const string BackupSuffix = ".phxcord.bak";
        private static readonly byte[] BackupMagic = Encoding.ASCII.GetBytes("PHXBAK01");
        private const string DllName = "phoenix.dll";
        private const string SymbolName = "DllMain";

        private sealed class PeSection
        {
            public string Name;
            public uint VirtualSize;
            public uint VirtualAddress;
            public uint RawSize;
            public uint RawPtr;
        }

        private static uint AlignUp(uint value, uint align)
        {
            if (align <= 1) return value;
            return (value + align - 1u) & ~(align - 1u);
        }

        private static long AlignUpLong(long value, uint align)
        {
            if (align <= 1) return value;
            long a = align;
            return (value + a - 1L) & ~(a - 1L);
        }

        private static long RvaToFileOffset(List<PeSection> secs, uint rva)
        {
            for (int i = 0; i < secs.Count; i++)
            {
                var s = secs[i];
                uint span = Math.Max(s.VirtualSize, s.RawSize);
                if (rva >= s.VirtualAddress && rva < s.VirtualAddress + span)
                {
                    return (long)s.RawPtr + (long)(rva - s.VirtualAddress);
                }
            }
            throw new InvalidDataException("RVA outside PE sections: 0x" + rva.ToString("x"));
        }

        private static byte[] ReadExact(Stream s, int count)
        {
            byte[] buf = new byte[count];
            int done = 0;
            while (done < count)
            {
                int n = s.Read(buf, done, count - done);
                if (n <= 0) throw new EndOfStreamException("Unexpected end of PE file.");
                done += n;
            }
            return buf;
        }

        private static string ReadSectionName(byte[] hdr, int off)
        {
            int len = 0;
            while (len < 8 && hdr[off + len] != 0) len++;
            return Encoding.ASCII.GetString(hdr, off, len);
        }

        private static FileStream OpenForPatch(string path)
        {
            Exception last = null;
            for (int attempt = 0; attempt < 15; attempt++)
            {
                try
                {
                    // 若目標檔案被標成唯讀，先溫柔解除唯讀屬性再寫入喔
                    try
                    {
                        FileAttributes attrs = File.GetAttributes(path);
                        if ((attrs & FileAttributes.ReadOnly) != 0)
                        {
                            File.SetAttributes(path, attrs & ~FileAttributes.ReadOnly);
                        }
                    }
                    catch { }
                    return new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException ex)
                {
                    last = ex;
                    Thread.Sleep(200);
                }
                catch (UnauthorizedAccessException ex)
                {
                    last = ex;
                    Thread.Sleep(200);
                }
            }
            throw new IOException("Discord.exe is currently locked. Please close Discord completely and try again.", last);
        }

        public static string GetBackupPath(string exePath)
        {
            return exePath + BackupSuffix;
        }

        public static bool IsPatched(string exePath)
        {
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return false;
            try
            {
                using (var fs = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length < 0x200) return false;
                    byte[] probe = ReadExact(fs, (int)Math.Min(fs.Length, 0x2000L));
                    if (probe[0] != (byte)'M' || probe[1] != (byte)'Z') return false;
                    int peOff = BitConverter.ToInt32(probe, 0x3C);
                    if (peOff <= 0 || peOff + 24 > probe.Length) return false;
                    if (probe[peOff] != (byte)'P' || probe[peOff + 1] != (byte)'E' ||
                        probe[peOff + 2] != 0 || probe[peOff + 3] != 0) return false;
                    ushort numSec = BitConverter.ToUInt16(probe, peOff + 6);
                    ushort optSz = BitConverter.ToUInt16(probe, peOff + 20);
                    int secOff = peOff + 24 + optSz;
                    if (secOff + numSec * 40 > probe.Length) return false;
                    for (int i = 0; i < numSec; i++)
                    {
                        if (string.Equals(ReadSectionName(probe, secOff + i * 40), SectionName, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static string ValidateTarget(string exePath)
        {
            using (var fs = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                byte[] probe = ReadExact(fs, (int)Math.Min(fs.Length, 0x2000L));
                if (probe[0] != (byte)'M' || probe[1] != (byte)'Z') throw new InvalidDataException("Not MZ");
                int peOff = BitConverter.ToInt32(probe, 0x3C);
                if (probe[peOff] != (byte)'P' || probe[peOff + 1] != (byte)'E') throw new InvalidDataException("Not PE");
                ushort machine = BitConverter.ToUInt16(probe, peOff + 4);
                ushort numSec = BitConverter.ToUInt16(probe, peOff + 6);
                ushort optSz = BitConverter.ToUInt16(probe, peOff + 20);
                int optOff = peOff + 24;
                ushort magic = BitConverter.ToUInt16(probe, optOff);
                if (machine != 0x8664 || magic != 0x020B) throw new InvalidDataException("Not PE32+ x64");
                uint sizeOfHeaders = BitConverter.ToUInt32(probe, optOff + 60);
                int secOff = optOff + optSz;
                bool already = false;
                var secs = new List<PeSection>();
                for (int i = 0; i < numSec; i++)
                {
                    int o = secOff + i * 40;
                    string n = ReadSectionName(probe, o);
                    if (n == SectionName) already = true;
                    secs.Add(new PeSection
                    {
                        Name = n,
                        VirtualSize = BitConverter.ToUInt32(probe, o + 8),
                        VirtualAddress = BitConverter.ToUInt32(probe, o + 12),
                        RawSize = BitConverter.ToUInt32(probe, o + 16),
                        RawPtr = BitConverter.ToUInt32(probe, o + 20)
                    });
                }
                if (!already && (secOff + (numSec + 1) * 40 > sizeOfHeaders))
                {
                    throw new InvalidDataException("No PE header slack for new section");
                }
                uint impRva = BitConverter.ToUInt32(probe, optOff + 112 + 8);
                if (impRva == 0) throw new InvalidDataException("No import directory");
                RvaToFileOffset(secs, impRva);
                uint lcRva = BitConverter.ToUInt32(probe, optOff + 112 + 10 * 8);
                uint lcSz = BitConverter.ToUInt32(probe, optOff + 112 + 10 * 8 + 4);
                ushort depFlags = 0;
                if (lcRva != 0 && lcSz >= 0x50)
                {
                    fs.Seek(RvaToFileOffset(secs, lcRva) + 0x4E, SeekOrigin.Begin);
                    depFlags = BitConverter.ToUInt16(ReadExact(fs, 2), 0);
                }
                return string.Format("PE64 sections={0} patched={1} depFlags=0x{2:x}", numSec, already, depFlags);
            }
        }

        public static void Patch(string exePath)
        {
            if (IsPatched(exePath)) return;

            using (var fs = OpenForPatch(exePath))
            {
                long origFileLen = fs.Length;
                fs.Seek(0, SeekOrigin.Begin);
                byte[] initial = ReadExact(fs, (int)Math.Min(origFileLen, 0x2000L));
                if (initial[0] != (byte)'M' || initial[1] != (byte)'Z')
                {
                    throw new InvalidDataException("Target is not a valid Windows executable.");
                }
                int peOff = BitConverter.ToInt32(initial, 0x3C);
                if (peOff <= 0 || peOff + 24 > initial.Length ||
                    initial[peOff] != (byte)'P' || initial[peOff + 1] != (byte)'E' ||
                    initial[peOff + 2] != 0 || initial[peOff + 3] != 0)
                {
                    throw new InvalidDataException("Invalid PE header.");
                }

                ushort machine = BitConverter.ToUInt16(initial, peOff + 4);
                ushort numSec = BitConverter.ToUInt16(initial, peOff + 6);
                ushort optSz = BitConverter.ToUInt16(initial, peOff + 20);
                int optOff = peOff + 24;
                ushort magic = BitConverter.ToUInt16(initial, optOff);
                if (machine != 0x8664 || magic != 0x020B)
                {
                    throw new InvalidDataException("Only 64-bit Windows executables are supported.");
                }

                uint secAlign = BitConverter.ToUInt32(initial, optOff + 32);
                uint fileAlign = BitConverter.ToUInt32(initial, optOff + 36);
                uint sizeOfImage = BitConverter.ToUInt32(initial, optOff + 56);
                uint sizeOfHeaders = BitConverter.ToUInt32(initial, optOff + 60);
                int secTableOff = optOff + optSz;

                fs.Seek(0, SeekOrigin.Begin);
                byte[] origHdr = ReadExact(fs, (int)sizeOfHeaders);

                if (secTableOff + (numSec + 1) * 40 > origHdr.Length)
                {
                    throw new InvalidDataException("Not enough space in PE header for import table.");
                }
                for (int b = 0; b < 40; b++)
                {
                    if (origHdr[secTableOff + numSec * 40 + b] != 0)
                    {
                        throw new InvalidDataException("PE section header slack area is not empty.");
                    }
                }

                var secs = new List<PeSection>(numSec);
                long maxSecRawEnd = 0;
                uint maxSecVaEnd = 0;
                for (int i = 0; i < numSec; i++)
                {
                    int o = secTableOff + i * 40;
                    var s = new PeSection
                    {
                        Name = ReadSectionName(origHdr, o),
                        VirtualSize = BitConverter.ToUInt32(origHdr, o + 8),
                        VirtualAddress = BitConverter.ToUInt32(origHdr, o + 12),
                        RawSize = BitConverter.ToUInt32(origHdr, o + 16),
                        RawPtr = BitConverter.ToUInt32(origHdr, o + 20)
                    };
                    if (string.Equals(s.Name, SectionName, StringComparison.Ordinal)) return;
                    secs.Add(s);
                    long rawEnd = (long)s.RawPtr + s.RawSize;
                    if (rawEnd > maxSecRawEnd) maxSecRawEnd = rawEnd;
                    uint vaEnd = s.VirtualAddress + Math.Max(s.VirtualSize, s.RawSize);
                    if (vaEnd > maxSecVaEnd) maxSecVaEnd = vaEnd;
                }

                uint impRva = BitConverter.ToUInt32(origHdr, optOff + 112 + 1 * 8);
                uint secDirOff = BitConverter.ToUInt32(origHdr, optOff + 112 + 4 * 8);
                uint secDirSz = BitConverter.ToUInt32(origHdr, optOff + 112 + 4 * 8 + 4);
                uint lcRva = BitConverter.ToUInt32(origHdr, optOff + 112 + 10 * 8);
                uint lcSz = BitConverter.ToUInt32(origHdr, optOff + 112 + 10 * 8 + 4);

                if (impRva == 0)
                {
                    throw new InvalidDataException("Executable has no import table.");
                }

                // Read existing IMAGE_IMPORT_DESCRIPTOR array
                var existingDescs = new List<byte>();
                fs.Seek(RvaToFileOffset(secs, impRva), SeekOrigin.Begin);
                while (true)
                {
                    byte[] ent = ReadExact(fs, 20);
                    bool allZero = true;
                    for (int k = 0; k < 20; k++)
                    {
                        if (ent[k] != 0) { allZero = false; break; }
                    }
                    if (allZero) break;
                    existingDescs.AddRange(ent);
                    if (existingDescs.Count > 20 * 4096) throw new InvalidDataException("Import table too large.");
                }

                // Read DependentLoadFlags from LoadConfig if present
                long lcDepFileOff = 0;
                ushort origDepFlags = 0;
                if (lcRva != 0 && lcSz >= 0x50)
                {
                    long lcOff = RvaToFileOffset(secs, lcRva);
                    fs.Seek(lcOff, SeekOrigin.Begin);
                    uint structSize = BitConverter.ToUInt32(ReadExact(fs, 4), 0);
                    if (structSize >= 0x50)
                    {
                        lcDepFileOff = lcOff + 0x4E;
                        fs.Seek(lcDepFileOff, SeekOrigin.Begin);
                        origDepFlags = BitConverter.ToUInt16(ReadExact(fs, 2), 0);
                    }
                }

                // Decide where to place the new .sbimp section cleanly
                long newRawPtr;
                byte[] tailBytes = new byte[0];
                bool certAtEnd = (secDirOff != 0 &&
                                  (long)secDirOff == maxSecRawEnd &&
                                  (long)secDirOff + secDirSz == origFileLen);
                if (certAtEnd)
                {
                    newRawPtr = AlignUpLong(maxSecRawEnd, fileAlign);
                    if (origFileLen > newRawPtr)
                    {
                        fs.Seek(newRawPtr, SeekOrigin.Begin);
                        tailBytes = ReadExact(fs, (int)(origFileLen - newRawPtr));
                    }
                }
                else
                {
                    newRawPtr = AlignUpLong(origFileLen, fileAlign);
                }

                if (newRawPtr > uint.MaxValue)
                {
                    throw new InvalidDataException("Executable exceeds 4 GB PE raw offset limit.");
                }

                uint newVa = AlignUp(Math.Max(sizeOfImage, maxSecVaEnd), secAlign);
                uint descTotal = (uint)existingDescs.Count + 40u;
                uint iltOff = AlignUp(descTotal, 8u);
                uint iatOff = iltOff + 16u;
                uint hnOff = iatOff + 16u;

                byte[] symAscii = Encoding.ASCII.GetBytes(SymbolName);
                int hnLen = 2 + symAscii.Length + 1;
                if ((hnLen & 1) != 0) hnLen++;
                uint dllOff = hnOff + (uint)hnLen;
                byte[] dllAscii = Encoding.ASCII.GetBytes(DllName);
                uint secVsz = dllOff + (uint)dllAscii.Length + 1u;
                uint secRsz = AlignUp(secVsz, fileAlign);

                byte[] secBuf = new byte[secRsz];
                Buffer.BlockCopy(existingDescs.ToArray(), 0, secBuf, 0, existingDescs.Count);
                // Append new import descriptor for phoenix.dll
                int newDescOff = existingDescs.Count;
                Buffer.BlockCopy(BitConverter.GetBytes(newVa + iltOff), 0, secBuf, newDescOff + 0, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(newVa + dllOff), 0, secBuf, newDescOff + 12, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(newVa + iatOff), 0, secBuf, newDescOff + 16, 4);
                // ILT & IAT 64-bit thunks -> Hint/Name RVA
                ulong thunkVal = (ulong)(newVa + hnOff);
                Buffer.BlockCopy(BitConverter.GetBytes(thunkVal), 0, secBuf, (int)iltOff, 8);
                Buffer.BlockCopy(BitConverter.GetBytes(thunkVal), 0, secBuf, (int)iatOff, 8);
                // Hint (0) + SymbolName
                Buffer.BlockCopy(symAscii, 0, secBuf, (int)hnOff + 2, symAscii.Length);
                // DLL Name
                Buffer.BlockCopy(dllAscii, 0, secBuf, (int)dllOff, dllAscii.Length);

                // Write crash-safe bit-for-bit undo backup BEFORE modifying Discord.exe
                string bakPath = GetBackupPath(exePath);
                byte[] bakPayload;
                using (var ms = new MemoryStream())
                using (var bw = new BinaryWriter(ms))
                {
                    bw.Write(BackupMagic);
                    bw.Write(origFileLen);
                    bw.Write(origHdr.Length);
                    bw.Write(origHdr);
                    bw.Write(lcDepFileOff);
                    bw.Write(origDepFlags);
                    bw.Write(newRawPtr);
                    bw.Write(tailBytes.Length);
                    bw.Write(tailBytes);
                    bw.Flush();
                    byte[] body = ms.ToArray();
                    uint crc = Crc32.Compute(body);
                    bw.Write(crc);
                    bw.Flush();
                    bakPayload = ms.ToArray();
                }
                string bakTmp = bakPath + ".tmp";
                using (var bfs = new FileStream(bakTmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    bfs.Write(bakPayload, 0, bakPayload.Length);
                    bfs.Flush(true);
                }
                if (File.Exists(bakPath)) File.Delete(bakPath);
                File.Move(bakTmp, bakPath);

                // Build patched PE header
                byte[] patchedHdr = new byte[origHdr.Length];
                Buffer.BlockCopy(origHdr, 0, patchedHdr, 0, origHdr.Length);
                Buffer.BlockCopy(BitConverter.GetBytes((ushort)(numSec + 1)), 0, patchedHdr, peOff + 6, 2);
                Buffer.BlockCopy(BitConverter.GetBytes(AlignUp(newVa + secVsz, secAlign)), 0, patchedHdr, optOff + 56, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(0u), 0, patchedHdr, optOff + 64, 4); // CheckSum = 0
                Buffer.BlockCopy(BitConverter.GetBytes(newVa), 0, patchedHdr, optOff + 112 + 1 * 8, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(descTotal), 0, patchedHdr, optOff + 112 + 1 * 8 + 4, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(0u), 0, patchedHdr, optOff + 112 + 4 * 8, 4); // Clear SecurityDir
                Buffer.BlockCopy(BitConverter.GetBytes(0u), 0, patchedHdr, optOff + 112 + 4 * 8 + 4, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(0u), 0, patchedHdr, optOff + 112 + 11 * 8, 4); // Clear BoundImport
                Buffer.BlockCopy(BitConverter.GetBytes(0u), 0, patchedHdr, optOff + 112 + 11 * 8 + 4, 4);

                int newShOff = secTableOff + numSec * 40;
                byte[] nameBytes = Encoding.ASCII.GetBytes(SectionName);
                Buffer.BlockCopy(nameBytes, 0, patchedHdr, newShOff, Math.Min(8, nameBytes.Length));
                Buffer.BlockCopy(BitConverter.GetBytes(secVsz), 0, patchedHdr, newShOff + 8, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(newVa), 0, patchedHdr, newShOff + 12, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(secRsz), 0, patchedHdr, newShOff + 16, 4);
                Buffer.BlockCopy(BitConverter.GetBytes((uint)newRawPtr), 0, patchedHdr, newShOff + 20, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(0xC0000040u), 0, patchedHdr, newShOff + 36, 4);

                // Write minimal diff into Discord.exe
                fs.Seek(0, SeekOrigin.Begin);
                fs.Write(patchedHdr, 0, patchedHdr.Length);
                if (lcDepFileOff != 0 && origDepFlags != 0)
                {
                    fs.Seek(lcDepFileOff, SeekOrigin.Begin);
                    fs.Write(new byte[] { 0, 0 }, 0, 2);
                }
                fs.Seek(newRawPtr, SeekOrigin.Begin);
                fs.Write(secBuf, 0, secBuf.Length);
                fs.SetLength(newRawPtr + secRsz);
                fs.Flush(true);
            }
        }

        public static bool Unpatch(string exePath)
        {
            string bakPath = GetBackupPath(exePath);
            if (!File.Exists(bakPath)) return false;

            // 先確認主程式目前確實有套用 .sbimp 補丁，絕對不能把舊備份寫到已經更新過的原版 Discord.exe 上喔！
            if (!IsPatched(exePath))
            {
                try { File.Delete(bakPath); } catch { }
                return false;
            }

            byte[] raw = File.ReadAllBytes(bakPath);
            if (raw.Length < 32) throw new InvalidDataException("Backup file is corrupted.");
            uint expectedCrc = BitConverter.ToUInt32(raw, raw.Length - 4);
            uint actualCrc = Crc32.Compute(raw, 0, raw.Length - 4);
            if (expectedCrc != actualCrc) throw new InvalidDataException("Backup file CRC mismatch.");

            long origFileLen;
            byte[] origHdr;
            long lcDepFileOff;
            ushort origDepFlags;
            long newRawPtr;
            byte[] tailBytes;

            using (var ms = new MemoryStream(raw, 0, raw.Length - 4))
            using (var br = new BinaryReader(ms))
            {
                byte[] magic = br.ReadBytes(8);
                for (int i = 0; i < 8; i++)
                {
                    if (magic[i] != BackupMagic[i]) throw new InvalidDataException("Backup magic mismatch.");
                }
                origFileLen = br.ReadInt64();
                int hdrLen = br.ReadInt32();
                if (hdrLen < 0x200 || hdrLen > 0x20000 || origFileLen < hdrLen)
                {
                    throw new InvalidDataException("Backup PE header metadata is invalid.");
                }
                origHdr = br.ReadBytes(hdrLen);
                if (origHdr.Length != hdrLen || origHdr[0] != (byte)'M' || origHdr[1] != (byte)'Z')
                {
                    throw new InvalidDataException("Backup PE header signature is invalid.");
                }
                lcDepFileOff = br.ReadInt64();
                origDepFlags = br.ReadUInt16();
                newRawPtr = br.ReadInt64();
                int tailLen = br.ReadInt32();
                if (tailLen < 0 || newRawPtr < hdrLen)
                {
                    throw new InvalidDataException("Backup tail metadata is invalid.");
                }
                tailBytes = br.ReadBytes(tailLen);
                if (tailBytes.Length != tailLen)
                {
                    throw new InvalidDataException("Backup tail data is truncated.");
                }
            }

            using (var fs = OpenForPatch(exePath))
            {
                // 比對目標 Discord.exe 的 .sbimp 區段位址是否與備份完全吻合，防呆避免跨版本誤覆寫呢
                fs.Seek(0, SeekOrigin.Begin);
                byte[] curProbe = ReadExact(fs, (int)Math.Min(fs.Length, 0x2000L));
                int peOff = BitConverter.ToInt32(curProbe, 0x3C);
                ushort numSec = BitConverter.ToUInt16(curProbe, peOff + 6);
                ushort optSz = BitConverter.ToUInt16(curProbe, peOff + 20);
                int secOff = peOff + 24 + optSz;
                bool matchedSection = false;
                for (int i = 0; i < numSec; i++)
                {
                    int o = secOff + i * 40;
                    if (o + 40 > curProbe.Length) break;
                    if (string.Equals(ReadSectionName(curProbe, o), SectionName, StringComparison.Ordinal))
                    {
                        uint sbRawPtr = BitConverter.ToUInt32(curProbe, o + 20);
                        uint sbRawSize = BitConverter.ToUInt32(curProbe, o + 16);
                        if ((long)sbRawPtr == newRawPtr && fs.Length == newRawPtr + sbRawSize)
                        {
                            matchedSection = true;
                        }
                        break;
                    }
                }
                if (!matchedSection)
                {
                    throw new InvalidDataException("Backup file does not match the current Discord.exe build.");
                }

                fs.Seek(0, SeekOrigin.Begin);
                fs.Write(origHdr, 0, origHdr.Length);
                if (lcDepFileOff != 0)
                {
                    fs.Seek(lcDepFileOff, SeekOrigin.Begin);
                    fs.Write(BitConverter.GetBytes(origDepFlags), 0, 2);
                }
                if (tailBytes.Length > 0)
                {
                    fs.Seek(newRawPtr, SeekOrigin.Begin);
                    fs.Write(tailBytes, 0, tailBytes.Length);
                }
                fs.SetLength(origFileLen);
                fs.Flush(true);
            }

            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    if (File.Exists(bakPath)) File.Delete(bakPath);
                    break;
                }
                catch { Thread.Sleep(150); }
            }
            return true;
        }
    }

    internal static class ApcLauncher
    {
        private const uint CREATE_SUSPENDED = 0x00000004u;
        private const uint CREATE_NO_WINDOW = 0x08000000u;
        private const uint STARTF_USESTDHANDLES = 0x00000100u;
        private const uint MEM_COMMIT_RESERVE = 0x00003000u;
        private const uint PAGE_READWRITE = 0x04u;
        private const uint SYNCHRONIZE = 0x00100000u;
        private const uint TH32CS_SNAPMODULE = 0x00000008u;
        private const uint TH32CS_SNAPMODULE32 = 0x00000010u;
        private const uint GENERIC_WRITE = 0x40000000u;
        private const uint FILE_SHARE_READ_WRITE = 0x00000003u;
        private const uint CREATE_ALWAYS = 2u;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x80u;
        private static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        private struct SECURITY_ATTRIBUTES
        {
            public int nLength;
            public IntPtr lpSecurityDescriptor;
            public int bInheritHandle;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct STARTUPINFOW
        {
            public int cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public int dwX;
            public int dwY;
            public int dwXSize;
            public int dwYSize;
            public int dwXCountChars;
            public int dwYCountChars;
            public int dwFillAttribute;
            public uint dwFlags;
            public short wShowWindow;
            public short cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput;
            public IntPtr hStdOutput;
            public IntPtr hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess;
            public IntPtr hThread;
            public uint dwProcessId;
            public uint dwThreadId;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MODULEENTRY32W
        {
            public uint dwSize;
            public uint th32ModuleID;
            public uint th32ProcessID;
            public uint GlblcntUsage;
            public uint ProccntUsage;
            public IntPtr modBaseAddr;
            public uint modBaseSize;
            public IntPtr hModule;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string szModule;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExePath;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateProcessW(
            string lpApplicationName,
            StringBuilder lpCommandLine,
            IntPtr lpProcessAttributes,
            IntPtr lpThreadAttributes,
            bool bInheritHandles,
            uint dwCreationFlags,
            IntPtr lpEnvironment,
            string lpCurrentDirectory,
            ref STARTUPINFOW lpStartupInfo,
            out PROCESS_INFORMATION lpProcessInformation);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(
            IntPtr hProcess, IntPtr lpAddress, UIntPtr dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(
            IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, UIntPtr nSize, out UIntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandleW(string lpModuleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true, ExactSpelling = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint QueueUserAPC(IntPtr pfnAPC, IntPtr hThread, UIntPtr dwData);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint ResumeThread(IntPtr hThread);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool TerminateProcess(IntPtr hProcess, uint uExitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeProcess(IntPtr hProcess, out uint lpExitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Module32FirstW(IntPtr hSnapshot, ref MODULEENTRY32W lpme);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Module32NextW(IntPtr hSnapshot, ref MODULEENTRY32W lpme);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFileW(
            string lpFileName, uint dwDesiredAccess, uint dwShareMode,
            ref SECURITY_ATTRIBUTES lpSecurityAttributes, uint dwCreationDisposition,
            uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        public static void WaitForProcessExit(int pid, int timeoutMs)
        {
            if (pid <= 0) return;
            IntPtr h = OpenProcess(SYNCHRONIZE, false, pid);
            if (h == IntPtr.Zero) return;
            try { WaitForSingleObject(h, (uint)Math.Max(0, timeoutMs)); }
            finally { CloseHandle(h); }
        }

        public static bool HasLoadedModule(int pid, string moduleFileName)
        {
            if (pid <= 0 || string.IsNullOrEmpty(moduleFileName)) return false;
            IntPtr snap = CreateToolhelp32Snapshot(TH32CS_SNAPMODULE | TH32CS_SNAPMODULE32, (uint)pid);
            if (snap == IntPtr.Zero || snap == INVALID_HANDLE_VALUE) return false;
            try
            {
                var me = new MODULEENTRY32W();
                me.dwSize = (uint)Marshal.SizeOf(typeof(MODULEENTRY32W));
                if (!Module32FirstW(snap, ref me)) return false;
                do
                {
                    if (string.Equals(me.szModule, moduleFileName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                } while (Module32NextW(snap, ref me));
                return false;
            }
            catch { return false; }
            finally { CloseHandle(snap); }
        }

        public static string QuoteWinArg(string arg)
        {
            if (arg == null) return "\"\"";
            if (arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return arg;
            var sb = new StringBuilder(arg.Length + 4);
            sb.Append('"');
            int bs = 0;
            for (int i = 0; i < arg.Length; i++)
            {
                char c = arg[i];
                if (c == '\\')
                {
                    bs++;
                }
                else if (c == '"')
                {
                    sb.Append('\\', bs * 2 + 1);
                    sb.Append('"');
                    bs = 0;
                }
                else
                {
                    if (bs > 0) { sb.Append('\\', bs); bs = 0; }
                    sb.Append(c);
                }
            }
            if (bs > 0) sb.Append('\\', bs * 2);
            sb.Append('"');
            return sb.ToString();
        }

        /// <summary>
        /// 無損啟動：以 CREATE_SUSPENDED 啟動未經修改的官方 Discord.exe，
        /// 透過 QueueUserAPC(LoadLibraryW) 載入 phoenix.dll，完整保留原廠數位簽章與 Krisp AI 降噪！
        /// </summary>
        public static int LaunchWithApcInjection(
            string exePath,
            string workDir,
            string dllPath,
            string[] forwardedArgs,
            string launcherExe,
            string savedPath,
            bool noRuntime,
            string phoenixHomeOverride = null,
            string stderrCaptureFile = null,
            bool waitForExit = false)
        {
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                throw new FileNotFoundException("Discord executable not found.", exePath);
            if (string.IsNullOrEmpty(dllPath) || !File.Exists(dllPath))
                throw new FileNotFoundException("phoenix.dll not found.", dllPath);

            string fullDll = Path.GetFullPath(dllPath);
            var cmd = new StringBuilder();
            cmd.Append(QuoteWinArg(exePath));
            if (forwardedArgs != null)
            {
                for (int i = 0; i < forwardedArgs.Length; i++)
                {
                    if (!string.IsNullOrEmpty(forwardedArgs[i]))
                    {
                        cmd.Append(' ').Append(QuoteWinArg(forwardedArgs[i]));
                    }
                }
            }

            // 設定與上游 Sunbird 啟動器完全一致的環境變數，讓 Discord 內建重啟／無插件重啟也能自動走無損啟動器！
            string prevDiscord = Environment.GetEnvironmentVariable("SUNBIRD_DISCORD");
            string prevRestartExe = Environment.GetEnvironmentVariable("SUNBIRD_RESTART_EXE");
            string prevRestartArgs = Environment.GetEnvironmentVariable("SUNBIRD_RESTART_ARGS");
            string prevGateOnly = Environment.GetEnvironmentVariable("SUNBIRD_GATE_ONLY");
            string prevHome = Environment.GetEnvironmentVariable("PHOENIX_HOME");

            IntPtr hStderr = IntPtr.Zero;
            IntPtr hStdout = IntPtr.Zero;
            try
            {
                if (!string.IsNullOrEmpty(savedPath))
                    Environment.SetEnvironmentVariable("SUNBIRD_DISCORD", savedPath);
                if (!string.IsNullOrEmpty(launcherExe))
                {
                    Environment.SetEnvironmentVariable("SUNBIRD_RESTART_EXE", launcherExe);
                    string rArgs = (noRuntime ? "--no-runtime " : "") +
                                   "--launch-discord " + QuoteWinArg(savedPath ?? Path.GetDirectoryName(exePath)) + " --";
                    Environment.SetEnvironmentVariable("SUNBIRD_RESTART_ARGS", rArgs);
                }
                Environment.SetEnvironmentVariable("SUNBIRD_GATE_ONLY", noRuntime ? "1" : null);
                if (!string.IsNullOrEmpty(phoenixHomeOverride))
                    Environment.SetEnvironmentVariable("PHOENIX_HOME", phoenixHomeOverride);

                var si = new STARTUPINFOW();
                si.cb = Marshal.SizeOf(typeof(STARTUPINFOW));
                bool inherit = false;
                uint flags = CREATE_SUSPENDED;
                if (!string.IsNullOrEmpty(stderrCaptureFile))
                {
                    var sa = new SECURITY_ATTRIBUTES { nLength = Marshal.SizeOf(typeof(SECURITY_ATTRIBUTES)), bInheritHandle = 1 };
                    hStderr = CreateFileW(stderrCaptureFile, GENERIC_WRITE, FILE_SHARE_READ_WRITE, ref sa, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, IntPtr.Zero);
                    hStdout = CreateFileW("NUL", GENERIC_WRITE, FILE_SHARE_READ_WRITE, ref sa, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, IntPtr.Zero);
                    if (hStderr != IntPtr.Zero && hStderr != INVALID_HANDLE_VALUE)
                    {
                        si.dwFlags = STARTF_USESTDHANDLES;
                        si.hStdError = hStderr;
                        si.hStdOutput = (hStdout != IntPtr.Zero && hStdout != INVALID_HANDLE_VALUE) ? hStdout : hStderr;
                        si.hStdInput = IntPtr.Zero;
                        inherit = true;
                        flags |= CREATE_NO_WINDOW;
                    }
                }

                PROCESS_INFORMATION pi;
                if (!CreateProcessW(exePath, cmd, IntPtr.Zero, IntPtr.Zero, inherit, flags, IntPtr.Zero, workDir, ref si, out pi))
                {
                    throw new IOException("CreateProcessW failed (win32=" + Marshal.GetLastWin32Error() + ")");
                }

                bool resumed = false;
                try
                {
                    byte[] dllWide = Encoding.Unicode.GetBytes(fullDll + "\0");
                    IntPtr remote = VirtualAllocEx(pi.hProcess, IntPtr.Zero, new UIntPtr((ulong)dllWide.Length), MEM_COMMIT_RESERVE, PAGE_READWRITE);
                    if (remote == IntPtr.Zero)
                        throw new IOException("VirtualAllocEx failed (win32=" + Marshal.GetLastWin32Error() + ")");

                    UIntPtr written;
                    if (!WriteProcessMemory(pi.hProcess, remote, dllWide, new UIntPtr((ulong)dllWide.Length), out written) ||
                        written.ToUInt64() < (ulong)dllWide.Length)
                        throw new IOException("WriteProcessMemory failed (win32=" + Marshal.GetLastWin32Error() + ")");

                    IntPtr k32 = GetModuleHandleW("kernel32.dll");
                    IntPtr loadLibW = (k32 != IntPtr.Zero) ? GetProcAddress(k32, "LoadLibraryW") : IntPtr.Zero;
                    if (loadLibW == IntPtr.Zero)
                        throw new IOException("GetProcAddress(LoadLibraryW) failed");

                    if (QueueUserAPC(loadLibW, pi.hThread, new UIntPtr((ulong)remote.ToInt64())) == 0)
                        throw new IOException("QueueUserAPC failed (win32=" + Marshal.GetLastWin32Error() + ")");

                    if (ResumeThread(pi.hThread) == 0xFFFFFFFFu)
                        throw new IOException("ResumeThread failed (win32=" + Marshal.GetLastWin32Error() + ")");
                    resumed = true;

                    if (waitForExit)
                    {
                        WaitForSingleObject(pi.hProcess, 15000);
                        uint ec = 0;
                        GetExitCodeProcess(pi.hProcess, out ec);
                        return (int)ec;
                    }
                    return 0;
                }
                finally
                {
                    if (!resumed)
                    {
                        try { TerminateProcess(pi.hProcess, 1); } catch { }
                    }
                    if (pi.hThread != IntPtr.Zero) CloseHandle(pi.hThread);
                    if (pi.hProcess != IntPtr.Zero) CloseHandle(pi.hProcess);
                }
            }
            finally
            {
                if (hStderr != IntPtr.Zero && hStderr != INVALID_HANDLE_VALUE) CloseHandle(hStderr);
                if (hStdout != IntPtr.Zero && hStdout != INVALID_HANDLE_VALUE) CloseHandle(hStdout);
                Environment.SetEnvironmentVariable("SUNBIRD_DISCORD", prevDiscord);
                Environment.SetEnvironmentVariable("SUNBIRD_RESTART_EXE", prevRestartExe);
                Environment.SetEnvironmentVariable("SUNBIRD_RESTART_ARGS", prevRestartArgs);
                Environment.SetEnvironmentVariable("SUNBIRD_GATE_ONLY", prevGateOnly);
                Environment.SetEnvironmentVariable("PHOENIX_HOME", prevHome);
            }
        }
    }

    internal static class CoreEngine
    {
        public const string AssetsBase = "https://assets.sunbird.tools";
        public const string ReleasesBase = "https://github.com/sunbird-tools/sunbird/releases/latest/download";
        public const string RegistryPrimary = "https://plugins.sunbird.tools";
        public const string RegistryFallback = "https://sunbird-tools.github.io/plugins";

        public static readonly string SunbirdBinDir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sunbird");

        private static readonly string[] ClientExeNames = new[]
        {
            "Discord.exe", "DiscordDevelopment.exe", "DiscordCanary.exe", "DiscordPTB.exe"
        };

        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000u;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        // 幫開拓者把資料夾路徑正規化，避免比對重複或斜線問題喔
        private static string NormalizeDirPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try
            {
                string trimmed = path.Trim().Trim('"');
                if (string.IsNullOrEmpty(trimmed)) return null;
                return Path.GetFullPath(trimmed).TrimEnd('\\', '/');
            }
            catch
            {
                return path.Trim().Trim('"').TrimEnd('\\', '/');
            }
        }

        // 精準判斷路徑是否在目標資料夾下，避免 Discord 誤判成 DiscordCanary 呢
        private static bool IsPathUnderDirectory(string path, string dir)
        {
            string normPath = NormalizeDirPath(path);
            string normDir = NormalizeDirPath(dir);
            if (string.IsNullOrEmpty(normPath) || string.IsNullOrEmpty(normDir)) return false;
            if (string.Equals(normPath, normDir, StringComparison.OrdinalIgnoreCase)) return true;
            return normPath.StartsWith(normDir + "\\", StringComparison.OrdinalIgnoreCase);
        }

        // 安全讀取執行中行程的實際路徑，就算權限較高也不會靜默失敗喔
        private static string TryGetProcessExecutablePath(Process process)
        {
            if (process == null) return null;
            try
            {
                if (process.MainModule != null && !string.IsNullOrEmpty(process.MainModule.FileName))
                {
                    return process.MainModule.FileName;
                }
            }
            catch { }

            IntPtr handle = IntPtr.Zero;
            try
            {
                handle = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, process.Id);
                if (handle != IntPtr.Zero)
                {
                    var sb = new StringBuilder(1024);
                    int size = sb.Capacity;
                    if (QueryFullProcessImageName(handle, 0, sb, ref size) && size > 0)
                    {
                        return sb.ToString(0, size);
                    }
                }
            }
            catch { }
            finally
            {
                if (handle != IntPtr.Zero) CloseHandle(handle);
            }
            return null;
        }

        // 依實際頻道取得啟動器路徑（支援 Stable / Canary / PTB / Development）
        private static string GetChannelLauncherPath(DiscordInstall install)
        {
            if (install == null) return null;
            string exeName = Path.GetFileName(install.ExePath);
            if (!string.IsNullOrEmpty(install.SavedPath) && !string.IsNullOrEmpty(exeName))
            {
                string candidate = Path.Combine(install.SavedPath, exeName);
                if (File.Exists(candidate)) return candidate;
            }
            if (!string.IsNullOrEmpty(install.SavedPath))
            {
                string fallback = Path.Combine(install.SavedPath, "Discord.exe");
                if (File.Exists(fallback)) return fallback;
            }
            return install.ExePath;
        }

        // 從指令或圖示字串中取出 exe 檔案路徑
        private static string ExtractExePathFromCommand(string cmd)
        {
            if (string.IsNullOrWhiteSpace(cmd)) return null;
            string s = cmd.Trim();
            if (s.StartsWith("\"", StringComparison.Ordinal))
            {
                int endQuote = s.IndexOf('"', 1);
                if (endQuote > 1) return s.Substring(1, endQuote - 1).Trim();
            }
            int exeIdx = s.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeIdx > 0) return s.Substring(0, exeIdx + 4).Trim().Trim('"');
            int commaIdx = s.IndexOf(',');
            if (commaIdx > 0) return s.Substring(0, commaIdx).Trim().Trim('"');
            return s.Trim('"');
        }

        public static string Sha256Hex(byte[] bytes)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static string LoadEmbeddedOrFile(string resourceName, string relativePayloadPath)
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string diskPath = Path.Combine(exeDir, relativePayloadPath);
                if (File.Exists(diskPath))
                {
                    return File.ReadAllText(diskPath, Encoding.UTF8);
                }
            }
            catch { }

            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("Missing embedded resource: " + resourceName);
                }
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }

        public static PluginPreset LoadPreset()
        {
            string json = LoadEmbeddedOrFile("plugin-preset.json", Path.Combine("payload", "plugins", "plugin-preset.json"));
            var serializer = new JavaScriptSerializer();
            return serializer.Deserialize<PluginPreset>(json);
        }

        private static string GetPackagedExecutable(string appDir)
        {
            try
            {
                string pkg = Path.Combine(appDir, "discord-packaging.json");
                if (!File.Exists(pkg)) return null;
                string raw = File.ReadAllText(pkg, Encoding.UTF8);
                var ser = new JavaScriptSerializer();
                var map = ser.Deserialize<Dictionary<string, object>>(raw);
                if (map != null && map.ContainsKey("runtime_executable"))
                {
                    string name = Convert.ToString(map["runtime_executable"]);
                    if (!string.IsNullOrEmpty(name) && name.IndexOfAny(new[] { '\\', '/', ':' }) < 0)
                    {
                        string candidate = Path.Combine(appDir, name);
                        if (File.Exists(candidate)) return candidate;
                    }
                }
            }
            catch { }
            return null;
        }

        private static string FindPhoenixExe(string appDir)
        {
            if (!Directory.Exists(appDir)) return null;
            bool marked = File.Exists(Path.Combine(appDir, "discord_media.exe")) ||
                          File.Exists(Path.Combine(appDir, "discord-packaging.json"));
            if (!marked || File.Exists(Path.Combine(appDir, "Update.exe"))) return null;

            string packaged = GetPackagedExecutable(appDir);
            if (packaged != null) return packaged;

            foreach (string name in ClientExeNames)
            {
                string p = Path.Combine(appDir, name);
                if (File.Exists(p)) return p;
            }
            return null;
        }

        private static Version TryParseBuildVersion(string folderName)
        {
            if (string.IsNullOrEmpty(folderName) ||
                !folderName.StartsWith("phoenix-", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            string raw = folderName.Substring("phoenix-".Length);
            Version v;
            return Version.TryParse(raw, out v) ? v : null;
        }

        public static string ResolveSunbirdHome(string appDir, out string savedPath, out string iconPath)
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string cleanAppDir = appDir.TrimEnd('\\', '/');
            string dirName = Path.GetFileName(cleanAppDir);
            string parent = Path.GetDirectoryName(cleanAppDir);

            // Mirrors Sunbird crates/inject/src/channel.rs & crates/loader/src/lib.rs
            // 相容沒有舊版 Squirrel Update.exe 的全新 Discord Phoenix 安裝結構
            bool hasRootMarker = !string.IsNullOrEmpty(parent) && (
                File.Exists(Path.Combine(parent, "Update.exe")) ||
                File.Exists(Path.Combine(parent, "updater_bootstrap.exe")) ||
                File.Exists(Path.Combine(parent, "launcher_settings.toml")) ||
                Directory.Exists(Path.Combine(parent, "phoenix")) ||
                Directory.Exists(Path.Combine(parent, "install-state"))
            );
            if (hasRootMarker && TryParseBuildVersion(dirName) != null)
            {
                savedPath = parent;
                string appIco = Path.Combine(parent, "app.ico");
                iconPath = File.Exists(appIco) ? appIco : (FindPhoenixExe(cleanAppDir) ?? Path.Combine(cleanAppDir, "Discord.exe"));

                string parentParent = Path.GetDirectoryName(parent);
                string parentName = Path.GetFileName(parent);
                string moved = Path.Combine(parentParent ?? local, parentName + "-PhoenixData");
                string dataDir = Directory.Exists(moved) ? moved : Path.Combine(parent, "phoenix");
                return Path.Combine(dataDir, "sunbird");
            }

            savedPath = cleanAppDir;
            iconPath = FindPhoenixExe(cleanAppDir) ?? Path.Combine(cleanAppDir, "Discord.exe");
            return Path.Combine(local, "DiscordPhoenix", "sunbird");
        }

        private static DiscordInstall BuildInstallEntry(string appDir)
        {
            if (string.IsNullOrEmpty(appDir)) return null;
            string exe = FindPhoenixExe(appDir);
            if (exe == null) return null;

            string savedPath;
            string iconPath;
            string home = ResolveSunbirdHome(appDir, out savedPath, out iconPath);

            string ver = "";
            try
            {
                var fvi = FileVersionInfo.GetVersionInfo(exe);
                if (!string.IsNullOrEmpty(fvi.FileVersion))
                {
                    ver = fvi.FileVersion.Trim();
                }
            }
            catch { }
            if (string.IsNullOrEmpty(ver))
            {
                string folder = Path.GetFileName(appDir);
                if (folder.StartsWith("phoenix-", StringComparison.OrdinalIgnoreCase))
                {
                    ver = folder.Substring("phoenix-".Length);
                }
            }

            string channelLabel = Path.GetFileName(savedPath);
            if (string.Equals(channelLabel, "app", StringComparison.OrdinalIgnoreCase))
            {
                channelLabel = "DiscordPhoenix";
            }
            string display = string.IsNullOrEmpty(ver)
                ? channelLabel
                : string.Format("{0} ({1})", channelLabel, ver);

            return new DiscordInstall
            {
                AppDir = appDir,
                SavedPath = savedPath,
                SunbirdHome = home,
                ExePath = exe,
                IconPath = iconPath,
                Version = ver,
                DisplayName = display
            };
        }

        private static string FindActivePhoenixBuildInRoot(string rootDir)
        {
            if (string.IsNullOrEmpty(rootDir) || !Directory.Exists(rootDir)) return null;
            // 1. Prefer the exact active version recorded in install-state\phoenix.toml (next first, then current)
            try
            {
                string stateFile = Path.Combine(rootDir, "install-state", "phoenix.toml");
                if (File.Exists(stateFile))
                {
                    string txt = File.ReadAllText(stateFile, Encoding.UTF8);
                    foreach (string key in new[] { "next", "current" })
                    {
                        var m = Regex.Match(txt, @"\b" + key + @"\s*=\s*""([^""]+)""", RegexOptions.IgnoreCase);
                        if (m.Success)
                        {
                            string cand = Path.Combine(rootDir, "phoenix-" + m.Groups[1].Value.Trim());
                            if (FindPhoenixExe(cand) != null) return cand;
                        }
                    }
                }
            }
            catch { }

            // 2. Fallback: highest semver phoenix-* subfolder
            string[] builds;
            try { builds = Directory.GetDirectories(rootDir, "phoenix-*"); } catch { return null; }
            string newestDir = null;
            Version newestVer = null;
            foreach (string b in builds)
            {
                Version v = TryParseBuildVersion(Path.GetFileName(b));
                if (v == null || FindPhoenixExe(b) == null) continue;
                if (newestVer == null || v > newestVer)
                {
                    newestVer = v;
                    newestDir = b;
                }
            }
            return newestDir;
        }

        public static DiscordInstall TryCreateInstallFromFolder(string selectedDir)
        {
            if (string.IsNullOrEmpty(selectedDir)) return null;
            string dir = selectedDir.Trim().Trim('"');
            if (File.Exists(dir)) dir = Path.GetDirectoryName(dir);
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;

            var direct = BuildInstallEntry(dir);
            if (direct != null) return direct;
            var appSub = BuildInstallEntry(Path.Combine(dir, "app"));
            if (appSub != null) return appSub;
            string newest = FindActivePhoenixBuildInRoot(dir);
            if (newest != null) return BuildInstallEntry(newest);
            try
            {
                string parent = Path.GetDirectoryName(dir.TrimEnd('\\', '/'));
                if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                {
                    string parentBuild = FindActivePhoenixBuildInRoot(parent);
                    if (parentBuild != null) return BuildInstallEntry(parentBuild);
                }
            }
            catch { }
            return null;
        }

        public static bool HasLegacyElectronDiscord()
        {
            var roots = new List<string>();
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(local)) roots.Add(local);
            string commonApp = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            if (!string.IsNullOrEmpty(commonApp))
            {
                roots.Add(Path.Combine(commonApp, Environment.UserName));
                roots.Add(commonApp);
            }
            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (string name in new[] { "Discord", "DiscordCanary", "DiscordPTB", "DiscordDevelopment" })
                {
                    string dir = Path.Combine(root, name);
                    if (!Directory.Exists(dir)) continue;
                    try
                    {
                        if (Directory.GetDirectories(dir, "app-*").Length > 0) return true;
                    }
                    catch { }
                }
            }
            return false;
        }

        // 多來源自動偵測 Discord Phoenix，讓開拓者打開就能直接安裝喔！
        public static List<DiscordInstall> DetectInstalls()
        {
            var found = new List<DiscordInstall>();
            var seenApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var runningApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Action<string> tryAdd = delegate(string appDir)
            {
                string norm = NormalizeDirPath(appDir);
                if (string.IsNullOrEmpty(norm) || seenApps.Contains(norm)) return;
                var entry = BuildInstallEntry(norm);
                if (entry == null) return;
                seenApps.Add(norm);
                found.Add(entry);
            };

            Action<string> tryAddCandidateDir = delegate(string dir)
            {
                string norm = NormalizeDirPath(dir);
                if (string.IsNullOrEmpty(norm) || !Directory.Exists(norm)) return;
                tryAdd(norm);
                tryAdd(Path.Combine(norm, "app"));
                string newestDir = FindActivePhoenixBuildInRoot(norm);
                if (newestDir != null) tryAdd(newestDir);
            };

            Action<string> tryAddFromExePath = delegate(string exePath)
            {
                if (string.IsNullOrEmpty(exePath)) return;
                try
                {
                    string dir = File.Exists(exePath)
                        ? Path.GetDirectoryName(exePath)
                        : (Directory.Exists(exePath) ? exePath : Path.GetDirectoryName(exePath));
                    if (!string.IsNullOrEmpty(dir))
                    {
                        tryAddCandidateDir(dir);
                        string parent = Path.GetDirectoryName(dir.TrimEnd('\\', '/'));
                        if (!string.IsNullOrEmpty(parent)) tryAddCandidateDir(parent);
                    }
                }
                catch { }
            };

            // 1. 優先檢查正在執行中的 Discord 行程（最快也最準確）
            foreach (string procName in new[] { "Discord", "DiscordCanary", "DiscordPTB", "DiscordDevelopment" })
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName(procName))
                    {
                        try
                        {
                            string exePath = TryGetProcessExecutablePath(p);
                            if (!string.IsNullOrEmpty(exePath))
                            {
                                string exeDir = NormalizeDirPath(Path.GetDirectoryName(exePath));
                                if (!string.IsNullOrEmpty(exeDir)) runningApps.Add(exeDir);
                                tryAddFromExePath(exePath);
                            }
                        }
                        catch { }
                        finally { p.Dispose(); }
                    }
                }
                catch { }
            }

            // 2. 檢查系統註冊表（discord:// 協定、開機自動啟動 Run、解除安裝清單 Uninstall）
            string[] protoKeys = new[]
            {
                @"Software\Classes\discord\shell\open\command",
                @"Software\Classes\discord-canary\shell\open\command",
                @"Software\Classes\discord-ptb\shell\open\command",
                @"Software\Classes\discord-development\shell\open\command"
            };
            RegistryKey[] hives = new[] { Registry.CurrentUser, Registry.LocalMachine };
            foreach (var hive in hives)
            {
                foreach (string sub in protoKeys)
                {
                    try
                    {
                        using (var k = hive.OpenSubKey(sub, false))
                        {
                            if (k != null) tryAddFromExePath(ExtractExePathFromCommand(k.GetValue(null) as string));
                        }
                    }
                    catch { }
                }
            }

            try
            {
                using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (runKey != null)
                    {
                        foreach (string valName in runKey.GetValueNames())
                        {
                            string val = runKey.GetValue(valName) as string;
                            if (string.IsNullOrEmpty(val)) continue;
                            if (valName.IndexOf("Discord", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                val.IndexOf("Discord", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                val.IndexOf("EmberAuto", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                val.IndexOf("EmberLauncher", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                tryAddFromExePath(ExtractExePathFromCommand(val));
                                foreach (Match m in Regex.Matches(val, @"""([A-Za-z]:\\[^""]+)"""))
                                {
                                    string qp = m.Groups[1].Value;
                                    if (Directory.Exists(qp)) tryAddCandidateDir(qp);
                                    else tryAddFromExePath(qp);
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            string[] uninstallRoots = new[]
            {
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall",
                @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            foreach (var hive in hives)
            {
                foreach (string uRoot in uninstallRoots)
                {
                    try
                    {
                        using (var uKey = hive.OpenSubKey(uRoot, false))
                        {
                            if (uKey == null) continue;
                            foreach (string subName in uKey.GetSubKeyNames())
                            {
                                try
                                {
                                    using (var entryKey = uKey.OpenSubKey(subName, false))
                                    {
                                        if (entryKey == null) continue;
                                        string disp = entryKey.GetValue("DisplayName") as string;
                                        if (subName.IndexOf("Discord", StringComparison.OrdinalIgnoreCase) < 0 &&
                                            (string.IsNullOrEmpty(disp) || disp.IndexOf("Discord", StringComparison.OrdinalIgnoreCase) < 0))
                                        {
                                            continue;
                                        }
                                        string loc = entryKey.GetValue("InstallLocation") as string;
                                        if (!string.IsNullOrEmpty(loc)) tryAddCandidateDir(loc);
                                        string icon = entryKey.GetValue("DisplayIcon") as string;
                                        if (!string.IsNullOrEmpty(icon)) tryAddFromExePath(ExtractExePathFromCommand(icon));
                                        string uninst = entryKey.GetValue("UninstallString") as string;
                                        if (!string.IsNullOrEmpty(uninst)) tryAddFromExePath(ExtractExePathFromCommand(uninst));
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }

            // 3. 檢查桌面、開始功能表與工作列釘選的 Discord 捷徑
            try
            {
                Type wshType = Type.GetTypeFromProgID("WScript.Shell");
                if (wshType != null)
                {
                    object wsh = null;
                    try
                    {
                        wsh = Activator.CreateInstance(wshType);
                        var lnkDirs = new List<string>();
                        string[] specialDirs = new[]
                        {
                            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                            Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                            Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
                            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar")
                        };
                        foreach (string sd in specialDirs)
                        {
                            if (string.IsNullOrEmpty(sd) || !Directory.Exists(sd)) continue;
                            lnkDirs.Add(sd);
                            string inc = Path.Combine(sd, "Discord Inc");
                            if (Directory.Exists(inc)) lnkDirs.Add(inc);
                        }
                        foreach (string ld in lnkDirs)
                        {
                            string[] lnks;
                            try { lnks = Directory.GetFiles(ld, "*Discord*.lnk"); } catch { continue; }
                            foreach (string lnk in lnks)
                            {
                                object sc = null;
                                try
                                {
                                    sc = wshType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, wsh, new object[] { lnk });
                                    string target = Convert.ToString(sc.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null)) ?? "";
                                    string workDir = Convert.ToString(sc.GetType().InvokeMember("WorkingDirectory", BindingFlags.GetProperty, null, sc, null)) ?? "";
                                    string args = Convert.ToString(sc.GetType().InvokeMember("Arguments", BindingFlags.GetProperty, null, sc, null)) ?? "";
                                    tryAddFromExePath(target);
                                    if (!string.IsNullOrEmpty(workDir))
                                    {
                                        tryAddCandidateDir(workDir);
                                        string parent = Path.GetDirectoryName(workDir.TrimEnd('\\', '/'));
                                        if (!string.IsNullOrEmpty(parent)) tryAddCandidateDir(parent);
                                    }
                                    foreach (Match m in Regex.Matches(args, @"""([A-Za-z]:\\[^""]+)"""))
                                    {
                                        tryAddCandidateDir(m.Groups[1].Value);
                                    }
                                }
                                catch { }
                                finally
                                {
                                    if (sc != null) try { Marshal.FinalReleaseComObject(sc); } catch { }
                                }
                            }
                        }
                    }
                    finally
                    {
                        if (wsh != null) try { Marshal.FinalReleaseComObject(wsh); } catch { }
                    }
                }
            }
            catch { }

            // 4. 掃描常見安裝根目錄（LocalAppData、ProgramData\<User>、Program Files、Scoop）
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string commonApp = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string progFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            var scanRoots = new List<string>();
            if (!string.IsNullOrEmpty(local))
            {
                scanRoots.Add(local);
                scanRoots.Add(Path.Combine(local, "Programs"));
            }
            if (!string.IsNullOrEmpty(commonApp))
            {
                scanRoots.Add(Path.Combine(commonApp, Environment.UserName));
                scanRoots.Add(commonApp);
            }
            if (!string.IsNullOrEmpty(progFiles)) scanRoots.Add(progFiles);
            if (!string.IsNullOrEmpty(progFilesX86)) scanRoots.Add(progFilesX86);

            foreach (string root in scanRoots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                bool onlyDiscordNamed =
                    string.Equals(root, progFiles, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(root, progFilesX86, StringComparison.OrdinalIgnoreCase);
                string[] subdirs;
                try { subdirs = Directory.GetDirectories(root); } catch { continue; }
                foreach (string dir in subdirs)
                {
                    string dName = Path.GetFileName(dir);
                    if (onlyDiscordNamed && (string.IsNullOrEmpty(dName) || dName.IndexOf("Discord", StringComparison.OrdinalIgnoreCase) < 0))
                    {
                        continue;
                    }
                    tryAddCandidateDir(dir);
                    if (string.Equals(root, commonApp, StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (string ch in new[] { "Discord", "DiscordCanary", "DiscordPTB", "DiscordDevelopment" })
                        {
                            string nested = Path.Combine(dir, ch);
                            if (Directory.Exists(nested)) tryAddCandidateDir(nested);
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(userProfile))
            {
                string scoopApps = Path.Combine(userProfile, "scoop", "apps");
                if (Directory.Exists(scoopApps))
                {
                    try
                    {
                        foreach (string scoopDir in Directory.GetDirectories(scoopApps, "*discord*"))
                        {
                            tryAddCandidateDir(Path.Combine(scoopDir, "current"));
                            tryAddCandidateDir(scoopDir);
                        }
                    }
                    catch { }
                }
            }

            // 5. 排序：優先把正在執行中、已安裝、版本較新的放最前面喔
            found.Sort(delegate(DiscordInstall a, DiscordInstall b)
            {
                bool aRun = runningApps.Contains(NormalizeDirPath(a.AppDir) ?? "");
                bool bRun = runningApps.Contains(NormalizeDirPath(b.AppDir) ?? "");
                if (aRun != bRun) return aRun ? -1 : 1;
                bool aInst = IsInstalled(a);
                bool bInst = IsInstalled(b);
                if (aInst != bInst) return aInst ? -1 : 1;
                int verCmp = CompareDottedVersion(b.Version, a.Version);
                if (verCmp != 0) return verCmp;
                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });

            return found;
        }

        public static bool IsLauncherModeInstalled(DiscordInstall install)
        {
            if (install == null || string.IsNullOrEmpty(install.SunbirdHome)) return false;
            return File.Exists(Path.Combine(install.SunbirdHome, "EmberLauncher.exe")) &&
                   File.Exists(Path.Combine(install.SunbirdHome, "phoenix.dll"));
        }

        public static bool IsInstalled(DiscordInstall install)
        {
            if (install == null) return false;
            if (IsLauncherModeInstalled(install)) return true;
            return PePatcher.IsPatched(install.ExePath) &&
                   File.Exists(Path.Combine(install.AppDir, "phoenix.dll"));
        }

        private static bool HasEmberAutoRunEntry()
        {
            try
            {
                using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (runKey == null) return false;
                    foreach (string name in runKey.GetValueNames())
                    {
                        if (string.Equals(name, EmberRunValueName, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(name, EmberLauncherRunValueName, StringComparison.OrdinalIgnoreCase)) return true;
                        string val = runKey.GetValue(name) as string;
                        if (!string.IsNullOrEmpty(val) &&
                            (val.IndexOf("EmberAuto.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             val.IndexOf("EmberLauncher.exe", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        private static List<string> EnumerateBuildDirs(DiscordInstall install)
        {
            var dirs = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (install == null) return dirs;

            Action<string> addDir = delegate(string d)
            {
                string norm = NormalizeDirPath(d);
                if (!string.IsNullOrEmpty(norm) && Directory.Exists(norm) && seen.Add(norm))
                {
                    dirs.Add(norm);
                }
            };

            addDir(install.AppDir);
            if (!string.IsNullOrEmpty(install.SavedPath) && Directory.Exists(install.SavedPath))
            {
                try
                {
                    foreach (string sub in Directory.GetDirectories(install.SavedPath, "phoenix-*"))
                    {
                        if (FindPhoenixExe(sub) != null ||
                            File.Exists(Path.Combine(sub, "phoenix.dll")) ||
                            File.Exists(Path.Combine(sub, "Discord.exe.phxcord.bak")))
                        {
                            addDir(sub);
                        }
                    }
                }
                catch { }
            }
            return dirs;
        }

        private static void DeleteFileRetry(string path, int retries = 15, int delayMs = 200)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            Exception last = null;
            for (int i = 0; i < retries; i++)
            {
                try
                {
                    try
                    {
                        FileAttributes attrs = File.GetAttributes(path);
                        if ((attrs & FileAttributes.ReadOnly) != 0)
                        {
                            File.SetAttributes(path, attrs & ~FileAttributes.ReadOnly);
                        }
                    }
                    catch { }
                    File.Delete(path);
                    if (!File.Exists(path)) return;
                }
                catch (IOException ex) { last = ex; }
                catch (UnauthorizedAccessException ex) { last = ex; }
                Thread.Sleep(delayMs);
            }
            if (File.Exists(path))
            {
                throw last ?? new IOException("File is still locked: " + path);
            }
        }

        private static void ClearReadOnlyRecursive(string dir)
        {
            try
            {
                foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                {
                    try
                    {
                        FileAttributes a = File.GetAttributes(f);
                        if ((a & FileAttributes.ReadOnly) != 0)
                        {
                            File.SetAttributes(f, a & ~FileAttributes.ReadOnly);
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static void DeleteDirectoryRetry(string dir, int retries = 15, int delayMs = 200)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            // 若開拓者剛好是從該資料夾內執行本程式，就不要刪除自己所在的目錄避免鎖死喔
            string selfExe = null;
            try { selfExe = Assembly.GetExecutingAssembly().Location; } catch { }
            bool runningInside = !string.IsNullOrEmpty(selfExe) && IsPathUnderDirectory(selfExe, dir);
            if (runningInside) return;

            Exception last = null;
            for (int i = 0; i < retries; i++)
            {
                try
                {
                    ClearReadOnlyRecursive(dir);
                    Directory.Delete(dir, true);
                    if (!Directory.Exists(dir)) return;
                }
                catch (IOException ex) { last = ex; }
                catch (UnauthorizedAccessException ex) { last = ex; }
                Thread.Sleep(delayMs);
            }
            if (Directory.Exists(dir))
            {
                throw last ?? new IOException("Folder is still locked: " + dir);
            }
        }

        private static void CloseEmberAutoProcesses(DiscordInstall install)
        {
            if (install == null || string.IsNullOrEmpty(install.SunbirdHome)) return;
            int selfPid = Process.GetCurrentProcess().Id;
            var targets = new List<Process>();
            foreach (string procName in new[] { "EmberAuto", "EmberLauncher" })
            {
                try
                {
                    foreach (var p in Process.GetProcessesByName(procName))
                    {
                        if (p.Id == selfPid) { p.Dispose(); continue; }
                        bool match = false;
                        try
                        {
                            string path = TryGetProcessExecutablePath(p);
                            if (!string.IsNullOrEmpty(path) && IsPathUnderDirectory(path, install.SunbirdHome))
                            {
                                match = true;
                            }
                        }
                        catch { }
                        if (match) targets.Add(p);
                        else p.Dispose();
                    }
                }
                catch { }
            }
            foreach (var p in targets)
            {
                try { p.Kill(); } catch { }
            }
            foreach (var p in targets)
            {
                try { p.WaitForExit(3000); } catch { }
                p.Dispose();
            }
        }

        private static string GetCachedBackupPath(DiscordInstall install, string exePath)
        {
            if (install == null || string.IsNullOrEmpty(install.SunbirdHome) || string.IsNullOrEmpty(exePath)) return null;
            string dirName = Path.GetFileName(Path.GetDirectoryName(exePath) ?? "app");
            string exeName = Path.GetFileName(exePath);
            string safeTag = Regex.Replace(dirName + "-" + exeName, @"[^A-Za-z0-9._-]", "_");
            return Path.Combine(install.SunbirdHome, "cache", "bak-" + safeTag + PePatcher.BackupSuffix);
        }

        // 在 SunbirdHome\cache 多留一份 11 KB 的主程式還原備份，就算原本的 .phxcord.bak 不小心被清掉也能安心還原喔
        private static void SaveBackupCopyToCache(DiscordInstall install, string exePath)
        {
            try
            {
                string src = PePatcher.GetBackupPath(exePath);
                string dst = GetCachedBackupPath(install, exePath);
                if (!string.IsNullOrEmpty(dst) && File.Exists(src))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    File.Copy(src, dst, true);
                }
            }
            catch { }
        }

        private static bool TryRecoverBackupFromCache(DiscordInstall install, string exePath)
        {
            try
            {
                string bakPath = PePatcher.GetBackupPath(exePath);
                if (File.Exists(bakPath)) return true;
                string cached = GetCachedBackupPath(install, exePath);
                if (!string.IsNullOrEmpty(cached) && File.Exists(cached))
                {
                    File.Copy(cached, bakPath, true);
                    return File.Exists(bakPath);
                }
            }
            catch { }
            return false;
        }

        public static bool HasAnyRemnant(DiscordInstall install)
        {
            if (install != null)
            {
                foreach (string buildDir in EnumerateBuildDirs(install))
                {
                    string exe = FindPhoenixExe(buildDir) ?? Path.Combine(buildDir, Path.GetFileName(install.ExePath));
                    if (PePatcher.IsPatched(exe)) return true;
                    if (File.Exists(PePatcher.GetBackupPath(exe))) return true;
                    if (File.Exists(Path.Combine(buildDir, "phoenix.dll"))) return true;
                    if (File.Exists(Path.Combine(buildDir, "phoenix.dll.orig"))) return true;
                    if (File.Exists(Path.Combine(buildDir, "phxcord-version.txt"))) return true;
                }
                if (Directory.Exists(install.SunbirdHome)) return true;
            }
            if (HasEmberAutoRunEntry()) return true;
            if (Directory.Exists(SunbirdBinDir)) return true;
            if (HasLegacyPhxCordCert()) return true;
            return false;
        }

        public static string GetActiveThemeFile(DiscordInstall install)
        {
            if (install == null) return null;
            try
            {
                string path = Path.Combine(install.SunbirdHome, "themes.json");
                if (!File.Exists(path)) return null;
                var map = ParseJsonDict(File.ReadAllText(path, Encoding.UTF8));
                if (map != null && map.ContainsKey("active") && map["active"] != null)
                {
                    string active = Convert.ToString(map["active"]).Trim();
                    if (!string.IsNullOrEmpty(active) &&
                        File.Exists(Path.Combine(install.SunbirdHome, "themes", active)))
                    {
                        return active;
                    }
                }
            }
            catch { }
            return null;
        }

        public static bool IsDiscordRunning(DiscordInstall install)
        {
            if (install == null) return false;
            string[] names = new[]
            {
                Path.GetFileNameWithoutExtension(install.ExePath),
                "Discord", "DiscordCanary", "DiscordPTB", "DiscordDevelopment"
            };
            foreach (string exeName in new HashSet<string>(names, StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(exeName)) continue;
                try
                {
                    var procs = Process.GetProcessesByName(exeName);
                    foreach (var p in procs)
                    {
                        try
                        {
                            string path = TryGetProcessExecutablePath(p);
                            if (!string.IsNullOrEmpty(path) &&
                                (IsPathUnderDirectory(path, install.SavedPath) || IsPathUnderDirectory(path, install.AppDir)))
                            {
                                return true;
                            }
                        }
                        catch { }
                        finally { p.Dispose(); }
                    }
                }
                catch { }
            }
            return false;
        }

        public static void CloseDiscordProcesses(DiscordInstall install)
        {
            if (install == null) return;
            string[] names = new[]
            {
                Path.GetFileNameWithoutExtension(install.ExePath),
                "Discord", "DiscordCanary", "DiscordPTB", "DiscordDevelopment",
                "discord_media", "Discord Helper (Crash Handler)",
                "DiscordHookHelper", "DiscordHookHelper64", "DiscordSystemHelper",
                "video-codec-probe", "updater_bootstrap", "Update"
            };
            var targets = new List<Process>();
            foreach (string n in new HashSet<string>(names, StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(n)) continue;
                try
                {
                    foreach (var p in Process.GetProcessesByName(n))
                    {
                        bool match = false;
                        try
                        {
                            string path = TryGetProcessExecutablePath(p);
                            if (!string.IsNullOrEmpty(path) &&
                                (IsPathUnderDirectory(path, install.SavedPath) || IsPathUnderDirectory(path, install.AppDir)))
                            {
                                match = true;
                            }
                        }
                        catch { }
                        if (match) targets.Add(p);
                        else p.Dispose();
                    }
                }
                catch { }
            }

            int killed = 0;
            foreach (var p in targets)
            {
                try { p.Kill(); killed++; } catch { }
            }
            foreach (var p in targets)
            {
                try { p.WaitForExit(5000); } catch { }
                p.Dispose();
            }
            if (killed > 0)
            {
                // 安裝器主動關閉或重啟 Discord 不算異常閃退，清除異常啟動計數避免誤觸安全模式喔
                try
                {
                    if (!string.IsNullOrEmpty(install.SunbirdHome))
                    {
                        File.Delete(Path.Combine(install.SunbirdHome, "unclean-starts"));
                    }
                }
                catch { }
            }
            Thread.Sleep(400);
        }

        public static byte[] DownloadBytes(string url, int timeoutMs = 45000)
        {
            Exception lastErr = null;
            int[] backoffs = new[] { 600, 1500 };
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "GET";
                    req.UserAgent = "Ember/2.4";
                    req.Timeout = timeoutMs;
                    req.ReadWriteTimeout = timeoutMs;
                    req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;

                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var stream = resp.GetResponseStream())
                    {
                        if (stream == null) throw new IOException("Empty HTTP response from " + url);
                        int cap = (resp.ContentLength > 0 && resp.ContentLength < 128L * 1024 * 1024)
                            ? (int)resp.ContentLength
                            : 65536;
                        using (var ms = new MemoryStream(cap))
                        {
                            byte[] buf = new byte[65536];
                            int read;
                            while ((read = stream.Read(buf, 0, buf.Length)) > 0)
                            {
                                ms.Write(buf, 0, read);
                            }
                            return ms.ToArray();
                        }
                    }
                }
                catch (WebException wex)
                {
                    lastErr = wex;
                    var httpResp = wex.Response as HttpWebResponse;
                    if (httpResp != null)
                    {
                        int code = (int)httpResp.StatusCode;
                        if (code >= 400 && code < 500 && code != 408 && code != 429) throw;
                    }
                    if (attempt < backoffs.Length) Thread.Sleep(backoffs[attempt]);
                }
                catch (IOException iex)
                {
                    lastErr = iex;
                    if (attempt < backoffs.Length) Thread.Sleep(backoffs[attempt]);
                }
            }
            throw lastErr ?? new IOException("Download failed: " + url);
        }

        public static string DownloadText(string url, int timeoutMs = 20000)
        {
            return Encoding.UTF8.GetString(DownloadBytes(url, timeoutMs));
        }

        private static bool ContainsAscii(byte[] haystack, string needle)
        {
            byte[] pat = Encoding.ASCII.GetBytes(needle);
            if (pat.Length == 0 || haystack.Length < pat.Length) return false;
            byte first = pat[0];
            int limit = haystack.Length - pat.Length;
            int pos = 0;
            while (pos <= limit)
            {
                int idx = Array.IndexOf(haystack, first, pos, limit - pos + 1);
                if (idx < 0) return false;
                bool ok = true;
                for (int j = 1; j < pat.Length; j++)
                {
                    if (haystack[idx + j] != pat[j])
                    {
                        ok = false;
                        break;
                    }
                }
                if (ok) return true;
                pos = idx + 1;
            }
            return false;
        }

        private static void ReplaceFileSafe(string dest, byte[] bytes)
        {
            string dir = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string tmp = dest + ".new";
            string old = dest + ".old";
            Exception lastErr = null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                try
                {
                    File.WriteAllBytes(tmp, bytes);

                    try { if (File.Exists(old)) File.Delete(old); } catch { }
                    if (File.Exists(dest))
                    {
                        try
                        {
                            File.Move(dest, old);
                        }
                        catch
                        {
                            File.Copy(tmp, dest, true);
                            try { File.Delete(tmp); } catch { }
                            return;
                        }
                    }
                    try
                    {
                        File.Move(tmp, dest);
                    }
                    catch
                    {
                        if (File.Exists(old) && !File.Exists(dest))
                        {
                            try { File.Move(old, dest); } catch { }
                        }
                        try { File.Delete(tmp); } catch { }
                        throw;
                    }
                    try { if (File.Exists(old)) File.Delete(old); } catch { }
                    return;
                }
                catch (IOException ex)
                {
                    lastErr = ex;
                    if (attempt < 5) Thread.Sleep(250);
                }
                catch (UnauthorizedAccessException ex)
                {
                    lastErr = ex;
                    if (attempt < 5) Thread.Sleep(250);
                }
            }
            throw lastErr ?? new IOException("Failed to write file: " + dest);
        }

        public static string FormatFriendlyError(Exception ex, UiLang lang)
        {
            bool zh = (lang == UiLang.ZhTW);
            if (ex == null) return zh ? "未知錯誤。" : "Unknown error.";
            string raw = ex.Message ?? ex.ToString();
            if (ex is UnauthorizedAccessException ||
                raw.IndexOf("being used by another process", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("access to the path", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return zh
                    ? "檔案目前被佔用或權限不足。\n請先從右下角系統匣完全結束 Discord、暫時放行防毒軟體（或 Windows Defender），再重試；若 Discord 安裝於 Program Files，請以系統管理員身分執行 Ember.exe。\n\n詳細訊息：" + raw
                    : "File is locked or access was denied.\nFully quit Discord from the system tray, allow Ember/phoenix.dll in your antivirus (or Windows Defender), and retry. If Discord is in Program Files, run Ember.exe as Administrator.\n\nDetails: " + raw;
            }
            if (ex is WebException ||
                raw.IndexOf("remote name could not be resolved", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("SSL/TLS", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return zh
                    ? "網路連線失敗，無法下載插件引擎。\n請檢查網路連線、VPN／代理伺服器或防火牆是否擋住 assets.sunbird.tools、plugins.sunbird.tools 或 github.com。\n\n詳細訊息：" + raw
                    : "Network error while downloading engine or plugins.\nCheck your internet connection, VPN/proxy, or firewall access to assets.sunbird.tools, plugins.sunbird.tools, and github.com.\n\nDetails: " + raw;
            }
            if (ex is InvalidDataException &&
                (raw.IndexOf("integrity", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 raw.IndexOf("hash", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 raw.IndexOf("invalid", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return zh
                    ? "下載的檔案不完整或校驗失敗。\n可能是網路中斷或防毒攔截，請稍後點擊「修復」重新下載。\n\n詳細訊息：" + raw
                    : "Downloaded file failed integrity verification.\nThis is usually caused by a dropped download or antivirus interference. Click Repair to retry.\n\nDetails: " + raw;
            }
            return raw;
        }

        public static List<string> GetMissingThemeComponents(DiscordInstall install)
        {
            var missing = new List<string>();
            if (install == null) return missing;
            string pluginsDir = Path.Combine(install.SunbirdHome, "plugins");
            var preset = LoadPreset();
            if (preset.wasmPlugins != null)
            {
                foreach (var p in preset.wasmPlugins)
                {
                    if (!File.Exists(Path.Combine(pluginsDir, p.name + ".wasm")))
                    {
                        missing.Add(p.name + ".wasm");
                    }
                }
            }
            if (preset.jsPlugins != null)
            {
                foreach (var js in preset.jsPlugins)
                {
                    if (!File.Exists(Path.Combine(pluginsDir, js.file)))
                    {
                        missing.Add(js.file);
                    }
                }
            }
            return missing;
        }

        public static List<string> GetDisabledThemePlugins(DiscordInstall install)
        {
            var disabledOut = new List<string>();
            if (install == null) return disabledOut;
            string pluginsJson = Path.Combine(install.SunbirdHome, "plugins.json");
            if (!File.Exists(pluginsJson)) return disabledOut;
            try
            {
                var doc = ParseJsonDict(File.ReadAllText(pluginsJson, Encoding.UTF8));
                if (doc == null || !doc.ContainsKey("disabled")) return disabledOut;
                var list = doc["disabled"] as System.Collections.ArrayList;
                if (list == null) return disabledOut;
                var required = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "desktop-themes", "shader-background", "ember-theme"
                };
                foreach (object o in list)
                {
                    string name = Convert.ToString(o);
                    if (!string.IsNullOrEmpty(name) && required.Contains(name))
                    {
                        disabledOut.Add(name);
                    }
                }
            }
            catch { }
            return disabledOut;
        }

        // 若使用者不小心把主題相依插件關掉了，在上傳背景圖或自動修復時溫柔幫它重新啟用喔
        public static void EnsurePluginsEnabled(DiscordInstall install, params string[] pluginNames)
        {
            if (install == null || pluginNames == null || pluginNames.Length == 0) return;
            string pluginsJson = Path.Combine(install.SunbirdHome, "plugins.json");
            if (!File.Exists(pluginsJson)) return;
            try
            {
                var doc = ParseJsonDict(File.ReadAllText(pluginsJson, Encoding.UTF8));
                if (doc == null || !doc.ContainsKey("disabled")) return;
                var list = doc["disabled"] as System.Collections.ArrayList;
                if (list == null || list.Count == 0) return;
                var toEnable = new HashSet<string>(pluginNames, StringComparer.OrdinalIgnoreCase);
                var kept = new System.Collections.ArrayList();
                bool changed = false;
                foreach (object o in list)
                {
                    string n = Convert.ToString(o);
                    if (!string.IsNullOrEmpty(n) && toEnable.Contains(n))
                    {
                        changed = true;
                    }
                    else
                    {
                        kept.Add(o);
                    }
                }
                if (changed)
                {
                    doc["disabled"] = kept;
                    var ser = new JavaScriptSerializer();
                    WriteUtf8NoBom(pluginsJson, ser.Serialize(doc) + "\n");
                }
            }
            catch { }
        }

        public static int EnsureThemeSupportInstalled(DiscordInstall install, UiLang lang, Action<int, string> report)
        {
            if (install == null) return 0;
            bool zh = (lang == UiLang.ZhTW);
            EnsurePluginsEnabled(install, "desktop-themes", "shader-background", "ember-theme");
            var missing = GetMissingThemeComponents(install);
            if (missing.Count == 0) return 0;

            string pluginsDir = Path.Combine(install.SunbirdHome, "plugins");
            Directory.CreateDirectory(pluginsDir);
            var preset = LoadPreset();
            int installedNow = 0;

            bool needWasm = false;
            foreach (var p in preset.wasmPlugins)
            {
                if (!File.Exists(Path.Combine(pluginsDir, p.name + ".wasm"))) { needWasm = true; break; }
            }

            if (needWasm)
            {
                if (report != null) report(20, zh ? "偵測到缺少背景主題引擎，正在自動補裝…" : "Missing theme engine detected, installing automatically...");
                string channelBase = AssetsBase;
                string loaderVersion = "0";
                Dictionary<string, object> wasmCrcs = null;
                try
                {
                    // 跟 Install() 保持一致：只有使用者的 Discord 比穩定版更新時才切 prerelease，避免版本錯配喔
                    string stablePin = TryReadPinnedWin64Version(AssetsBase);
                    if (!string.IsNullOrEmpty(stablePin) &&
                        !string.IsNullOrEmpty(install.Version) &&
                        CompareDottedVersion(install.Version, stablePin) > 0)
                    {
                        string prePin = TryReadPinnedWin64Version(AssetsBase + "/prerelease");
                        if (!string.IsNullOrEmpty(prePin) && CompareDottedVersion(prePin, stablePin) > 0)
                        {
                            channelBase = AssetsBase + "/prerelease";
                        }
                    }
                    string versionRaw = null;
                    try { versionRaw = DownloadText(channelBase + "/version.json", 15000); }
                    catch
                    {
                        try { versionRaw = DownloadText(ReleasesBase + "/version.json", 15000); } catch { }
                    }
                    var manifest = !string.IsNullOrEmpty(versionRaw) ? ParseJsonDict(versionRaw) : null;
                    if (manifest != null)
                    {
                        loaderVersion = manifest.ContainsKey("loader") ? Convert.ToString(manifest["loader"]) : "0";
                        wasmCrcs = manifest.ContainsKey("wasm_plugins") ? (manifest["wasm_plugins"] as Dictionary<string, object>) : null;
                    }
                }
                catch { }
                var registry = FetchRegistry(loaderVersion);
                var tasks = new List<Task>();
                foreach (var item in preset.wasmPlugins)
                {
                    var p = item;
                    string destWasm = Path.Combine(pluginsDir, p.name + ".wasm");
                    if (File.Exists(destWasm)) continue;
                    tasks.Add(Task.Run(delegate
                    {
                        if (string.Equals(p.source, "registry", StringComparison.OrdinalIgnoreCase))
                        {
                            RegistryEntry entry;
                            if (!registry.TryGetValue(p.name, out entry)) return;
                            byte[] bytes = DownloadBytes(entry.Url, 45000);
                            if (!string.Equals(Sha256Hex(bytes), entry.Sha256, StringComparison.OrdinalIgnoreCase))
                            {
                                throw new InvalidDataException("Plugin hash mismatch: " + p.name);
                            }
                            ReplaceFileSafe(destWasm, bytes);
                            Interlocked.Increment(ref installedNow);
                        }
                        else
                        {
                            uint? expectedCrc = ReadUint(wasmCrcs, p.name);
                            byte[] bytes = DownloadBytes(channelBase + "/plugins/" + p.name + ".wasm", 45000);
                            if (expectedCrc.HasValue && Crc32.Compute(bytes) != expectedCrc.Value)
                            {
                                throw new InvalidDataException("Plugin integrity check failed: " + p.name);
                            }
                            ReplaceFileSafe(destWasm, bytes);
                            Interlocked.Increment(ref installedNow);
                        }
                    }));
                }
                try
                {
                    Task.WaitAll(tasks.ToArray());
                }
                catch (AggregateException aex)
                {
                    throw aex.Flatten().InnerException ?? aex;
                }
            }

            if (preset.jsPlugins != null)
            {
                if (report != null) report(80, zh ? "正在補齊外觀調色盤插件…" : "Installing appearance palette helper...");
                foreach (var js in preset.jsPlugins)
                {
                    string destJs = Path.Combine(pluginsDir, js.file);
                    if (File.Exists(destJs)) continue;
                    string rawCode = LoadEmbeddedOrFile(js.file, Path.Combine("payload", "plugins", js.file));
                    WriteUtf8NoBom(destJs, LocalizeJsPlugin(rawCode, lang));
                    installedNow++;
                }
            }
            if (report != null) report(100, zh ? "背景相依元件已補齊。" : "Theme components ready.");
            return installedNow;
        }

        public static string BuildDiagnosticsReport(DiscordInstall install, UiLang lang, out bool hasAutoFixableIssues)
        {
            bool zh = (lang == UiLang.ZhTW);
            hasAutoFixableIssues = false;
            var sb = new StringBuilder();
            sb.AppendLine(zh ? "=== Ember 環境與疑難排解診斷 ===" : "=== Ember Environment Diagnostics ===");
            sb.AppendLine(string.Format("{0}: Windows x64 ({1}) / .NET {2}",
                zh ? "系統環境" : "System",
                Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit (NOT SUPPORTED)",
                Environment.Version));

            if (install == null)
            {
                bool hasClassic = HasLegacyElectronDiscord();
                sb.AppendLine(zh
                    ? (hasClassic
                        ? "[!] Discord Phoenix：未找到（偵測到你安裝的是舊版 Electron Discord，請先升級至 Phoenix 新版，或點「手動選擇」指定路徑）"
                        : "[!] Discord Phoenix：未找到（請先安裝並開啟過一次 Discord Phoenix，或點「手動選擇」指定路徑）")
                    : (hasClassic
                        ? "[!] Discord Phoenix: Not found (Classic Electron Discord detected; Phoenix is required, or use Browse)"
                        : "[!] Discord Phoenix: Not found (install & run Discord Phoenix once, or use Browse)"));
            }
            else
            {
                sb.AppendLine(string.Format("[OK] Discord Phoenix: {0} ({1})", install.DisplayName, install.AppDir));
                try
                {
                    string peInfo = PePatcher.ValidateTarget(install.ExePath);
                    sb.AppendLine(string.Format("[OK] {0}: {1}", zh ? "主程式結構檢查" : "Executable PE Check", peInfo));
                }
                catch (Exception peEx)
                {
                    sb.AppendLine(string.Format("[!] {0}: {1}", zh ? "主程式結構異常" : "Executable PE Error", peEx.Message));
                }
                bool launcherMode = IsLauncherModeInstalled(install);
                bool patched = PePatcher.IsPatched(install.ExePath);
                bool hasBak = File.Exists(PePatcher.GetBackupPath(install.ExePath));
                bool hasDll = launcherMode
                    ? File.Exists(Path.Combine(install.SunbirdHome, "phoenix.dll"))
                    : File.Exists(Path.Combine(install.AppDir, "phoenix.dll"));
                if (launcherMode && !patched)
                {
                    sb.AppendLine(zh
                        ? "[OK] 載入模式：無損啟動模式（Discord.exe 保持官方原版數位簽章，完整支援 Krisp AI 降噪）"
                        : "[OK] Load Mode: Non-modifying launcher (official Discord.exe signature & Krisp intact)");
                }
                else
                {
                    sb.AppendLine(string.Format("[{0}] {1}: launcher={2}, patched={3}, phoenix.dll={4}, backup={5}",
                        ((launcherMode || patched) && hasDll) ? "OK" : "!",
                        zh ? "核心注入狀態" : "Core Status",
                        launcherMode, patched, hasDll, hasBak));
                }

                // Check launcher_settings.toml distribution
                string launcherToml = Path.Combine(install.SavedPath, "launcher_settings.toml");
                if (File.Exists(launcherToml))
                {
                    try
                    {
                        string toml = File.ReadAllText(launcherToml, Encoding.UTF8);
                        if (toml.IndexOf("distribution = \"legacy\"", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            hasAutoFixableIssues = true;
                            sb.AppendLine(zh
                                ? "[!] 啟動器設定：目前指向舊版 legacy（可一鍵修正為 phoenix）"
                                : "[!] Launcher setting: set to legacy instead of phoenix (auto-fixable)");
                        }
                        else
                        {
                            sb.AppendLine(zh ? "[OK] 啟動器設定：正常指向 Phoenix" : "[OK] Launcher setting: Phoenix");
                        }
                    }
                    catch { }
                }

                // Check Safe Mode lock (unclean-starts >= 2)
                string uncleanPath = Path.Combine(install.SunbirdHome, "unclean-starts");
                if (File.Exists(uncleanPath))
                {
                    try
                    {
                        int cnt = 0;
                        int.TryParse(File.ReadAllText(uncleanPath).Trim(), out cnt);
                        if (cnt >= 2)
                        {
                            hasAutoFixableIssues = true;
                            sb.AppendLine(zh
                                ? string.Format("[!] 安全模式鎖定：偵測到連續異常啟動 ({0})，插件可能被暫時停用（可一鍵重置）", cnt)
                                : string.Format("[!] Safe Mode triggered (unclean-starts={0}): plugins paused (auto-fixable)", cnt));
                        }
                    }
                    catch { }
                }

                // Check missing or disabled theme plugins if a theme is active
                string activeTheme = GetActiveThemeFile(install);
                if (!string.IsNullOrEmpty(activeTheme))
                {
                    var missing = GetMissingThemeComponents(install);
                    var disabledTheme = GetDisabledThemePlugins(install);
                    if (missing.Count > 0)
                    {
                        hasAutoFixableIssues = true;
                        sb.AppendLine(zh
                            ? "[!] 背景主題缺少相依插件：" + string.Join(", ", missing.ToArray()) + "（可一鍵自動補齊！）"
                            : "[!] Active theme missing required plugins: " + string.Join(", ", missing.ToArray()) + " (auto-fixable!)");
                    }
                    else if (disabledTheme.Count > 0)
                    {
                        hasAutoFixableIssues = true;
                        sb.AppendLine(zh
                            ? "[!] 背景主題相依插件目前被停用：" + string.Join(", ", disabledTheme.ToArray()) + "（可一鍵自動重新啟用！）"
                            : "[!] Active theme required plugins are disabled: " + string.Join(", ", disabledTheme.ToArray()) + " (auto-fixable!)");
                    }
                    else
                    {
                        sb.AppendLine(zh
                            ? "[OK] 背景主題與相依插件完整：" + activeTheme
                            : "[OK] Active theme & required plugins OK: " + activeTheme);
                    }
                }
                else
                {
                    sb.AppendLine(zh ? "[OK] 外觀主題：原版外觀（無缺失元件）" : "[OK] Theme: Default (no missing components)");
                }

                // Check launcher shortcut/startup state or legacy EmberAuto remnants
                bool guardOk = IsAutoGuardInstalled(install);
                bool hasStaleGuardExe = !launcherMode && !guardOk && HasAnyAutoGuardRemnant(install);
                if (launcherMode)
                {
                    if (File.Exists(Path.Combine(install.SunbirdHome, "EmberAuto.exe")))
                    {
                        hasAutoFixableIssues = true;
                        sb.AppendLine(zh
                            ? "[!] 偵測到舊版 EmberAuto.exe 殘檔，可一鍵自動清理"
                            : "[!] Legacy EmberAuto.exe remnant detected (auto-fixable)");
                    }
                    else
                    {
                        sb.AppendLine(zh
                            ? "[OK] 無損啟動器：已就緒（重開機與 Discord 更新後自動生效，保留原廠簽章與 Krisp）"
                            : "[OK] Non-modifying launcher: Active (survives reboots & updates with official signature & Krisp)");
                    }
                }
                else if (hasStaleGuardExe)
                {
                    hasAutoFixableIssues = true;
                    sb.AppendLine(zh
                        ? "[!] 偵測到舊版殘留的自動重套程式（EmberAuto.exe）或啟動項，建議點修復清理以免覆蓋新版引擎"
                        : "[!] Stale legacy EmberAuto.exe or startup entry detected — run Repair to clean up");
                }
                else if (IsInstalled(install))
                {
                    sb.AppendLine(zh
                        ? "[INFO] 載入模式：相容直接寫入模式（無官方簽章／Krisp 退回標準模式；如需 Krisp 請勾選「保留原廠簽章與 Krisp 降噪」並點更新）"
                        : "[INFO] Load Mode: Direct PE-patch mode (no official signature / no Krisp; check 'Keep official signature & Krisp' and Update to switch)");
                }
            }

            // Network connectivity check
            string[] endpoints = new[]
            {
                AssetsBase + "/version.json",
                RegistryPrimary + "/index.json"
            };
            bool netOk = true;
            foreach (string ep in endpoints)
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(ep);
                    req.Method = "HEAD";
                    req.UserAgent = "Ember/2.4";
                    req.Timeout = 6000;
                    using (var resp = (HttpWebResponse)req.GetResponse()) { }
                }
                catch (WebException wex)
                {
                    var resp = wex.Response as HttpWebResponse;
                    // 若代理伺服器或 CDN 拒絕 HEAD (405)，其實伺服器是有回應且可連線的喔
                    if (resp == null || (int)resp.StatusCode != 405)
                    {
                        netOk = false;
                    }
                }
                catch
                {
                    netOk = false;
                }
            }
            sb.AppendLine(netOk
                ? (zh ? "[OK] 網路連線：可正常連線至官方插件伺服器" : "[OK] Network: Official plugin servers reachable")
                : (zh ? "[!] 網路連線：部分插件伺服器連線逾時，請檢查 VPN／代理／防火牆" : "[!] Network: Could not reach plugin servers (check VPN/proxy/firewall)"));

            return sb.ToString();
        }

        public static void AutoFixDiagnosticsIssues(DiscordInstall install, UiLang lang, Action<int, string> report)
        {
            if (install == null) return;
            // 1. Reset Safe Mode lock (unclean-starts)
            try { File.Delete(Path.Combine(install.SunbirdHome, "unclean-starts")); } catch { }
            // 2. Fix launcher_settings.toml if pointing to legacy
            string launcherToml = Path.Combine(install.SavedPath, "launcher_settings.toml");
            if (File.Exists(launcherToml))
            {
                try
                {
                    string toml = File.ReadAllText(launcherToml, Encoding.UTF8);
                    if (toml.IndexOf("distribution = \"legacy\"", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        toml = Regex.Replace(toml, @"distribution\s*=\s*""legacy""", "distribution = \"phoenix\"", RegexOptions.IgnoreCase);
                        WriteUtf8NoBom(launcherToml, toml);
                    }
                }
                catch { }
            }
            // 3. Install/re-enable any missing or disabled theme/background components if a theme is active
            if (!string.IsNullOrEmpty(GetActiveThemeFile(install)))
            {
                EnsurePluginsEnabled(install, "desktop-themes", "shader-background", "ember-theme");
                EnsureThemeSupportInstalled(install, lang, report);
            }
            // 4. Refresh active launcher routing, or clean up stale legacy EmberAuto.exe remnants
            if (IsLauncherModeInstalled(install))
            {
                InstallPersistentAutoGuard(install);
            }
            else if (HasAnyAutoGuardRemnant(install))
            {
                RemovePersistentAutoGuard(install);
            }
        }

        private static void WriteUtf8NoBom(string path, string content)
        {
            // 改採原子替換寫入，就算 Discord 正在監看 themes.json 或 .theme.css 也絕不會讀到半截檔案喔
            byte[] bytes = new UTF8Encoding(false).GetBytes(content ?? "");
            ReplaceFileSafe(path, bytes);
        }

        private static Dictionary<string, object> ParseJsonDict(string json)
        {
            var ser = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
            return ser.Deserialize<Dictionary<string, object>>(json);
        }

        private static uint? ReadUint(Dictionary<string, object> map, string key)
        {
            if (map == null || !map.ContainsKey(key) || map[key] == null) return null;
            try { return Convert.ToUInt32(map[key]); } catch { return null; }
        }

        private static int CompareSemver(string a, string b)
        {
            Version va, vb;
            if (Version.TryParse(a, out va) && Version.TryParse(b, out vb))
            {
                return va.CompareTo(vb);
            }
            return string.CompareOrdinal(a, b);
        }

        private static string DetectImageExt(byte[] bytes)
        {
            if (bytes != null && bytes.Length >= 8 &&
                bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
                bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
            {
                return ".png";
            }
            if (bytes != null && bytes.Length >= 3 &&
                bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            {
                return ".jpg";
            }
            return null;
        }

        private static string SanitizeThemeStem(string raw, string fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            var sb = new StringBuilder();
            foreach (char c in raw)
            {
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') || c == '-' || c == '_')
                {
                    sb.Append(c);
                }
                else if (c == ' ')
                {
                    sb.Append('-');
                }
            }
            string s = sb.ToString().Trim('-', '_');
            if (string.IsNullOrEmpty(s)) return fallback;
            if (s.Length > 40) s = s.Substring(0, 40);
            return s;
        }

        private static string TryParseAccentHex(string css)
        {
            // Support --accentcolor: 80, 200, 205; or --accent-color: #50c8cd;
            var hexMatch = Regex.Match(css, @"--(?:accent-color|accentcolor|accent)\s*:\s*(#[0-9a-fA-F]{6})\b", RegexOptions.IgnoreCase);
            if (hexMatch.Success)
            {
                return hexMatch.Groups[1].Value.ToLowerInvariant();
            }
            var rgbMatch = Regex.Match(css, @"--(?:accentcolor|accent-color|accent)\s*:\s*(\d{1,3})\s*,\s*(\d{1,3})\s*,\s*(\d{1,3})", RegexOptions.IgnoreCase);
            if (rgbMatch.Success)
            {
                int r, g, b;
                if (int.TryParse(rgbMatch.Groups[1].Value, out r) &&
                    int.TryParse(rgbMatch.Groups[2].Value, out g) &&
                    int.TryParse(rgbMatch.Groups[3].Value, out b) &&
                    r <= 255 && g <= 255 && b <= 255)
                {
                    return string.Format("#{0:x2}{1:x2}{2:x2}", r, g, b);
                }
            }
            return "#50c8cd";
        }

        private static string TryParseDim(string css)
        {
            var m = Regex.Match(css, @"--(?:transparencyalpha|messagetransparency)\s*:\s*([0-9]*\.?[0-9]+)", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                double val;
                if (double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                {
                    val = Math.Max(0.10, Math.Min(0.85, val));
                    return val.ToString("0.00", CultureInfo.InvariantCulture);
                }
            }
            return "0.48";
        }

        private static string TryParseCssName(string css, string fallback)
        {
            var m = Regex.Match(css, @"@name\s+([^\r\n*]+)", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                string name = m.Groups[1].Value.Trim();
                if (!string.IsNullOrEmpty(name)) return name.Replace("*/", "");
            }
            return fallback;
        }

        private static string BuildThemeFromTemplate(string displayName, string imageFile, string dim, string panel, string accentHex)
        {
            string tpl = LoadEmbeddedOrFile(
                "CustomBackground.template.css",
                Path.Combine("payload", "themes", "CustomBackground.template.css"));
            return tpl
                .Replace("{{NAME}}", displayName.Replace("\r", "").Replace("\n", "").Replace("*/", ""))
                .Replace("{{IMAGE_FILE}}", imageFile)
                .Replace("{{DIM}}", dim)
                .Replace("{{PANEL}}", panel)
                .Replace("{{ACCENT}}", accentHex);
        }

        private static string StripCssComments(string css)
        {
            if (string.IsNullOrEmpty(css)) return "";
            return Regex.Replace(css, @"/\*[\s\S]*?\*/", " ");
        }

        private static System.Drawing.Imaging.ImageCodecInfo GetJpegEncoder()
        {
            foreach (var c in System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders())
            {
                if (string.Equals(c.MimeType, "image/jpeg", StringComparison.OrdinalIgnoreCase)) return c;
            }
            return null;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        public static double GetTotalRamGb()
        {
            try
            {
                var st = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
                if (GlobalMemoryStatusEx(ref st) && st.ullTotalPhys > 0)
                {
                    return st.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                }
            }
            catch { }
            return 16.0;
        }

        // 一鍵效能優化：安裝官方減負插件（去遙測／減動畫／去廣告欄）並安全清理 Discord 過期快取、舊日誌與閒置背景殘檔喔
        public static string OptimizeDiscordPerformance(DiscordInstall install, UiLang lang, bool dryRun, Action<int, string> report)
        {
            bool zh = (lang == UiLang.ZhTW);
            if (install == null) throw new InvalidOperationException(zh ? "找不到 Discord Phoenix 安裝位置。" : "No Discord Phoenix installation found.");

            var sb = new StringBuilder();
            sb.AppendLine(zh ? "=== Ember Discord 與插件效能優化報告 ===" : "=== Ember Discord & Plugin Performance Report ===");

            string phoenixDataDir = Path.GetDirectoryName(install.SunbirdHome);
            string pluginsDir = Path.Combine(install.SunbirdHome, "plugins");
            string themesDir = Path.Combine(install.SunbirdHome, "themes");
            Directory.CreateDirectory(pluginsDir);

            // 1. 安裝官方效能減負插件（SHA-256 驗證）：no-telemetry / no-animations / no-ads
            string[] perfPlugins = new[] { "no-telemetry", "no-animations", "no-ads" };
            var missingPerf = new List<string>();
            foreach (string pn in perfPlugins)
            {
                if (!File.Exists(Path.Combine(pluginsDir, pn + ".wasm"))) missingPerf.Add(pn);
            }

            var installedNow = new List<string>();
            var failedPerf = new List<string>();
            bool perfNetError = false;
            if (missingPerf.Count > 0 && !dryRun)
            {
                if (report != null) report(15, zh ? "正在取得官方效能減負插件清單…" : "Fetching official lightweight performance plugins...");
                string loaderVer = "0";
                try
                {
                    string stampHome = Path.Combine(install.SunbirdHome, "phxcord-version.txt");
                    string stampApp = Path.Combine(install.AppDir, "phxcord-version.txt");
                    string stamp = File.Exists(stampHome) ? stampHome : stampApp;
                    if (File.Exists(stamp))
                    {
                        string raw = File.ReadAllText(stamp).Trim();
                        int bar = raw.IndexOf('|');
                        loaderVer = bar > 0 ? raw.Substring(0, bar) : raw;
                    }
                }
                catch { }
                // 離線或連線逾時時溫柔略過插件下載，絕不中斷後面的本機快取清理喔！
                Dictionary<string, RegistryEntry> reg = null;
                try
                {
                    reg = FetchRegistry(loaderVer);
                }
                catch
                {
                    perfNetError = true;
                }
                if (reg != null)
                {
                    int done = 0;
                    foreach (string pn in missingPerf)
                    {
                        RegistryEntry entry;
                        if (!reg.TryGetValue(pn, out entry))
                        {
                            failedPerf.Add(pn);
                            continue;
                        }
                        try
                        {
                            if (report != null) report(20 + done * 15, zh ? ("正在安裝減負插件：" + pn) : ("Installing: " + pn));
                            byte[] bytes = DownloadBytes(entry.Url, 30000);
                            if (string.Equals(Sha256Hex(bytes), entry.Sha256, StringComparison.OrdinalIgnoreCase))
                            {
                                ReplaceFileSafe(Path.Combine(pluginsDir, pn + ".wasm"), bytes);
                                installedNow.Add(pn);
                            }
                            else
                            {
                                failedPerf.Add(pn);
                            }
                        }
                        catch
                        {
                            failedPerf.Add(pn);
                        }
                        done++;
                    }
                }
                else
                {
                    failedPerf.AddRange(missingPerf);
                }
            }
            if (!dryRun)
            {
                EnsurePluginsEnabled(install, perfPlugins);
            }

            if (installedNow.Count > 0)
            {
                sb.AppendLine(zh
                    ? "[OK] 已安裝並啟用減負插件：" + string.Join(", ", installedNow.ToArray()) + "（阻擋遙測回傳、減少動畫重繪與移除任務廣告列）"
                    : "[OK] Installed & enabled performance plugins: " + string.Join(", ", installedNow.ToArray()));
            }
            if (!dryRun && failedPerf.Count > 0)
            {
                sb.AppendLine(zh
                    ? "[!] 部分減負插件暫無法連線下載（已安全略過，本機快取仍照常清理）：" + string.Join(", ", failedPerf.ToArray()) + (perfNetError ? "（目前離線或連線逾時）" : "")
                    : "[!] Could not download performance plugins right now (skipped safely; cache cleanup still ran): " + string.Join(", ", failedPerf.ToArray()));
            }
            else if (installedNow.Count == 0)
            {
                sb.AppendLine(zh
                    ? "[OK] 官方減負插件狀態：" + (missingPerf.Count == 0 ? "已完整啟用（no-telemetry / no-animations / no-ads）" : "待安裝：" + string.Join(", ", missingPerf.ToArray()))
                    : "[OK] Lightweight performance plugins: " + (missingPerf.Count == 0 ? "all active (no-telemetry, no-animations, no-ads)" : "pending: " + string.Join(", ", missingPerf.ToArray())));
            }

            // 2. 安全清理 Discord Phoenix 暫存快取（不動帳號、設定與聊天紀錄喔）
            if (report != null) report(68, zh ? "正在清理過期媒體快取與舊日誌…" : "Cleaning expired media cache and old logs...");
            long freedBytes = 0;
            int freedFiles = 0;

            Action<string> tryCleanFile = delegate(string fp)
            {
                try
                {
                    var fi = new FileInfo(fp);
                    if (!fi.Exists) return;
                    long sz = fi.Length;
                    if (!dryRun) File.Delete(fp);
                    freedBytes += sz;
                    freedFiles++;
                }
                catch { } // 被執行中的 Discord 鎖住的檔案安全略過
            };

            if (!string.IsNullOrEmpty(phoenixDataDir) && Directory.Exists(phoenixDataDir))
            {
                // (a) Discord media 暫存快取（avatars / 預覽圖暫存）
                string mediaDir = Path.Combine(phoenixDataDir, "media");
                if (Directory.Exists(mediaDir))
                {
                    try
                    {
                        foreach (string f in Directory.GetFiles(mediaDir, "*", SearchOption.AllDirectories))
                        {
                            tryCleanFile(f);
                        }
                    }
                    catch { }
                }

                // (b) 舊輪替日誌 (*.log.1, *.log.2, *.old) 與 Sentry 遙測佇列
                string logsDir = Path.Combine(phoenixDataDir, "logs");
                if (Directory.Exists(logsDir))
                {
                    try
                    {
                        foreach (string f in Directory.GetFiles(logsDir, "*"))
                        {
                            string fn = Path.GetFileName(f);
                            if (fn.EndsWith(".1", StringComparison.OrdinalIgnoreCase) ||
                                fn.EndsWith(".2", StringComparison.OrdinalIgnoreCase) ||
                                fn.EndsWith(".old", StringComparison.OrdinalIgnoreCase))
                            {
                                tryCleanFile(f);
                            }
                        }
                    }
                    catch { }
                }

                string sentryDir = Path.Combine(phoenixDataDir, "crashes", "sentry-queue");
                if (Directory.Exists(sentryDir))
                {
                    try
                    {
                        foreach (string f in Directory.GetFiles(sentryDir, "*", SearchOption.AllDirectories))
                        {
                            tryCleanFile(f);
                        }
                    }
                    catch { }
                }
            }

            // (c) 清理 sunbird\themes 中沒被任何 .theme.css 引用的舊背景圖片殘檔與 .tmp
            if (Directory.Exists(themesDir))
            {
                try
                {
                    var referenced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string cssFile in Directory.GetFiles(themesDir, "*.css"))
                    {
                        try
                        {
                            string txt = File.ReadAllText(cssFile, Encoding.UTF8);
                            foreach (Match m in Regex.Matches(txt, @"@image\s+([^\r\n;]+)", RegexOptions.IgnoreCase))
                            {
                                referenced.Add(m.Groups[1].Value.Trim().Trim('\'', '"'));
                            }
                        }
                        catch { }
                    }
                    foreach (string f in Directory.GetFiles(themesDir, "*"))
                    {
                        string fn = Path.GetFileName(f);
                        bool isTemp = fn.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase);
                        bool isEmberBg = fn.StartsWith("ember-bg-", StringComparison.OrdinalIgnoreCase) ||
                                         fn.StartsWith("custom-bg-", StringComparison.OrdinalIgnoreCase);
                        if (isTemp || (isEmberBg && !referenced.Contains(fn)))
                        {
                            tryCleanFile(f);
                        }
                    }
                }
                catch { }
            }

            // (d) 清理已被新版取代的舊版 phoenix-* 殘留目錄（只刪非當前使用的舊版本！）
            if (!string.IsNullOrEmpty(install.SavedPath) && Directory.Exists(install.SavedPath))
            {
                string curNorm = NormalizeDirPath(install.AppDir);
                foreach (string buildDir in EnumerateBuildDirs(install))
                {
                    if (string.Equals(NormalizeDirPath(buildDir), curNorm, StringComparison.OrdinalIgnoreCase)) continue;
                    string exeInOld = FindPhoenixExe(buildDir);
                    if (exeInOld != null && PePatcher.IsPatched(exeInOld)) continue; // 避免動到已修補的其他版本
                    try
                    {
                        long dirBytes = 0;
                        foreach (string f in Directory.GetFiles(buildDir, "*", SearchOption.AllDirectories))
                        {
                            try { dirBytes += new FileInfo(f).Length; } catch { }
                        }
                        if (!dryRun) DeleteDirectoryRetry(buildDir, 3, 100);
                        freedBytes += dirBytes;
                    }
                    catch { }
                }
            }

            if (report != null) report(100, zh ? "效能優化完成！" : "Optimization complete!");

            double freedMb = freedBytes / (1024.0 * 1024.0);
            sb.AppendLine(zh
                ? string.Format(CultureInfo.InvariantCulture, "[OK] 安全清理快取與舊日誌：{0} {1:F1} MB（{2} 個暫存檔）", dryRun ? "預估可釋放" : "已釋放", freedMb, freedFiles)
                : string.Format(CultureInfo.InvariantCulture, "[OK] Safe cache & log cleanup: {0} {1:F1} MB ({2} files)", dryRun ? "would free" : "freed", freedMb, freedFiles));

            // 3. 硬體與重負載插件個人化建議
            double ramGb = GetTotalRamGb();
            bool hasMsgLogger = File.Exists(Path.Combine(pluginsDir, "message-logger.wasm"));
            if (ramGb <= 8.5)
            {
                sb.AppendLine(zh
                    ? string.Format(CultureInfo.InvariantCulture, "[TIP] 偵測到本機記憶體約 {0:F1} GB：建議在 Discord「遊戲內嵌介面」關閉 Overlay、於「協助工具」開啟「減少動態效果」並關閉貼圖／GIF 自動播放；Ember 上傳背景圖時也會自動壓縮至 1920px 節省約 44% 顯存喔！", ramGb)
                    : string.Format(CultureInfo.InvariantCulture, "[TIP] {0:F1} GB RAM detected: disabling Discord Game Overlay and GIF/Sticker autoplay will greatly reduce frame stutters; Ember also auto-caps new wallpapers to 1920px (-44% VRAM).", ramGb));
            }
            if (hasMsgLogger)
            {
                sb.AppendLine(zh
                    ? "[TIP] 偵測到已安裝 message-logger（防撤回）：若長時間常駐覺得吃記憶體，可在插件設定限制保存上限或視需要開關。"
                    : "[TIP] message-logger is installed: if RAM grows over long sessions, consider capping its saved history or toggling when not needed.");
            }
            return sb.ToString();
        }

        private static byte[] EnsurePngOrJpg(byte[] bytes, out string ext)
        {
            ext = DetectImageExt(bytes);
            // 依據本機記憶體自動決定最佳化上限：8GB 以下機型（內顯共享記憶體）壓至 1920px 省下約 44% 顯存與解碼時間，大記憶體機型維持 2560px 喔
            try
            {
                using (var ms = new MemoryStream(bytes))
                using (var img = Image.FromStream(ms, false, false))
                {
                    bool lowRam = GetTotalRamGb() <= 8.5;
                    int maxEdge = lowRam ? 1920 : 2560;
                    long jpgQuality = lowRam ? 88L : 92L;
                    bool tooBig = img.Width > maxEdge || img.Height > maxEdge;
                    bool hasAlpha = (img.PixelFormat & System.Drawing.Imaging.PixelFormat.Alpha) != 0 &&
                                    img.PixelFormat != System.Drawing.Imaging.PixelFormat.Format32bppRgb;
                    bool heavyPng = (ext == ".png" && bytes.Length > (lowRam ? 1024 * 1024 : 2 * 1024 * 1024) && !hasAlpha);
                    if (ext != null && !tooBig && !heavyPng)
                    {
                        return bytes;
                    }

                    int dstW = img.Width;
                    int dstH = img.Height;
                    if (tooBig)
                    {
                        double scale = (double)maxEdge / Math.Max(img.Width, img.Height);
                        dstW = Math.Max(1, (int)Math.Round(img.Width * scale));
                        dstH = Math.Max(1, (int)Math.Round(img.Height * scale));
                    }

                    using (var bmp = new Bitmap(dstW, dstH, hasAlpha
                        ? System.Drawing.Imaging.PixelFormat.Format32bppArgb
                        : System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                    {
                        using (var g = Graphics.FromImage(bmp))
                        {
                            g.CompositingQuality = CompositingQuality.HighQuality;
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(img, 0, 0, dstW, dstH);
                        }
                        using (var outMs = new MemoryStream())
                        {
                            var jpgEnc = !hasAlpha ? GetJpegEncoder() : null;
                            if (jpgEnc != null)
                            {
                                using (var ep = new System.Drawing.Imaging.EncoderParameters(1))
                                {
                                    ep.Param[0] = new System.Drawing.Imaging.EncoderParameter(
                                        System.Drawing.Imaging.Encoder.Quality, jpgQuality);
                                    bmp.Save(outMs, jpgEnc, ep);
                                }
                                ext = ".jpg";
                            }
                            else
                            {
                                bmp.Save(outMs, System.Drawing.Imaging.ImageFormat.Png);
                                ext = ".png";
                            }
                            byte[] optimized = outMs.ToArray();
                            if (ext == DetectImageExt(bytes) && !tooBig && optimized.Length >= bytes.Length)
                            {
                                return bytes;
                            }
                            return optimized;
                        }
                    }
                }
            }
            catch
            {
                if (ext != null) return bytes;
                ext = null;
                return null;
            }
        }

        public static string ConvertLegacyThemeCss(string rawCss, string stem, string imageFile)
        {
            string uncommented = StripCssComments(rawCss);
            string displayName = TryParseCssName(rawCss, stem);
            string dim = TryParseDim(uncommented);
            string accent = TryParseAccentHex(uncommented);
            return BuildThemeFromTemplate(displayName, imageFile, dim, "0.38", accent);
        }

        public static string ExtractLegacyBackgroundUrl(string rawCss)
        {
            string uncommented = StripCssComments(rawCss);
            var m = Regex.Match(
                uncommented,
                @"(?:--background-image|--background|--bg-image|background-image)\s*:\s*url\(\s*['""]?(https://[^'"")\s]+)['""]?\s*\)",
                RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : null;
        }

        public static string ImportCustomTheme(string sunbirdHome, ThemeImportChoice choice, UiLang lang)
        {
            if (choice == null || choice.Kind == ThemeImportKind.None || string.IsNullOrEmpty(choice.FilePath))
            {
                return null;
            }
            bool zh = (lang == UiLang.ZhTW);
            if (!File.Exists(choice.FilePath))
            {
                throw new FileNotFoundException(zh ? "找不到選擇的檔案。" : "Selected file not found.", choice.FilePath);
            }

            string themesDir = Path.Combine(sunbirdHome, "themes");
            Directory.CreateDirectory(themesDir);

            string activeThemeFile;
            if (choice.Kind == ThemeImportKind.ImageFile)
            {
                var fi = new FileInfo(choice.FilePath);
                if (fi.Length <= 0 || fi.Length > 64L * 1024 * 1024)
                {
                    throw new InvalidDataException(zh
                        ? "背景圖片檔案為空或超過 64 MB 上限，請換一張圖片再試。"
                        : "Image file is empty or exceeds the 64 MB limit.");
                }
                byte[] rawImg = File.ReadAllBytes(choice.FilePath);
                string ext;
                byte[] imgBytes = EnsurePngOrJpg(rawImg, out ext);
                if (ext == null || imgBytes == null)
                {
                    throw new InvalidDataException(zh
                        ? "只支援 PNG、JPG/JPEG、BMP 或 GIF 格式的圖片檔。"
                        : "Only PNG, JPG/JPEG, BMP, or GIF image files are supported.");
                }
                // 使用時間戳檔名並以原子替換寫入，避免更換新圖時 Discord 貼圖快取不刷新或留下舊圖檔喔
                string imgName = "custom-bg-" + (DateTime.UtcNow.Ticks & 0xFFFFFFFFFFFFL) + ext;
                ReplaceFileSafe(Path.Combine(themesDir, imgName), imgBytes);

                string fileLabel = Path.GetFileNameWithoutExtension(choice.FilePath);
                string displayName = zh
                    ? string.Format("自訂背景（{0}）", fileLabel)
                    : string.Format("Custom Wallpaper ({0})", fileLabel);
                int dimPct = (choice.DimPercent >= 10 && choice.DimPercent <= 85) ? choice.DimPercent : 48;
                int panelPct = (choice.PanelPercent >= 0 && choice.PanelPercent <= 85) ? choice.PanelPercent : 38;
                string dimStr = (dimPct / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                string panelStr = (panelPct / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                string accentHex = (!string.IsNullOrEmpty(choice.AccentHex) &&
                    Regex.IsMatch(choice.AccentHex, @"^#[0-9a-fA-F]{6}$"))
                    ? choice.AccentHex.ToLowerInvariant()
                    : "#f97316";
                string css = BuildThemeFromTemplate(displayName, imgName, dimStr, panelStr, accentHex);
                activeThemeFile = "CustomBackground.theme.css";
                WriteUtf8NoBom(Path.Combine(themesDir, activeThemeFile), css);

                // 新主題寫妥後再清理舊版 custom-bg* 圖檔，避免資料夾越積越多喔
                try
                {
                    foreach (string oldImg in Directory.GetFiles(themesDir, "custom-bg*"))
                    {
                        if (!string.Equals(Path.GetFileName(oldImg), imgName, StringComparison.OrdinalIgnoreCase))
                        {
                            try { File.Delete(oldImg); } catch { }
                        }
                    }
                }
                catch { }
            }
            else
            {
                string rawCss = File.ReadAllText(choice.FilePath, Encoding.UTF8);
                string origName = Path.GetFileName(choice.FilePath);
                string stem = origName;
                if (stem.EndsWith(".theme.css", StringComparison.OrdinalIgnoreCase))
                {
                    stem = stem.Substring(0, stem.Length - ".theme.css".Length);
                }
                else
                {
                    stem = Path.GetFileNameWithoutExtension(stem);
                }
                string safeStem = SanitizeThemeStem(stem, "ImportedTheme");
                activeThemeFile = safeStem + ".theme.css";

                bool hasNativeShader = Regex.IsMatch(StripCssComments(rawCss), @"@shader\s+background\b", RegexOptions.IgnoreCase);
                string bgUrl = hasNativeShader ? null : ExtractLegacyBackgroundUrl(rawCss);

                if (!hasNativeShader && !string.IsNullOrEmpty(bgUrl))
                {
                    // Auto-convert BetterDiscord / Vencord BasicBackground or ClearVision theme into native GPU wallpaper theme
                    byte[] rawImg = DownloadBytes(bgUrl, 45000);
                    string ext;
                    byte[] imgBytes = EnsurePngOrJpg(rawImg, out ext);
                    if (ext == null || imgBytes == null)
                    {
                        throw new InvalidDataException(zh
                            ? "主題檔內的背景圖片連結不是有效的 PNG 或 JPG 圖片。"
                            : "The background image URL inside the theme is not a valid PNG or JPG image.");
                    }
                    string imgFile = safeStem.ToLowerInvariant() + "-bg" + ext;
                    File.WriteAllBytes(Path.Combine(themesDir, imgFile), imgBytes);

                    string convertedCss = ConvertLegacyThemeCss(rawCss, stem, imgFile);
                    WriteUtf8NoBom(Path.Combine(themesDir, activeThemeFile), convertedCss);
                }
                else
                {
                    WriteUtf8NoBom(Path.Combine(themesDir, activeThemeFile), rawCss);
                    // Also copy sibling @image <file> if present in the same directory as the imported native theme
                    string srcDir = Path.GetDirectoryName(choice.FilePath);
                    if (!string.IsNullOrEmpty(srcDir))
                    {
                        foreach (Match im in Regex.Matches(StripCssComments(rawCss), @"@image\s+([^\r\n;]+)", RegexOptions.IgnoreCase))
                        {
                            string refName = im.Groups[1].Value.Trim().Trim('\'', '"');
                            if (string.IsNullOrEmpty(refName) || refName.IndexOf("..", StringComparison.Ordinal) >= 0 ||
                                refName.IndexOf('\\') >= 0 || refName.IndexOf('/') >= 0)
                            {
                                continue;
                            }
                            string srcImg = Path.Combine(srcDir, refName);
                            if (File.Exists(srcImg))
                            {
                                File.Copy(srcImg, Path.Combine(themesDir, refName), true);
                            }
                        }
                    }
                }
            }

            var ser = new JavaScriptSerializer();
            string themesJsonPath = Path.Combine(sunbirdHome, "themes.json");
            var cfg = new Dictionary<string, object>();
            if (File.Exists(themesJsonPath))
            {
                try
                {
                    var existing = ParseJsonDict(File.ReadAllText(themesJsonPath, Encoding.UTF8));
                    if (existing != null) cfg = existing;
                }
                catch { }
            }
            cfg["active"] = activeThemeFile;
            if (!cfg.ContainsKey("quick_css")) cfg["quick_css"] = "";
            var settingsMap = cfg.ContainsKey("settings") ? (cfg["settings"] as Dictionary<string, object>) : null;
            if (settingsMap == null)
            {
                settingsMap = new Dictionary<string, object>();
                cfg["settings"] = settingsMap;
            }
            if (choice.Kind == ThemeImportKind.ImageFile)
            {
                // Fresh image upload uses the newly chosen accent & dimness cleanly
                settingsMap.Remove(activeThemeFile);
            }
            WriteUtf8NoBom(themesJsonPath, ser.Serialize(cfg));
            return activeThemeFile;
        }

        public static string ApplyVisualStudioLive(DiscordInstall install, ThemeImportChoice choice, UiLang lang)
        {
            if (install == null) throw new InvalidOperationException("No Discord installation selected.");
            Directory.CreateDirectory(install.SunbirdHome);
            Directory.CreateDirectory(Path.Combine(install.SunbirdHome, "themes"));

            // If user picked a new image or .theme.css, import and activate it immediately
            if (choice != null && choice.Kind != ThemeImportKind.None && !string.IsNullOrEmpty(choice.FilePath))
            {
                return ImportCustomTheme(install.SunbirdHome, choice, lang);
            }

            string accentHex = (choice != null && !string.IsNullOrEmpty(choice.AccentHex) &&
                Regex.IsMatch(choice.AccentHex, @"^#[0-9a-fA-F]{6}$"))
                ? choice.AccentHex.ToLowerInvariant()
                : "#f97316";
            int dimPct = (choice != null && choice.DimPercent >= 10 && choice.DimPercent <= 85)
                ? choice.DimPercent
                : 48;
            int panelPct = (choice != null && choice.PanelPercent >= 0 && choice.PanelPercent <= 85)
                ? choice.PanelPercent
                : 38;
            double dimVal = Math.Round(dimPct / 100.0, 2);
            double panelVal = Math.Round(panelPct / 100.0, 2);

            var ser = new JavaScriptSerializer();
            string themesJsonPath = Path.Combine(install.SunbirdHome, "themes.json");
            var cfg = new Dictionary<string, object>();
            if (File.Exists(themesJsonPath))
            {
                try
                {
                    var existing = ParseJsonDict(File.ReadAllText(themesJsonPath, Encoding.UTF8));
                    if (existing != null) cfg = existing;
                }
                catch { }
            }

            string active = (cfg.ContainsKey("active") && cfg["active"] != null)
                ? Convert.ToString(cfg["active"]).Trim()
                : null;
            if (!string.IsNullOrEmpty(active) &&
                File.Exists(Path.Combine(install.SunbirdHome, "themes", active)))
            {
                var settingsMap = cfg.ContainsKey("settings") ? (cfg["settings"] as Dictionary<string, object>) : null;
                if (settingsMap == null)
                {
                    settingsMap = new Dictionary<string, object>();
                    cfg["settings"] = settingsMap;
                }
                var perTheme = settingsMap.ContainsKey(active) ? (settingsMap[active] as Dictionary<string, object>) : null;
                if (perTheme == null)
                {
                    perTheme = new Dictionary<string, object>();
                    settingsMap[active] = perTheme;
                }
                perTheme["accent"] = accentHex;
                perTheme["dim"] = dimVal;
                perTheme["panel"] = panelVal;
                if (!cfg.ContainsKey("quick_css")) cfg["quick_css"] = "";
                WriteUtf8NoBom(themesJsonPath, ser.Serialize(cfg));
                return active;
            }
            else
            {
                string colorCss =
                    "/**\n" +
                    " * @name " + (lang == UiLang.ZhTW ? "Ember 配色" : "Ember Accent") + "\n" +
                    " * @description " + (lang == UiLang.ZhTW ? "Ember 自訂配色主題" : "Ember accent theme") + "\n" +
                    " * @author Ember\n" +
                    " * @version 2.2.0\n" +
                    " * @mode dark\n" +
                    " * @param accent color " + accentHex + " " + (lang == UiLang.ZhTW ? "主題配色" : "Accent") + "\n" +
                    " */\n\n" +
                    ":root {\n" +
                    "  --accent-color: var(--param-accent);\n" +
                    "  --interactive-background-hover: color-mix(in hsl, var(--param-accent) 16%, transparent);\n" +
                    "  --interactive-background-selected: color-mix(in hsl, var(--param-accent) 26%, transparent);\n" +
                    "  --interactive-background-active: color-mix(in hsl, var(--param-accent) 34%, transparent);\n" +
                    "  --interactive-accent-background-hover: color-mix(in hsl, var(--param-accent) 22%, transparent);\n" +
                    "  --interactive-accent-background-selected: color-mix(in hsl, var(--param-accent) 32%, transparent);\n" +
                    "  --background-mod-subtle: color-mix(in hsl, var(--param-accent) 12%, transparent);\n" +
                    "  --background-mod-normal: color-mix(in hsl, var(--param-accent) 20%, transparent);\n" +
                    "  --background-mod-strong: color-mix(in hsl, var(--param-accent) 28%, transparent);\n" +
                    "  --background-modifier-hover: color-mix(in hsl, var(--param-accent) 16%, transparent);\n" +
                    "  --background-modifier-selected: color-mix(in hsl, var(--param-accent) 26%, transparent);\n" +
                    "  --ui-border-color: color-mix(in hsl, var(--param-accent) 28%, transparent);\n" +
                    "  --input-border-active: var(--param-accent);\n" +
                    "}\n";
                string colorFile = "EmberColor.theme.css";
                WriteUtf8NoBom(Path.Combine(install.SunbirdHome, "themes", colorFile), colorCss);
                cfg["active"] = colorFile;
                if (!cfg.ContainsKey("quick_css")) cfg["quick_css"] = "";
                if (!cfg.ContainsKey("settings")) cfg["settings"] = new Dictionary<string, object>();
                WriteUtf8NoBom(themesJsonPath, ser.Serialize(cfg));
                return colorFile;
            }
        }

        public static void ClearActiveThemeLive(DiscordInstall install)
        {
            if (install == null) return;
            string themesJsonPath = Path.Combine(install.SunbirdHome, "themes.json");
            if (!File.Exists(themesJsonPath)) return;
            try
            {
                var ser = new JavaScriptSerializer();
                var cfg = ParseJsonDict(File.ReadAllText(themesJsonPath, Encoding.UTF8)) ?? new Dictionary<string, object>();
                cfg["active"] = null;
                cfg["quick_css"] = "";
                WriteUtf8NoBom(themesJsonPath, ser.Serialize(cfg));
            }
            catch { }
        }

        public static string LocalizeJsPlugin(string rawCode, UiLang lang)
        {
            bool isEn = (lang == UiLang.En);
            string s = rawCode.Replace("{{LANG}}", isEn ? "en" : "zh");
            s = Regex.Replace(s, @"\{\{DESC:([^|}]*)\|([^}]*)\}\}", delegate(Match m)
            {
                return isEn ? m.Groups[2].Value : m.Groups[1].Value;
            });
            return s;
        }

        /// <summary>
        /// Downgrades Sunbird's non-essential "access_gate" health check inside phoenix.dll from
        /// Kind::Critical (0) to Kind::Feature (1). Discord Phoenix 2.0.101989+ renamed/removed the
        /// closed-alpha "desktop_access_gate_blocked" screen, causing upstream Sunbird to pop up a
        /// false-alarm "Sunbird - Patch Error" dialog even when all 75+ plugin hooks succeed and the
        /// user has full official access. Real critical failures (gpui/settings/modal/gateway) stay
        /// untouched, and Discord's own ClientAccessGate is never modified.
        /// </summary>
        public static bool NormalizeAccessGateHealthSeverity(byte[] dllBytes)
        {
            if (dllBytes == null || dllBytes.Length < 0x1000) return false;
            if (dllBytes[0] != (byte)'M' || dllBytes[1] != (byte)'Z') return false;
            int pe = BitConverter.ToInt32(dllBytes, 0x3C);
            if (pe <= 0 || pe + 24 > dllBytes.Length) return false;
            if (dllBytes[pe] != (byte)'P' || dllBytes[pe + 1] != (byte)'E') return false;
            ushort nsec = BitConverter.ToUInt16(dllBytes, pe + 6);
            ushort optSz = BitConverter.ToUInt16(dllBytes, pe + 20);
            int optOff = pe + 24;
            int secOff = optOff + optSz;
            if (secOff + nsec * 40 > dllBytes.Length) return false;

            uint textVa = 0, textPtr = 0, textSize = 0;
            uint rdataVa = 0, rdataPtr = 0, rdataSize = 0;
            for (int i = 0; i < nsec; i++)
            {
                int o = secOff + i * 40;
                int len = 0;
                while (len < 8 && dllBytes[o + len] != 0) len++;
                string name = Encoding.ASCII.GetString(dllBytes, o, len);
                uint va = BitConverter.ToUInt32(dllBytes, o + 12);
                uint rs = BitConverter.ToUInt32(dllBytes, o + 16);
                uint rp = BitConverter.ToUInt32(dllBytes, o + 20);
                if (name == ".text") { textVa = va; textPtr = rp; textSize = rs; }
                else if (name == ".rdata") { rdataVa = va; rdataPtr = rp; rdataSize = rs; }
            }
            if (textSize < 64 || rdataSize < 32) return false;
            if ((long)textPtr + textSize > dllBytes.Length || (long)rdataPtr + rdataSize > dllBytes.Length) return false;

            // Collect every occurrence of ASCII "access_gate" inside .rdata
            byte[] needle = Encoding.ASCII.GetBytes("access_gate");
            var candidateRvas = new HashSet<uint>();
            uint rEnd = rdataPtr + rdataSize - (uint)needle.Length;
            for (uint p = rdataPtr; p <= rEnd; p++)
            {
                if (dllBytes[p] != needle[0] || dllBytes[p + 6] != needle[6]) continue;
                bool eq = true;
                for (int j = 1; j < needle.Length; j++)
                {
                    if (dllBytes[p + j] != needle[j]) { eq = false; break; }
                }
                if (eq)
                {
                    candidateRvas.Add(rdataVa + (p - rdataPtr));
                }
            }
            if (candidateRvas.Count == 0) return false;

            // Locate the unique .text call site:
            //   lea rcx, [rip + disp32]  -> "access_gate"
            //   ... (<= 16 bytes) ...
            //   mov edx, 11              (BA 0B 00 00 00)
            //   xor r8d, r8d             (45 31 C0)       <-- Kind::Critical (0)
            //   call health::record      (E8 rel32)       <-- target inside .text
            var patchSites = new List<int>();
            uint tEnd = textPtr + textSize - 24;
            for (uint p = textPtr; p < tEnd; p++)
            {
                if (dllBytes[p] == 0x48 && dllBytes[p + 1] == 0x8D && dllBytes[p + 2] == 0x0D)
                {
                    int disp = BitConverter.ToInt32(dllBytes, (int)p + 3);
                    long targetRva = (long)textVa + (p - textPtr) + 7L + disp;
                    if (targetRva < 0 || targetRva > uint.MaxValue) continue;
                    if (!candidateRvas.Contains((uint)targetRva)) continue;

                    int scanLimit = Math.Min((int)(textPtr + textSize - 13), (int)p + 24);
                    for (int q = (int)p + 7; q <= scanLimit; q++)
                    {
                        if (dllBytes[q] == 0xBA && dllBytes[q + 1] == 0x0B &&
                            dllBytes[q + 2] == 0x00 && dllBytes[q + 3] == 0x00 && dllBytes[q + 4] == 0x00 &&
                            dllBytes[q + 5] == 0x45 && dllBytes[q + 6] == 0x31 && dllBytes[q + 7] == 0xC0 &&
                            dllBytes[q + 8] == 0xE8)
                        {
                            int rel = BitConverter.ToInt32(dllBytes, q + 9);
                            long callDest = (long)(q + 8) + 5L + rel;
                            if (callDest >= textPtr && callDest < (long)textPtr + textSize)
                            {
                                patchSites.Add(q + 5);
                                break;
                            }
                        }
                    }
                }
            }

            if (patchSites.Count != 1) return false;

            int site = patchSites[0];
            // Replace `xor r8d, r8d` (Kind::Critical = 0) with `mov r8b, 1` (Kind::Feature = 1)
            dllBytes[site] = 0x41;
            dllBytes[site + 1] = 0xB0;
            dllBytes[site + 2] = 0x01;
            // Clear PE optional header CheckSum
            if (optOff + 68 <= dllBytes.Length)
            {
                dllBytes[optOff + 64] = 0;
                dllBytes[optOff + 65] = 0;
                dllBytes[optOff + 66] = 0;
                dllBytes[optOff + 67] = 0;
            }
            return true;
        }

        private static uint AlignUpU32(uint v, uint align)
        {
            if (align <= 1) return v;
            uint rem = v % align;
            return rem == 0 ? v : v + (align - rem);
        }

        // 支援包含索引暫存器的完整 SIB 定址（例如 [rsp + rax + 0x58]），避免漏掉搜尋框 placeholder 等第二處使用喔
        private static bool DecodeMemStore(byte[] d, int pos, out int srcReg, out int baseReg, out int indexReg, out int scale, out int disp, out int insLen)
        {
            srcReg = baseReg = disp = insLen = 0;
            indexReg = -1;
            scale = 0;
            if (pos + 4 >= d.Length) return false;
            byte rex = d[pos];
            // REX.W (0x48..0x4F) + 0x89 (mov r/m64, r64)
            if ((rex & 0xF8) != 0x48 || d[pos + 1] != 0x89) return false;
            byte modrm = d[pos + 2];
            int mod = (modrm >> 6) & 3;
            if (mod == 3) return false;
            int reg = (((rex & 4) != 0) ? 8 : 0) | ((modrm >> 3) & 7);
            int rm = (((rex & 1) != 0) ? 8 : 0) | (modrm & 7);
            int p = pos + 3;
            if ((rm & 7) == 4)
            {
                if (p >= d.Length) return false;
                byte sib = d[p++];
                int sc = (sib >> 6) & 3;
                int idx = (((rex & 2) != 0) ? 8 : 0) | ((sib >> 3) & 7);
                int bas = (((rex & 1) != 0) ? 8 : 0) | (sib & 7);
                if (mod == 0 && (bas & 7) == 5) return false;
                rm = bas;
                if (idx != 4)
                {
                    indexReg = idx;
                    scale = sc;
                }
            }
            else if (mod == 0 && (rm & 7) == 5)
            {
                return false; // RIP-relative
            }
            if (mod == 0) { disp = 0; }
            else if (mod == 1) { if (p >= d.Length) return false; disp = (sbyte)d[p++]; }
            else { if (p + 4 > d.Length) return false; disp = BitConverter.ToInt32(d, p); p += 4; }
            srcReg = reg;
            baseReg = rm;
            insLen = p - pos;
            return true;
        }

        private static bool DecodeMemImm64(byte[] d, int pos, out int baseReg, out int indexReg, out int scale, out int disp, out int immOff, out int immVal)
        {
            baseReg = disp = immOff = immVal = 0;
            indexReg = -1;
            scale = 0;
            if (pos + 7 >= d.Length) return false;
            byte rex = d[pos];
            // REX.W (0x48..0x4B) + 0xC7 /0 (mov qword ptr [mem], imm32)
            if ((rex & 0xFC) != 0x48) return false;
            if (d[pos + 1] != 0xC7) return false;
            byte modrm = d[pos + 2];
            int mod = (modrm >> 6) & 3;
            if (mod == 3 || ((modrm >> 3) & 7) != 0) return false;
            int rm = (((rex & 1) != 0) ? 8 : 0) | (modrm & 7);
            int p = pos + 3;
            if ((rm & 7) == 4)
            {
                if (p >= d.Length) return false;
                byte sib = d[p++];
                int sc = (sib >> 6) & 3;
                int idx = (((rex & 2) != 0) ? 8 : 0) | ((sib >> 3) & 7);
                int bas = (((rex & 1) != 0) ? 8 : 0) | (sib & 7);
                if (mod == 0 && (bas & 7) == 5) return false;
                rm = bas;
                if (idx != 4)
                {
                    indexReg = idx;
                    scale = sc;
                }
            }
            else if (mod == 0 && (rm & 7) == 5)
            {
                return false;
            }
            if (mod == 0) { disp = 0; }
            else if (mod == 1) { if (p >= d.Length) return false; disp = (sbyte)d[p++]; }
            else { if (p + 4 > d.Length) return false; disp = BitConverter.ToInt32(d, p); p += 4; }
            if (p + 4 > d.Length) return false;
            baseReg = rm;
            immOff = p;
            immVal = BitConverter.ToInt32(d, p);
            return true;
        }

        // 找出同一個 LEA 字串指標的所有長度立即值（含 LLVM 重複使用暫存器展開的第二處，徹底防止 UTF-8 截斷閃退！）
        private static List<int> FindAllStrLenImmOffsets(byte[] d, int leaOff, int origLen, int textMin, int textMax)
        {
            var results = new List<int>(2);
            byte b0 = d[leaOff];
            byte modrm = d[leaOff + 2];
            int leaReg = (((b0 & 4) != 0) ? 8 : 0) | ((modrm >> 3) & 7);

            // Case 1: Immediate store `mov [mem], leaReg` followed by `mov qword [mem+8], origLen`
            int sReg, sBase, sIdx, sScale, sDisp, sLen;
            if (DecodeMemStore(d, leaOff + 7, out sReg, out sBase, out sIdx, out sScale, out sDisp, out sLen) && sReg == leaReg)
            {
                int scanStart = leaOff + 7 + sLen;
                int scanEnd = Math.Min(textMax - 8, scanStart + 44);
                for (int k = scanStart; k < scanEnd; k++)
                {
                    int b2, ix2, sc2, d2, iOff, iVal;
                    if (DecodeMemImm64(d, k, out b2, out ix2, out sc2, out d2, out iOff, out iVal) &&
                        b2 == sBase && ix2 == sIdx && sc2 == sScale && d2 == sDisp + 8 && iVal == origLen)
                    {
                        results.Add(iOff);
                        break;
                    }
                }

                // 繼續往後掃描同函式內是否再次把同一個 leaReg 寫入其他欄位並搭配原始長度
                // （非揮發性暫存器 rbx/rbp/rsi/rdi/r12..r15 可能被 LLVM 溢寫到 [rbp+disp] 再載回，保留 +8192B 涵蓋大型彈窗；
                //   揮發性暫存器限制在 +512B 涵蓋同一基本區塊／工具列複用，同時大幅縮窄跨區塊誤判範圍）
                if (results.Count > 0)
                {
                    bool isCalleeSaved = (leaReg == 3 || leaReg == 5 || leaReg == 6 || leaReg == 7 || leaReg >= 12);
                    int reuseSpan = isCalleeSaved ? 8192 : 512;
                    int reuseEnd = Math.Min(textMax - 12, leaOff + reuseSpan);
                    for (int q = scanStart; q < reuseEnd; q++)
                    {
                        if (d[q] == 0xCC && d[q + 1] == 0xCC) break; // 函式結尾填充
                        if ((d[q] == 0x48 || d[q] == 0x4C) && d[q + 1] == 0x8D && (d[q + 2] & 0xC7) == 0x05)
                        {
                            int qReg = (((d[q] & 4) != 0) ? 8 : 0) | ((d[q + 2] >> 3) & 7);
                            if (qReg == leaReg) break; // leaReg 已被重新載入其他位址
                        }
                        if ((d[q] == 0x48 || d[q] == 0x49) && d[q + 1] >= 0xB8 && d[q + 1] <= 0xBF)
                        {
                            int qReg = (((d[q] & 1) != 0) ? 8 : 0) | (d[q + 1] - 0xB8);
                            if (qReg == leaReg) break; // leaReg 已被 mov reg, imm64 覆寫
                        }

                        int r2, b2, ix2, sc2, d2, sl2;
                        if (DecodeMemStore(d, q, out r2, out b2, out ix2, out sc2, out d2, out sl2) && r2 == leaReg)
                        {
                            int kEnd = Math.Min(textMax - 8, q + sl2 + 64);
                            for (int k = q + sl2; k < kEnd; k++)
                            {
                                int mb, mix, msc, md, mOff, mVal;
                                if (DecodeMemImm64(d, k, out mb, out mix, out msc, out md, out mOff, out mVal) &&
                                    mb == b2 && mix == ix2 && msc == sc2 && md == d2 + 8 && mVal == origLen)
                                {
                                    if (!results.Contains(mOff)) results.Add(mOff);
                                    break;
                                }
                            }
                        }
                    }
                    return results;
                }
            }

            // Case 2: Register ABI pairs (rcx/edx|eax, rdx/r8d, r8/r9d, r9/[rsp+0x20], r12/eax|r15d)
            int back = Math.Max(textMin, leaOff - 24);
            int fwd = Math.Min(textMax - 8, leaOff + 30);
            if (leaReg == 1) // rcx -> edx (BA) or eax (B8)
            {
                for (int k = leaOff + 7; k < fwd; k++)
                {
                    if ((d[k] == 0xBA || d[k] == 0xB8) && BitConverter.ToInt32(d, k + 1) == origLen)
                    {
                        results.Add(k + 1);
                        return results;
                    }
                }
                for (int k = leaOff - 1; k >= back; k--)
                {
                    if ((d[k] == 0xBA || d[k] == 0xB8) && BitConverter.ToInt32(d, k + 1) == origLen)
                    {
                        results.Add(k + 1);
                        return results;
                    }
                }
            }
            else if (leaReg == 2) // rdx -> r8d (41 B8)
            {
                for (int k = leaOff + 7; k < fwd; k++)
                {
                    if (d[k] == 0x41 && d[k + 1] == 0xB8 && BitConverter.ToInt32(d, k + 2) == origLen)
                    {
                        results.Add(k + 2);
                        return results;
                    }
                }
                for (int k = leaOff - 2; k >= back; k--)
                {
                    if (d[k] == 0x41 && d[k + 1] == 0xB8 && BitConverter.ToInt32(d, k + 2) == origLen)
                    {
                        results.Add(k + 2);
                        return results;
                    }
                }
            }
            else if (leaReg == 8) // r8 -> r9d (41 B9)
            {
                for (int k = leaOff + 7; k < fwd; k++)
                {
                    if (d[k] == 0x41 && d[k + 1] == 0xB9 && BitConverter.ToInt32(d, k + 2) == origLen)
                    {
                        results.Add(k + 2);
                        return results;
                    }
                }
                for (int k = leaOff - 2; k >= back; k--)
                {
                    if (d[k] == 0x41 && d[k + 1] == 0xB9 && BitConverter.ToInt32(d, k + 2) == origLen)
                    {
                        results.Add(k + 2);
                        return results;
                    }
                }
            }
            else if (leaReg == 9) // r9 -> [rsp+0x20]
            {
                for (int k = back; k < fwd; k++)
                {
                    int b2, ix2, sc2, d2, iOff, iVal;
                    if (DecodeMemImm64(d, k, out b2, out ix2, out sc2, out d2, out iOff, out iVal) &&
                        b2 == 4 && ix2 == -1 && d2 == 0x20 && iVal == origLen)
                    {
                        results.Add(iOff);
                        return results;
                    }
                }
            }
            else if (leaReg == 12) // r12 (update_state / tabs) -> mov eax, origLen or mov r15d, origLen right before
            {
                for (int k = leaOff - 5; k >= back; k--)
                {
                    if (d[k] == 0xB8 && BitConverter.ToInt32(d, k + 1) == origLen)
                    {
                        results.Add(k + 1);
                        return results;
                    }
                    if (k + 6 <= leaOff && d[k] == 0x41 && d[k + 1] == 0xBF && BitConverter.ToInt32(d, k + 2) == origLen)
                    {
                        results.Add(k + 2);
                        return results;
                    }
                }
            }

            return results;
        }

        // 檢查 card_text 呼叫端與函式本體是否維持 7 參數堆疊排列（desc_ptr=[rsp+0x28], desc_len=[rsp+0x30]），避免未來上游改版誤寫堆疊喔
        private static bool VerifyCardTextAbi(byte[] buf, uint textVa, uint textPtr, uint textSize, uint cardTextRva, uint catCallRva, uint plgCallRva)
        {
            uint textEnd = textVa + textSize;
            if (cardTextRva < textVa || cardTextRva + 64 >= textEnd) return false;

            // 1. 檢查兩個呼叫點前 48 bytes 都有寫入 [rsp+0x20] 與 [rsp+0x30]
            foreach (uint callRva in new[] { catCallRva, plgCallRva })
            {
                if (callRva < textVa + 48 || callRva + 5 > textEnd) return false;
                int cOff = (int)(textPtr + (callRva - textVa));
                bool has20 = false, has30 = false;
                for (int p = cOff - 48; p <= cOff - 3; p++)
                {
                    if (buf[p] == 0x24 && buf[p + 1] == 0x20) has20 = true;
                    if (buf[p] == 0x24 && buf[p + 1] == 0x30) has30 = true;
                }
                if (!has20 || !has30) return false;
            }

            // 2. 解析 card_text 開頭的 push 數量與 sub rsp, imm32，驗證函式內確實從 [rsp + frame + 0x28/0x30] 讀取 desc_ptr/desc_len
            int fOff = (int)(textPtr + (cardTextRva - textVa));
            int pos = fOff;
            int pushes = 0;
            int maxPrologue = Math.Min((int)(textPtr + textSize) - 8, fOff + 32);
            while (pos < maxPrologue)
            {
                byte b = buf[pos];
                if (b == 0x41 && pos + 1 < maxPrologue && buf[pos + 1] >= 0x50 && buf[pos + 1] <= 0x57)
                {
                    pushes++;
                    pos += 2;
                }
                else if (b >= 0x50 && b <= 0x57)
                {
                    pushes++;
                    pos += 1;
                }
                else
                {
                    break;
                }
            }
            if (pos + 7 > maxPrologue || buf[pos] != 0x48 || buf[pos + 1] != 0x81 || buf[pos + 2] != 0xEC)
            {
                return false;
            }
            int subRsp = BitConverter.ToInt32(buf, pos + 3);
            if (subRsp <= 0 || subRsp > 0x4000) return false;

            int descPtrOff = pushes * 8 + subRsp + 0x28;
            int descLenOff = descPtrOff + 8;
            byte[] pPat = BitConverter.GetBytes(descPtrOff);
            byte[] lPat = BitConverter.GetBytes(descLenOff);
            int bodyEnd = Math.Min((int)(textPtr + textSize) - 4, fOff + 1400);
            bool foundPtr = false, foundLen = false;
            for (int k = pos + 7; k < bodyEnd; k++)
            {
                if (!foundPtr && buf[k] == pPat[0] && buf[k + 1] == pPat[1] && buf[k + 2] == pPat[2] && buf[k + 3] == pPat[3])
                    foundPtr = true;
                if (!foundLen && buf[k] == lPat[0] && buf[k + 1] == lPat[1] && buf[k + 2] == lPat[2] && buf[k + 3] == lPat[3])
                    foundLen = true;
                if (foundPtr && foundLen) return true;
            }
            return false;
        }

        // 確認 .ember 內的字串全部都是合法 UTF-8 且以 NUL 結尾，任何異常都安全退回原版 DLL 絕不寫壞檔案喔
        private static bool IsValidUtf8NullTerminated(byte[] buf, int off, int byteLen)
        {
            if (off < 0 || byteLen < 0 || off + byteLen + 1 > buf.Length) return false;
            if (buf[off + byteLen] != 0) return false;
            try
            {
                var strictUtf8 = new UTF8Encoding(false, true);
                strictUtf8.GetString(buf, off, byteLen);
                return true;
            }
            catch
            {
                return false;
            }
        }

        // 動態掃描上游 phoenix.dll v0.8.8 缺少第 4 參數 r9 的 hosted::slider::state_new 呼叫點（零寫死位址，唯一命中才修補）
        private static bool TryFindSliderStateNewCallSite(byte[] buf, uint textVa, uint textPtr, uint textSize, out uint callRva, out uint slotRva)
        {
            callRva = 0;
            slotRva = 0;
            int tStart = (int)textPtr;
            int tEnd = (int)(textPtr + textSize) - 25;
            int hits = 0;
            uint foundCall = 0, foundSlot = 0;
            for (int f = tStart; f <= tEnd; f++)
            {
                if (buf[f] != 0x48 || buf[f + 1] != 0x8D || buf[f + 2] != 0x8D) continue;
                if (buf[f + 7] != 0x4C || buf[f + 8] != 0x8D || buf[f + 9] != 0x85) continue;
                if (buf[f + 14] != 0xFF || buf[f + 15] != 0x15) continue;
                if (buf[f + 20] != 0xE9) continue;

                // 確認前方 0xE0 bytes 內有 shufps xmm0, xmm6, 0xff; movss [rbp+disp32], xmm0（slider 初始值寫入特徵）
                bool hasShuf = false;
                int backLo = Math.Max(tStart, f - 0xE0);
                for (int p = backLo; p <= f - 8; p++)
                {
                    if (buf[p] == 0x0F && buf[p + 1] == 0xC6 && buf[p + 2] == 0xC6 && buf[p + 3] == 0xFF &&
                        buf[p + 4] == 0xF3 && buf[p + 5] == 0x0F && buf[p + 6] == 0x11 && buf[p + 7] == 0x85)
                    {
                        hasShuf = true;
                        break;
                    }
                }
                if (!hasShuf) continue;

                uint cRva = textVa + (uint)(f + 14 - tStart);
                int disp = BitConverter.ToInt32(buf, f + 16);
                long sRva = (long)(cRva + 6u) + disp;
                if (sRva <= 0 || sRva >= 0x10000000L) continue;
                hits++;
                foundCall = cRva;
                foundSlot = (uint)sRva;
            }
            if (hits == 1)
            {
                callRva = foundCall;
                slotRva = foundSlot;
                return true;
            }
            return false;
        }

        // 英文版也一併套用 hosted::slider::state_new 4 參數閃退修補與 Sunbird → Ember 品牌改名（保留內部定位器不動，雙語都能穩跑喔！）
        public static byte[] PatchPhoenixDllSliderCompat(byte[] origBytes, out bool patched)
        {
            patched = false;
            if (origBytes == null || origBytes.Length < 0x1000) return origBytes;
            if (origBytes[0] != (byte)'M' || origBytes[1] != (byte)'Z') return origBytes;
            int pe = BitConverter.ToInt32(origBytes, 0x3C);
            if (pe <= 0 || pe + 24 > origBytes.Length) return origBytes;
            if (origBytes[pe] != (byte)'P' || origBytes[pe + 1] != (byte)'E') return origBytes;
            ushort nsec = BitConverter.ToUInt16(origBytes, pe + 6);
            ushort optSz = BitConverter.ToUInt16(origBytes, pe + 20);
            int optOff = pe + 24;
            if (optSz < 112 || optOff + optSz > origBytes.Length) return origBytes;
            if (BitConverter.ToUInt16(origBytes, optOff) != 0x20B) return origBytes;
            ulong imageBase = BitConverter.ToUInt64(origBytes, optOff + 24);
            uint secAlign = BitConverter.ToUInt32(origBytes, optOff + 32);
            uint fileAlign = BitConverter.ToUInt32(origBytes, optOff + 36);
            uint sizeOfHeaders = BitConverter.ToUInt32(origBytes, optOff + 60);
            int secOff = optOff + optSz;
            if (secOff + (nsec + 1) * 40 > (int)sizeOfHeaders) return origBytes;
            bool hasTwoSlots = (secOff + (nsec + 2) * 40 <= (int)sizeOfHeaders);
            for (int b = 0; b < (hasTwoSlots ? 80 : 40); b++)
            {
                if (origBytes[secOff + nsec * 40 + b] != 0)
                {
                    if (b < 40) return origBytes;
                    hasTwoSlots = false;
                    break;
                }
            }

            uint textVa = 0, textPtr = 0, textSize = 0;
            uint rdataVa = 0, rdataPtr = 0, rdataSize = 0;
            uint maxEndVa = 0;
            for (int i = 0; i < nsec; i++)
            {
                int o = secOff + i * 40;
                int len = 0;
                while (len < 8 && origBytes[o + len] != 0) len++;
                string name = Encoding.ASCII.GetString(origBytes, o, len);
                if (name == ".ember" || name == ".emberx") return origBytes;
                uint vs = BitConverter.ToUInt32(origBytes, o + 8);
                uint va = BitConverter.ToUInt32(origBytes, o + 12);
                uint rs = BitConverter.ToUInt32(origBytes, o + 16);
                uint rp = BitConverter.ToUInt32(origBytes, o + 20);
                uint endVa = va + Math.Max(vs, rs);
                if (endVa > maxEndVa) maxEndVa = endVa;
                if (name == ".text") { textVa = va; textPtr = rp; textSize = rs; }
                else if (name == ".rdata") { rdataVa = va; rdataPtr = rp; rdataSize = rs; }
            }
            if (textSize < 256) return origBytes;

            uint sliderCallRva, sliderSlotRva;
            bool hasSliderFix = TryFindSliderStateNewCallSite(origBytes, textVa, textPtr, textSize, out sliderCallRva, out sliderSlotRva);

            byte[] work = (byte[])origBytes.Clone();
            bool selectNoneFixed = (rdataSize >= 256) &&
                TryPatchNativeSelectNoneNiche(work, textVa, textPtr, textSize, rdataVa, rdataPtr, rdataSize);
            if (!hasSliderFix && !hasTwoSlots && !selectNoneFixed) return origBytes;

            var pool = new List<byte>(1024);
            var internPool = new Dictionary<string, KeyValuePair<uint, int>>(StringComparer.Ordinal);
            uint emberVa = AlignUpU32(maxEndVa, secAlign);
            int brandSites = 0;

            if (hasTwoSlots && rdataSize >= 256)
            {
                var enMap = new KeyValuePair<string, string>[]
                {
                    new KeyValuePair<string, string>("Sunbird Settings", "Ember Settings"),
                    new KeyValuePair<string, string>("Start Sunbird on login", "Start Ember on login"),
                    new KeyValuePair<string, string>("Open Discord with Sunbird when you sign in to your computer.", "Open Discord with Ember when you sign in to your computer."),
                    new KeyValuePair<string, string>("Open Discord in the system tray when Sunbird starts at Windows sign-in.", "Open Discord in the system tray when Ember starts at Windows sign-in."),
                    new KeyValuePair<string, string>("Auto-update Sunbird on launch", "Auto-update Ember on launch"),
                    new KeyValuePair<string, string>("Download the newest Sunbird loader each time the launcher starts Discord.", "Download the newest Ember loader each time the launcher starts Discord."),
                    new KeyValuePair<string, string>("Download the newest Sunbird loader and update plugins each time the launcher starts Discord.", "Download the newest Ember loader and update plugins each time the launcher starts Discord."),
                    new KeyValuePair<string, string>("Sunbird Updates", "Ember Updates"),
                    new KeyValuePair<string, string>("Restart Sunbird", "Restart Ember"),
                    new KeyValuePair<string, string>("Sunbird ready", "Ember ready"),
                    new KeyValuePair<string, string>("Sunbird safe mode", "Ember safe mode"),
                    new KeyValuePair<string, string>("Sunbird update available", "Ember update available"),
                    new KeyValuePair<string, string>("Sunbird - Patch Error", "Ember - Patch Error"),
                    new KeyValuePair<string, string>("Sunbird Discord Server", "Engine Discord Server"),
                    new KeyValuePair<string, string>("Sunbird does not review plugins from these. Install only from people you trust.", "Ember does not review plugins from these. Install only from people you trust."),
                    new KeyValuePair<string, string>("Sunbird is up to date", "Ember is up to date"),
                    new KeyValuePair<string, string>("Welcome to Sunbird", "Welcome to Ember"),
                    new KeyValuePair<string, string>("Sunbird is running inside Discord. Choose how it starts; you can change this any time in User Settings -> Sunbird -> General.", "Ember is running inside Discord. Choose how it starts; you can change this any time in User Settings -> Ember Settings -> General."),
                    new KeyValuePair<string, string>("Restarting Sunbird...", "Restarting Ember..."),
                    new KeyValuePair<string, string>("Checking for the Discord build Sunbird supports...", "Checking for the Discord build Ember supports..."),
                    new KeyValuePair<string, string>("Discord is older than Sunbird supports", "Discord is older than Ember supports"),
                    new KeyValuePair<string, string>("Discord is not a build Sunbird supports", "Discord is not a build Ember supports"),
                    new KeyValuePair<string, string>("Discord is newer than Sunbird supports", "Discord is newer than Ember supports"),
                    new KeyValuePair<string, string>("Discord is newer than Sunbird Stable supports", "Discord is newer than Ember Stable supports"),
                    new KeyValuePair<string, string>("Sunbird Prerelease is tested with this build. Switch to it to keep every feature on.", "Ember Prerelease is tested with this build. Switch to it to keep every feature on."),
                    new KeyValuePair<string, string>("Paste an https:// URL pointing to a Sunbird .js or .wasm plugin.", "Paste an https:// URL pointing to an Ember .js or .wasm plugin."),
                    new KeyValuePair<string, string>("Sunbird has not started", "Ember has not started"),
                    new KeyValuePair<string, string>("A PNG you choose shows on the shortcuts that start Sunbird at once, and on the taskbar once Discord starts again.", "A PNG you choose shows on the shortcuts that start Ember at once, and on the taskbar once Discord starts again."),
                    new KeyValuePair<string, string>("Send Sunbird's recent log and this device's details here", "Send Ember's recent log and this device's details here"),
                    new KeyValuePair<string, string>("Get Sunbird builds from the prerelease branch before they reach a release. They can break: if one won't start, run Sunbird's installer or launcher with --channel stable.", "Get Ember builds from the prerelease branch before release. If one fails to start, run Ember.exe to repair."),
                    new KeyValuePair<string, string>("Fetching live Discord manifests (canary, development, ptb, stable) and Sunbird's pinned build...", "Fetching live Discord manifests (canary, development, ptb, stable) and Ember's pinned build..."),
                    new KeyValuePair<string, string>("Enable Sunbird Developer Mode?", "Enable Ember Developer Mode?"),
                    new KeyValuePair<string, string>("Developer Mode unlocks unsupported tools such as installing any Windows Discord build from manifests. Builds installed this way can break Sunbird patches or crash Discord.\n\nYou will not receive support while Developer Mode is enabled.", "Developer Mode unlocks unsupported tools such as installing any Windows Discord build from manifests. Builds installed this way can break Ember patches or crash Discord.\n\nYou will not receive support while Developer Mode is enabled."),
                    new KeyValuePair<string, string>("Sunbird developer mode", "Ember developer mode"),
                    new KeyValuePair<string, string>("apply in Sunbird Settings", "apply in Ember Settings"),
                    new KeyValuePair<string, string>("Open Settings -> Sunbird", "Open Settings -> Ember"),
                    new KeyValuePair<string, string>("restart Sunbird to update", "restart Ember to update"),
                    new KeyValuePair<string, string>("the theme sets no colors Sunbird can apply", "the theme sets no colors Ember can apply"),
                    new KeyValuePair<string, string>("Install Sunbird Plugin (.js, .wasm)", "Install Ember Plugin (.js, .wasm)"),
                    new KeyValuePair<string, string>("Import Sunbird Plugin List (.json)", "Import Ember Plugin List (.json)"),
                    new KeyValuePair<string, string>("Sunbird Plugins", "Ember Plugins"),
                    new KeyValuePair<string, string>("Restart Discord to install it with the Sunbird update. Later installs both the next time Discord starts.", "Restart Discord to install it with the Ember update. Later installs both the next time Discord starts."),
                    new KeyValuePair<string, string>("the Sunbird launcher is not installed", "the Ember launcher is not installed"),
                    new KeyValuePair<string, string>("this loader was not installed by the Sunbird launcher", "this loader was not installed by the Ember launcher"),
                };

                var rvaCache = new Dictionary<string, List<uint>>(StringComparer.Ordinal);
                Func<string, List<uint>> findRvas = delegate(string s)
                {
                    List<uint> cached;
                    if (rvaCache.TryGetValue(s, out cached)) return cached;
                    var rvas = new List<uint>();
                    byte[] needle = Encoding.UTF8.GetBytes(s);
                    if (needle.Length > 0)
                    {
                        byte first = needle[0];
                        int rStart = (int)rdataPtr;
                        int rLim = rStart + (int)rdataSize - needle.Length;
                        int pos = rStart;
                        while (pos <= rLim)
                        {
                            int idx = Array.IndexOf(origBytes, first, pos, rLim - pos + 1);
                            if (idx < 0) break;
                            bool ok = true;
                            for (int j = 1; j < needle.Length; j++)
                            {
                                if (origBytes[idx + j] != needle[j]) { ok = false; break; }
                            }
                            if (ok) rvas.Add(rdataVa + (uint)(idx - rStart));
                            pos = idx + 1;
                        }
                    }
                    rvaCache[s] = rvas;
                    return rvas;
                };

                var wantedRvas = new HashSet<uint>();
                foreach (string k in new[] { "Sunbird", "Reload All" })
                {
                    foreach (uint r in findRvas(k)) wantedRvas.Add(r);
                }
                foreach (var kv in enMap)
                {
                    foreach (uint r in findRvas(kv.Key)) wantedRvas.Add(r);
                }

                var leaMap = new Dictionary<uint, List<uint>>(wantedRvas.Count);
                uint rdataLo = rdataVa, rdataHi = rdataVa + rdataSize;
                int textEndScan = (int)(textPtr + textSize) - 7;
                uint textDelta = textVa - textPtr;
                for (int f = (int)textPtr; f <= textEndScan; f++)
                {
                    byte b0 = origBytes[f];
                    if ((b0 == 0x48 || b0 == 0x4C) && origBytes[f + 1] == 0x8D && (origBytes[f + 2] & 0xC7) == 0x05)
                    {
                        int disp = BitConverter.ToInt32(origBytes, f + 3);
                        uint leaRva = (uint)f + textDelta;
                        long target = (long)(leaRva + 7u) + disp;
                        if (target >= rdataLo && target < rdataHi && wantedRvas.Contains((uint)target))
                        {
                            List<uint> list;
                            if (!leaMap.TryGetValue((uint)target, out list))
                            {
                                list = new List<uint>(2);
                                leaMap[(uint)target] = list;
                            }
                            list.Add(leaRva);
                        }
                    }
                }

                Func<string, KeyValuePair<uint, int>> addStr = delegate(string s)
                {
                    KeyValuePair<uint, int> existing;
                    if (internPool.TryGetValue(s, out existing)) return existing;
                    while ((pool.Count & 3) != 0) pool.Add(0);
                    uint rva = emberVa + (uint)pool.Count;
                    byte[] utf8 = Encoding.UTF8.GetBytes(s);
                    pool.AddRange(utf8);
                    pool.Add(0);
                    var entry = new KeyValuePair<uint, int>(rva, utf8.Length);
                    internPool[s] = entry;
                    return entry;
                };

                var patchedLeas = new HashSet<uint>();
                int textMin = (int)textPtr;
                int textMax = (int)(textPtr + textSize);
                Action<uint, int, string> patchLeaAt = delegate(uint leaRva, int origLen, string repl)
                {
                    if (patchedLeas.Contains(leaRva)) return;
                    int lf = (int)(textPtr + (leaRva - textVa));
                    var lenOffs = FindAllStrLenImmOffsets(work, lf, origLen, textMin, textMax);
                    if (lenOffs.Count == 0) return;
                    var z = addStr(repl);
                    Array.Copy(BitConverter.GetBytes((int)((long)z.Key - (long)(leaRva + 7))), 0, work, lf + 3, 4);
                    byte[] lenBytes = BitConverter.GetBytes(z.Value);
                    for (int i = 0; i < lenOffs.Count; i++)
                    {
                        Array.Copy(lenBytes, 0, work, lenOffs[i], 4);
                    }
                    patchedLeas.Add(leaRva);
                    brandSites++;
                };

                uint anchorReloadAll = 0;
                foreach (uint r in findRvas("Reload All"))
                {
                    if (leaMap.ContainsKey(r) && leaMap[r].Count > 0) { anchorReloadAll = leaMap[r][0]; break; }
                }

                // 1. Replace exact UI brand strings
                foreach (var kv in enMap)
                {
                    foreach (uint r in findRvas(kv.Key))
                    {
                        if (!leaMap.ContainsKey(r)) continue;
                        foreach (uint lr in leaMap[r])
                        {
                            patchLeaAt(lr, kv.Key.Length, kv.Value);
                        }
                    }
                }

                // 2. Replace scoped Settings header card & all safe user-visible standalone "Sunbird" LEAs (notices, tray, toast, dialogs)
                foreach (uint r in findRvas("Sunbird"))
                {
                    if (!leaMap.ContainsKey(r)) continue;
                    foreach (uint lr in leaMap[r])
                    {
                        if (anchorReloadAll != 0 && lr < anchorReloadAll && (anchorReloadAll - lr) < 4096)
                        {
                            int lf = (int)(textPtr + (lr - textVa));
                            if (work[lf] == 0x4C && ((work[lf + 2] >> 3) & 7) == 0)
                            {
                                patchLeaAt(lr, 7, "Ember");
                            }
                        }
                    }
                }
                PatchSafeStandaloneSunbirdLeas(origBytes, textVa, textPtr, textSize, rdataVa, rdataPtr, rdataSize, findRvas, leaMap, patchedLeas, patchLeaAt);

                // 3. Replace Tab::title static pointer table ("Sunbird" -> "Ember")
                for (uint off = 8; off + 40 <= rdataSize; off += 8)
                {
                    int f = (int)(rdataPtr + off);
                    if (work[f - 8] != 7 || work[f - 6] != 14 || work[f - 5] != 7 || work[f - 4] != 7) continue;
                    ulong p0 = BitConverter.ToUInt64(work, f);
                    ulong p1 = BitConverter.ToUInt64(work, f + 8);
                    ulong p2 = BitConverter.ToUInt64(work, f + 16);
                    ulong p3 = BitConverter.ToUInt64(work, f + 24);
                    ulong p4 = BitConverter.ToUInt64(work, f + 32);
                    if (p1 != 0) continue;
                    ulong lo = imageBase + rdataVa, hi = lo + rdataSize;
                    if (p0 < lo || p0 >= hi || p2 < lo || p2 >= hi || p3 < lo || p3 >= hi || p4 < lo || p4 >= hi) continue;
                    if (MatchesAsciiAt(work, (int)(rdataPtr + (uint)(p0 - lo)), "Plugins") &&
                        MatchesAsciiAt(work, (int)(rdataPtr + (uint)(p2 - lo)), "Plugin Catalog") &&
                        MatchesAsciiAt(work, (int)(rdataPtr + (uint)(p3 - lo)), "Sunbird") &&
                        MatchesAsciiAt(work, (int)(rdataPtr + (uint)(p4 - lo)), "Updater"))
                    {
                        var zEmber = addStr("Ember");
                        work[f - 5] = (byte)zEmber.Value;
                        Array.Copy(BitConverter.GetBytes(imageBase + zEmber.Key), 0, work, f + 24, 8);
                        brandSites++;
                        break;
                    }
                }

                // 4. Replace top title bar relative-offset table ("Sunbird" -> "Ember")
                for (uint off = 8; off + 20 <= rdataSize; off += 8)
                {
                    int f = (int)(rdataPtr + off);
                    if (work[f - 8] != 7 || work[f - 7] != 6 || work[f - 6] != 14 || work[f - 5] != 7 || work[f - 4] != 7 ||
                        work[f - 3] != 0 || work[f - 2] != 0 || work[f - 1] != 0) continue;
                    uint tableRva = rdataVa + off;
                    long t0 = (long)tableRva + BitConverter.ToInt32(work, f + 0);
                    long t1 = (long)tableRva + BitConverter.ToInt32(work, f + 4);
                    long t2 = (long)tableRva + BitConverter.ToInt32(work, f + 8);
                    long t3 = (long)tableRva + BitConverter.ToInt32(work, f + 12);
                    long t4 = (long)tableRva + BitConverter.ToInt32(work, f + 16);
                    if (t0 < rdataLo || t0 >= rdataHi || t1 < rdataLo || t1 >= rdataHi ||
                        t2 < rdataLo || t2 >= rdataHi || t3 < rdataLo || t3 >= rdataHi ||
                        t4 < rdataLo || t4 >= rdataHi) continue;
                    if (MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t0 - rdataVa)), "Plugins") &&
                        MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t1 - rdataVa)), "Themes") &&
                        MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t2 - rdataVa)), "Plugin Catalog") &&
                        MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t3 - rdataVa)), "Sunbird") &&
                        MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t4 - rdataVa)), "Updater"))
                    {
                        var zEmber = addStr("Ember");
                        work[f - 5] = (byte)zEmber.Value;
                        Array.Copy(BitConverter.GetBytes((int)((long)zEmber.Key - (long)tableRva)), 0, work, f + 12, 4);
                        brandSites++;
                        break;
                    }
                }

                // 5. Replace exact-byte-length Rust fmt::Arguments templates & DevTools HTML brand strings in .rdata
                brandSites += PatchRdataExactTemplateStrings(work, rdataPtr, rdataSize);
            }

            if (!hasSliderFix && brandSites == 0 && !selectNoneFixed) return origBytes;

            if (!hasSliderFix && pool.Count == 0)
            {
                work[optOff + 64] = 0; work[optOff + 65] = 0; work[optOff + 66] = 0; work[optOff + 67] = 0;
                patched = true;
                return work;
            }

            // Append optional `.ember` (EN rebrand strings) and optional `.emberx` (9B slider fix shim)
            uint emberRawPtr = AlignUpU32((uint)work.Length, fileAlign);
            uint emberRawSize = (pool.Count > 0) ? AlignUpU32((uint)pool.Count, fileAlign) : 0u;
            uint emberxVa = (pool.Count > 0) ? AlignUpU32(emberVa + (uint)pool.Count, secAlign) : emberVa;
            uint emberxRawPtr = emberRawPtr + emberRawSize;
            byte[] shim = null;
            if (hasSliderFix)
            {
                // 9B 精簡跳板：補齊第 4 參數 r9 = r8（有效 &f32）再尾端跳轉至原 hosted::slider::state_new
                shim = new byte[9];
                shim[0] = 0x4D; shim[1] = 0x89; shim[2] = 0xC1; // mov r9, r8
                shim[3] = 0xFF; shim[4] = 0x25;                 // jmp qword ptr [rip + disp32]
                Array.Copy(BitConverter.GetBytes((int)((long)sliderSlotRva - (long)(emberxVa + 9u))), 0, shim, 5, 4);

                int callOff = (int)(textPtr + (sliderCallRva - textVa));
                work[callOff] = 0xE8;
                Array.Copy(BitConverter.GetBytes((int)((long)emberxVa - (long)(sliderCallRva + 5u))), 0, work, callOff + 1, 4);
                work[callOff + 5] = 0x90;
            }
            uint emberxRawSize = (shim != null) ? AlignUpU32((uint)shim.Length, fileAlign) : 0u;
            byte[] outBuf = new byte[emberxRawPtr + emberxRawSize];
            Array.Copy(work, 0, outBuf, 0, work.Length);

            int curSecIdx = nsec;
            uint finalEndVa = maxEndVa;
            if (pool.Count > 0)
            {
                pool.CopyTo(outBuf, (int)emberRawPtr);
                int shOff = secOff + curSecIdx * 40;
                Array.Copy(Encoding.ASCII.GetBytes(".ember\0\0"), 0, outBuf, shOff, 8);
                Array.Copy(BitConverter.GetBytes((uint)pool.Count), 0, outBuf, shOff + 8, 4);
                Array.Copy(BitConverter.GetBytes(emberVa), 0, outBuf, shOff + 12, 4);
                Array.Copy(BitConverter.GetBytes(emberRawSize), 0, outBuf, shOff + 16, 4);
                Array.Copy(BitConverter.GetBytes(emberRawPtr), 0, outBuf, shOff + 20, 4);
                Array.Copy(BitConverter.GetBytes(0x40000040u), 0, outBuf, shOff + 36, 4);
                curSecIdx++;
                finalEndVa = emberVa + (uint)pool.Count;
            }
            if (shim != null)
            {
                Array.Copy(shim, 0, outBuf, (int)emberxRawPtr, shim.Length);
                int shOff = secOff + curSecIdx * 40;
                Array.Copy(Encoding.ASCII.GetBytes(".emberx\0"), 0, outBuf, shOff, 8);
                Array.Copy(BitConverter.GetBytes((uint)shim.Length), 0, outBuf, shOff + 8, 4);
                Array.Copy(BitConverter.GetBytes(emberxVa), 0, outBuf, shOff + 12, 4);
                Array.Copy(BitConverter.GetBytes(emberxRawSize), 0, outBuf, shOff + 16, 4);
                Array.Copy(BitConverter.GetBytes(emberxRawPtr), 0, outBuf, shOff + 20, 4);
                Array.Copy(BitConverter.GetBytes(0x60000020u), 0, outBuf, shOff + 36, 4);
                curSecIdx++;
                finalEndVa = emberxVa + (uint)shim.Length;
            }

            Array.Copy(BitConverter.GetBytes((ushort)curSecIdx), 0, outBuf, pe + 6, 2);
            Array.Copy(BitConverter.GetBytes(AlignUpU32(finalEndVa, secAlign)), 0, outBuf, optOff + 56, 4);
            outBuf[optOff + 64] = 0; outBuf[optOff + 65] = 0; outBuf[optOff + 66] = 0; outBuf[optOff + 67] = 0;

            patched = true;
            return outBuf;
        }

        /// <summary>
        /// 修復上游 `native_select` 在 `chosen == None` 時誤寫 `Option&lt;String&gt;::None = [1 &lt;&lt; 63, 0, 0]` 的 ABI 閃退！
        /// Discord 2.0.102170+ 的 `select::select.value` 以 `cap == -1`（`usize::MAX`）判斷 `None`，
        /// 若收到 `1 &lt;&lt; 63` 會誤認成有效 `String` 並呼叫 `RawVecInner::deallocate(NULL, 1&lt;&lt;63)` 直接崩潰。
        /// 透過 `"sunbird-catalog-filter"` 錨點動態定位 `native_select` 並原地改寫為 `-1`（`0xFFFFFFFFFFFFFFFF`）。
        /// </summary>
        private static bool TryPatchNativeSelectNoneNiche(
            byte[] work, uint textVa, uint textPtr, uint textSize,
            uint rdataVa, uint rdataPtr, uint rdataSize)
        {
            if (work == null || textSize < 256 || rdataSize < 64) return false;
            byte[] needle = Encoding.ASCII.GetBytes("sunbird-catalog-filter");
            int rStart = (int)rdataPtr;
            int rLim = rStart + (int)rdataSize - needle.Length;
            var filterRvas = new HashSet<uint>();
            int pos = rStart;
            while (pos <= rLim)
            {
                int idx = Array.IndexOf(work, needle[0], pos, rLim - pos + 1);
                if (idx < 0) break;
                bool ok = true;
                for (int j = 1; j < needle.Length; j++)
                {
                    if (work[idx + j] != needle[j]) { ok = false; break; }
                }
                if (ok) filterRvas.Add(rdataVa + (uint)(idx - rStart));
                pos = idx + 1;
            }
            if (filterRvas.Count == 0) return false;

            int textMin = (int)textPtr;
            int textMax = (int)(textPtr + textSize);
            uint rdataLo = rdataVa, rdataHi = rdataVa + rdataSize;
            uint textDelta = textVa - textPtr;
            int foundOff = -1;
            int foundCount = 0;

            for (int f = textMin; f <= textMax - 7; f++)
            {
                byte b0 = work[f];
                if ((b0 != 0x48 && b0 != 0x4C) || work[f + 1] != 0x8D || (work[f + 2] & 0xC7) != 0x05) continue;
                uint leaRva = (uint)f + textDelta;
                long target = (long)(leaRva + 7u) + BitConverter.ToInt32(work, f + 3);
                if (target < rdataLo || target >= rdataHi || !filterRvas.Contains((uint)target)) continue;

                int callLim = Math.Min(textMax - 5, f + 0x160);
                for (int m = f + 7; m < callLim; m++)
                {
                    if (work[m] != 0xE8) continue;
                    uint cVa = (uint)m + textDelta;
                    long dst = (long)(cVa + 5u) + BitConverter.ToInt32(work, m + 1);
                    if (dst < textVa || dst >= (long)textVa + textSize) continue;

                    int fnOff = (int)(textPtr + ((uint)dst - textVa));
                    int fnLim = Math.Min(textMax - 32, fnOff + 0x680);
                    int localHit = -1;
                    int localHits = 0;
                    for (int k = fnOff; k < fnLim; k++)
                    {
                        // mov rax, 0x8000000000000000
                        if (work[k] != 0x48 || work[k + 1] != 0xB8 ||
                            work[k + 2] != 0x00 || work[k + 3] != 0x00 || work[k + 4] != 0x00 || work[k + 5] != 0x00 ||
                            work[k + 6] != 0x00 || work[k + 7] != 0x00 || work[k + 8] != 0x00 || work[k + 9] != 0x80)
                        {
                            continue;
                        }
                        // 緊接 mov [mem], rax 且 28B 內將其餘兩個 usize 清零（pxor/xorps xmm0, xmm0）
                        if (work[k + 10] != 0x48 || work[k + 11] != 0x89) continue;
                        bool hasZeroXmm = false;
                        for (int z = k + 12; z <= k + 28; z++)
                        {
                            if ((work[z] == 0x66 && work[z + 1] == 0x0F && work[z + 2] == 0xEF && work[z + 3] == 0xC0) ||
                                (work[z] == 0x0F && work[z + 1] == 0x57 && work[z + 2] == 0xC0))
                            {
                                hasZeroXmm = true;
                                break;
                            }
                        }
                        if (!hasZeroXmm) continue;
                        localHit = k;
                        localHits++;
                    }
                    if (localHits == 1)
                    {
                        if (foundOff != localHit)
                        {
                            foundOff = localHit;
                            foundCount++;
                        }
                    }
                }
            }

            if (foundCount != 1 || foundOff < 0) return false;
            for (int i = 0; i < 8; i++) work[foundOff + 2 + i] = 0xFF; // mov rax, -1 (usize::MAX)
            return true;
        }

        private static bool MatchesAsciiAt(byte[] d, int off, string ascii)
        {
            if (off < 0 || off + ascii.Length > d.Length) return false;
            for (int i = 0; i < ascii.Length; i++)
            {
                if (d[off + i] != (byte)ascii[i]) return false;
            }
            return true;
        }

        // 原地等長（UTF-8 位元組數 100% 相同）替換 .rdata 中的 Rust fmt::Arguments 動態訊息模板與 DevTools HTML 標題，
        // 嚴格保留所有內部路徑、機碼與除錯識別字，徹底消除彈窗與通知內殘留的 Sunbird 字樣！
        private static int PatchRdataExactTemplateStrings(byte[] work, uint rdataPtr, uint rdataSize)
        {
            if (work == null || rdataSize < 64 || (long)rdataPtr + rdataSize > work.Length) return 0;
            var pairs = new KeyValuePair<string, string>[]
            {
                new KeyValuePair<string, string>("Sunbird cannot check or limit it.", "Ember cannot inspect or limit it."),
                new KeyValuePair<string, string>("write new files in Sunbird's exports folder", "write new files inside Ember's export dir. "),
                new KeyValuePair<string, string>("**Sunbird debug report**\nSunbird ", "**Ember debug report**  \nEmber v."),
                new KeyValuePair<string, string>("\x08Sunbird ", "\x08[Ember] "),
                new KeyValuePair<string, string>(" \u00b7 Sunbird ", " \u00b7 [Ember] "),
                new KeyValuePair<string, string>("Restart Sunbird to apply.", "Restart Ember to apply..."),
                new KeyValuePair<string, string>("Updated to Sunbird ", "Updated to [Ember] "),
                new KeyValuePair<string, string>("Downloading Sunbird ", "Downloading [Ember] "),
                new KeyValuePair<string, string>("Updated loader to Sunbird ", "Updated loader to [Ember] "),
                new KeyValuePair<string, string>("Sunbird updated to ", "[Ember] updated to "),
                new KeyValuePair<string, string>("Installing Sunbird ", "Installing [Ember] "),
                new KeyValuePair<string, string>("<title>Sunbird DevTools</title>", "<title>Ember DevTools</title>  "),
                new KeyValuePair<string, string>("<div class=\"brand\">Sunbird DevTools</div>", "<div class=\"brand\">Ember DevTools  </div>"),
                new KeyValuePair<string, string>("Sunbird does not review them.", "Ember does not audit plugins."),
                new KeyValuePair<string, string>("Show Sunbird's menu in the ", "Show the Ember menu in the "),
                new KeyValuePair<string, string>("The rest of Sunbird works.", "The rest of [Ember] works."),
                new KeyValuePair<string, string>("restart Sunbird to update.", "restart [Ember] to update."),
                new KeyValuePair<string, string>("User Settings -> Sunbird", "User Settings -> [Ember]"),
                new KeyValuePair<string, string>("Open Settings -> Sunbird", "Open Settings -> [Ember]"),
                new KeyValuePair<string, string>("(Sunbird supported)", "([Ember] supported)"),
                new KeyValuePair<string, string>("Sunbird stays on Stable", "[Ember] stays on Stable"),
                new KeyValuePair<string, string>("Sunbird switches to ", "[Ember] switches to "),
                new KeyValuePair<string, string>("Sunbird never downgrades Discord.", "[Ember] never downgrades Discord."),
                new KeyValuePair<string, string>("Sunbird is tested with ", "[Ember] is tested with "),
                new KeyValuePair<string, string>("Sunbird runs its ", "[Ember] runs its "),
                new KeyValuePair<string, string>("Couldn't restart Sunbird: ", "Couldn't restart [Ember]: "),
                new KeyValuePair<string, string>("needs Sunbird ", "needs [Ember] "),
                new KeyValuePair<string, string>("update Sunbird first", "update [Ember] first"),
                new KeyValuePair<string, string>("update Sunbird to ", "update [Ember] to "),
                new KeyValuePair<string, string>("built for another Sunbird", "built for another [Ember]"),
                new KeyValuePair<string, string>("not a Sunbird plugin list", "not a [Ember] plugin list"),
                new KeyValuePair<string, string>("update Sunbird to import it", "update [Ember] to import it"),
                new KeyValuePair<string, string>("lists no plugins Sunbird can install", "lists no plugins [Ember] can install"),
                new KeyValuePair<string, string>("Quit Discord and open Sunbird again.", "Quit Discord and open [Ember] again."),
                new KeyValuePair<string, string>("Check for a Sunbird update", "Check for a [Ember] update"),
                new KeyValuePair<string, string>("before Sunbird did.", "before [Ember] did."),
                new KeyValuePair<string, string>("before a Sunbird build", "before a [Ember] build"),
                new KeyValuePair<string, string>("start Sunbird in ", "start [Ember] in "),
                new KeyValuePair<string, string>("Sunbird's launcher replaced it with ", "[Ember]'s launcher replaced it with "),
                new KeyValuePair<string, string>("Sunbird can't keep it on one it has tested.", "[Ember] can't keep it on one it has tested."),
                new KeyValuePair<string, string>("Sunbird can't read which Discord build", "[Ember] can't read which Discord build"),
                new KeyValuePair<string, string>("Sunbird Prerelease", "[Ember] Prerelease"),
                new KeyValuePair<string, string>("discord linksSunbird ", "discord linksEmber - "),
                new KeyValuePair<string, string>("Sunbird's settings: ", "[Ember]'s settings: "),
                new KeyValuePair<string, string>("The launcher fetches Sunbird from ", "The launcher fetches [Ember] from "),
                new KeyValuePair<string, string>("for Sunbird\x00", "for [Ember]\x00"),
                new KeyValuePair<string, string>("for Sunbird ", "for [Ember] "),
                new KeyValuePair<string, string>("with Sunbird ", "with [Ember] "),
                new KeyValuePair<string, string>(". Sunbird ", ". [Ember] "),
                new KeyValuePair<string, string>("a build Sunbird ", "a build [Ember] "),
                new KeyValuePair<string, string>("and Sunbird can only update", "and [Ember] can only update"),
                new KeyValuePair<string, string>("the Sunbird launcher", "the [Ember] launcher"),
                new KeyValuePair<string, string>("Sunbird's installer or launcher", "[Ember]'s installer or launcher"),
                new KeyValuePair<string, string>("Sunbird's pinned build", "[Ember]'s pinned build"),
                new KeyValuePair<string, string>("Sunbird patches or crash", "[Ember] patches or crash"),
                new KeyValuePair<string, string>("which Sunbird does not update", "which [Ember] does not update"),
                new KeyValuePair<string, string>("installed Sunbird ", "installed [Ember] "),
                new KeyValuePair<string, string>("restored Sunbird's files", "restored [Ember]'s files"),
                new KeyValuePair<string, string>("Sunbird's recent log", "[Ember]'s recent log"),
                new KeyValuePair<string, string>("Sunbird is up to date", "[Ember] is up to date"),
                new KeyValuePair<string, string>(" from Sunbird's catalog.", " from [Ember]'s catalog."),
                new KeyValuePair<string, string>("Sunbird has no home yet", "[Ember] has no home yet"),
                new KeyValuePair<string, string>("the Sunbird update.", "the [Ember] update."),
                new KeyValuePair<string, string>("Sunbird update available", "[Ember] update available"),
                new KeyValuePair<string, string>("Restarting Sunbird...", "Restarting [Ember]..."),
                new KeyValuePair<string, string>("and open Sunbird again", "and open [Ember] again"),
                new KeyValuePair<string, string>("Welcome to Sunbird", "Welcome to [Ember]"),
                new KeyValuePair<string, string>("Sunbird is running inside Discord.", "[Ember] is running inside Discord."),
                new KeyValuePair<string, string>("Start Sunbird on login", "Start [Ember] on login"),
                new KeyValuePair<string, string>("Open Discord with Sunbird", "Open Discord with [Ember]"),
                new KeyValuePair<string, string>("Auto-update Sunbird on launch", "Auto-update [Ember] on launch"),
                new KeyValuePair<string, string>("Download the newest Sunbird loader", "Download the newest [Ember] loader"),
                new KeyValuePair<string, string>("Discord build Sunbird supports...", "Discord build [Ember] supports..."),
                new KeyValuePair<string, string>("older than Sunbird supports", "older than [Ember] supports"),
                new KeyValuePair<string, string>("newer than Sunbird supports", "newer than [Ember] supports"),
                new KeyValuePair<string, string>("newer than Sunbird Stable supports", "newer than [Ember] Stable supports"),
                new KeyValuePair<string, string>("pointing to a Sunbird .js or .wasm", "pointing to a [Ember] .js or .wasm"),
                new KeyValuePair<string, string>("Sunbird has not started", "[Ember] has not started"),
                new KeyValuePair<string, string>("start Sunbird at once", "start [Ember] at once"),
                new KeyValuePair<string, string>("Sunbird - Patch Error", "[Ember] - Patch Error"),
                new KeyValuePair<string, string>("Sunbird does not review plugins", "[Ember] does not review plugins"),
                new KeyValuePair<string, string>("Sunbird Discord Server", "[Ember] Discord Server"),
                new KeyValuePair<string, string>("Get Sunbird builds", "Get [Ember] builds"),
                new KeyValuePair<string, string>("when Sunbird starts", "when [Ember] starts"),
                new KeyValuePair<string, string>("Restart Sunbird", "Restart [Ember]"),
                new KeyValuePair<string, string>("Sunbird Updates", "[Ember] Updates"),
                new KeyValuePair<string, string>("Enable Sunbird Developer Mode?", "Enable [Ember] Developer Mode?"),
                new KeyValuePair<string, string>("Import Sunbird Plugin List (.json)", "Import [Ember] Plugin List (.json)"),
                new KeyValuePair<string, string>("Sunbird developer mode", "[Ember] developer mode"),
                new KeyValuePair<string, string>("apply in Sunbird Settings", "apply in [Ember] Settings"),
                new KeyValuePair<string, string>("Sunbird safe mode", "[Ember] safe mode"),
                new KeyValuePair<string, string>("Sunbird ready", "[Ember] ready"),
                new KeyValuePair<string, string>("restart Sunbird to update", "restart [Ember] to update"),
                new KeyValuePair<string, string>("colors Sunbird can apply", "colors [Ember] can apply"),
                new KeyValuePair<string, string>("Install Sunbird Plugin (.js, .wasm)", "Install [Ember] Plugin (.js, .wasm)"),
                new KeyValuePair<string, string>("Sunbird Plugins", "[Ember] Plugins"),
            };

            int rStart = (int)rdataPtr;
            int rEnd = rStart + (int)rdataSize;
            int total = 0;
            foreach (var kv in pairs)
            {
                byte[] ob = Encoding.UTF8.GetBytes(kv.Key);
                byte[] rb = Encoding.UTF8.GetBytes(kv.Value);
                if (ob.Length == 0 || ob.Length != rb.Length) continue;
                byte first = ob[0];
                int lim = rEnd - ob.Length;
                int pos = rStart;
                while (pos <= lim)
                {
                    int idx = Array.IndexOf(work, first, pos, lim - pos + 1);
                    if (idx < 0) break;
                    bool eq = true;
                    for (int j = 1; j < ob.Length; j++)
                    {
                        if (work[idx + j] != ob[j]) { eq = false; break; }
                    }
                    if (eq)
                    {
                        Buffer.BlockCopy(rb, 0, work, idx, rb.Length);
                        total++;
                        pos = idx + rb.Length;
                    }
                    else
                    {
                        pos = idx + 1;
                    }
                }
            }
            return total;
        }

        // 安全替換通知來源、系統匣標題、Windows Toast DisplayName 等獨立 7-byte "Sunbird" LEA -> "Ember"，
        // 嚴格跳過 LOCALAPPDATA、Windows Run 機碼、sunbird.exe 與 settings::relabel（7-byte Phoenix 原地覆寫）！
        private static void PatchSafeStandaloneSunbirdLeas(
            byte[] origBytes,
            uint textVa, uint textPtr, uint textSize,
            uint rdataVa, uint rdataPtr, uint rdataSize,
            Func<string, List<uint>> findRvas,
            Dictionary<uint, List<uint>> leaMap,
            HashSet<uint> alreadyPatchedLeas,
            Action<uint, int, string> patchLeaAt)
        {
            int textMin = (int)textPtr;
            int textMax = (int)(textPtr + textSize);
            uint rdataLo = rdataVa;
            uint rdataHi = rdataVa + rdataSize;
            uint textDelta = textVa - textPtr;

            foreach (uint r in findRvas("Sunbird"))
            {
                if (!leaMap.ContainsKey(r)) continue;
                foreach (uint lr in leaMap[r])
                {
                    if (alreadyPatchedLeas != null && alreadyPatchedLeas.Contains(lr)) continue;
                    int lf = (int)(textPtr + (lr - textVa));
                    int wLo = Math.Max(textMin, lf - 256);
                    int wHi = Math.Min(textMax - 7, lf + 256);
                    bool isInternal = false;
                    for (int q = wLo; q <= wHi; q++)
                    {
                        if (q == lf) continue;
                        byte b0 = origBytes[q];
                        if ((b0 != 0x48 && b0 != 0x4C) || origBytes[q + 1] != 0x8D || (origBytes[q + 2] & 0xC7) != 0x05) continue;
                        uint qVa = (uint)q + textDelta;
                        long tgt = (long)(qVa + 7u) + BitConverter.ToInt32(origBytes, q + 3);
                        if (tgt < rdataLo || tgt >= rdataHi) continue;
                        int rOff = (int)(rdataPtr + (uint)(tgt - rdataVa));
                        int maxLen = Math.Min(72, (int)(rdataPtr + rdataSize) - rOff);
                        if (maxLen < 6) continue;
                        string snippet = Encoding.ASCII.GetString(origBytes, rOff, maxLen);
                        if (snippet.IndexOf("LOCALAPPDATA", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            snippet.IndexOf("CurrentVersion\\Run", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            snippet.IndexOf("sunbird.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            snippet.IndexOf("relabel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            snippet.IndexOf("SUNBIRD", StringComparison.Ordinal) >= 0)
                        {
                            isInternal = true;
                            break;
                        }
                    }
                    if (!isInternal)
                    {
                        patchLeaAt(lr, 7, "Ember");
                    }
                }
            }
        }

        /// <summary>
        /// Appends `.ember` (read-only UTF-8 strings + 99-plugin ZH lookup table) and `.emberx` (PIC x86-64
        /// trampoline for `card_text`) PE64 sections to `phoenix.dll`, localizing:
        /// - Settings sidebar category + 5 tabs
        /// - All 5 Settings pages (General, Plugins, Themes, Catalog, Updater)
        /// - Catalog `Install` / `Reinstall` buttons (`安裝` / `重新安裝`)
        /// - All 96 official catalog plugins + 3 Ember plugins (title & description in both Plugins & Catalog tabs)
        /// Build-independent via string anchors + Windows x64 ABI pair verification; returns original bytes if unsafe.
        /// </summary>
        public static byte[] LocalizePhoenixDllZh(byte[] origBytes, out int patchedSites)
        {
            patchedSites = 0;
            if (origBytes == null || origBytes.Length < 0x1000) return origBytes;
            if (origBytes[0] != (byte)'M' || origBytes[1] != (byte)'Z') return origBytes;
            int pe = BitConverter.ToInt32(origBytes, 0x3C);
            if (pe <= 0 || pe + 24 > origBytes.Length) return origBytes;
            if (origBytes[pe] != (byte)'P' || origBytes[pe + 1] != (byte)'E') return origBytes;
            ushort nsec = BitConverter.ToUInt16(origBytes, pe + 6);
            ushort optSz = BitConverter.ToUInt16(origBytes, pe + 20);
            int optOff = pe + 24;
            if (optSz < 112 || optOff + optSz > origBytes.Length) return origBytes;
            if (BitConverter.ToUInt16(origBytes, optOff) != 0x20B) return origBytes; // PE64 only
            ulong imageBase = BitConverter.ToUInt64(origBytes, optOff + 24);
            uint secAlign = BitConverter.ToUInt32(origBytes, optOff + 32);
            uint fileAlign = BitConverter.ToUInt32(origBytes, optOff + 36);
            uint sizeOfHeaders = BitConverter.ToUInt32(origBytes, optOff + 60);
            int secOff = optOff + optSz;
            if (secOff + (nsec + 2) * 40 > (int)sizeOfHeaders) return origBytes;
            // 確認區段表後方預留空間確實為全 0，避免覆蓋到異常標頭資料
            for (int b = 0; b < 80; b++)
            {
                if (origBytes[secOff + nsec * 40 + b] != 0) return origBytes;
            }

            uint textVa = 0, textPtr = 0, textSize = 0;
            uint rdataVa = 0, rdataPtr = 0, rdataSize = 0;
            uint maxEndVa = 0;
            for (int i = 0; i < nsec; i++)
            {
                int o = secOff + i * 40;
                int len = 0;
                while (len < 8 && origBytes[o + len] != 0) len++;
                string name = Encoding.ASCII.GetString(origBytes, o, len);
                if (name == ".ember" || name == ".emberx") return origBytes; // already localized
                uint vs = BitConverter.ToUInt32(origBytes, o + 8);
                uint va = BitConverter.ToUInt32(origBytes, o + 12);
                uint rs = BitConverter.ToUInt32(origBytes, o + 16);
                uint rp = BitConverter.ToUInt32(origBytes, o + 20);
                uint endVa = va + Math.Max(vs, rs);
                if (endVa > maxEndVa) maxEndVa = endVa;
                if (name == ".text") { textVa = va; textPtr = rp; textSize = rs; }
                else if (name == ".rdata") { rdataVa = va; rdataPtr = rp; rdataSize = rs; }
            }
            if (textSize < 256 || rdataSize < 256) return origBytes;

            // Define unique UI localization map up front so we only index the ~110 target RVAs
            // instead of allocating ~200,000 List<uint> objects across the entire .text section
            var uiMap = new KeyValuePair<string, string>[]
            {
                new KeyValuePair<string, string>("Sunbird Settings", "Ember 設定"),
                new KeyValuePair<string, string>("Reload All", "全部重載"),
                new KeyValuePair<string, string>("DevTools", "開發者工具"),
                new KeyValuePair<string, string>("Safe mode: plugins off", "安全模式：插件已停用"),
                new KeyValuePair<string, string>("Search for a plugin...", "搜尋插件…"),
                new KeyValuePair<string, string>("Nothing here", "沒有符合的項目"),

                // General tab
                new KeyValuePair<string, string>("Startup", "啟動設定"),
                new KeyValuePair<string, string>("Staff Unlock", "解鎖官方內部設定"),
                new KeyValuePair<string, string>("Unlock Discord staff-only settings, experiments, and internal developer menus.", "啟用 Discord 內部實驗功能與開發者選單。"),
                new KeyValuePair<string, string>("Developer Mode", "開發者模式"),
                new KeyValuePair<string, string>("Unlock unsupported options such as installing any Windows Discord build from manifests. You will not receive support while this is enabled.", "解鎖進階選項（例如安裝指定版本的 Discord 封裝）。啟用期間不提供支援。"),
                new KeyValuePair<string, string>("Runtime Console & DevTools", "開發者主控台"),
                new KeyValuePair<string, string>("Safe Mode", "安全模式"),
                new KeyValuePair<string, string>("Restart Discord with every plugin off for one start, to find one that crashes or freezes it. Your plugin choices are kept.", "暫時停用全部插件並重開一次以排查問題，原有設定不會遺失。"),
                new KeyValuePair<string, string>("Restart Without Plugins", "無插件重啟"),
                new KeyValuePair<string, string>("Start Sunbird on login", "開機自動啟動"),
                new KeyValuePair<string, string>("Open Discord with Sunbird when you sign in to your computer.", "登入 Windows 時自動啟動含插件的 Discord。"),
                new KeyValuePair<string, string>("Start minimized on login", "開機時最小化啟動"),
                new KeyValuePair<string, string>("Open Discord in the system tray when Sunbird starts at Windows sign-in.", "開機自動啟動時將 Discord 縮小至系統匣。"),
                new KeyValuePair<string, string>("Auto-update Sunbird on launch", "啟動時自動檢查更新"),
                new KeyValuePair<string, string>("Download the newest Sunbird loader each time the launcher starts Discord.", "啟動時自動檢查底層引擎更新。"),
                new KeyValuePair<string, string>("Download the newest Sunbird loader and update plugins each time the launcher starts Discord.", "啟動時自動檢查底層引擎與插件更新。"),
                new KeyValuePair<string, string>("Patch Health", "相容狀態"),

                // Plugins tab
                new KeyValuePair<string, string>("Show All", "顯示全部"),
                new KeyValuePair<string, string>("Show Enabled", "只顯示已啟用"),
                new KeyValuePair<string, string>("Show Disabled", "只顯示已停用"),
                new KeyValuePair<string, string>("Enable All", "全部啟用"),
                new KeyValuePair<string, string>("Disable All", "全部停用"),
                new KeyValuePair<string, string>("Install from URL", "從網址安裝"),
                new KeyValuePair<string, string>("Install from File", "從檔案安裝"),
                new KeyValuePair<string, string>("Open Plugins Folder", "開啟插件資料夾"),
                new KeyValuePair<string, string>("Import Plugin List", "匯入插件清單"),
                new KeyValuePair<string, string>("Export Plugin List", "匯出插件清單"),
                new KeyValuePair<string, string>("No plugins match the current filters.", "找不到符合篩選條件的插件。"),
                new KeyValuePair<string, string>("Broken on this Discord build", "此 Discord 版本暫不支援"),

                // Themes tab
                new KeyValuePair<string, string>("One theme shows at a time. Turning it off brings back Discord's colors.", "同時僅套用一個主題，關閉開關即可恢復原版配色。"),
                new KeyValuePair<string, string>("Open Themes Folder", "開啟主題資料夾"),
                new KeyValuePair<string, string>("Auto-update themes", "自動更新主題"),
                new KeyValuePair<string, string>("Check HTTPS links when Discord starts. Locally edited themes stay unchanged.", "啟動 Discord 時自動檢查 HTTPS 主題連結，本機修改過的主題不會被覆蓋。"),
                new KeyValuePair<string, string>("Import a .theme.css file or link, or put one in the themes folder.", "點上方「上傳背景」或「調色盤」即可直接換圖與調色；亦可匯入 .theme.css 主題檔。"),
                new KeyValuePair<string, string>("Icon packs", "圖示包"),
                new KeyValuePair<string, string>("Import an icon pack from a link or a file, or put one in the icon-packs folder.", "可從連結或檔案匯入圖示包，或直接放入 icon-packs 資料夾。"),

                // Catalog tab
                new KeyValuePair<string, string>("Desktop Ready", "支援桌面版"),
                new KeyValuePair<string, string>("Partial Desktop Support", "部分支援桌面版"),
                new KeyValuePair<string, string>("Add Repository", "新增插件來源"),
                new KeyValuePair<string, string>("Remove Repository", "移除來源"),
                new KeyValuePair<string, string>("Refresh", "重新整理"),
                new KeyValuePair<string, string>("Fetching catalog...", "正在載入插件清單…"),
                new KeyValuePair<string, string>("Loading official plugins from assets.sunbird.tools.", "正在從官方伺服器載入插件清單…"),
                new KeyValuePair<string, string>("Could not reach catalog", "無法連線至插件商店"),
                new KeyValuePair<string, string>("Retry", "重試"),
                new KeyValuePair<string, string>("Choose Image", "選擇圖片"),
                new KeyValuePair<string, string>("Plugin Repositories", "第三方插件來源"),
                new KeyValuePair<string, string>("Sunbird does not review plugins from these. Install only from people you trust.", "Ember 不會審核第三方來源的插件，請僅從信任的來源安裝。"),

                // Modals, general buttons, notifications & tray
                new KeyValuePair<string, string>("Close", "關閉"),
                new KeyValuePair<string, string>("Cancel", "取消"),
                new KeyValuePair<string, string>("Save & Reload", "儲存並重載"),
                new KeyValuePair<string, string>("Copy Source", "複製原始碼"),
                new KeyValuePair<string, string>("Delete", "刪除"),
                new KeyValuePair<string, string>("Uninstall", "解除安裝"),
                new KeyValuePair<string, string>("Reset", "重置"),
                new KeyValuePair<string, string>("Install Plugin", "安裝插件"),
                new KeyValuePair<string, string>("Open DevTools", "開啟開發者工具"),
                new KeyValuePair<string, string>("Tray Icon", "系統匣圖示"),
                new KeyValuePair<string, string>("Appearance", "外觀"),
                new KeyValuePair<string, string>("Chat", "聊天"),
                new KeyValuePair<string, string>("Use the full width below plugin buttons when your message wraps.", "訊息換行時在插件按鈕下方使用完整寬度。"),
                new KeyValuePair<string, string>("Update available", "有可用更新"),
                new KeyValuePair<string, string>("Restart to apply", "重開套用"),
                new KeyValuePair<string, string>("Sunbird ready", "Ember 已就緒"),
                new KeyValuePair<string, string>("Sunbird safe mode", "Ember 安全模式"),
                new KeyValuePair<string, string>("Sunbird update available", "Ember 有可用更新"),
                new KeyValuePair<string, string>("restart to apply", "重新啟動以套用"),
                new KeyValuePair<string, string>("restart to update", "重新啟動以更新"),
                new KeyValuePair<string, string>("Reload All Plugins", "全部重載插件"),
                new KeyValuePair<string, string>("Copy DevTools URL", "複製開發者工具網址"),
                new KeyValuePair<string, string>("You restarted without plugins.", "你已選擇無插件重啟。"),
                new KeyValuePair<string, string>("Discord crashed or froze twice in a row.", "偵測到 Discord 連續兩次異常閃退或無回應。"),
                new KeyValuePair<string, string>("Sunbird - Patch Error", "Ember - 補丁錯誤"),

                // Updater tab & remaining brand notices
                new KeyValuePair<string, string>("Sunbird Updates", "引擎更新"),
                new KeyValuePair<string, string>("Check for Updates", "檢查更新"),
                new KeyValuePair<string, string>("Apply Updates", "套用更新"),
                new KeyValuePair<string, string>("Restart Sunbird", "重新啟動"),
                new KeyValuePair<string, string>("Checking for updates...", "正在檢查更新…"),
                new KeyValuePair<string, string>("Prerelease Channel", "搶先測試版通道"),
                new KeyValuePair<string, string>("Restart Needed", "需要重新啟動"),
                new KeyValuePair<string, string>("Sunbird Discord Server", "底層引擎官方群組"),
                new KeyValuePair<string, string>("Get help, report bugs, and follow new releases.", "回報相容問題與追蹤底層引擎更新。"),
                new KeyValuePair<string, string>("Join Server", "加入伺服器"),
                new KeyValuePair<string, string>("Sunbird is up to date", "Ember 已是最新版本"),
                new KeyValuePair<string, string>("Welcome to Sunbird", "歡迎使用 Ember"),
                new KeyValuePair<string, string>("Sunbird is running inside Discord. Choose how it starts; you can change this any time in User Settings -> Sunbird -> General.", "Ember 已在 Discord 內運行，可隨時在「使用者設定 → Ember 設定 → 一般設定」變更啟動方式。"),
                new KeyValuePair<string, string>("Restarting Sunbird...", "正在重新啟動 Ember…"),
                new KeyValuePair<string, string>("Checking for the Discord build Sunbird supports...", "正在檢查 Ember 支援的 Discord 版本…"),
                new KeyValuePair<string, string>("Discord is older than Sunbird supports", "目前 Discord 版本低於 Ember 支援範圍"),
                new KeyValuePair<string, string>("Discord is not a build Sunbird supports", "目前 Discord 版本不在 Ember 支援清單內"),
                new KeyValuePair<string, string>("Discord is newer than Sunbird supports", "目前 Discord 版本較 Ember 測試版更新"),
                new KeyValuePair<string, string>("Discord is newer than Sunbird Stable supports", "目前 Discord 版本較 Ember 穩定版更新"),
                new KeyValuePair<string, string>("Sunbird Prerelease is tested with this build. Switch to it to keep every feature on.", "Ember 搶先測試版已支援此版本，可切換通道以啟用全部功能。"),
                new KeyValuePair<string, string>("Paste an https:// URL pointing to a Sunbird .js or .wasm plugin.", "請貼上指向 .js 或 .wasm 插件的 https:// 網址。"),
                new KeyValuePair<string, string>("Sunbird has not started", "Ember 尚未啟動"),
                new KeyValuePair<string, string>("A PNG you choose shows on the shortcuts that start Sunbird at once, and on the taskbar once Discord starts again.", "選擇的 PNG 圖片會立即套用至啟動捷徑，重開 Discord 後亦會顯示於工作列。"),
                new KeyValuePair<string, string>("Send Sunbird's recent log and this device's details here", "在此傳送 Ember 近期日誌與裝置資訊"),
                new KeyValuePair<string, string>("Get Sunbird builds from the prerelease branch before they reach a release. They can break: if one won't start, run Sunbird's installer or launcher with --channel stable.", "搶先取得測試版引擎更新（可能較不穩定；若異常請重新執行 Ember.exe 修復）。"),
                new KeyValuePair<string, string>("Fetching live Discord manifests (canary, development, ptb, stable) and Sunbird's pinned build...", "正在讀取 Discord 版本清單與 Ember 支援版本…"),
                new KeyValuePair<string, string>("Enable Sunbird Developer Mode?", "確定啟用 Ember 開發者模式？"),
                new KeyValuePair<string, string>("Developer Mode unlocks unsupported tools such as installing any Windows Discord build from manifests. Builds installed this way can break Sunbird patches or crash Discord.\n\nYou will not receive support while Developer Mode is enabled.", "開發者模式將解鎖未經測試的進階工具（如指定 Discord 版本），可能導致補丁失效或閃退。\n\n啟用期間不提供支援。"),
                new KeyValuePair<string, string>("Sunbird developer mode", "Ember 開發者模式"),
                new KeyValuePair<string, string>("apply in Sunbird Settings", "請在 Ember 設定中套用"),
                new KeyValuePair<string, string>("Open Settings -> Sunbird", "開啟設定 → Ember 設定"),
                new KeyValuePair<string, string>("restart Sunbird to update", "重新啟動以更新"),
                new KeyValuePair<string, string>("the theme sets no colors Sunbird can apply", "此主題未包含可套用的色彩設定"),
                new KeyValuePair<string, string>("Install Sunbird Plugin (.js, .wasm)", "安裝 Ember 插件 (.js, .wasm)"),
                new KeyValuePair<string, string>("Import Sunbird Plugin List (.json)", "匯入 Ember 插件清單 (.json)"),
                new KeyValuePair<string, string>("Sunbird Plugins", "Ember 插件"),
                new KeyValuePair<string, string>("Restart Discord to install it with the Sunbird update. Later installs both the next time Discord starts.", "重新啟動 Discord 以一併套用更新；選擇稍後則會在下次啟動時套用。"),
                new KeyValuePair<string, string>("the Sunbird launcher is not installed", "尚未安裝 Ember 啟動器"),
                new KeyValuePair<string, string>("this loader was not installed by the Sunbird launcher", "此核心引擎並非由 Ember 啟動器安裝")
            };

            // Zero-allocation ASCII scanner over .rdata using CLR SIMD Array.IndexOf
            int rdataStart = (int)rdataPtr;
            int rdataEnd = (int)(rdataPtr + rdataSize);
            var rvaCache = new Dictionary<string, List<uint>>(128, StringComparer.Ordinal);
            Func<string, List<uint>> findRvas = delegate(string s)
            {
                List<uint> cached;
                if (rvaCache.TryGetValue(s, out cached)) return cached;
                var rvas = new List<uint>(2);
                byte[] pat = Encoding.ASCII.GetBytes(s);
                if (pat.Length > 0 && pat.Length <= rdataSize)
                {
                    byte first = pat[0];
                    int limit = rdataEnd - pat.Length;
                    int pos = rdataStart;
                    while (pos <= limit)
                    {
                        int idx = Array.IndexOf(origBytes, first, pos, limit - pos + 1);
                        if (idx < 0) break;
                        bool ok = true;
                        for (int j = 1; j < pat.Length; j++)
                        {
                            if (origBytes[idx + j] != pat[j]) { ok = false; break; }
                        }
                        if (ok) rvas.Add(rdataVa + (uint)(idx - rdataStart));
                        pos = idx + 1;
                    }
                }
                rvaCache[s] = rvas;
                return rvas;
            };

            // Pre-collect ONLY the target .rdata RVAs we care about
            var wantedRvas = new HashSet<uint>();
            string[] extraKeys = new[]
            {
                "Reinstall", "Delete", "Themes", "Sunbird", "Developer", "Plugins", "Plugin Catalog", "Settings", "Run",
                "Show Installed", "Hide Installed", "sunbird-theme-import-url"
            };
            foreach (string k in extraKeys)
            {
                foreach (uint r in findRvas(k)) wantedRvas.Add(r);
            }
            foreach (var kv in uiMap)
            {
                foreach (uint r in findRvas(kv.Key)) wantedRvas.Add(r);
            }

            // Single linear scan of .text recording ONLY LEAs that reference a wanted target RVA
            var leaMap = new Dictionary<uint, List<uint>>(wantedRvas.Count);
            uint rdataLo = rdataVa;
            uint rdataHi = rdataVa + rdataSize;
            int textEndScan = (int)(textPtr + textSize) - 7;
            int textBaseF = (int)textPtr;
            uint textDelta = textVa - textPtr;
            for (int f = textBaseF; f <= textEndScan; f++)
            {
                byte b0 = origBytes[f];
                if ((b0 == 0x48 || b0 == 0x4C) && origBytes[f + 1] == 0x8D && (origBytes[f + 2] & 0xC7) == 0x05)
                {
                    int disp = BitConverter.ToInt32(origBytes, f + 3);
                    uint leaRva = (uint)f + textDelta;
                    long target = (long)(leaRva + 7u) + disp;
                    if (target >= rdataLo && target < rdataHi)
                    {
                        uint tr = (uint)target;
                        if (wantedRvas.Contains(tr))
                        {
                            List<uint> list;
                            if (!leaMap.TryGetValue(tr, out list))
                            {
                                list = new List<uint>(2);
                                leaMap[tr] = list;
                            }
                            list.Add(leaRva);
                        }
                    }
                }
            }

            // Prepare `.ember` string table (NUL-terminated, 4-byte aligned)
            uint emberVa = AlignUpU32(maxEndVa, secAlign);
            var pool = new List<byte>(16384);
            var internPool = new Dictionary<string, KeyValuePair<uint, int>>(StringComparer.Ordinal);
            Func<string, KeyValuePair<uint, int>> addStr = delegate(string zh)
            {
                KeyValuePair<uint, int> existing;
                if (internPool.TryGetValue(zh, out existing)) return existing;
                while ((pool.Count & 3) != 0) pool.Add(0);
                uint rva = emberVa + (uint)pool.Count;
                byte[] utf8 = Encoding.UTF8.GetBytes(zh);
                pool.AddRange(utf8);
                pool.Add(0);
                var entry = new KeyValuePair<uint, int>(rva, utf8.Length);
                internPool[zh] = entry;
                return entry;
            };

            // Work on a mutable copy (resized once we know exact pool & trampoline sizes)
            byte[] work = (byte[])origBytes.Clone();
            int textMin = (int)textPtr;
            int textMax = (int)(textPtr + textSize);
            int sites = 0;
            var patchedLeas = new HashSet<uint>();

            Action<uint, int, string> patchLeaAt = delegate(uint leaRva, int origLen, string zh)
            {
                if (patchedLeas.Contains(leaRva)) return;
                int lf = (int)(textPtr + (leaRva - textVa));
                var lenOffs = FindAllStrLenImmOffsets(work, lf, origLen, textMin, textMax);
                if (lenOffs.Count == 0) return;
                var z = addStr(zh);
                int newDisp = (int)((long)z.Key - (long)(leaRva + 7));
                Array.Copy(BitConverter.GetBytes(newDisp), 0, work, lf + 3, 4);
                byte[] lenBytes = BitConverter.GetBytes(z.Value);
                for (int i = 0; i < lenOffs.Count; i++)
                {
                    Array.Copy(lenBytes, 0, work, lenOffs[i], 4);
                }
                patchedLeas.Add(leaRva);
                sites++;
            };

            // Locate anchor LEAs for scoped shared strings
            uint anchorSettingsHeading = 0;
            uint anchorReloadAll = 0;
            uint anchorStaffUnlock = 0;
            uint anchorBrokenPlugin = 0;
            uint anchorReinstall = 0;
            uint anchorThemeCardEdit = 0;
            foreach (uint r in findRvas("Sunbird Settings"))
            {
                if (leaMap.ContainsKey(r) && leaMap[r].Count > 0) { anchorSettingsHeading = leaMap[r][0]; break; }
            }
            foreach (uint r in findRvas("Reload All"))
            {
                if (leaMap.ContainsKey(r) && leaMap[r].Count > 0) { anchorReloadAll = leaMap[r][0]; break; }
            }
            foreach (uint r in findRvas("Staff Unlock"))
            {
                if (leaMap.ContainsKey(r) && leaMap[r].Count > 0) { anchorStaffUnlock = leaMap[r][0]; break; }
            }
            foreach (uint r in findRvas("Broken on this Discord build"))
            {
                if (leaMap.ContainsKey(r) && leaMap[r].Count > 0) { anchorBrokenPlugin = leaMap[r][0]; break; }
            }
            foreach (uint r in findRvas("Reinstall"))
            {
                if (leaMap.ContainsKey(r) && leaMap[r].Count > 0) { anchorReinstall = leaMap[r][0]; break; }
            }
            foreach (uint r in findRvas("Delete"))
            {
                if (leaMap.ContainsKey(r) && leaMap[r].Count == 1) { anchorThemeCardEdit = leaMap[r][0]; break; }
            }

            // 1. Patch Tab::title static pointer + length table in .rdata
            for (uint off = 8; off + 40 <= rdataSize; off += 8)
            {
                int f = (int)(rdataPtr + off);
                if (work[f - 8] != 7 || work[f - 6] != 14 || work[f - 5] != 7 || work[f - 4] != 7) continue;
                ulong p0 = BitConverter.ToUInt64(work, f);
                ulong p1 = BitConverter.ToUInt64(work, f + 8);
                ulong p2 = BitConverter.ToUInt64(work, f + 16);
                ulong p3 = BitConverter.ToUInt64(work, f + 24);
                ulong p4 = BitConverter.ToUInt64(work, f + 32);
                if (p1 != 0) continue;
                ulong lo = imageBase + rdataVa, hi = lo + rdataSize;
                if (p0 < lo || p0 >= hi || p2 < lo || p2 >= hi || p3 < lo || p3 >= hi || p4 < lo || p4 >= hi) continue;
                int o0 = (int)(rdataPtr + (uint)(p0 - lo));
                int o2 = (int)(rdataPtr + (uint)(p2 - lo));
                int o3 = (int)(rdataPtr + (uint)(p3 - lo));
                int o4 = (int)(rdataPtr + (uint)(p4 - lo));
                if (MatchesAsciiAt(work, o0, "Plugins") &&
                    MatchesAsciiAt(work, o2, "Plugin Catalog") &&
                    MatchesAsciiAt(work, o3, "Sunbird") &&
                    MatchesAsciiAt(work, o4, "Updater"))
                {
                    var zPlugins = addStr("插件管理");
                    var zCatalog = addStr("插件商店");
                    var zGeneral = addStr("一般設定");
                    var zUpdater = addStr("檢查更新");
                    work[f - 8] = (byte)zPlugins.Value;
                    work[f - 6] = (byte)zCatalog.Value;
                    work[f - 5] = (byte)zGeneral.Value;
                    work[f - 4] = (byte)zUpdater.Value;
                    Array.Copy(BitConverter.GetBytes(imageBase + zPlugins.Key), 0, work, f, 8);
                    Array.Copy(BitConverter.GetBytes(imageBase + zCatalog.Key), 0, work, f + 16, 8);
                    Array.Copy(BitConverter.GetBytes(imageBase + zGeneral.Key), 0, work, f + 24, 8);
                    Array.Copy(BitConverter.GetBytes(imageBase + zUpdater.Key), 0, work, f + 32, 8);
                    sites += 4;
                    break;
                }
            }

            // 1b. 一併中文化頂部標題列 sunbird_title 的相對偏移表，讓切換分頁時上方標題也顯示繁體中文喔
            for (uint off = 8; off + 20 <= rdataSize; off += 8)
            {
                int f = (int)(rdataPtr + off);
                if (work[f - 8] != 7 || work[f - 7] != 6 || work[f - 6] != 14 || work[f - 5] != 7 || work[f - 4] != 7 ||
                    work[f - 3] != 0 || work[f - 2] != 0 || work[f - 1] != 0)
                {
                    continue;
                }
                uint tableRva = rdataVa + off;
                int r0 = BitConverter.ToInt32(work, f + 0);
                int r1 = BitConverter.ToInt32(work, f + 4);
                int r2 = BitConverter.ToInt32(work, f + 8);
                int r3 = BitConverter.ToInt32(work, f + 12);
                int r4 = BitConverter.ToInt32(work, f + 16);
                long t0 = (long)tableRva + r0;
                long t1 = (long)tableRva + r1;
                long t2 = (long)tableRva + r2;
                long t3 = (long)tableRva + r3;
                long t4 = (long)tableRva + r4;
                if (t0 < rdataLo || t0 >= rdataHi || t1 < rdataLo || t1 >= rdataHi ||
                    t2 < rdataLo || t2 >= rdataHi || t3 < rdataLo || t3 >= rdataHi ||
                    t4 < rdataLo || t4 >= rdataHi)
                {
                    continue;
                }
                if (MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t0 - rdataVa)), "Plugins") &&
                    MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t1 - rdataVa)), "Themes") &&
                    MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t2 - rdataVa)), "Plugin Catalog") &&
                    MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t3 - rdataVa)), "Sunbird") &&
                    MatchesAsciiAt(work, (int)(rdataPtr + (uint)(t4 - rdataVa)), "Updater"))
                {
                    var zPlugins = addStr("插件管理");
                    var zThemes = addStr("外觀主題");
                    var zCatalog = addStr("插件商店");
                    var zGeneral = addStr("一般設定");
                    var zUpdater = addStr("檢查更新");
                    work[f - 8] = (byte)zPlugins.Value;
                    work[f - 7] = (byte)zThemes.Value;
                    work[f - 6] = (byte)zCatalog.Value;
                    work[f - 5] = (byte)zGeneral.Value;
                    work[f - 4] = (byte)zUpdater.Value;
                    Array.Copy(BitConverter.GetBytes((int)((long)zPlugins.Key - (long)tableRva)), 0, work, f + 0, 4);
                    Array.Copy(BitConverter.GetBytes((int)((long)zThemes.Key - (long)tableRva)), 0, work, f + 4, 4);
                    Array.Copy(BitConverter.GetBytes((int)((long)zCatalog.Key - (long)tableRva)), 0, work, f + 8, 4);
                    Array.Copy(BitConverter.GetBytes((int)((long)zGeneral.Key - (long)tableRva)), 0, work, f + 12, 4);
                    Array.Copy(BitConverter.GetBytes((int)((long)zUpdater.Key - (long)tableRva)), 0, work, f + 16, 4);
                    sites += 5;
                    break;
                }
            }

            // 2. Patch inline `Themes` sidebar rows (`lea rcx, "Themes"; mov eax, 6`) & Themes grid title (`lea r8`)
            foreach (uint r in findRvas("Themes"))
            {
                if (!leaMap.ContainsKey(r)) continue;
                foreach (uint lr in leaMap[r])
                {
                    int lf = (int)(textPtr + (lr - textVa));
                    byte b0 = work[lf], mr = work[lf + 2];
                    int reg = (((b0 & 4) != 0) ? 8 : 0) | ((mr >> 3) & 7);
                    if (reg == 1 || reg == 8) patchLeaAt(lr, 6, "外觀主題");
                }
            }

            // 3. Patch scoped shared strings ("Sunbird", "Developer", "Plugins" grid, "Plugin Catalog" grid)
            foreach (uint r in findRvas("Sunbird"))
            {
                if (!leaMap.ContainsKey(r)) continue;
                foreach (uint lr in leaMap[r])
                {
                    if (anchorSettingsHeading != 0 && Math.Abs((long)lr - (long)anchorSettingsHeading) < 1024)
                    {
                        patchLeaAt(lr, 7, "一般設定");
                    }
                    else if (anchorReloadAll != 0 && lr < anchorReloadAll && (anchorReloadAll - lr) < 4096)
                    {
                        int lf = (int)(textPtr + (lr - textVa));
                        if (work[lf] == 0x4C && ((work[lf + 2] >> 3) & 7) == 0) // lea r8
                            patchLeaAt(lr, 7, "Ember");
                    }
                }
            }
            foreach (uint r in findRvas("Developer"))
            {
                if (!leaMap.ContainsKey(r)) continue;
                foreach (uint lr in leaMap[r])
                {
                    if (anchorStaffUnlock != 0 && Math.Abs((long)lr - (long)anchorStaffUnlock) < 4096)
                    {
                        patchLeaAt(lr, 9, "開發者");
                    }
                }
            }
            foreach (uint r in findRvas("Plugins"))
            {
                if (!leaMap.ContainsKey(r)) continue;
                foreach (uint lr in leaMap[r])
                {
                    int lf = (int)(textPtr + (lr - textVa));
                    if (work[lf] == 0x4C && ((work[lf + 2] >> 3) & 7) == 0) // lea r8 (grid title)
                        patchLeaAt(lr, 7, "已安裝插件");
                }
            }
            foreach (uint r in findRvas("Plugin Catalog"))
            {
                if (!leaMap.ContainsKey(r)) continue;
                foreach (uint lr in leaMap[r])
                {
                    int lf = (int)(textPtr + (lr - textVa));
                    if (work[lf] == 0x4C && ((work[lf + 2] >> 3) & 7) == 0) // lea r8 (grid title)
                        patchLeaAt(lr, 14, "插件商店");
                }
            }
            // 插件詳情彈窗內的 Settings 標題（僅限 lea r8 + 後接 sunbird-setting，絕對不會誤改 locate::settings_sidebar 的比對字串喔！）
            foreach (uint r in findRvas("Settings"))
            {
                int rOff = (int)(rdataPtr + (r - rdataVa));
                if (!MatchesAsciiAt(work, rOff + 9, "sunbird-setting-")) continue;
                if (!leaMap.ContainsKey(r)) continue;
                foreach (uint lr in leaMap[r])
                {
                    int lf = (int)(textPtr + (lr - textVa));
                    if (work[lf] == 0x4C && ((work[lf + 2] >> 3) & 7) == 0) // lea r8
                        patchLeaAt(lr, 8, "設定");
                }
            }
            // 插件設定彈窗內的動作按鈕 Run（精準比對前置 mov esi, 3 + lea rcx, "Run"）
            foreach (uint r in findRvas("Run"))
            {
                if (!leaMap.ContainsKey(r)) continue;
                foreach (uint lr in leaMap[r])
                {
                    int lf = (int)(textPtr + (lr - textVa));
                    if (lf >= textMin + 5 &&
                        work[lf] == 0x48 && ((work[lf + 2] >> 3) & 7) == 1 && // lea rcx
                        work[lf - 5] == 0xBE && BitConverter.ToInt32(work, lf - 4) == 3)
                    {
                        var zRun = addStr("執行");
                        int newDisp = (int)((long)zRun.Key - (long)(lr + 7));
                        Array.Copy(BitConverter.GetBytes(newDisp), 0, work, lf + 3, 4);
                        Array.Copy(BitConverter.GetBytes(zRun.Value), 0, work, lf - 4, 4);
                        sites++;
                    }
                }
            }

            // 3b. Patch Catalog `Reinstall` / `Install` button pair (`lea rax, "Reinstall"; lea r15, "Install"` + `lea rdi, [rax*2+7]`)
            if (anchorReinstall != 0)
            {
                int rf = (int)(textPtr + (anchorReinstall - textVa));
                int inf = rf + 7;
                if (inf + 7 <= textMax &&
                    (work[inf] == 0x48 || work[inf] == 0x4C) && work[inf + 1] == 0x8D && (work[inf + 2] & 0xC7) == 0x05)
                {
                    int inDisp = BitConverter.ToInt32(work, inf + 3);
                    long inTarget = (long)(anchorReinstall + 14) + inDisp;
                    if (inTarget >= rdataVa && inTarget + 7 <= (long)rdataVa + rdataSize &&
                        MatchesAsciiAt(work, (int)(rdataPtr + (uint)(inTarget - rdataVa)), "Install"))
                    {
                        // Scan forward for `48 8D 3C 45 07 00 00 00` (`lea rdi, [rax*2 + 7]`)
                        int scanEnd = Math.Min(textMax - 8, rf + 0x380);
                        for (int k = inf + 7; k < scanEnd; k++)
                        {
                            if (work[k] == 0x48 && work[k + 1] == 0x8D && work[k + 2] == 0x3C && work[k + 3] == 0x45 &&
                                work[k + 4] == 0x07 && work[k + 5] == 0x00 && work[k + 6] == 0x00 && work[k + 7] == 0x00)
                            {
                                var zReinstall = addStr("重新安裝"); // 12 bytes
                                var zInstall = addStr("安裝");       // 6 bytes
                                int dRe = (int)((long)zReinstall.Key - (long)(anchorReinstall + 7));
                                int dIn = (int)((long)zInstall.Key - (long)(anchorReinstall + 14));
                                Array.Copy(BitConverter.GetBytes(dRe), 0, work, rf + 3, 4);
                                Array.Copy(BitConverter.GetBytes(dIn), 0, work, inf + 3, 4);
                                // Replace `lea rdi, [rax*2 + 7]` (8B) with `imul edi, eax, 6; add edi, 6; nop; nop` (8B)
                                byte diff = (byte)(zReinstall.Value - zInstall.Value);
                                byte baseLen = (byte)zInstall.Value;
                                work[k + 0] = 0x6B; work[k + 1] = 0xF8; work[k + 2] = diff;
                                work[k + 3] = 0x83; work[k + 4] = 0xC7; work[k + 5] = baseLen;
                                work[k + 6] = 0x90; work[k + 7] = 0x90;
                                sites += 2;
                                break;
                            }
                        }
                    }
                }
            }

            // 3c. 一併中文化插件商店的 Show Installed / Hide Installed 共用長度 cmov 配對，兩者皆為 15 bytes 避免切換時截字喔
            {
                var zShowInst = addStr("顯示已安裝"); // 15 bytes
                var zHideInst = addStr("隱藏已安裝"); // 15 bytes
                var patchedHideRvas = new HashSet<uint>();
                foreach (uint sr in findRvas("Show Installed"))
                {
                    if (!leaMap.ContainsKey(sr)) continue;
                    foreach (uint slr in leaMap[sr])
                    {
                        int sf = (int)(textPtr + (slr - textVa));
                        int hf = sf + 7;
                        if (hf + 7 <= textMax &&
                            (work[hf] == 0x48 || work[hf] == 0x4C) && work[hf + 1] == 0x8D && (work[hf + 2] & 0xC7) == 0x05)
                        {
                            int hDisp = BitConverter.ToInt32(work, hf + 3);
                            long hTgt = (long)(slr + 14) + hDisp;
                            if (hTgt >= rdataVa && hTgt + 14 <= (long)rdataVa + rdataSize &&
                                MatchesAsciiAt(work, (int)(rdataPtr + (uint)(hTgt - rdataVa)), "Hide Installed"))
                            {
                                // 搜尋後方 +144B 內共用的 `mov qword [rsp+0x28], 14` 長度立即值（中間穿插 alloc_or_oom 呼叫）
                                int lenPos = -1;
                                int scanLim = Math.Min(textMax - 9, hf + 0xA0);
                                for (int k = hf + 7; k < scanLim; k++)
                                {
                                    if (work[k] == 0x48 && work[k + 1] == 0xC7 && work[k + 2] == 0x44 && work[k + 3] == 0x24 &&
                                        BitConverter.ToInt32(work, k + 5) == 14)
                                    {
                                        lenPos = k + 5;
                                        break;
                                    }
                                }
                                if (lenPos > 0 && zShowInst.Value == zHideInst.Value)
                                {
                                    Array.Copy(BitConverter.GetBytes((int)((long)zShowInst.Key - (long)(slr + 7))), 0, work, sf + 3, 4);
                                    Array.Copy(BitConverter.GetBytes((int)((long)zHideInst.Key - (long)(slr + 14))), 0, work, hf + 3, 4);
                                    Array.Copy(BitConverter.GetBytes(zHideInst.Value), 0, work, lenPos, 4);
                                    patchedHideRvas.Add(slr + 7);
                                    sites += 2;
                                }
                            }
                        }
                    }
                }
                foreach (uint hr in findRvas("Hide Installed"))
                {
                    if (!leaMap.ContainsKey(hr)) continue;
                    foreach (uint hlr in leaMap[hr])
                    {
                        if (!patchedHideRvas.Contains(hlr)) patchLeaAt(hlr, 14, "隱藏已安裝");
                    }
                }
            }

            // 4. Patch unique UI strings across Settings sidebar, Hero, General, Plugins, Themes, Catalog, Updater
            foreach (var kv in uiMap)
            {
                bool isManaIconCollisionKey = string.Equals(kv.Key, "Refresh", StringComparison.Ordinal);
                foreach (uint r in findRvas(kv.Key))
                {
                    if (!leaMap.ContainsKey(r)) continue;
                    foreach (uint lr in leaMap[r])
                    {
                        // catalog::render_tab 把圖示名 "Refresh" 與提示文字 "Refresh" 摺疊成同一個 LEA（連寫兩個相鄰欄位）；
                        // 必須跳過該處以避免把 Mana 圖示名改成 "重新整理" 導致圖示變拼圖，只翻 Updater 獨立按鈕！
                        if (isManaIconCollisionKey)
                        {
                            int lf = (int)(textPtr + (lr - textVa));
                            var checkOffs = FindAllStrLenImmOffsets(work, lf, kv.Key.Length, textMin, textMax);
                            if (checkOffs.Count > 1) continue;
                        }
                        patchLeaAt(lr, kv.Key.Length, kv.Value);
                    }
                }
            }

            // 4b. 同步修復上游 native_select 在未選取（Option<String>::None）時的 1<<63 vs -1 ABI 閃退
            if (TryPatchNativeSelectNoneNiche(work, textVa, textPtr, textSize, rdataVa, rdataPtr, rdataSize))
            {
                sites++;
            }

            // 4c. 徹底清理剩餘的使用者可見獨立 "Sunbird" LEA（通知／系統匣／彈窗）與 .rdata fmt::Arguments 動態模板
            PatchSafeStandaloneSunbirdLeas(origBytes, textVa, textPtr, textSize, rdataVa, rdataPtr, rdataSize, findRvas, leaMap, patchedLeas, patchLeaAt);
            sites += PatchRdataExactTemplateStrings(work, rdataPtr, rdataSize);

            // 5. Locate shared `card_text` called exactly once in catalog::item_card, plugins::card, and themes::card,
            //    build the 99-plugin ZH lookup table inside `.ember`, and redirect catalog & plugins calls via `.emberx`
            uint cardTextTarget = 0;
            uint catalogCardCallRva = 0;
            uint pluginsCardCallRva = 0;
            if (anchorReinstall != 0 && anchorBrokenPlugin != 0 && anchorThemeCardEdit != 0)
            {
                Func<uint, uint, Dictionary<uint, List<uint>>> scanCalls = delegate(uint vaStart, uint vaEnd)
                {
                    var m = new Dictionary<uint, List<uint>>();
                    uint lo = Math.Max(textVa, vaStart);
                    uint hi = Math.Min(textVa + textSize - 5, vaEnd);
                    for (uint va = lo; va < hi; va++)
                    {
                        int f = (int)(textPtr + (va - textVa));
                        if (work[f] != 0xE8) continue;
                        int rel = BitConverter.ToInt32(work, f + 1);
                        long dst = (long)(va + 5) + rel;
                        if (dst < textVa || dst >= (long)textVa + textSize) continue;
                        uint d = (uint)dst;
                        List<uint> list;
                        if (!m.TryGetValue(d, out list)) { list = new List<uint>(); m[d] = list; }
                        list.Add(va);
                    }
                    return m;
                };
                var cCat = scanCalls(anchorReinstall > 0x380 ? anchorReinstall - 0x380 : textVa, anchorReinstall);
                var cPlg = scanCalls(anchorBrokenPlugin, anchorBrokenPlugin + 0x260);
                var cThm = scanCalls(anchorThemeCardEdit > 0x680 ? anchorThemeCardEdit - 0x680 : textVa, anchorThemeCardEdit);
                foreach (var kv in cCat)
                {
                    if (kv.Value.Count == 1 &&
                        cPlg.ContainsKey(kv.Key) && cPlg[kv.Key].Count == 1 &&
                        cThm.ContainsKey(kv.Key) && cThm[kv.Key].Count == 1)
                    {
                        cardTextTarget = kv.Key;
                        catalogCardCallRva = kv.Value[0];
                        pluginsCardCallRva = cPlg[kv.Key][0];
                        break;
                    }
                }
            }

            byte[] trampCode = null;
            uint emberxVaPlanned = 0;
            if (cardTextTarget != 0 && catalogCardCallRva != 0 && pluginsCardCallRva != 0 &&
                VerifyCardTextAbi(work, textVa, textPtr, textSize, cardTextTarget, catalogCardCallRva, pluginsCardCallRva))
            {
                string[,] pluginZh = new string[,]
                {
                    { "always-expand-roles", "自動展開身分組", "在個人資料彈窗中自動展開完整身分組清單" },
                    { "always-super", "預設超級回應", "每次新增表情回應時皆以超級回應送出" },
                    { "anonymise-file-names", "匿名附件檔名", "上傳檔案時自動隨機更名並保留副檔名" },
                    { "better-folders", "資料夾側邊欄", "將開啟的伺服器資料夾顯示於側邊欄並可自訂圖示" },
                    { "bigger-stream-preview", "放大直播預覽", "從右鍵選單以全尺寸預覽他人的直播畫面" },
                    { "block-keywords", "關鍵字過濾", "自動隱藏包含指定關鍵字或規則的訊息" },
                    { "blur-nsfw", "NSFW 媒體模糊", "模糊限制級頻道的圖片、影片與 GIF，點擊才顯示" },
                    { "call-timer", "通話計時器", "在語音通話中顯示已通話時間（需重啟生效）" },
                    { "character-counter", "輸入字數統計", "在聊天輸入欄旁固定顯示目前字數／上限" },
                    { "clear-urls", "清除網址追蹤碼", "自動移除收發連結中的追蹤參數" },
                    { "collapse-channels", "收合頻道列表", "透過頂部按鈕或快捷鍵收合與展開左側頻道欄" },
                    { "copy-user-urls", "複製用戶連結", "在使用者與訊息選單新增「複製用戶連結」" },
                    { "ctrl-enter-send", "Ctrl+Enter 傳送", "改為 Enter 換行、Ctrl+Enter 送出訊息" },
                    { "custom-idle", "自訂閒置時間", "調整無操作多久後切換為閒置狀態，或永不閒置" },
                    { "custom-sounds", "自訂音效", "靜音或替換各項 Discord 提示音效（已播放音效需重啟套用）" },
                    { "custom-timestamps", "自訂時間格式", "依自訂格式顯示訊息時間，可包含秒數" },
                    { "dearrow", "YouTube 標題淨化", "使用 DeArrow 替換 YouTube 嵌入預覽的標題與縮圖" },
                    { "desktop-themes", "外觀主題引擎", "支援桌面版即時套用 .theme.css（上傳背景圖片請用「Ember 背景圖片與調色盤」或 /wallpaper）" },
                    { "disable-call-idle", "停用語音閒置踢出", "防止私訊通話獨處 3 分鐘自動掛斷或被移至掛機頻道" },
                    { "double-click-voice-channel", "雙擊加入語音", "改為雙擊語音頻道才加入，避免誤觸" },
                    { "edit-users", "自訂他人暱稱", "為聯絡人設定僅自己可見的備註名稱（右鍵或 /editname）" },
                    { "emoji-spam", "連續表情回應", "批次為訊息加上一組表情符號或字母回應" },
                    { "fakenitro", "免費 Nitro 輔助", "解鎖串流畫質與主題圖示，並以連結傳送與還原跨群表情貼圖" },
                    { "fake-profile-themes", "個人檔案配色", "顯示透過自介隱藏編碼設定的自訂個人檔案主題色" },
                    { "favorite-anything", "任意媒體收藏", "為圖片、圖片連結與影片加上如同 GIF 的收藏星號" },
                    { "fix-embeds", "修復社群預覽", "自動轉換 X/Twitter、Instagram、TikTok 等連結讓預覽正常顯示" },
                    { "font-changer", "自訂字體", "更換 Discord 桌面版介面顯示字體" },
                    { "game-activity-toggle", "遊戲狀態快捷鍵", "在麥克風靜音鈕旁新增遊戲動態顯示開關" },
                    { "gif-names", "GIF 快捷名稱", "為收藏 GIF 命名，輸入 :名稱: 即可快速傳送" },
                    { "gif-paste", "GIF 貼入輸入框", "點選 GIF 時改為貼到輸入框而非立刻送出" },
                    { "gif-provider-switcher", "切換 GIF 搜尋來源", "可自由切換 Tenor、Giphy 或 Klipy 搜尋 GIF" },
                    { "gif-shuffle", "隨機收藏 GIF", "在 GIF 選單新增按鈕，隨機傳送一張收藏 GIF" },
                    { "global-badges", "跨平台徽章顯示", "在個人資料上顯示其他 Discord 擴充工具的使用者徽章" },
                    { "hide-composer-buttons", "隱藏輸入欄多餘按鈕", "隱藏訊息輸入列中的贈禮、語音訊息等按鈕" },
                    { "hide-media", "隱藏媒體預覽", "預設隱藏附件、連結預覽與貼圖，點擊後再顯示" },
                    { "horizontal-server-list", "橫向伺服器列", "將伺服器清單改為顯示在視窗頂部或底部" },
                    { "ignore-calls", "略過來電提示", "將指定聯絡人、群組或全部來電設為靜音" },
                    { "image-zoom", "圖片放大鏡", "在圖片檢視器按住左鍵放大，滾輪縮放倍率、Shift+滾輪調鏡片大小" },
                    { "keyword-notify", "關鍵字提醒", "在指定伺服器出現設定的關鍵字或規則時發送通知" },
                    { "member-count", "伺服器人數統計", "滑鼠移到伺服器圖示時顯示總人數與線上人數" },
                    { "mention-avatars", "提及顯示頭像", "在使用者提及旁顯示頭像，在身分組提及旁顯示圖示" },
                    { "message-latency", "訊息延遲標記", "傳送耗時過長的訊息會在標題列顯示時鐘標記" },
                    { "message-logger", "防撤回與編輯紀錄", "保留已被刪除的訊息與編輯前後歷史紀錄" },
                    { "message-tags", "常用訊息標籤", "將常用文字存成標籤，用 /名稱 送出或 /tags 管理" },
                    { "middle-click-autoscroll", "中鍵自動捲動", "點擊滑鼠中鍵開啟平滑自動捲動列表" },
                    { "more-quick-reactions", "更多快速回應", "在訊息懸停工具列顯示更多常用表情按鈕" },
                    { "native-titlebar", "系統原生標題列", "使用系統標題列取代 Discord 自訂視窗按鈕（僅 Linux）" },
                    { "new-guild-settings", "新伺服器預設靜音", "加入新伺服器時自動套用預設靜音與通知規則" },
                    { "no-accidental-calls", "防止誤按通話", "隱藏私訊頁面上方的語音／視訊通話按鈕" },
                    { "no-ads", "隱藏推銷與 Nitro 廣告", "隱藏私訊列表的 Nitro、商店、任務與輸入框贈禮鈕" },
                    { "no-animations", "減少介面動畫", "關閉多項 Discord 介面過場與動態效果" },
                    { "no-blocked-messages", "徹底隱藏封鎖訊息", "完全隱藏已封鎖（及可選已忽略）使用者的訊息摺疊列" },
                    { "no-f1", "停用 F1 說明頁", "防止誤按 F1 鍵跳出 Discord 說明網頁" },
                    { "no-haptics", "關閉震動回饋", "停用應用程式內的觸覺與震動回饋" },
                    { "no-pending-count", "隱藏待處理紅點", "隱藏好友邀請與陌生訊息請求的數字徽章" },
                    { "no-profile-themes", "關閉個人檔案特效", "移除個人資料主題配色、頭像裝飾與特效" },
                    { "no-reply-mention", "回覆預設不標註", "回覆他人訊息時預設關閉 @ 提及通知" },
                    { "no-telemetry", "隱私保護（阻擋追蹤）", "封鎖 Discord 遙測數據回傳與使用行為統計" },
                    { "notification-volume", "降低通知音量", "調低通知、來電與其他系統提示音效音量" },
                    { "permissions-viewer", "權限檢視器", "檢視成員在伺服器與頻道中的身分組及完整權限" },
                    { "pin-dms", "置頂私訊分類", "將私訊與群組釘選至可折疊的彩色分類中" },
                    { "platform-indicators", "上線裝置顯示", "顯示對方目前使用桌面版、手機、網頁或主機上線" },
                    { "preview-message", "訊息預覽按鈕", "在送出前預覽訊息套用插件後的最終顯示樣子" },
                    { "questify", "任務通知與過濾", "提醒新任務與完成狀態，並隱藏不想看到的任務" },
                    { "quick-delete", "快速刪除訊息", "刪除訊息時略過確認彈窗直接刪除" },
                    { "quick-mention", "快速提及", "在訊息右鍵選單新增「快速提及」選項" },
                    { "read-all", "全部標為已讀", "在伺服器列首頁下方新增全部標為已讀按鈕" },
                    { "relationship-notifier", "好友與群組異動通知", "被解除好友、取消邀請或移出伺服器／群組時通知你" },
                    { "reverse-image-search", "以圖搜圖", "從訊息右鍵選單快速對圖片進行網路反向搜尋" },
                    { "reviewdb", "ReviewDB 評價", "在使用者個人資料頁面新增 ReviewDB 評價分頁" },
                    { "role-color-everywhere", "身分組名稱上色", "讓聊天訊息與介面文字套用發言者的身分組顏色" },
                    { "scroll-speed-fix", "修正滾輪速度", "修正畫面縮放時滑鼠滾輪捲動過慢的問題（僅 Linux）" },
                    { "send-and-forget", "轉發後留在原頻道", "轉發訊息到其他頻道或私訊後不自動跳轉離開" },
                    { "send-timestamps", "快捷時間戳記", "將反引號內的時間（如 13:37）自動轉為 Discord 時間戳記" },
                    { "server-details", "伺服器詳細資訊", "右鍵檢視伺服器資訊、好友與封鎖名單，並可懸停預覽" },
                    { "server-list-indicators", "首頁線上人數統計", "在伺服器列首頁下方顯示線上好友數與伺服器數量" },
                    { "session-notifier", "新裝置登入提醒", "帳號在其他新裝置登入時立即發出提醒" },
                    { "shader-background", "背景圖渲染引擎", "在 Discord 視窗底層渲染自訂背景圖與著色器效果" },
                    { "shortcut-screenshare", "快捷鍵控制螢幕分享", "透過全域快捷鍵啟動、停止或切換螢幕／視窗分享" },
                    { "show-all-message-buttons", "常駐顯示訊息按鈕", "不需按住 Shift 也固定顯示所有訊息操作按鈕" },
                    { "show-me-your-name", "同時顯示帳號名稱", "在使用者暱稱與顯示名稱旁同時顯示原始帳號名" },
                    { "show-timeout-duration", "顯示禁言剩餘時間", "在遭禁言成員名稱旁顯示剩餘禁言時間" },
                    { "silent-message-toggle", "靜音訊息開關", "可設定預設或加前綴發送不打擾對方的靜音訊息" },
                    { "silent-typing", "隱藏正在輸入狀態", "打字時不向伺服器送出「正在輸入…」提示" },
                    { "spoiler-mode", "自動防雷模式", "新增開關，開啟後送出的文字與媒體自動加上防雷遮罩" },
                    { "spotify-tweaks", "Spotify 播放增強", "語音通話不斷音、閒置保留狀態，免 Premium 也可一起聽" },
                    { "stream-codec-selector", "串流編碼選擇器", "自訂螢幕分享與直播偏好的影片／音訊編碼格式" },
                    { "taptap", "雙擊回覆與編輯", "雙擊他人訊息快速回覆，雙擊自己訊息快速編輯" },
                    { "text-replace", "自動文字替換", "送出訊息前依自訂尋找與取代規則自動轉換文字" },
                    { "translate", "訊息即時翻譯", "從訊息右鍵選單或指定頻道自動翻譯訊息（Google / Kagi）" },
                    { "typing-indicator", "頻道輸入中圖示", "有人在頻道打字時，於左側頻道列尾端顯示輸入圖示" },
                    { "unsuppress-embeds", "切換嵌入預覽", "從訊息右鍵選單隱藏或重新顯示連結嵌入預覽" },
                    { "valid-user", "修復未知用戶提及", "修復尚未載入的使用者提及顯示成 @unknown-user 的問題" },
                    { "view-icons", "頭像與圖示檢視", "在媒體檢視器中檢視、複製與儲存頭像及伺服器圖示" },
                    { "view-raw", "檢視原始訊息", "以純文字與 JSON 檢視器查看訊息原始內容" },
                    { "voice-indicator", "語音狀態標示", "在已加入語音頻道的使用者名稱旁顯示喇叭圖示" },
                    { "ember-theme", "Ember 背景圖片與調色盤", "直接上傳本機背景圖片（PNG/JPG/BMP）、調色盤、背景暗度與頻道框體（/bg、/wallpaper）" },
                    { "ember-emoji", "跨群表情與連結", "無 Nitro 跨群傳送動態／自訂表情與貼圖連結" },
                    { "ember-helper", "Ember 實用工具", "伺服器資訊（/serverinfo）、訊息複製純文字與快捷指令（/ember）" }
                };

                // Build O(1) length-bucketed lookup table (32 buckets * 4B = 128B directory + sorted 20B entries)
                int rawCount = pluginZh.GetLength(0);
                var sorted = new List<string[]>(rawCount);
                for (int i = 0; i < rawCount; i++)
                {
                    string k = pluginZh[i, 0];
                    if (k.Length > 0 && k.Length < 32)
                    {
                        sorted.Add(new[] { k, pluginZh[i, 1], pluginZh[i, 2] });
                    }
                }
                sorted.Sort(delegate(string[] a, string[] b)
                {
                    int c = a[0].Length.CompareTo(b[0].Length);
                    return c != 0 ? c : string.CompareOrdinal(a[0], b[0]);
                });

                int count = sorted.Count;
                ushort[] bucketStart = new ushort[32];
                ushort[] bucketCount = new ushort[32];
                for (int i = 0; i < count; i++)
                {
                    int kl = sorted[i][0].Length;
                    if (bucketCount[kl] == 0) bucketStart[kl] = (ushort)i;
                    bucketCount[kl]++;
                }

                while ((pool.Count & 3) != 0) pool.Add(0);
                int tablePoolStart = pool.Count;
                uint tableRva = emberVa + (uint)tablePoolStart;

                // Reserve 128B bucket directory + count * 20B packed entries
                int tableHeaderBytes = 128 + count * 20;
                for (int i = 0; i < tableHeaderBytes; i++) pool.Add(0);
                for (int b = 0; b < 32; b++)
                {
                    int off = tablePoolStart + b * 4;
                    pool[off + 0] = (byte)(bucketStart[b] & 0xFF);
                    pool[off + 1] = (byte)((bucketStart[b] >> 8) & 0xFF);
                    pool[off + 2] = (byte)(bucketCount[b] & 0xFF);
                    pool[off + 3] = (byte)((bucketCount[b] >> 8) & 0xFF);
                }

                for (int i = 0; i < count; i++)
                {
                    var kEntry = addStr(sorted[i][0]);
                    var tEntry = addStr(sorted[i][1]);
                    var dEntry = addStr(sorted[i][2]);
                    int eOff = tablePoolStart + 128 + i * 20;
                    uint[] fields = new uint[]
                    {
                        kEntry.Key - tableRva,
                        tEntry.Key - tableRva, (uint)tEntry.Value,
                        dEntry.Key - tableRva, (uint)dEntry.Value
                    };
                    for (int f = 0; f < 5; f++)
                    {
                        byte[] fb = BitConverter.GetBytes(fields[f]);
                        for (int b = 0; b < 4; b++) pool[eOff + f * 4 + b] = fb[b];
                    }
                }

                // 在計算 `.emberx` 虛擬位址之前先把外觀主題頁雙按鈕與直開選圖字串放進 `.ember`，確保兩者頁邊界完全一致喔
                var emberUploadBtnId = addStr("ember-theme-upload");
                var emberUploadBtnLabel = addStr("上傳背景");
                var emberPaletteBtnId = addStr("ember-theme-palette");
                var emberPaletteBtnLabel = addStr("調色盤");
                var emberPluginIdStr = addStr("ember-theme");
                var emberPickKeyStr = addStr("pickWallpaperBtn");

                // Compute `.emberx` VA right after `.ember`
                uint emberxVa = AlignUpU32(emberVa + (uint)pool.Count, secAlign);
                emberxVaPlanned = emberxVa;

                // Assemble O(1) length-bucketed PIC x86-64 trampoline for
                // card_text(sret=rcx, b=rdx, name=r8/r9, desc=[rsp+0x28]/[rsp+0x30])
                var code = new List<byte>(128);
                code.AddRange(new byte[] { 0x49, 0x83, 0xF9, 0x20 });             // cmp r9, 32
                int jaeDirectPatch = code.Count + 1;
                code.AddRange(new byte[] { 0x73, 0x00 });                         // jae .direct_tail (zero push/pop!)
                int leaDispPos = code.Count + 3;
                code.AddRange(new byte[] { 0x4C, 0x8D, 0x15, 0, 0, 0, 0 });       // lea r10, [rip + tableRva]
                int tableDisp = (int)((long)tableRva - (long)(emberxVa + (uint)code.Count));
                byte[] tdB = BitConverter.GetBytes(tableDisp);
                for (int i = 0; i < 4; i++) code[leaDispPos + i] = tdB[i];

                code.AddRange(new byte[] { 0x43, 0x0F, 0xB7, 0x44, 0x8A, 0x02 }); // movzx eax, word [r10 + r9*4 + 2] (count)
                code.AddRange(new byte[] { 0x85, 0xC0 });                         // test eax, eax
                int jzDirectPatch = code.Count + 1;
                code.AddRange(new byte[] { 0x74, 0x00 });                         // jz .direct_tail (zero push/pop!)

                code.Add(0x53); // push rbx
                code.Add(0x56); // push rsi
                code.Add(0x57); // push rdi
                code.AddRange(new byte[] { 0x47, 0x0F, 0xB7, 0x1C, 0x8A });       // movzx r11d, word [r10 + r9*4] (startIdx)
                code.AddRange(new byte[] { 0x4F, 0x8D, 0x1C, 0x9B });             // lea r11, [r11 + r11*4]        (*5)
                code.AddRange(new byte[] { 0x4F, 0x8D, 0x9C, 0x9A, 0x80, 0, 0, 0 }); // lea r11, [r10 + r11*4 + 128] (*20 + 128)

                int lblLoop = code.Count;
                code.AddRange(new byte[] { 0x41, 0x8B, 0x3B });                   // mov edi, [r11] (keyOff)
                code.AddRange(new byte[] { 0x4C, 0x01, 0xD7 });                   // add rdi, r10
                code.AddRange(new byte[] { 0x4C, 0x89, 0xCE });                   // mov rsi, r9    (keyLen > 0)

                int lblCmp = code.Count;
                code.AddRange(new byte[] { 0x48, 0xFF, 0xCE });                   // dec rsi
                code.AddRange(new byte[] { 0x41, 0x8A, 0x1C, 0x30 });             // mov bl, [r8 + rsi]
                code.AddRange(new byte[] { 0x3A, 0x1C, 0x37 });                   // cmp bl, [rdi + rsi]
                int jneNextPatch = code.Count + 1;
                code.AddRange(new byte[] { 0x75, 0x00 });                         // jne .next
                code.AddRange(new byte[] { 0x48, 0x85, 0xF6 });                   // test rsi, rsi
                int jnzCmpRel = lblCmp - (code.Count + 2);
                code.AddRange(new byte[] { 0x75, (byte)(sbyte)jnzCmpRel });       // jnz .cmp

                // Found!
                code.AddRange(new byte[] { 0x45, 0x8B, 0x43, 0x04 });             // mov r8d, [r11 + 4]  (titleOff)
                code.AddRange(new byte[] { 0x4D, 0x01, 0xD0 });                   // add r8, r10         (titlePtr)
                code.AddRange(new byte[] { 0x45, 0x8B, 0x4B, 0x08 });             // mov r9d, [r11 + 8]  (titleLen)
                code.AddRange(new byte[] { 0x41, 0x8B, 0x43, 0x0C });             // mov eax, [r11 + 12] (descOff)
                code.AddRange(new byte[] { 0x4C, 0x01, 0xD0 });                   // add rax, r10        (descPtr)
                code.AddRange(new byte[] { 0x45, 0x8B, 0x5B, 0x10 });             // mov r11d, [r11 + 16](descLen)
                code.AddRange(new byte[] { 0x5F, 0x5E, 0x5B });                   // pop rdi; pop rsi; pop rbx
                code.AddRange(new byte[] { 0x48, 0x89, 0x44, 0x24, 0x28 });       // mov [rsp + 0x28], rax
                code.AddRange(new byte[] { 0x4C, 0x89, 0x5C, 0x24, 0x30 });       // mov [rsp + 0x30], r11
                int jmp1Pos = code.Count + 1;
                code.AddRange(new byte[] { 0xE9, 0, 0, 0, 0 });                   // jmp card_text
                int jmp1Rel = (int)((long)cardTextTarget - (long)(emberxVa + (uint)code.Count));
                byte[] j1B = BitConverter.GetBytes(jmp1Rel);
                for (int i = 0; i < 4; i++) code[jmp1Pos + i] = j1B[i];

                int lblNext = code.Count;
                code[jneNextPatch] = (byte)(sbyte)(lblNext - (jneNextPatch + 1));
                code.AddRange(new byte[] { 0x49, 0x83, 0xC3, 0x14 });             // add r11, 20
                code.AddRange(new byte[] { 0xFF, 0xC8 });                         // dec eax
                int jnzLoopRel = lblLoop - (code.Count + 2);
                code.AddRange(new byte[] { 0x75, (byte)(sbyte)jnzLoopRel });      // jnz .loop

                code.AddRange(new byte[] { 0x5F, 0x5E, 0x5B });                   // pop rdi; pop rsi; pop rbx

                int lblDirectTail = code.Count;
                code[jaeDirectPatch] = (byte)(sbyte)(lblDirectTail - (jaeDirectPatch + 1));
                code[jzDirectPatch] = (byte)(sbyte)(lblDirectTail - (jzDirectPatch + 1));
                int jmp2Pos = code.Count + 1;
                code.AddRange(new byte[] { 0xE9, 0, 0, 0, 0 });                   // jmp card_text
                int jmp2Rel = (int)((long)cardTextTarget - (long)(emberxVa + (uint)code.Count));
                byte[] j2B = BitConverter.GetBytes(jmp2Rel);
                for (int i = 0; i < 4; i++) code[jmp2Pos + i] = j2B[i];

                trampCode = code.ToArray();

                // Redirect catalog::item_card and plugins::card calls to `emberxVa`
                int catCallOff = (int)(textPtr + (catalogCardCallRva - textVa));
                int plgCallOff = (int)(textPtr + (pluginsCardCallRva - textVa));
                int catRel = (int)((long)emberxVa - (long)(catalogCardCallRva + 5));
                int plgRel = (int)((long)emberxVa - (long)(pluginsCardCallRva + 5));
                Array.Copy(BitConverter.GetBytes(catRel), 0, work, catCallOff + 1, 4);
                Array.Copy(BitConverter.GetBytes(plgRel), 0, work, plgCallOff + 1, 4);
                sites += count;

                // 6. 讓插件管理與插件商店搜尋框同時支援「繁體中文＋英文」關鍵字搜尋！
                //    精準定位 catalog::item_card 與 plugins::next_matching_card 共用的 matches_query(name, desc, query) -> bool
                uint matchesQueryTarget = 0;
                uint catSearchCallRva = 0;
                uint plgSearchCallRva = 0;
                {
                    Func<uint, uint, Dictionary<uint, List<uint>>> scanSearchCalls = delegate(uint vaStart, uint vaEnd)
                    {
                        var m = new Dictionary<uint, List<uint>>();
                        uint lo = Math.Max(textVa, vaStart);
                        uint hi = Math.Min(textVa + textSize - 7, vaEnd);
                        for (uint va = lo; va < hi; va++)
                        {
                            int f = (int)(textPtr + (va - textVa));
                            if (work[f] != 0xE8) continue;
                            // 驗證呼叫後緊接 `84 C0` (`test al, al`) 且前方 32 bytes 內有 `0F 7F 44 24 20` (`movdqu [rsp+0x20], xmm0`)
                            if (work[f + 5] != 0x84 || work[f + 6] != 0xC0) continue;
                            bool hasStackQuery = false;
                            int lookBack = Math.Max((int)textPtr, f - 32);
                            for (int p = lookBack; p <= f - 5; p++)
                            {
                                if (work[p] == 0x0F && work[p + 1] == 0x7F && work[p + 2] == 0x44 &&
                                    work[p + 3] == 0x24 && work[p + 4] == 0x20)
                                {
                                    hasStackQuery = true;
                                    break;
                                }
                            }
                            if (!hasStackQuery) continue;
                            int rel = BitConverter.ToInt32(work, f + 1);
                            long dst = (long)(va + 5) + rel;
                            if (dst < textVa || dst >= (long)textVa + textSize) continue;
                            uint d = (uint)dst;
                            List<uint> list;
                            if (!m.TryGetValue(d, out list)) { list = new List<uint>(1); m[d] = list; }
                            list.Add(va);
                        }
                        return m;
                    };

                    var sCat = scanSearchCalls(catalogCardCallRva > 0xC00 ? catalogCardCallRva - 0xC00 : textVa, catalogCardCallRva);
                    var sPlg = scanSearchCalls(pluginsCardCallRva > 0x600 ? pluginsCardCallRva - 0x600 : textVa, pluginsCardCallRva);
                    foreach (var kv in sCat)
                    {
                        if (kv.Value.Count == 1 && sPlg.ContainsKey(kv.Key) && sPlg[kv.Key].Count == 1)
                        {
                            matchesQueryTarget = kv.Key;
                            catSearchCallRva = kv.Value[0];
                            plgSearchCallRva = sPlg[kv.Key][0];
                            break;
                        }
                    }
                }

                if (matchesQueryTarget != 0 && catSearchCallRva != 0 && plgSearchCallRva != 0)
                {
                    while ((code.Count & 15) != 0) code.Add(0xCC);
                    uint searchTrampVa = emberxVa + (uint)code.Count;

                    // matches_query_zh(rcx=name_ptr, rdx=name_len, r8=desc_ptr, r9=desc_len, [rsp+0x28]=query_ptr, [rsp+0x30]=query_len) -> al
                    // 6 pushes (48B) + sub rsp, 0x38 (56B) => rsp 16-byte aligned; entry [rsp+0x28]/[rsp+0x30] at [rsp+0x90]/[rsp+0x98]
                    code.AddRange(new byte[] { 0x53, 0x56, 0x57, 0x41, 0x54, 0x41, 0x55, 0x41, 0x56 }); // push rbx,rsi,rdi,r12,r13,r14
                    code.AddRange(new byte[] { 0x48, 0x83, 0xEC, 0x38 });                               // sub rsp, 0x38
                    code.AddRange(new byte[] { 0x49, 0x89, 0xCC });                                     // mov r12, rcx (name_ptr)
                    code.AddRange(new byte[] { 0x49, 0x89, 0xD5 });                                     // mov r13, rdx (name_len)
                    code.AddRange(new byte[] { 0x4C, 0x8B, 0xB4, 0x24, 0x90, 0x00, 0x00, 0x00 });       // mov r14, [rsp+0x90] (query_ptr)
                    code.AddRange(new byte[] { 0x48, 0x8B, 0x9C, 0x24, 0x98, 0x00, 0x00, 0x00 });       // mov rbx, [rsp+0x98] (query_len)

                    // 1) 先用原本的英文名稱與英文描述比對，英文關鍵字（如 nitro / translate）照常命中
                    code.AddRange(new byte[] { 0x4C, 0x89, 0x74, 0x24, 0x20 });                         // mov [rsp+0x20], r14
                    code.AddRange(new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x28 });                         // mov [rsp+0x28], rbx
                    int sqCall1Pos = code.Count + 1;
                    code.AddRange(new byte[] { 0xE8, 0, 0, 0, 0 });                                     // call matches_query
                    int sqCall1Rel = (int)((long)matchesQueryTarget - (long)(emberxVa + (uint)code.Count));
                    byte[] sq1B = BitConverter.GetBytes(sqCall1Rel);
                    for (int i = 0; i < 4; i++) code[sqCall1Pos + i] = sq1B[i];

                    code.AddRange(new byte[] { 0x84, 0xC0 });                                           // test al, al
                    int jnzDonePos = code.Count + 2;
                    code.AddRange(new byte[] { 0x0F, 0x85, 0, 0, 0, 0 });                               // jnz .ret_done

                    // 2) 若英文沒中，從 .ember 99 插件繁中表查出中文標題與中文簡介再比對一次喔！
                    code.AddRange(new byte[] { 0x49, 0x83, 0xFD, 0x20 });                               // cmp r13, 32
                    int jaeZeroPos = code.Count + 2;
                    code.AddRange(new byte[] { 0x0F, 0x83, 0, 0, 0, 0 });                               // jae .ret_zero

                    int sqLeaPos = code.Count + 3;
                    code.AddRange(new byte[] { 0x4C, 0x8D, 0x15, 0, 0, 0, 0 });                         // lea r10, [rip + tableRva]
                    int sqTableDisp = (int)((long)tableRva - (long)(emberxVa + (uint)code.Count));
                    byte[] sqTdB = BitConverter.GetBytes(sqTableDisp);
                    for (int i = 0; i < 4; i++) code[sqLeaPos + i] = sqTdB[i];

                    code.AddRange(new byte[] { 0x43, 0x0F, 0xB7, 0x44, 0xAA, 0x02 });                   // movzx eax, word [r10 + r13*4 + 2]
                    code.AddRange(new byte[] { 0x85, 0xC0 });                                           // test eax, eax
                    int jzZeroPos = code.Count + 2;
                    code.AddRange(new byte[] { 0x0F, 0x84, 0, 0, 0, 0 });                               // jz .ret_zero

                    code.AddRange(new byte[] { 0x47, 0x0F, 0xB7, 0x1C, 0xAA });                         // movzx r11d, word [r10 + r13*4]
                    code.AddRange(new byte[] { 0x4F, 0x8D, 0x1C, 0x9B });                               // lea r11, [r11 + r11*4]
                    code.AddRange(new byte[] { 0x4F, 0x8D, 0x9C, 0x9A, 0x80, 0, 0, 0 });                // lea r11, [r10 + r11*4 + 128]

                    int sqLblLoop = code.Count;
                    code.AddRange(new byte[] { 0x41, 0x8B, 0x3B });                                     // mov edi, [r11]
                    code.AddRange(new byte[] { 0x4C, 0x01, 0xD7 });                                     // add rdi, r10
                    code.AddRange(new byte[] { 0x4C, 0x89, 0xEE });                                     // mov rsi, r13

                    int sqLblCmp = code.Count;
                    code.AddRange(new byte[] { 0x48, 0xFF, 0xCE });                                     // dec rsi
                    code.AddRange(new byte[] { 0x41, 0x8A, 0x0C, 0x34 });                               // mov cl, [r12 + rsi]
                    code.AddRange(new byte[] { 0x3A, 0x0C, 0x37 });                                     // cmp cl, [rdi + rsi]
                    int sqJneNextPatch = code.Count + 1;
                    code.AddRange(new byte[] { 0x75, 0x00 });                                           // jne .next
                    code.AddRange(new byte[] { 0x48, 0x85, 0xF6 });                                     // test rsi, rsi
                    int sqJnzCmpRel = sqLblCmp - (code.Count + 2);
                    code.AddRange(new byte[] { 0x75, (byte)(sbyte)sqJnzCmpRel });                       // jnz .cmp

                    // 找到對應繁中標題與簡介，直接重用原函式做完整 UTF-8 / 大小寫無關搜尋！
                    code.AddRange(new byte[] { 0x41, 0x8B, 0x4B, 0x04 });                               // mov ecx, [r11 + 4]
                    code.AddRange(new byte[] { 0x4C, 0x01, 0xD1 });                                     // add rcx, r10
                    code.AddRange(new byte[] { 0x41, 0x8B, 0x53, 0x08 });                               // mov edx, [r11 + 8]
                    code.AddRange(new byte[] { 0x45, 0x8B, 0x43, 0x0C });                               // mov r8d, [r11 + 12]
                    code.AddRange(new byte[] { 0x4D, 0x01, 0xD0 });                                     // add r8, r10
                    code.AddRange(new byte[] { 0x45, 0x8B, 0x4B, 0x10 });                               // mov r9d, [r11 + 16]
                    code.AddRange(new byte[] { 0x4C, 0x89, 0x74, 0x24, 0x20 });                         // mov [rsp+0x20], r14
                    code.AddRange(new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x28 });                         // mov [rsp+0x28], rbx
                    int sqCall2Pos = code.Count + 1;
                    code.AddRange(new byte[] { 0xE8, 0, 0, 0, 0 });                                     // call matches_query
                    int sqCall2Rel = (int)((long)matchesQueryTarget - (long)(emberxVa + (uint)code.Count));
                    byte[] sq2B = BitConverter.GetBytes(sqCall2Rel);
                    for (int i = 0; i < 4; i++) code[sqCall2Pos + i] = sq2B[i];
                    int jmpDonePatch = code.Count + 1;
                    code.AddRange(new byte[] { 0xEB, 0x00 });                                           // jmp .ret_done

                    int sqLblNext = code.Count;
                    code[sqJneNextPatch] = (byte)(sbyte)(sqLblNext - (sqJneNextPatch + 1));
                    code.AddRange(new byte[] { 0x49, 0x83, 0xC3, 0x14 });                               // add r11, 20
                    code.AddRange(new byte[] { 0xFF, 0xC8 });                                           // dec eax
                    int sqJnzLoopRel = sqLblLoop - (code.Count + 2);
                    code.AddRange(new byte[] { 0x75, (byte)(sbyte)sqJnzLoopRel });                      // jnz .loop

                    int sqLblZero = code.Count;
                    byte[] jaeB = BitConverter.GetBytes(sqLblZero - (jaeZeroPos + 4));
                    byte[] jzB = BitConverter.GetBytes(sqLblZero - (jzZeroPos + 4));
                    for (int i = 0; i < 4; i++) { code[jaeZeroPos + i] = jaeB[i]; code[jzZeroPos + i] = jzB[i]; }
                    code.AddRange(new byte[] { 0x31, 0xC0 });                                           // xor eax, eax

                    int sqLblDone = code.Count;
                    byte[] jnzDoneB = BitConverter.GetBytes(sqLblDone - (jnzDonePos + 4));
                    for (int i = 0; i < 4; i++) code[jnzDonePos + i] = jnzDoneB[i];
                    code[jmpDonePatch] = (byte)(sbyte)(sqLblDone - (jmpDonePatch + 1));
                    code.AddRange(new byte[] { 0x48, 0x83, 0xC4, 0x38 });                               // add rsp, 0x38
                    code.AddRange(new byte[] { 0x41, 0x5E, 0x41, 0x5D, 0x41, 0x5C, 0x5F, 0x5E, 0x5B, 0xC3 }); // pop r14..rbx; ret

                    trampCode = code.ToArray();

                    int catSrOff = (int)(textPtr + (catSearchCallRva - textVa));
                    int plgSrOff = (int)(textPtr + (plgSearchCallRva - textVa));
                    int catSrRel = (int)((long)searchTrampVa - (long)(catSearchCallRva + 5));
                    int plgSrRel = (int)((long)searchTrampVa - (long)(plgSearchCallRva + 5));
                    Array.Copy(BitConverter.GetBytes(catSrRel), 0, work, catSrOff + 1, 4);
                    Array.Copy(BitConverter.GetBytes(plgSrRel), 0, work, plgSrOff + 1, 4);
                    sites += 2;
                }

                // 6b. 修復上游 phoenix.dll v0.8.8 在 Discord 2.0.102170+ 開啟任何含滑桿設定視窗即閃退的 ABI 錯誤！
                //     上游呼叫 hosted::slider::state_new 時漏傳第 4 參數 r9（&f32），導致 Discord.exe 讀取無效指標 0xC0000005；
                //     在這裡用 9B 跳板補齊 mov r9, r8 再尾端跳轉，一次徹底修好調色盤、主題齒輪與所有插件滑桿！
                {
                    uint sliderCallRva, sliderSlotRva;
                    if (TryFindSliderStateNewCallSite(work, textVa, textPtr, textSize, out sliderCallRva, out sliderSlotRva))
                    {
                        while ((code.Count & 15) != 0) code.Add(0xCC);
                        uint sliderFixVa = emberxVa + (uint)code.Count;
                        code.AddRange(new byte[] { 0x4D, 0x89, 0xC1 });       // mov r9, r8
                        int jmpSlotPos = code.Count + 2;
                        code.AddRange(new byte[] { 0xFF, 0x25, 0, 0, 0, 0 }); // jmp qword ptr [rip + sliderSlotRva]
                        byte[] slotRelB = BitConverter.GetBytes((int)((long)sliderSlotRva - (long)(emberxVa + (uint)code.Count)));
                        for (int i = 0; i < 4; i++) code[jmpSlotPos + i] = slotRelB[i];

                        trampCode = code.ToArray();

                        int sCallOff = (int)(textPtr + (sliderCallRva - textVa));
                        work[sCallOff] = 0xE8;
                        Array.Copy(BitConverter.GetBytes((int)((long)sliderFixVa - (long)(sliderCallRva + 5u))), 0, work, sCallOff + 1, 4);
                        work[sCallOff + 5] = 0x90;
                        sites++;
                    }
                }

                // 7. 在「Ember 設定 → 外觀主題」頂部工具列獨立拆分兩個原生按鈕：「上傳背景」與「調色盤」！
                //    「上傳背景」點擊直接呼出 Windows 原生圖片上傳視窗（零多餘彈窗）；
                //    「調色盤」點擊開啟已徹底修復滑桿閃退的 2D 全彩調色盤＋色碼輸入＋RGB 浮動面板設定視窗喔！
                {
                    uint themesImportUrlLea = 0;
                    foreach (uint r in findRvas("sunbird-theme-import-url"))
                    {
                        if (leaMap.ContainsKey(r) && leaMap[r].Count == 1) { themesImportUrlLea = leaMap[r][0]; break; }
                    }

                    uint themesImportUrlCallRva = 0, iconButtonTarget = 0;
                    uint allocActionSlotTarget = 0, actionButtonTarget = 0, actionVtableRva = 0;
                    uint gpuiAllocOff = 0, gpuiDivChildBtnOff = 0, rustAllocTarget = 0;
                    uint takeActionCallRva = 0, takeActionTarget = 0, pressPluginBtnTarget = 0;

                    if (themesImportUrlLea != 0 && anchorReloadAll != 0)
                    {
                        // (a) 定位 Themes 頂部工具列第一個 icon_button 呼叫點（緊接 cmp dword [rbp+disp], 1; jne）與前方的 256B row_div
                        int tLeaOff = (int)(textPtr + (themesImportUrlLea - textVa));
                        bool hasRowDiv = false;
                        int divScanLo = Math.Max(textMin, tLeaOff - 0x80);
                        for (int k = divScanLo; k <= tLeaOff - 12; k++)
                        {
                            if (work[k] == 0x48 && work[k + 1] == 0x8D && work[k + 2] == 0x9D) // lea rbx, [rbp+disp32]
                            {
                                for (int m = k + 7; m <= Math.Min(tLeaOff - 6, k + 24); m++)
                                {
                                    if (work[m] == 0x41 && work[m + 1] == 0xB8 &&
                                        work[m + 2] == 0x00 && work[m + 3] == 0x01 && work[m + 4] == 0x00 && work[m + 5] == 0x00)
                                    {
                                        hasRowDiv = true;
                                        break;
                                    }
                                }
                                if (hasRowDiv) break;
                            }
                        }
                        if (hasRowDiv)
                        {
                            int tScanHi = Math.Min(textMax - 14, tLeaOff + 0x200);
                            for (int k = tLeaOff; k < tScanHi; k++)
                            {
                                if (work[k] == 0xE8 && work[k + 5] == 0x90 &&
                                    work[k + 6] == 0x83 && work[k + 7] == 0xBD &&
                                    work[k + 12] == 0x01 && work[k + 13] == 0x75)
                                {
                                    uint callVa = textVa + (uint)(k - textPtr);
                                    int rel = BitConverter.ToInt32(work, k + 1);
                                    long dst = (long)(callVa + 5) + rel;
                                    if (dst >= textVa && dst < (long)textVa + textSize)
                                    {
                                        // 驗證後面還有 2 個對同一個 icon_button 的呼叫（import-file、folder）
                                        int sameCount = 0;
                                        int verifyHi = Math.Min(textMax - 5, k + 0x260);
                                        for (int v = k + 5; v < verifyHi; v++)
                                        {
                                            if (work[v] == 0xE8)
                                            {
                                                uint vVa = textVa + (uint)(v - textPtr);
                                                if ((long)(vVa + 5) + BitConverter.ToInt32(work, v + 1) == dst) sameCount++;
                                            }
                                        }
                                        if (sameCount == 2)
                                        {
                                            themesImportUrlCallRva = callVa;
                                            iconButtonTarget = (uint)dst;
                                            break;
                                        }
                                    }
                                }
                            }
                        }

                        // (b) 從 Hero「Reload All」錨點精準萃取 alloc_action_slot、action_button、vtable 與 gpui 偏移
                        int rLeaOff = (int)(textPtr + (anchorReloadAll - textVa));
                        int rLo = Math.Max(textMin, rLeaOff - 0x70);
                        for (int k = rLo; k <= rLeaOff - 7; k++)
                        {
                            if (k <= rLeaOff - 15 && work[k] == 0x48 && work[k + 1] == 0xB8 &&
                                work[k + 2] == 0x0F && work[k + 3] == 0x00 && work[k + 4] == 0x00 && work[k + 5] == 0x00 &&
                                work[k + 6] == 0x00 && work[k + 7] == 0x00 && work[k + 8] == 0x00 && work[k + 9] == 0x80)
                            {
                                for (int m = k + 10; m <= Math.Min(rLeaOff - 5, k + 36); m++)
                                {
                                    if (work[m] == 0xE8)
                                    {
                                        uint cVa = textVa + (uint)(m - textPtr);
                                        long d = (long)(cVa + 5) + BitConverter.ToInt32(work, m + 1);
                                        if (d >= textVa && d < (long)textVa + textSize) { allocActionSlotTarget = (uint)d; break; }
                                    }
                                }
                            }
                            if (gpuiAllocOff == 0 && work[k] == 0xFF && work[k + 1] == 0x97) // call [rdi + disp32]
                            {
                                uint off = BitConverter.ToUInt32(work, k + 2);
                                if (off >= 0x100 && off <= 0x600) gpuiAllocOff = off;
                            }
                            if (actionVtableRva == 0 && work[k] == 0x4C && work[k + 1] == 0x8D && work[k + 2] == 0x35) // lea r14, [rip+disp32]
                            {
                                uint lVa = textVa + (uint)(k - textPtr);
                                long vt = (long)(lVa + 7) + BitConverter.ToInt32(work, k + 3);
                                if (vt >= rdataVa && vt + 32 <= (long)rdataVa + rdataSize)
                                {
                                    int vOff = (int)(rdataPtr + (uint)(vt - rdataVa));
                                    if (BitConverter.ToUInt64(work, vOff + 8) == 8 && BitConverter.ToUInt64(work, vOff + 16) == 8)
                                        actionVtableRva = (uint)vt;
                                }
                            }
                        }
                        int rHi = Math.Min(textMax - 6, rLeaOff + 0x100);
                        for (int k = rLeaOff; k < rHi; k++)
                        {
                            if (actionButtonTarget == 0 && work[k] == 0xE8)
                            {
                                uint cVa = textVa + (uint)(k - textPtr);
                                long d = (long)(cVa + 5) + BitConverter.ToInt32(work, k + 1);
                                if (d >= textVa && d < (long)textVa + textSize)
                                {
                                    // 驗證 action_button 結尾確實回傳 2048B (0x800) Button 結構
                                    int abOff = (int)(textPtr + ((uint)d - textVa));
                                    int abEnd = Math.Min(textMax - 6, abOff + 0x200);
                                    bool is2048 = false;
                                    for (int j = abOff; j < abEnd; j++)
                                    {
                                        if (work[j] == 0x41 && work[j + 1] == 0xB8 &&
                                            work[j + 2] == 0x00 && work[j + 3] == 0x08 && work[j + 4] == 0x00 && work[j + 5] == 0x00)
                                        {
                                            is2048 = true;
                                            break;
                                        }
                                    }
                                    if (is2048) actionButtonTarget = (uint)d;
                                }
                            }
                            if (actionButtonTarget != 0 && gpuiDivChildBtnOff == 0 && work[k] == 0xFF && work[k + 1] == 0x90) // call [rax + disp32]
                            {
                                uint off = BitConverter.ToUInt32(work, k + 2);
                                if (off >= 0x100 && off <= 0x600) gpuiDivChildBtnOff = off;
                            }
                        }

                        // (c) 從 plugins::card 的 OpenPlugin (tag 6) 精準萃取 Rust HeapAlloc 包裝函式
                        int pCardOff = (int)(textPtr + (pluginsCardCallRva - textVa));
                        int pScanHi = Math.Min(textMax - 10, pCardOff + 0x600);
                        for (int k = pCardOff; k < pScanHi; k++)
                        {
                            if (work[k] == 0x48 && work[k + 1] == 0xBA &&
                                work[k + 2] == 0x06 && work[k + 3] == 0x00 && work[k + 4] == 0x00 && work[k + 5] == 0x00 &&
                                work[k + 6] == 0x00 && work[k + 7] == 0x00 && work[k + 8] == 0x00 && work[k + 9] == 0x80)
                            {
                                int backLo = Math.Max(textMin, k - 0x90);
                                for (int m = k - 10; m >= backLo; m--)
                                {
                                    if (work[m] == 0x31 && work[m + 1] == 0xD2 &&
                                        work[m + 2] == 0x4D && work[m + 3] == 0x89 && work[m + 4] == 0xE8 &&
                                        work[m + 5] == 0xE8)
                                    {
                                        uint cVa = textVa + (uint)(m + 5 - textPtr);
                                        long d = (long)(cVa + 5) + BitConverter.ToInt32(work, m + 6);
                                        if (d >= textVa && d < (long)textVa + textSize)
                                        {
                                            int aOff = (int)(textPtr + ((uint)d - textVa));
                                            if (aOff + 16 < textMax &&
                                                work[aOff] == 0x55 && work[aOff + 1] == 0x56 && work[aOff + 2] == 0x57 &&
                                                work[aOff + 3] == 0x48 && work[aOff + 4] == 0x83 && work[aOff + 5] == 0xEC && work[aOff + 6] == 0x20)
                                            {
                                                rustAllocTarget = (uint)d;
                                            }
                                        }
                                        break;
                                    }
                                }
                                break;
                            }
                        }

                        // (d) 動態定位 actionVtable::call 內的 take_action 呼叫點，以及 press_plugin_setting_button（直開背景選圖）
                        if (actionVtableRva != 0)
                        {
                            int vtOff = (int)(rdataPtr + (actionVtableRva - rdataVa));
                            ulong vtCallAbs = BitConverter.ToUInt64(work, vtOff + 24);
                            if (vtCallAbs >= imageBase + textVa && vtCallAbs + 0x48 < imageBase + textVa + textSize)
                            {
                                uint vtCallRva = (uint)(vtCallAbs - imageBase);
                                int vcOff = (int)(textPtr + (vtCallRva - textVa));
                                for (int k = vcOff; k <= vcOff + 0x38; k++)
                                {
                                    if (work[k] == 0x48 && work[k + 1] == 0x8B && work[k + 2] == 0x11 &&
                                        work[k + 3] == 0x48 && work[k + 4] == 0x8D && work[k + 5] == 0x4D && work[k + 6] == 0xB0 &&
                                        work[k + 7] == 0xE8 && work[k + 12] == 0x90 &&
                                        work[k + 13] == 0x48 && work[k + 14] == 0x83 && work[k + 15] == 0x7D &&
                                        work[k + 16] == 0xB0 && work[k + 17] == 0xFF)
                                    {
                                        uint cVa = textVa + (uint)(k + 7 - textPtr);
                                        long dst = (long)(cVa + 5) + BitConverter.ToInt32(work, k + 8);
                                        if (dst >= textVa && dst < (long)textVa + textSize)
                                        {
                                            takeActionCallRva = cVa;
                                            takeActionTarget = (uint)dst;
                                            break;
                                        }
                                    }
                                }
                            }

                            // 唯一特徵定位插件設定按鈕觸發函式 press_plugin_setting_button(plugin_ptr, plugin_len, key_ptr, key_len)
                            byte[] pressTailPat = new byte[]
                            {
                                0x4C, 0x8B, 0x43, 0x20, 0x4C, 0x8B, 0x4B, 0x28,
                                0x48, 0x89, 0xF1, 0x48, 0x89, 0xFA, 0x48, 0x83,
                                0xC4, 0x38, 0x5B, 0x5D, 0x5F, 0x5E, 0x41, 0x5E, 0x41, 0x5F, 0xE9
                            };
                            int pressHits = 0;
                            uint pressCand = 0;
                            int pLim = textMax - pressTailPat.Length - 4;
                            for (int f = textMin; f <= pLim; f++)
                            {
                                if (work[f] != 0x4C || work[f + 1] != 0x8B || work[f + 2] != 0x43) continue;
                                bool ok = true;
                                for (int j = 3; j < pressTailPat.Length; j++)
                                {
                                    if (work[f + j] != pressTailPat[j]) { ok = false; break; }
                                }
                                if (!ok) continue;
                                int jmpOff = f + pressTailPat.Length - 1;
                                uint jmpVa = textVa + (uint)(jmpOff - textPtr);
                                long dst = (long)(jmpVa + 5) + BitConverter.ToInt32(work, jmpOff + 1);
                                if (dst >= textVa && dst + 10 < (long)textVa + textSize)
                                {
                                    int dOff = (int)(textPtr + ((uint)dst - textVa));
                                    if (work[dOff] == 0x55 && work[dOff + 1] == 0x41 && work[dOff + 2] == 0x56 &&
                                        work[dOff + 3] == 0x56 && work[dOff + 4] == 0x57 && work[dOff + 5] == 0x53 &&
                                        work[dOff + 6] == 0x48 && work[dOff + 7] == 0x83 && work[dOff + 8] == 0xEC && work[dOff + 9] == 0x40)
                                    {
                                        pressHits++;
                                        pressCand = (uint)dst;
                                    }
                                }
                            }
                            if (pressHits == 1) pressPluginBtnTarget = pressCand;
                        }
                    }

                    if (themesImportUrlCallRva != 0 && iconButtonTarget != 0 &&
                        allocActionSlotTarget != 0 && actionButtonTarget != 0 && actionVtableRva != 0 &&
                        gpuiAllocOff != 0 && gpuiDivChildBtnOff != 0 && rustAllocTarget != 0)
                    {
                        bool canDirectUpload = (takeActionCallRva != 0 && takeActionTarget != 0 && pressPluginBtnTarget != 0);

                        if (canDirectUpload)
                        {
                            // take_action_ember_hook: 攔截專屬魔法編號 EMBERUP1，直接呼出 ember-theme.pickWallpaperBtn 原生選圖視窗！
                            while ((code.Count & 15) != 0) code.Add(0xCC);
                            uint takeHookVa = emberxVa + (uint)code.Count;

                            code.AddRange(new byte[] { 0x48, 0xB8, 0x31, 0x50, 0x55, 0x52, 0x45, 0x42, 0x4D, 0x45 }); // mov rax, 0x454D424552555031 ("EMBERUP1")
                            code.AddRange(new byte[] { 0x48, 0x39, 0xC2 });                                           // cmp rdx, rax
                            code.AddRange(new byte[] { 0x74, 0x05 });                                                 // je +5 (.do_upload)
                            int jmpTakePos = code.Count + 1;
                            code.AddRange(new byte[] { 0xE9, 0, 0, 0, 0 });                                           // jmp takeActionTarget
                            byte[] jmpTakeB = BitConverter.GetBytes((int)((long)takeActionTarget - (long)(emberxVa + (uint)code.Count)));
                            for (int i = 0; i < 4; i++) code[jmpTakePos + i] = jmpTakeB[i];

                            // .do_upload: 保持 16-byte 對齊並預留 32B Win64 shadow space
                            code.Add(0x53);                                                                           // push rbx
                            code.AddRange(new byte[] { 0x48, 0x83, 0xEC, 0x20 });                                     // sub rsp, 0x20
                            code.AddRange(new byte[] { 0x48, 0x89, 0xCB });                                           // mov rbx, rcx (save sret)
                            int pIdLeaPos = code.Count + 3;
                            code.AddRange(new byte[] { 0x48, 0x8D, 0x0D, 0, 0, 0, 0 });                               // lea rcx, [rip + "ember-theme"]
                            byte[] pIdDispB = BitConverter.GetBytes((int)((long)emberPluginIdStr.Key - (long)(emberxVa + (uint)code.Count)));
                            for (int i = 0; i < 4; i++) code[pIdLeaPos + i] = pIdDispB[i];
                            code.Add(0xBA);                                                                           // mov edx, len("ember-theme")
                            code.AddRange(BitConverter.GetBytes(emberPluginIdStr.Value));
                            int pKeyLeaPos = code.Count + 3;
                            code.AddRange(new byte[] { 0x4C, 0x8D, 0x05, 0, 0, 0, 0 });                               // lea r8, [rip + "pickWallpaperBtn"]
                            byte[] pKeyDispB = BitConverter.GetBytes((int)((long)emberPickKeyStr.Key - (long)(emberxVa + (uint)code.Count)));
                            for (int i = 0; i < 4; i++) code[pKeyLeaPos + i] = pKeyDispB[i];
                            code.AddRange(new byte[] { 0x41, 0xB9 });                                                 // mov r9d, len("pickWallpaperBtn")
                            code.AddRange(BitConverter.GetBytes(emberPickKeyStr.Value));
                            int pressCallPos = code.Count + 1;
                            code.AddRange(new byte[] { 0xE8, 0, 0, 0, 0 });                                           // call pressPluginBtnTarget
                            byte[] pressRelB = BitConverter.GetBytes((int)((long)pressPluginBtnTarget - (long)(emberxVa + (uint)code.Count)));
                            for (int i = 0; i < 4; i++) code[pressCallPos + i] = pressRelB[i];
                            code.AddRange(new byte[] { 0x48, 0xC7, 0x03, 0xFF, 0xFF, 0xFF, 0xFF });                   // mov qword ptr [rbx], -1 (Option::None)
                            code.AddRange(new byte[] { 0x48, 0x83, 0xC4, 0x20, 0x5B, 0xC3 });                         // add rsp, 0x20; pop rbx; ret

                            int tkOff = (int)(textPtr + (takeActionCallRva - textVa));
                            int tkRel = (int)((long)takeHookVa - (long)(takeActionCallRva + 5));
                            Array.Copy(BitConverter.GetBytes(tkRel), 0, work, tkOff + 1, 4);
                            sites++;
                        }

                        while ((code.Count & 15) != 0) code.Add(0xCC);
                        uint themesBtnTrampVa = emberxVa + (uint)code.Count;

                        // 保留 6 個 callee-saved 暫存器並開闢 0x988 bytes（< 4KB 單頁且 rsp 16-byte 對齊！）
                        code.AddRange(new byte[] { 0x56, 0x57, 0x41, 0x54, 0x41, 0x55, 0x41, 0x56, 0x41, 0x57 }); // push rsi,rdi,r12..r15
                        code.AddRange(new byte[] { 0x48, 0x81, 0xEC, 0x88, 0x09, 0x00, 0x00 });                   // sub rsp, 0x988
                        code.AddRange(new byte[] { 0x49, 0x89, 0xCC });                                           // mov r12, rcx
                        code.AddRange(new byte[] { 0x49, 0x89, 0xD5 });                                           // mov r13, rdx (gpui_ctx)
                        code.AddRange(new byte[] { 0x4D, 0x89, 0xC6 });                                           // mov r14, r8
                        code.AddRange(new byte[] { 0x4D, 0x89, 0xCF });                                           // mov r15, r9

                        var jzTailPatches = new List<int>(8);
                        // 防呆檢查：gpui_ctx、row_div、alloc_or_oom、div_child_button 任一為空即安全跳回原按鈕
                        code.AddRange(new byte[] { 0x4D, 0x85, 0xED });                                           // test r13, r13
                        jzTailPatches.Add(code.Count + 2);
                        code.AddRange(new byte[] { 0x0F, 0x84, 0, 0, 0, 0 });                                     // jz .tail
                        code.AddRange(new byte[] { 0x48, 0x85, 0xDB });                                           // test rbx, rbx
                        jzTailPatches.Add(code.Count + 2);
                        code.AddRange(new byte[] { 0x0F, 0x84, 0, 0, 0, 0 });                                     // jz .tail
                        code.AddRange(new byte[] { 0x49, 0x8B, 0x85 });                                           // mov rax, [r13 + gpuiAllocOff]
                        code.AddRange(BitConverter.GetBytes(gpuiAllocOff));
                        code.AddRange(new byte[] { 0x48, 0x85, 0xC0 });                                           // test rax, rax
                        jzTailPatches.Add(code.Count + 2);
                        code.AddRange(new byte[] { 0x0F, 0x84, 0, 0, 0, 0 });                                     // jz .tail
                        code.AddRange(new byte[] { 0x49, 0x8B, 0x85 });                                           // mov rax, [r13 + gpuiDivChildBtnOff]
                        code.AddRange(BitConverter.GetBytes(gpuiDivChildBtnOff));
                        code.AddRange(new byte[] { 0x48, 0x85, 0xC0 });                                           // test rax, rax
                        jzTailPatches.Add(code.Count + 2);
                        code.AddRange(new byte[] { 0x0F, 0x84, 0, 0, 0, 0 });                                     // jz .tail

                        // 共用小幫手：在 row_div(rbx) 塞入一顆按鈕（前置已備好 rsi = slot_handle/magic）
                        Action<KeyValuePair<uint, int>, KeyValuePair<uint, int>, byte> emitPushActionButton = delegate(
                            KeyValuePair<uint, int> btnId, KeyValuePair<uint, int> btnLabel, byte variant)
                        {
                            code.AddRange(new byte[] { 0xB9, 0x08, 0x00, 0x00, 0x00 });                               // mov ecx, 8
                            code.AddRange(new byte[] { 0xBA, 0x18, 0x00, 0x00, 0x00 });                               // mov edx, 24
                            code.AddRange(new byte[] { 0x41, 0xFF, 0x95 });                                           // call [r13 + gpuiAllocOff]
                            code.AddRange(BitConverter.GetBytes(gpuiAllocOff));
                            code.AddRange(new byte[] { 0x48, 0x85, 0xC0 });                                           // test rax, rax
                            jzTailPatches.Add(code.Count + 2);
                            code.AddRange(new byte[] { 0x0F, 0x84, 0, 0, 0, 0 });                                     // jz .tail
                            code.AddRange(new byte[] { 0x48, 0xC7, 0x00, 0x01, 0x00, 0x00, 0x00 });                   // mov qword [rax], 1
                            code.AddRange(new byte[] { 0x48, 0xC7, 0x40, 0x08, 0x01, 0x00, 0x00, 0x00 });             // mov qword [rax+8], 1
                            code.AddRange(new byte[] { 0x48, 0x89, 0x70, 0x10 });                                     // mov [rax+16], rsi

                            code.AddRange(new byte[] { 0x48, 0x89, 0x44, 0x24, 0x48 });                               // mov [rsp+0x48], rax (arc)
                            int vtLeaPos = code.Count + 3;
                            code.AddRange(new byte[] { 0x48, 0x8D, 0x05, 0, 0, 0, 0 });                               // lea rax, [rip+actionVtableRva]
                            byte[] vtDispB = BitConverter.GetBytes((int)((long)actionVtableRva - (long)(emberxVa + (uint)code.Count)));
                            for (int i = 0; i < 4; i++) code[vtLeaPos + i] = vtDispB[i];
                            code.AddRange(new byte[] { 0x48, 0x89, 0x44, 0x24, 0x40 });                               // mov [rsp+0x40], rax (vtable)
                            code.AddRange(new byte[] { 0xC6, 0x44, 0x24, 0x38, 0x01 });                               // size = 1 (Small, 32px)
                            code.AddRange(new byte[] { 0xC6, 0x44, 0x24, 0x30, variant });                            // variant (0=Primary, 1=Secondary)
                            code.AddRange(new byte[] { 0x48, 0xC7, 0x44, 0x24, 0x28 });                               // mov qword [rsp+0x28], labelLen
                            code.AddRange(BitConverter.GetBytes(btnLabel.Value));
                            int lblLeaPos = code.Count + 3;
                            code.AddRange(new byte[] { 0x48, 0x8D, 0x05, 0, 0, 0, 0 });                               // lea rax, [rip+labelRva]
                            byte[] lblDispB = BitConverter.GetBytes((int)((long)btnLabel.Key - (long)(emberxVa + (uint)code.Count)));
                            for (int i = 0; i < 4; i++) code[lblLeaPos + i] = lblDispB[i];
                            code.AddRange(new byte[] { 0x48, 0x89, 0x44, 0x24, 0x20 });                               // mov [rsp+0x20], rax
                            code.AddRange(new byte[] { 0x41, 0xB9 });                                                 // mov r9d, idLen
                            code.AddRange(BitConverter.GetBytes(btnId.Value));
                            int idLeaPos = code.Count + 3;
                            code.AddRange(new byte[] { 0x4C, 0x8D, 0x05, 0, 0, 0, 0 });                               // lea r8, [rip+idRva]
                            byte[] idDispB = BitConverter.GetBytes((int)((long)btnId.Key - (long)(emberxVa + (uint)code.Count)));
                            for (int i = 0; i < 4; i++) code[idLeaPos + i] = idDispB[i];
                            code.AddRange(new byte[] { 0x4C, 0x89, 0xEA });                                           // mov rdx, r13 (gpui_ctx)
                            code.AddRange(new byte[] { 0x48, 0x8D, 0x8C, 0x24, 0x80, 0x01, 0x00, 0x00 });             // lea rcx, [rsp+0x180]
                            int abCallPos = code.Count + 1;
                            code.AddRange(new byte[] { 0xE8, 0, 0, 0, 0 });                                           // call actionButtonTarget
                            byte[] abRelB = BitConverter.GetBytes((int)((long)actionButtonTarget - (long)(emberxVa + (uint)code.Count)));
                            for (int i = 0; i < 4; i++) code[abCallPos + i] = abRelB[i];

                            code.AddRange(new byte[] { 0x48, 0x8D, 0xBC, 0x24, 0x80, 0x00, 0x00, 0x00 });             // lea rdi, [rsp+0x80]
                            code.AddRange(new byte[] { 0x31, 0xC0, 0xB9, 0x20, 0x00, 0x00, 0x00, 0xFC, 0xF3, 0x48, 0xAB }); // xor eax; mov ecx,32; cld; rep stosq
                            code.AddRange(new byte[] { 0x48, 0x8D, 0x8C, 0x24, 0x80, 0x00, 0x00, 0x00 });             // lea rcx, [rsp+0x80]
                            code.AddRange(new byte[] { 0x48, 0x89, 0xDA });                                           // mov rdx, rbx
                            code.AddRange(new byte[] { 0x4C, 0x8D, 0x84, 0x24, 0x80, 0x01, 0x00, 0x00 });             // lea r8, [rsp+0x180]
                            code.AddRange(new byte[] { 0x41, 0xFF, 0x95 });                                           // call [r13 + gpuiDivChildBtnOff]
                            code.AddRange(BitConverter.GetBytes(gpuiDivChildBtnOff));
                            code.AddRange(new byte[] { 0x48, 0x89, 0xDF });                                           // mov rdi, rbx
                            code.AddRange(new byte[] { 0x48, 0x8D, 0xB4, 0x24, 0x80, 0x00, 0x00, 0x00 });             // lea rsi, [rsp+0x80]
                            code.AddRange(new byte[] { 0xB9, 0x20, 0x00, 0x00, 0x00, 0xFC, 0xF3, 0x48, 0xA5 });       // mov ecx,32; cld; rep movsq
                        };

                        // 按鈕 1：「上傳背景」（Primary 藍色）-> 點擊直接彈出 Windows 選圖視窗！
                        if (canDirectUpload)
                        {
                            code.AddRange(new byte[] { 0x48, 0xBE, 0x31, 0x50, 0x55, 0x52, 0x45, 0x42, 0x4D, 0x45 }); // mov rsi, 0x454D424552555031 ("EMBERUP1")
                            emitPushActionButton(emberUploadBtnId, emberUploadBtnLabel, 0x00);
                        }

                        // 按鈕 2：「調色盤」（Secondary 框線）-> 點擊開啟原生 2D 調色盤＋色碼輸入＋RGB 浮動面板設定視窗！
                        code.AddRange(new byte[] { 0x31, 0xD2 });                                                 // xor edx, edx
                        code.AddRange(new byte[] { 0x41, 0xB8, 0x0B, 0x00, 0x00, 0x00 });                         // mov r8d, 11
                        int allocCallPos = code.Count + 1;
                        code.AddRange(new byte[] { 0xE8, 0, 0, 0, 0 });                                           // call rustAllocTarget
                        byte[] allocRelB = BitConverter.GetBytes((int)((long)rustAllocTarget - (long)(emberxVa + (uint)code.Count)));
                        for (int i = 0; i < 4; i++) code[allocCallPos + i] = allocRelB[i];
                        code.AddRange(new byte[] { 0x48, 0x85, 0xC0 });                                           // test rax, rax
                        jzTailPatches.Add(code.Count + 2);
                        code.AddRange(new byte[] { 0x0F, 0x84, 0, 0, 0, 0 });                                     // jz .tail

                        code.AddRange(new byte[] { 0x48, 0xB9, 0x65, 0x6D, 0x62, 0x65, 0x72, 0x2D, 0x74, 0x68 }); // mov rcx, "ember-th"
                        code.AddRange(new byte[] { 0x48, 0x89, 0x08 });                                           // mov [rax], rcx
                        code.AddRange(new byte[] { 0x66, 0xC7, 0x40, 0x08, 0x65, 0x6D });                         // mov word [rax+8], "em"
                        code.AddRange(new byte[] { 0xC6, 0x40, 0x0A, 0x65 });                                     // mov byte [rax+10], 'e'

                        code.AddRange(new byte[] { 0x48, 0xB9, 0x06, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x80 }); // mov rcx, tag 6 (OpenPlugin)
                        code.AddRange(new byte[] { 0x48, 0x89, 0x4C, 0x24, 0x50 });                               // mov [rsp+0x50], rcx
                        code.AddRange(new byte[] { 0x48, 0xC7, 0x44, 0x24, 0x58, 0x0B, 0x00, 0x00, 0x00 });       // mov qword [rsp+0x58], 11
                        code.AddRange(new byte[] { 0x48, 0x89, 0x44, 0x24, 0x60 });                               // mov [rsp+0x60], rax
                        code.AddRange(new byte[] { 0x48, 0xC7, 0x44, 0x24, 0x68, 0x0B, 0x00, 0x00, 0x00 });       // mov qword [rsp+0x68], 11
                        code.AddRange(new byte[] { 0x31, 0xC0 });                                                 // xor eax, eax
                        code.AddRange(new byte[] { 0x48, 0x89, 0x44, 0x24, 0x70 });                               // mov [rsp+0x70], rax
                        code.AddRange(new byte[] { 0x48, 0x89, 0x44, 0x24, 0x78 });                               // mov [rsp+0x78], rax

                        code.AddRange(new byte[] { 0x48, 0x8D, 0x4C, 0x24, 0x50 });                               // lea rcx, [rsp+0x50]
                        int slotCallPos = code.Count + 1;
                        code.AddRange(new byte[] { 0xE8, 0, 0, 0, 0 });                                           // call allocActionSlotTarget
                        byte[] slotRelB = BitConverter.GetBytes((int)((long)allocActionSlotTarget - (long)(emberxVa + (uint)code.Count)));
                        for (int i = 0; i < 4; i++) code[slotCallPos + i] = slotRelB[i];
                        code.AddRange(new byte[] { 0x48, 0x89, 0xC6 });                                           // mov rsi, rax (slot_handle)

                        emitPushActionButton(emberPaletteBtnId, emberPaletteBtnLabel, canDirectUpload ? (byte)0x01 : (byte)0x00);

                        // .tail: 完整還原暫存器與堆疊並尾端跳回原版 icon_button
                        int lblTail = code.Count;
                        for (int p = 0; p < jzTailPatches.Count; p++)
                        {
                            byte[] jb = BitConverter.GetBytes(lblTail - (jzTailPatches[p] + 4));
                            for (int i = 0; i < 4; i++) code[jzTailPatches[p] + i] = jb[i];
                        }
                        code.AddRange(new byte[] { 0x4C, 0x89, 0xE1 });                                           // mov rcx, r12
                        code.AddRange(new byte[] { 0x4C, 0x89, 0xEA });                                           // mov rdx, r13
                        code.AddRange(new byte[] { 0x4D, 0x89, 0xF0 });                                           // mov r8, r14
                        code.AddRange(new byte[] { 0x4D, 0x89, 0xF9 });                                           // mov r9, r15
                        code.AddRange(new byte[] { 0x48, 0x81, 0xC4, 0x88, 0x09, 0x00, 0x00 });                   // add rsp, 0x988
                        code.AddRange(new byte[] { 0x41, 0x5F, 0x41, 0x5E, 0x41, 0x5D, 0x41, 0x5C, 0x5F, 0x5E }); // pop r15..rsi
                        int jmpIconPos = code.Count + 1;
                        code.AddRange(new byte[] { 0xE9, 0, 0, 0, 0 });                                           // jmp iconButtonTarget
                        byte[] jmpIconB = BitConverter.GetBytes((int)((long)iconButtonTarget - (long)(emberxVa + (uint)code.Count)));
                        for (int i = 0; i < 4; i++) code[jmpIconPos + i] = jmpIconB[i];

                        trampCode = code.ToArray();

                        int impCallOff = (int)(textPtr + (themesImportUrlCallRva - textVa));
                        int impRel = (int)((long)themesBtnTrampVa - (long)(themesImportUrlCallRva + 5));
                        Array.Copy(BitConverter.GetBytes(impRel), 0, work, impCallOff + 1, 4);
                        sites++;
                    }
                }
            }

            if (sites == 0 || pool.Count == 0) return origBytes;

            // Append `.ember` (RO data) and optional `.emberx` (RX trampoline) sections
            uint emberRawPtr = AlignUpU32((uint)work.Length, fileAlign);
            uint emberRawSize = AlignUpU32((uint)pool.Count, fileAlign);
            uint emberxVaFinal = AlignUpU32(emberVa + (uint)pool.Count, secAlign);
            if (trampCode != null && emberxVaFinal != emberxVaPlanned) return origBytes;
            uint emberxRawPtr = emberRawPtr + emberRawSize;
            uint emberxRawSize = trampCode != null ? AlignUpU32((uint)trampCode.Length, fileAlign) : 0u;
            uint totalFileLen = emberxRawPtr + emberxRawSize;

            byte[] outBuf = new byte[totalFileLen];
            Array.Copy(work, 0, outBuf, 0, work.Length);
            pool.CopyTo(outBuf, (int)emberRawPtr);

            // Section header: `.ember`
            int newSecOff = secOff + nsec * 40;
            Array.Copy(Encoding.ASCII.GetBytes(".ember\0\0"), 0, outBuf, newSecOff, 8);
            Array.Copy(BitConverter.GetBytes((uint)pool.Count), 0, outBuf, newSecOff + 8, 4);
            Array.Copy(BitConverter.GetBytes(emberVa), 0, outBuf, newSecOff + 12, 4);
            Array.Copy(BitConverter.GetBytes(emberRawSize), 0, outBuf, newSecOff + 16, 4);
            Array.Copy(BitConverter.GetBytes(emberRawPtr), 0, outBuf, newSecOff + 20, 4);
            Array.Copy(BitConverter.GetBytes(0x40000040u), 0, outBuf, newSecOff + 36, 4); // CNT_INITIALIZED_DATA | MEM_READ

            ushort addedSecs = 1;
            uint finalEndVa = emberVa + (uint)pool.Count;

            if (trampCode != null)
            {
                Array.Copy(trampCode, 0, outBuf, (int)emberxRawPtr, trampCode.Length);
                int sec2Off = newSecOff + 40;
                Array.Copy(Encoding.ASCII.GetBytes(".emberx\0"), 0, outBuf, sec2Off, 8);
                Array.Copy(BitConverter.GetBytes((uint)trampCode.Length), 0, outBuf, sec2Off + 8, 4);
                Array.Copy(BitConverter.GetBytes(emberxVaFinal), 0, outBuf, sec2Off + 12, 4);
                Array.Copy(BitConverter.GetBytes(emberxRawSize), 0, outBuf, sec2Off + 16, 4);
                Array.Copy(BitConverter.GetBytes(emberxRawPtr), 0, outBuf, sec2Off + 20, 4);
                Array.Copy(BitConverter.GetBytes(0x60000020u), 0, outBuf, sec2Off + 36, 4); // CNT_CODE | MEM_EXECUTE | MEM_READ
                addedSecs = 2;
                finalEndVa = emberxVaFinal + (uint)trampCode.Length;
            }

            // Update COFF NumberOfSections, OptionalHeader SizeOfImage, and clear CheckSum
            Array.Copy(BitConverter.GetBytes((ushort)(nsec + addedSecs)), 0, outBuf, pe + 6, 2);
            uint newSizeOfImage = AlignUpU32(finalEndVa, secAlign);
            Array.Copy(BitConverter.GetBytes(newSizeOfImage), 0, outBuf, optOff + 56, 4);
            outBuf[optOff + 64] = 0; outBuf[optOff + 65] = 0; outBuf[optOff + 66] = 0; outBuf[optOff + 67] = 0;

            // 最後一道安全防線：驗證所有寫入 .ember 的字串皆為合法 UTF-8 且以 NUL 結尾，若有異常安全回退原版
            foreach (var kv in internPool)
            {
                int relOff = (int)(kv.Value.Key - emberVa);
                if (!IsValidUtf8NullTerminated(outBuf, (int)emberRawPtr + relOff, kv.Value.Value))
                {
                    patchedSites = 0;
                    return origBytes;
                }
            }

            patchedSites = sites;
            return outBuf;
        }

        private sealed class RegistryEntry
        {
            public string Version;
            public string Url;
            public string Sha256;
        }

        // 數值化比較引擎版本號，避免 "0.10.0" < "0.9.0" 或 "2026.10" < "2026.9" 的字串排序誤判喔
        private static bool IsLoaderVersionBelow(string currentLoader, string minRequired)
        {
            if (string.IsNullOrWhiteSpace(currentLoader) || string.IsNullOrWhiteSpace(minRequired)) return false;
            string a = currentLoader.Trim();
            string b = minRequired.Trim();
            int dashA = a.IndexOf('-'); if (dashA > 0) a = a.Substring(0, dashA);
            int dashB = b.IndexOf('-'); if (dashB > 0) b = b.Substring(0, dashB);
            string[] pa = a.Split('.');
            string[] pb = b.Split('.');
            long a0 = 0, b0 = 0;
            if (!long.TryParse(pa[0], out a0) || !long.TryParse(pb[0], out b0))
            {
                return string.CompareOrdinal(a, b) < 0;
            }
            // 日期制（2026.x）與語意版號（0.x）分屬不同版本體系時不誤判跳過
            if ((a0 >= 2000 && b0 < 100) || (b0 >= 2000 && a0 < 100)) return false;
            return CompareDottedVersion(a, b) < 0;
        }

        private static Dictionary<string, RegistryEntry> FetchRegistry(string loaderVersion)
        {
            var result = new Dictionary<string, RegistryEntry>(StringComparer.OrdinalIgnoreCase);
            string[] origins = new[] { RegistryPrimary, RegistryFallback };
            foreach (string origin in origins)
            {
                try
                {
                    string raw = DownloadText(origin + "/index.json", 15000);
                    var doc = ParseJsonDict(raw);
                    if (doc == null || !doc.ContainsKey("plugins")) continue;
                    string globalMin = doc.ContainsKey("min-sunbird") ? Convert.ToString(doc["min-sunbird"]) : "";
                    bool hasValidLoader = !string.IsNullOrEmpty(loaderVersion) && !string.Equals(loaderVersion, "0", StringComparison.Ordinal);
                    if (hasValidLoader && IsLoaderVersionBelow(loaderVersion, globalMin))
                    {
                        continue;
                    }
                    var list = doc["plugins"] as System.Collections.ArrayList;
                    if (list == null) continue;
                    foreach (object itemObj in list)
                    {
                        var item = itemObj as Dictionary<string, object>;
                        if (item == null) continue;
                        string name = item.ContainsKey("name") ? Convert.ToString(item["name"]) : null;
                        string ver = item.ContainsKey("version") ? Convert.ToString(item["version"]) : null;
                        string sha = item.ContainsKey("sha256") ? Convert.ToString(item["sha256"]) : null;
                        string minSb = item.ContainsKey("min-sunbird") ? Convert.ToString(item["min-sunbird"]) : null;
                        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(ver) || string.IsNullOrEmpty(sha)) continue;
                        if (hasValidLoader && IsLoaderVersionBelow(loaderVersion, minSb)) continue;

                        if (!result.ContainsKey(name) || CompareSemver(ver, result[name].Version) > 0)
                        {
                            result[name] = new RegistryEntry
                            {
                                Version = ver,
                                Url = string.Format("{0}/{1}/{2}/plugin.wasm", origin, name, ver),
                                Sha256 = sha.ToLowerInvariant()
                            };
                        }
                    }
                    if (result.Count > 0) return result;
                }
                catch { }
            }
            return result;
        }

        public static bool HasLegacyPhxCordCert()
        {
            try
            {
                using (var store = new X509Store(StoreName.Root, StoreLocation.CurrentUser))
                {
                    store.Open(OpenFlags.ReadOnly);
                    foreach (var cert in store.Certificates)
                    {
                        if (cert.Subject != null &&
                            cert.Subject.IndexOf("PhxCord Local Root CA", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public static int RemoveLegacyPhxCordCerts()
        {
            int removed = 0;
            try
            {
                using (var store = new X509Store(StoreName.Root, StoreLocation.CurrentUser))
                {
                    store.Open(OpenFlags.ReadWrite);
                    var toRemove = new List<X509Certificate2>();
                    foreach (var cert in store.Certificates)
                    {
                        if (cert.Subject != null &&
                            cert.Subject.IndexOf("PhxCord Local Root CA", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            toRemove.Add(cert);
                        }
                    }
                    foreach (var cert in toRemove)
                    {
                        store.Remove(cert);
                        removed++;
                    }
                }
            }
            catch { }
            return removed;
        }

        private static void CleanupLegacyShortcutsAndLauncher()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            string[] shortcutNames = new[]
            {
                "Discord（插件版）.lnk",
                "Discord (Modded).lnk",
                "Sunbird.lnk",
                "Sunbird (access gate only).lnk"
            };
            foreach (string folder in new[] { desktop, programs })
            {
                foreach (string name in shortcutNames)
                {
                    string p = Path.Combine(folder, name);
                    try { if (File.Exists(p)) File.Delete(p); } catch { }
                }
            }
            try
            {
                using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (runKey != null) runKey.DeleteValue("Sunbird", false);
                }
            }
            catch { }
            try
            {
                if (Directory.Exists(SunbirdBinDir))
                {
                    DeleteDirectoryRetry(SunbirdBinDir, 5, 150);
                }
            }
            catch { }
        }

        private static int CompareDottedVersion(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0;
            string[] pa = a.Trim().Split('.');
            string[] pb = b.Trim().Split('.');
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                long va = 0, vb = 0;
                if (i < pa.Length) long.TryParse(pa[i], out va);
                if (i < pb.Length) long.TryParse(pb[i], out vb);
                if (va != vb) return va < vb ? -1 : 1;
            }
            return 0;
        }

        private static string TryReadPinnedWin64Version(string channelBase)
        {
            try
            {
                var doc = ParseJsonDict(DownloadText(channelBase + "/discord.json", 12000));
                if (doc != null && doc.ContainsKey("distros"))
                {
                    var distros = doc["distros"] as Dictionary<string, object>;
                    if (distros != null && distros.ContainsKey("windows-x86_64"))
                    {
                        var win = distros["windows-x86_64"] as Dictionary<string, object>;
                        if (win != null && win.ContainsKey("version"))
                        {
                            return Convert.ToString(win["version"]);
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public static void Install(
            DiscordInstall install,
            ThemeImportChoice themeChoice,
            bool installPlugins,
            bool repair,
            UiLang lang,
            Action<int, string> report,
            bool useLauncherMode = true)
        {
            bool zh = (lang == UiLang.ZhTW);
            report(5, zh ? "正在連線確認適用版本…" : "Checking matching engine version...");

            // 1. Auto-select stable vs prerelease based on the user's installed Discord Phoenix build!
            string channelName = "stable";
            string channelBase = AssetsBase;
            string stablePin = TryReadPinnedWin64Version(AssetsBase);
            if (!string.IsNullOrEmpty(stablePin) &&
                !string.IsNullOrEmpty(install.Version) &&
                CompareDottedVersion(install.Version, stablePin) > 0)
            {
                string prePin = TryReadPinnedWin64Version(AssetsBase + "/prerelease");
                if (!string.IsNullOrEmpty(prePin) && CompareDottedVersion(prePin, stablePin) > 0)
                {
                    channelName = "prerelease";
                    channelBase = AssetsBase + "/prerelease";
                }
            }

            // Fetch version.json for the selected channel
            string versionJsonRaw = null;
            bool fromReleasesFallback = false;
            try
            {
                versionJsonRaw = DownloadText(channelBase + "/version.json", 15000);
            }
            catch
            {
                versionJsonRaw = DownloadText(ReleasesBase + "/version.json", 20000);
                fromReleasesFallback = true;
                channelName = "stable";
                channelBase = AssetsBase;
            }
            var manifest = ParseJsonDict(versionJsonRaw);
            string loaderVersion = Convert.ToString(manifest["loader"]);
            var loaderCrcs = manifest["loader_crcs"] as Dictionary<string, object>;
            var wasmCrcs = manifest["wasm_plugins"] as Dictionary<string, object>;
            uint? expectedLoaderCrc = ReadUint(loaderCrcs, "phoenix-windows-x86_64.dll");

            // 2. Prepare phoenix.dll (v2.4.0 default: stored in SunbirdHome for Non-Modifying APC Launcher Mode
            //    so Discord.exe stays 100% untouched with official signature & Krisp AI noise suppression intact!)
            Directory.CreateDirectory(install.SunbirdHome);
            string cacheDir = Path.Combine(install.SunbirdHome, "cache");
            Directory.CreateDirectory(cacheDir);
            string cachedDllOrig = Path.Combine(cacheDir, "phoenix.dll.orig");
            string cachedDllReady = Path.Combine(cacheDir, "phoenix.dll");
            string cachedStampPath = Path.Combine(cacheDir, "phxcord-version.txt");

            string dllDest = useLauncherMode
                ? Path.Combine(install.SunbirdHome, "phoenix.dll")
                : Path.Combine(install.AppDir, "phoenix.dll");
            string dllOrig = useLauncherMode
                ? cachedDllOrig
                : Path.Combine(install.AppDir, "phoenix.dll.orig");
            string stampPath = useLauncherMode
                ? Path.Combine(install.SunbirdHome, "phxcord-version.txt")
                : Path.Combine(install.AppDir, "phxcord-version.txt");
            string desiredStamp = loaderVersion + "|ag1|" + (zh ? "zh10" : "en5");
            bool needDll = repair || !File.Exists(dllDest) ||
                !File.Exists(stampPath) ||
                !string.Equals(File.ReadAllText(stampPath).Trim(), desiredStamp, StringComparison.Ordinal);

            if (needDll)
            {
                byte[] dllBytes = null;
                // Reuse existing verified pristine phoenix.dll already on disk via streaming CRC32 (even during repair when CRC matches latest!)
                string[] reusePaths = new[]
                {
                    dllOrig,
                    cachedDllOrig,
                    Path.Combine(install.AppDir, "phoenix.dll.orig"),
                    dllDest,
                    Path.Combine(install.AppDir, "phoenix.dll"),
                    Path.Combine(SunbirdBinDir, "phoenix.dll")
                };
                if (expectedLoaderCrc.HasValue)
                {
                    foreach (string candPath in reusePaths)
                    {
                        if (!File.Exists(candPath)) continue;
                        try
                        {
                            if (Crc32.ComputeFile(candPath) != expectedLoaderCrc.Value) continue;
                            byte[] candidate = File.ReadAllBytes(candPath);
                            if (candidate.Length > 2 && candidate[0] == (byte)'M' && candidate[1] == (byte)'Z' &&
                                ContainsAscii(candidate, "phoenix-version:"))
                            {
                                dllBytes = candidate;
                                break;
                            }
                        }
                        catch { }
                    }
                }

                if (dllBytes == null)
                {
                    report(22, zh ? "正在下載核心外掛引擎（約 38 MB，請稍候）…" : "Downloading core engine (~38 MB)...");
                    try
                    {
                        string dllUrl = fromReleasesFallback
                            ? ReleasesBase + "/phoenix-windows-x86_64.dll"
                            : channelBase + "/plugins/phoenix-windows-x86_64.dll";
                        dllBytes = DownloadBytes(dllUrl, 120000);
                    }
                    catch
                    {
                        // 備援切換至 GitHub 穩定版時，同步更新 CRC 校驗值避免跟測試版衝突喔
                        dllBytes = DownloadBytes(ReleasesBase + "/phoenix-windows-x86_64.dll", 120000);
                        try
                        {
                            var ghManifest = ParseJsonDict(DownloadText(ReleasesBase + "/version.json", 15000));
                            if (ghManifest != null && ghManifest.ContainsKey("loader_crcs"))
                            {
                                uint? ghCrc = ReadUint(ghManifest["loader_crcs"] as Dictionary<string, object>, "phoenix-windows-x86_64.dll");
                                if (ghCrc.HasValue) expectedLoaderCrc = ghCrc;
                            }
                        }
                        catch { }
                    }
                    if (dllBytes.Length < 2 || dllBytes[0] != (byte)'M' || dllBytes[1] != (byte)'Z' ||
                        !ContainsAscii(dllBytes, "phoenix-version:"))
                    {
                        throw new InvalidDataException("Downloaded engine file is invalid.");
                    }
                    if (expectedLoaderCrc.HasValue && Crc32.Compute(dllBytes) != expectedLoaderCrc.Value)
                    {
                        throw new InvalidDataException("Core engine integrity check failed.");
                    }
                }

                // Keep pristine unpatched copy so switching CN <-> EN never needs a re-download
                try { ReplaceFileSafe(dllOrig, dllBytes); } catch { }
                if (!string.Equals(dllOrig, cachedDllOrig, StringComparison.OrdinalIgnoreCase))
                {
                    try { ReplaceFileSafe(cachedDllOrig, dllBytes); } catch { }
                }

                // Prevent false-alarm "Ember - Patch Error (access_gate)" popup on Discord 2.0.101989+
                NormalizeAccessGateHealthSeverity(dllBytes);

                // 套用繁體中文化、全介面 Sunbird→Ember 品牌淨化與滑桿／下拉選單閃退修補（雙語皆生效！）
                if (zh)
                {
                    int zhSites;
                    dllBytes = LocalizePhoenixDllZh(dllBytes, out zhSites);
                }
                else
                {
                    bool enSliderFixed;
                    dllBytes = PatchPhoenixDllSliderCompat(dllBytes, out enSliderFixed);
                }

                string prevStamp = File.Exists(stampPath) ? File.ReadAllText(stampPath).Trim() : "";
                string locPath = Path.Combine(install.SunbirdHome, "locators.json");
                string nativeLocPath = Path.Combine(install.SunbirdHome, "native-locators.json");
                bool locCorrupt = (File.Exists(locPath) && new FileInfo(locPath).Length < 512) ||
                    (File.Exists(nativeLocPath) && new FileInfo(nativeLocPath).Length < 64);
                if (repair || locCorrupt || string.IsNullOrEmpty(prevStamp) ||
                    !prevStamp.StartsWith(loaderVersion + "|", StringComparison.Ordinal))
                {
                    try { File.Delete(locPath); } catch { }
                    try { File.Delete(nativeLocPath); } catch { }
                }
                ReplaceFileSafe(dllDest, dllBytes);
                WriteUtf8NoBom(stampPath, desiredStamp);
            }
            // 每次安裝或更新都清除異常啟動計數，避免殘留安全模式鎖定喔
            try { File.Delete(Path.Combine(install.SunbirdHome, "unclean-starts")); } catch { }

            // Persist ready-to-use phoenix.dll + orig inside SunbirdHome\cache (Discord updates never wipe SunbirdHome!)
            try
            {
                if (File.Exists(dllDest)) File.Copy(dllDest, cachedDllReady, true);
                if (File.Exists(dllOrig) && !string.Equals(dllOrig, cachedDllOrig, StringComparison.OrdinalIgnoreCase))
                    File.Copy(dllOrig, cachedDllOrig, true);
                if (File.Exists(stampPath)) File.Copy(stampPath, cachedStampPath, true);
                WriteUtf8NoBom(Path.Combine(cacheDir, "last-discord-build.txt"), install.AppDir + "\n");
            }
            catch { }

            // 3. Apply selected load mode:
            //    - Default Non-Modifying Launcher Mode: restores any previously PE-patched Discord.exe back to
            //      100% official signed binary so Krisp AI noise suppression works natively!
            //    - Optional Direct PE-Patch Mode: patches Discord.exe directly (bit-for-bit reversible via .phxcord.bak).
            if (useLauncherMode)
            {
                report(38, zh ? "正在確認 Discord 主程式維持官方原版（保留原廠簽章與 Krisp）…" : "Ensuring Discord.exe stays untouched (preserving official signature & Krisp)...");
                foreach (string buildDir in EnumerateBuildDirs(install))
                {
                    string exePath = FindPhoenixExe(buildDir) ?? Path.Combine(buildDir, Path.GetFileName(install.ExePath));
                    string bakPath = PePatcher.GetBackupPath(exePath);
                    if (PePatcher.IsPatched(exePath))
                    {
                        TryRecoverBackupFromCache(install, exePath);
                        if (File.Exists(bakPath))
                        {
                            try { PePatcher.Unpatch(exePath); } catch { }
                        }
                    }
                    else
                    {
                        try { DeleteFileRetry(bakPath, 3, 100); } catch { }
                    }

                    // 只有確認該目錄的 Discord.exe 已還原為原版未修補狀態時，才刪除旁邊舊版 phoenix.dll；
                    // 若因舊備份遺失而仍處於已修補狀態，則同步更新旁邊的 phoenix.dll 避免影響開啟！
                    if (!PePatcher.IsPatched(exePath))
                    {
                        foreach (string oldFile in new[] { "phoenix.dll", "phoenix.dll.orig", "phoenix.dll.old", "phoenix.dll.new", "phxcord-version.txt" })
                        {
                            try { DeleteFileRetry(Path.Combine(buildDir, oldFile), 5, 100); } catch { }
                        }
                    }
                    else if (File.Exists(dllDest))
                    {
                        try { ReplaceFileSafe(Path.Combine(buildDir, "phoenix.dll"), File.ReadAllBytes(dllDest)); } catch { }
                    }
                }
                WriteUtf8NoBom(Path.Combine(install.SunbirdHome, "install-mode.txt"), "launcher\n");
            }
            else
            {
                report(38, zh ? "正在將插件引擎寫入 Discord 主程式（相容模式）…" : "Patching Discord executable directly (compatibility mode)...");
                if (repair && PePatcher.IsPatched(install.ExePath) && File.Exists(PePatcher.GetBackupPath(install.ExePath)))
                {
                    PePatcher.Unpatch(install.ExePath);
                }
                PePatcher.Patch(install.ExePath);
                SaveBackupCopyToCache(install, install.ExePath);
                WriteUtf8NoBom(Path.Combine(install.SunbirdHome, "install-mode.txt"), "patch\n");
            }

            // 4. Prepare Sunbird home directory
            string home = install.SunbirdHome;
            string pluginsDir = Path.Combine(home, "plugins");
            string themesDir = Path.Combine(home, "themes");
            Directory.CreateDirectory(pluginsDir);
            Directory.CreateDirectory(themesDir);

            // 保留開拓者在 Discord「Ember 設定 → 一般設定」勾選過的偏好，不會每次更新就被重置成預設值喔！
            string confPath = Path.Combine(home, "launcher.conf");
            var confKv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "onboarded", "true" },
                { "auto_start", "false" },
                { "start_minimized", "false" },
                { "auto_update", "false" },
                { "patch_build_expiry", "true" },
                { "developer_mode", "false" },
                { "channel", channelName }
            };
            if (File.Exists(confPath))
            {
                try
                {
                    foreach (string line in File.ReadAllLines(confPath, Encoding.UTF8))
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = line.Substring(0, eq).Trim();
                        string v = line.Substring(eq + 1).Trim();
                        if (k.Length > 0 && v.Length > 0 && confKv.ContainsKey(k))
                        {
                            confKv[k] = v;
                        }
                    }
                }
                catch { }
            }
            confKv["onboarded"] = "true";
            confKv["patch_build_expiry"] = "true";
            confKv["channel"] = channelName;
            var confSb = new StringBuilder();
            foreach (string key in new[] { "onboarded", "auto_start", "start_minimized", "auto_update", "patch_build_expiry", "developer_mode", "channel" })
            {
                confSb.Append(key).Append('=').Append(confKv[key]).Append('\n');
            }
            WriteUtf8NoBom(confPath, confSb.ToString());

            // 5. Optional theme/background support (default is clean with no pre-installed plugins;
            //    users pick any plugins themselves inside Discord's Plugin Catalog)
            var preset = LoadPreset();
            bool hasExistingTheme = !string.IsNullOrEmpty(GetActiveThemeFile(install));
            bool hasExistingEmberJs = File.Exists(Path.Combine(pluginsDir, "ember-theme.js"));
            bool needThemeSupport = installPlugins ||
                (themeChoice != null && themeChoice.Kind != ThemeImportKind.None) ||
                hasExistingTheme ||
                hasExistingEmberJs;
            var toInstallWasm = new List<PresetPlugin>();
            if (needThemeSupport)
            {
                toInstallWasm.AddRange(preset.wasmPlugins);
            }

            if (toInstallWasm.Count > 0)
            {
                report(45, zh ? "正在取得官方插件清單…" : "Fetching official plugin catalog...");
                var registry = FetchRegistry(loaderVersion);
                int doneCount = 0;
                var tasks = new List<Task>(toInstallWasm.Count);

                foreach (var item in toInstallWasm)
                {
                    var p = item;
                    tasks.Add(Task.Run(delegate
                    {
                        string destWasm = Path.Combine(pluginsDir, p.name + ".wasm");
                        if (string.Equals(p.source, "registry", StringComparison.OrdinalIgnoreCase))
                        {
                            RegistryEntry entry;
                            if (!registry.TryGetValue(p.name, out entry)) return;
                            if (!repair && File.Exists(destWasm) &&
                                string.Equals(Sha256Hex(File.ReadAllBytes(destWasm)), entry.Sha256, StringComparison.OrdinalIgnoreCase))
                            {
                                return;
                            }
                            byte[] bytes = DownloadBytes(entry.Url, 45000);
                            if (!string.Equals(Sha256Hex(bytes), entry.Sha256, StringComparison.OrdinalIgnoreCase))
                            {
                                throw new InvalidDataException("Plugin hash mismatch: " + p.name);
                            }
                            ReplaceFileSafe(destWasm, bytes);
                        }
                        else
                        {
                            uint? expectedCrc = ReadUint(wasmCrcs, p.name);
                            if (!repair && File.Exists(destWasm) && expectedCrc.HasValue &&
                                Crc32.ComputeFile(destWasm) == expectedCrc.Value)
                            {
                                return;
                            }
                            byte[] bytes = DownloadBytes(channelBase + "/plugins/" + p.name + ".wasm", 45000);
                            if (expectedCrc.HasValue && Crc32.Compute(bytes) != expectedCrc.Value)
                            {
                                throw new InvalidDataException("Plugin integrity check failed: " + p.name);
                            }
                            ReplaceFileSafe(destWasm, bytes);
                        }
                        int finished = Interlocked.Increment(ref doneCount);
                        int pct = 48 + (int)(finished * 32.0 / toInstallWasm.Count);
                        string label = zh ? p.zh : p.en;
                        report(pct, zh
                            ? string.Format("已完成 ({0}/{1})：{2}", finished, toInstallWasm.Count, label)
                            : string.Format("Installed ({0}/{1}): {2}", finished, toInstallWasm.Count, label));
                    }));
                }
                try
                {
                    Task.WaitAll(tasks.ToArray());
                }
                catch (AggregateException aex)
                {
                    throw aex.Flatten().InnerException ?? aex;
                }
            }

            // Install optional Ember appearance helper only when theme/background support is requested
            foreach (string legacyJs in new[] { "easy-background.js", "zh-emoji-links.js", "zh-guide-helper.js" })
            {
                string legacyPath = Path.Combine(pluginsDir, legacyJs);
                try { if (File.Exists(legacyPath)) File.Delete(legacyPath); } catch { }
            }
            if (needThemeSupport && preset.jsPlugins != null)
            {
                report(84, zh ? "正在安裝外觀調色盤…" : "Installing appearance helper...");
                foreach (var js in preset.jsPlugins)
                {
                    string rawCode = LoadEmbeddedOrFile(js.file, Path.Combine("payload", "plugins", js.file));
                    string localized = LocalizeJsPlugin(rawCode, lang);
                    WriteUtf8NoBom(Path.Combine(pluginsDir, js.file), localized);
                }
            }
            WriteUtf8NoBom(Path.Combine(home, "ember-lang.txt"), zh ? "zh\n" : "en\n");
            try { File.Delete(Path.Combine(home, "phxcord-lang.txt")); } catch { }

            string pluginsJsonPath = Path.Combine(home, "plugins.json");
            if (!File.Exists(pluginsJsonPath))
            {
                WriteUtf8NoBom(pluginsJsonPath,
                    "{\n  \"disabled\": [],\n  \"enabled\": [],\n  \"settings\": {},\n  \"staff\": false,\n  \"remote_shell\": false\n}\n");
            }

            if (needThemeSupport)
            {
                EnsurePluginsEnabled(install, "desktop-themes", "shader-background", "ember-theme");
            }
            // 6. Import user's custom image or theme (ONLY if they picked one; existing themes are preserved untouched!)
            if (themeChoice != null && themeChoice.Kind != ThemeImportKind.None)
            {
                report(90, zh ? "正在匯入你選擇的背景圖 / 主題…" : "Importing your selected wallpaper / theme...");
                ImportCustomTheme(home, themeChoice, lang);
            }

            // 7. 依所選模式設定無損啟動器（預設）或清理殘留啟動器（直接寫入相容模式）
            if (useLauncherMode)
            {
                report(94, zh ? "正在部署無損啟動器並串接 Discord 捷徑與開機啟動…" : "Deploying non-modifying launcher and routing Discord shortcuts...");
                InstallPersistentAutoGuard(install);
            }
            else if (HasAnyAutoGuardRemnant(install))
            {
                report(94, zh ? "正在移除啟動器並還原原始捷徑…" : "Removing launcher and restoring original shortcuts...");
                RemovePersistentAutoGuard(install);
            }
            else
            {
                report(94, zh ? "正在完成相容模式安裝…" : "Finalizing compatibility-mode install...");
            }

            // 8. Clean up obsolete separate shortcuts & old sunbird.exe folder
            report(97, zh ? "正在清理舊版殘留捷徑…" : "Cleaning up obsolete launcher remnants...");
            CleanupLegacyShortcutsAndLauncher();

            report(100, useLauncherMode
                ? (zh ? "安裝完成！Discord 原廠簽章與 Krisp 降噪完整保留，重開機與更新後也自動生效。" : "Done! Official Discord signature & Krisp stay intact across reboots and updates.")
                : (zh ? "安裝完成！（相容直接寫入模式，重開機照常生效）" : "Done! (Direct PE-patch mode; normal reboots auto-load Ember.)"));
        }

        private const string EmberRunValueName = "EmberAuto";
        private const string EmberLauncherRunValueName = "EmberLauncher";

        public static bool IsAutoGuardInstalled(DiscordInstall install)
        {
            if (install == null) return false;
            if (IsLauncherModeInstalled(install)) return true;
            string autoExe = Path.Combine(install.SunbirdHome, "EmberAuto.exe");
            string cachedDll = Path.Combine(install.SunbirdHome, "cache", "phoenix.dll");
            if (!File.Exists(autoExe) || !File.Exists(cachedDll)) return false;
            try
            {
                using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (runKey == null) return false;
                    string val = runKey.GetValue(EmberRunValueName) as string;
                    return !string.IsNullOrEmpty(val) &&
                           val.IndexOf("EmberAuto.exe", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }

        public static bool HasAnyAutoGuardRemnant(DiscordInstall install)
        {
            if (IsAutoGuardInstalled(install)) return true;
            if (install != null && !string.IsNullOrEmpty(install.SunbirdHome))
            {
                if (File.Exists(Path.Combine(install.SunbirdHome, "EmberLauncher.exe"))) return true;
                if (File.Exists(Path.Combine(install.SunbirdHome, "EmberAuto.exe"))) return true;
                if (File.Exists(Path.Combine(install.SunbirdHome, "phoenix.dll"))) return true;
                if (File.Exists(Path.Combine(install.SunbirdHome, "run-backup.txt"))) return true;
                if (File.Exists(Path.Combine(install.SunbirdHome, "shortcut-backup.txt"))) return true;
            }
            if (HasEmberAutoRunEntry()) return true;
            return false;
        }

        public static void RemovePersistentAutoGuard(DiscordInstall install)
        {
            if (install != null)
            {
                CloseEmberAutoProcesses(install);
            }
            RestoreLegacyElectronAutoStart(install);
            if (install != null && !string.IsNullOrEmpty(install.SunbirdHome))
            {
                foreach (string f in new[] { "EmberLauncher.exe", "EmberAuto.exe", "phoenix.dll", "phxcord-version.txt", "run-backup.txt", "shortcut-backup.txt" })
                {
                    DeleteFileRetry(Path.Combine(install.SunbirdHome, f));
                }
            }
        }

        public static void InstallPersistentAutoGuard(DiscordInstall install)
        {
            if (install == null || string.IsNullOrEmpty(install.SavedPath)) return;
            try
            {
                Directory.CreateDirectory(install.SunbirdHome);
                string cacheDir = Path.Combine(install.SunbirdHome, "cache");
                Directory.CreateDirectory(cacheDir);
                WriteUtf8NoBom(Path.Combine(cacheDir, "ember-channel.txt"), install.SavedPath + "\n");

                // Ensure home & cached phoenix.dll stay in sync
                string homeDll = Path.Combine(install.SunbirdHome, "phoenix.dll");
                string cachedDll = Path.Combine(cacheDir, "phoenix.dll");
                if (File.Exists(homeDll) && (!File.Exists(cachedDll) || new FileInfo(homeDll).Length != new FileInfo(cachedDll).Length || File.GetLastWriteTimeUtc(homeDll) > File.GetLastWriteTimeUtc(cachedDll)))
                {
                    try { File.Copy(homeDll, cachedDll, true); } catch { }
                }
                else if (!File.Exists(homeDll) && File.Exists(cachedDll))
                {
                    try { File.Copy(cachedDll, homeDll, true); } catch { }
                }

                // Deploy lightweight EmberLauncher.exe inside SunbirdHome and clean up legacy EmberAuto.exe
                CloseEmberAutoProcesses(install);
                string launcherExe = Path.Combine(install.SunbirdHome, "EmberLauncher.exe");
                string selfExe = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(selfExe) && File.Exists(selfExe) &&
                    !string.Equals(Path.GetFullPath(selfExe), Path.GetFullPath(launcherExe), StringComparison.OrdinalIgnoreCase))
                {
                    ReplaceFileSafe(launcherExe, File.ReadAllBytes(selfExe));
                }
                try { DeleteFileRetry(Path.Combine(install.SunbirdHome, "EmberAuto.exe"), 3, 100); } catch { }
                if (!File.Exists(launcherExe)) return;

                // 1. Route HKCU\...\Run\Discord (if present) + register dedicated EmberLauncher boot sync
                WireAutoStartEntries(install, launcherExe);

                // 2. Route Desktop, Start Menu & Taskbar Discord shortcuts (preserving Discord's exact native icon)
                WrapDiscordShortcuts(install, launcherExe);
            }
            catch { }
        }

        private static void WireAutoStartEntries(DiscordInstall install, string launcherExe)
        {
            string updateExe = Path.Combine(install.SavedPath, "Update.exe");
            string channelLauncher = GetChannelLauncherPath(install) ?? Path.Combine(install.SavedPath, "Discord.exe");
            try
            {
                using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (runKey == null) return;
                    // Remove legacy EmberAuto value if migrating from v2.3.x
                    try { runKey.DeleteValue(EmberRunValueName, false); } catch { }

                    // Dedicated guard key that Discord's updater never overwrites
                    string syncCmd = string.Format("\"{0}\" --sync-on-boot \"{1}\"", launcherExe, install.SavedPath);
                    runKey.SetValue(EmberLauncherRunValueName, syncCmd, RegistryValueKind.String);

                    // Route existing Discord Run entry through EmberLauncher so APC injection runs cleanly on reboot
                    foreach (string name in runKey.GetValueNames())
                    {
                        if (string.Equals(name, EmberLauncherRunValueName, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(name, EmberRunValueName, StringComparison.OrdinalIgnoreCase)) continue;
                        string val = runKey.GetValue(name) as string;
                        if (string.IsNullOrEmpty(val)) continue;
                        string runExe = ExtractExePathFromCommand(val);
                        bool isEmberWrapped =
                            val.IndexOf("EmberAuto.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            val.IndexOf("EmberLauncher.exe", StringComparison.OrdinalIgnoreCase) >= 0;
                        bool isThisDiscord =
                            (!string.IsNullOrEmpty(runExe) && IsPathUnderDirectory(runExe, install.SavedPath)) ||
                            (isEmberWrapped && val.IndexOf(install.SavedPath + "\"", StringComparison.OrdinalIgnoreCase) >= 0);
                        if (!isThisDiscord) continue;

                        if (!isEmberWrapped)
                        {
                            string bakPath = Path.Combine(install.SunbirdHome, "run-backup.txt");
                            if (!File.Exists(bakPath))
                            {
                                string cleanOrig = val.IndexOf(updateExe, StringComparison.OrdinalIgnoreCase) >= 0
                                    ? string.Format("\"{0}\"", channelLauncher)
                                    : val;
                                WriteUtf8NoBom(bakPath, name + "\t" + cleanOrig + "\n");
                            }
                        }
                        bool minimized =
                            val.IndexOf("--start-minimized", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            val.IndexOf("--start-inactive", StringComparison.OrdinalIgnoreCase) >= 0;
                        string wrapped = minimized
                            ? string.Format("\"{0}\" --launch-discord \"{1}\" --start-minimized", launcherExe, install.SavedPath)
                            : string.Format("\"{0}\" --launch-discord \"{1}\"", launcherExe, install.SavedPath);
                        runKey.SetValue(name, wrapped, RegistryValueKind.String);
                    }
                }
            }
            catch { }
        }

        private static List<string> FindDiscordShortcuts(string savedPath)
        {
            var lnks = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var searchDirs = new List<string>();
            string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string taskbar = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
            if (!string.IsNullOrEmpty(programs) && Directory.Exists(programs))
            {
                searchDirs.Add(programs);
                string dcInc = Path.Combine(programs, "Discord Inc");
                if (Directory.Exists(dcInc)) searchDirs.Add(dcInc);
            }
            if (!string.IsNullOrEmpty(desktop) && Directory.Exists(desktop))
            {
                searchDirs.Add(desktop);
            }
            if (!string.IsNullOrEmpty(taskbar) && Directory.Exists(taskbar))
            {
                searchDirs.Add(taskbar);
            }
            foreach (string dir in searchDirs)
            {
                try
                {
                    foreach (string f in Directory.GetFiles(dir, "*Discord*.lnk"))
                    {
                        if (seen.Add(f)) lnks.Add(f);
                    }
                }
                catch { }
            }
            return lnks;
        }

        private static void WrapDiscordShortcuts(DiscordInstall install, string autoExe)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                string bakPath = Path.Combine(install.SunbirdHome, "shortcut-backup.txt");
                var existingBackup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(bakPath))
                {
                    foreach (string line in File.ReadAllLines(bakPath, Encoding.UTF8))
                    {
                        int t = line.IndexOf('\t');
                        if (t > 0) existingBackup[line.Substring(0, t)] = line;
                    }
                }

                string iconPath = File.Exists(Path.Combine(install.SavedPath, "app.ico"))
                    ? Path.Combine(install.SavedPath, "app.ico") + ",0"
                    : install.ExePath + ",0";
                bool backupChanged = false;

                foreach (string lnkPath in FindDiscordShortcuts(install.SavedPath))
                {
                    object sc = null;
                    try
                    {
                        sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                        string target = Convert.ToString(sc.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null)) ?? "";
                        string args = Convert.ToString(sc.GetType().InvokeMember("Arguments", BindingFlags.GetProperty, null, sc, null)) ?? "";
                        string workDir = Convert.ToString(sc.GetType().InvokeMember("WorkingDirectory", BindingFlags.GetProperty, null, sc, null)) ?? "";
                        string icon = Convert.ToString(sc.GetType().InvokeMember("IconLocation", BindingFlags.GetProperty, null, sc, null)) ?? "";

                        bool pointsToChannel = IsPathUnderDirectory(target, install.SavedPath);
                        bool isLegacyEmber = target.IndexOf("EmberAuto.exe", StringComparison.OrdinalIgnoreCase) >= 0;
                        bool alreadyWrapped = string.Equals(target, autoExe, StringComparison.OrdinalIgnoreCase);
                        if (!pointsToChannel && !alreadyWrapped && !isLegacyEmber) continue;

                        if (!alreadyWrapped && !isLegacyEmber && !existingBackup.ContainsKey(lnkPath))
                        {
                            existingBackup[lnkPath] = string.Join("\t", new[] { lnkPath, target, args, workDir, icon });
                            backupChanged = true;
                        }

                        string newArgs = string.Format("--launch-discord \"{0}\"", install.SavedPath);
                        if (alreadyWrapped && string.Equals(args, newArgs, StringComparison.OrdinalIgnoreCase)) continue;

                        sc.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { autoExe });
                        sc.GetType().InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { newArgs });
                        sc.GetType().InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { install.SavedPath });
                        sc.GetType().InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { iconPath });
                        sc.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                    }
                    catch { }
                    finally
                    {
                        if (sc != null) try { Marshal.FinalReleaseComObject(sc); } catch { }
                    }
                }

                if (backupChanged)
                {
                    var lines = new List<string>(existingBackup.Values);
                    WriteUtf8NoBom(bakPath, string.Join("\n", lines.ToArray()) + "\n");
                }
            }
            catch { }
            finally
            {
                if (shell != null) try { Marshal.FinalReleaseComObject(shell); } catch { }
            }
        }

        private static List<string> FindDiscordShortcutsForRestore(string savedPath)
        {
            var lnks = new List<string>(FindDiscordShortcuts(savedPath));
            var seen = new HashSet<string>(lnks, StringComparer.OrdinalIgnoreCase);
            try
            {
                string taskbar = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
                if (Directory.Exists(taskbar))
                {
                    foreach (string f in Directory.GetFiles(taskbar, "*Discord*.lnk"))
                    {
                        if (seen.Add(f)) lnks.Add(f);
                    }
                }
            }
            catch { }
            return lnks;
        }

        private static void RestoreDiscordShortcuts(DiscordInstall install)
        {
            if (install == null) return;
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;

            string channelLauncher = GetChannelLauncherPath(install) ?? install.ExePath;
            string defaultIcon = (!string.IsNullOrEmpty(install.SavedPath) && File.Exists(Path.Combine(install.SavedPath, "app.ico")))
                ? Path.Combine(install.SavedPath, "app.ico") + ",0"
                : channelLauncher + ",0";
            string defaultWorkDir = (!string.IsNullOrEmpty(install.SavedPath) && Directory.Exists(install.SavedPath))
                ? install.SavedPath
                : Path.GetDirectoryName(channelLauncher);

            object shell = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                string bakPath = Path.Combine(install.SunbirdHome, "shortcut-backup.txt");
                if (File.Exists(bakPath))
                {
                    foreach (string line in File.ReadAllLines(bakPath, Encoding.UTF8))
                    {
                        string[] parts = line.Split('\t');
                        if (parts.Length < 5 || !File.Exists(parts[0])) continue;
                        object sc = null;
                        try
                        {
                            string origTarget = parts[1];
                            if (string.IsNullOrWhiteSpace(origTarget) ||
                                origTarget.IndexOf("EmberAuto.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                origTarget.IndexOf("EmberLauncher.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                !File.Exists(origTarget))
                            {
                                origTarget = channelLauncher;
                            }
                            string origArgs = parts[2] ?? "";
                            if (origArgs.IndexOf("--launch-discord", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                origArgs = "";
                            }
                            string origWorkDir = (!string.IsNullOrWhiteSpace(parts[3]) && Directory.Exists(parts[3]))
                                ? parts[3]
                                : defaultWorkDir;
                            // 避開空路徑的 ",0" 圖示設定，確保還原後桌面與開始功能表圖示完整清晰喔
                            string origIcon = parts[4] ?? "";
                            if (string.IsNullOrWhiteSpace(origIcon) || origIcon.TrimStart().StartsWith(",", StringComparison.Ordinal))
                            {
                                origIcon = defaultIcon;
                            }

                            sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { parts[0] });
                            sc.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { origTarget });
                            sc.GetType().InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { origArgs });
                            sc.GetType().InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { origWorkDir });
                            sc.GetType().InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { origIcon });
                            sc.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                        }
                        catch { }
                        finally
                        {
                            if (sc != null) try { Marshal.FinalReleaseComObject(sc); } catch { }
                        }
                    }
                }

                // 安全兜底掃描：就算備份檔遺失，也要確認所有捷徑都不會指向即將被刪除的 EmberAuto.exe 喔！
                foreach (string lnkPath in FindDiscordShortcutsForRestore(install.SavedPath))
                {
                    object sc = null;
                    try
                    {
                        sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                        string target = Convert.ToString(sc.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null)) ?? "";
                        if (target.IndexOf("EmberAuto.exe", StringComparison.OrdinalIgnoreCase) < 0 &&
                            target.IndexOf("EmberLauncher.exe", StringComparison.OrdinalIgnoreCase) < 0) continue;

                        sc.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { channelLauncher });
                        sc.GetType().InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { "" });
                        sc.GetType().InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { defaultWorkDir });
                        sc.GetType().InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { defaultIcon });
                        sc.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                    }
                    catch { }
                    finally
                    {
                        if (sc != null) try { Marshal.FinalReleaseComObject(sc); } catch { }
                    }
                }
            }
            catch { }
            finally
            {
                if (shell != null) try { Marshal.FinalReleaseComObject(shell); } catch { }
            }
        }

        private static DiscordInstall ResolveAutoGuardTarget(string savedPath)
        {
            if (!string.IsNullOrEmpty(savedPath))
            {
                var found = TryCreateInstallFromFolder(savedPath);
                if (found != null) return found;
            }
            // Fallback: check ember-channel.txt next to EmberAuto.exe
            try
            {
                string selfDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (!string.IsNullOrEmpty(selfDir))
                {
                    string chFile = Path.Combine(selfDir, "cache", "ember-channel.txt");
                    if (File.Exists(chFile))
                    {
                        string p = File.ReadAllText(chFile, Encoding.UTF8).Trim();
                        var found = TryCreateInstallFromFolder(p);
                        if (found != null) return found;
                    }
                }
            }
            catch { }
            var all = DetectInstalls();
            return all.Count > 0 ? all[0] : null;
        }

        public static bool EnsureActiveBuildPatchedFast(DiscordInstall target)
        {
            if (target == null) return false;
            string appDll = Path.Combine(target.AppDir, "phoenix.dll");
            if (PePatcher.IsPatched(target.ExePath) && File.Exists(appDll))
            {
                return false; // Already patched; zero work needed (<5ms)
            }

            string cacheDir = Path.Combine(target.SunbirdHome, "cache");
            string cachedDll = Path.Combine(cacheDir, "phoenix.dll");
            string cachedOrig = Path.Combine(cacheDir, "phoenix.dll.orig");
            string cachedStamp = Path.Combine(cacheDir, "phxcord-version.txt");

            if (File.Exists(cachedDll))
            {
                byte[] cachedBytes = File.ReadAllBytes(cachedDll);
                if (cachedBytes.Length > 0x1000 && cachedBytes[0] == (byte)'M' && cachedBytes[1] == (byte)'Z' &&
                    ContainsAscii(cachedBytes, "phoenix-version:"))
                {
                    // Fast offline re-patch after a Discord phoenix-2.0.xxxxxx update (~50ms!)
                    ReplaceFileSafe(appDll, cachedBytes);
                    if (File.Exists(cachedOrig))
                    {
                        try { ReplaceFileSafe(Path.Combine(target.AppDir, "phoenix.dll.orig"), File.ReadAllBytes(cachedOrig)); } catch { }
                    }
                    if (File.Exists(cachedStamp))
                    {
                        try { File.Copy(cachedStamp, Path.Combine(target.AppDir, "phxcord-version.txt"), true); } catch { }
                    }
                    // New Discord build needs fresh locator scan & clean start counter
                    try { File.Delete(Path.Combine(target.SunbirdHome, "locators.json")); } catch { }
                    try { File.Delete(Path.Combine(target.SunbirdHome, "native-locators.json")); } catch { }
                    try { File.Delete(Path.Combine(target.SunbirdHome, "unclean-starts")); } catch { }
                    PePatcher.Patch(target.ExePath);
                    SaveBackupCopyToCache(target, target.ExePath);
                    return true;
                }
            }

            // Fallback if cache was missing: run normal online install using saved language
            UiLang savedLang = UiLang.ZhTW;
            try
            {
                string langFile = Path.Combine(target.SunbirdHome, "ember-lang.txt");
                if (File.Exists(langFile) && File.ReadAllText(langFile).Trim().Equals("en", StringComparison.OrdinalIgnoreCase))
                {
                    savedLang = UiLang.En;
                }
            }
            catch { }
            Install(target, ThemeImportChoice.Empty(), false, false, savedLang, delegate { }, true);
            return true;
        }

        private static void LaunchChannelLauncher(DiscordInstall target, bool minimized)
        {
            if (target == null) return;
            string exe = GetChannelLauncherPath(target);
            var psi = new ProcessStartInfo(exe)
            {
                WorkingDirectory = Path.GetDirectoryName(exe),
                UseShellExecute = true,
                Arguments = minimized ? "--start-minimized" : ""
            };
            Process.Start(psi);
        }

        private static List<int> GetRunningDiscordPids(DiscordInstall install)
        {
            var pids = new List<int>();
            if (install == null) return pids;
            string[] names = new[]
            {
                Path.GetFileNameWithoutExtension(install.ExePath),
                "Discord", "DiscordCanary", "DiscordPTB", "DiscordDevelopment"
            };
            foreach (string exeName in new HashSet<string>(names, StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(exeName)) continue;
                try
                {
                    foreach (var p in Process.GetProcessesByName(exeName))
                    {
                        try
                        {
                            string path = TryGetProcessExecutablePath(p);
                            if (!string.IsNullOrEmpty(path) &&
                                (IsPathUnderDirectory(path, install.SavedPath) || IsPathUnderDirectory(path, install.AppDir)))
                            {
                                pids.Add(p.Id);
                            }
                        }
                        catch { }
                        finally { p.Dispose(); }
                    }
                }
                catch { }
            }
            return pids;
        }

        private static bool ShouldUseLauncherMode(DiscordInstall target)
        {
            if (target == null || string.IsNullOrEmpty(target.SunbirdHome)) return false;
            try
            {
                string modePath = Path.Combine(target.SunbirdHome, "install-mode.txt");
                if (File.Exists(modePath))
                {
                    string modeText = File.ReadAllText(modePath, Encoding.UTF8).Trim();
                    if (string.Equals(modeText, "patch", StringComparison.OrdinalIgnoreCase)) return false;
                    if (string.Equals(modeText, "launcher", StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch { }
            return File.Exists(Path.Combine(target.SunbirdHome, "EmberLauncher.exe")) ||
                   File.Exists(Path.Combine(target.SunbirdHome, "phoenix.dll"));
        }

        private static string EnsureHomePhoenixDllReady(DiscordInstall target)
        {
            string homeDll = Path.Combine(target.SunbirdHome, "phoenix.dll");
            if (File.Exists(homeDll)) return homeDll;
            string cachedDll = Path.Combine(target.SunbirdHome, "cache", "phoenix.dll");
            if (File.Exists(cachedDll))
            {
                try
                {
                    ReplaceFileSafe(homeDll, File.ReadAllBytes(cachedDll));
                    if (File.Exists(homeDll)) return homeDll;
                }
                catch { }
            }
            return null;
        }

        private static void ClearLocatorsIfBuildChanged(DiscordInstall target)
        {
            try
            {
                string cacheDir = Path.Combine(target.SunbirdHome, "cache");
                Directory.CreateDirectory(cacheDir);
                string buildFile = Path.Combine(cacheDir, "last-discord-build.txt");
                string prevBuild = File.Exists(buildFile) ? File.ReadAllText(buildFile, Encoding.UTF8).Trim() : "";
                if (!string.Equals(NormalizeDirPath(prevBuild), NormalizeDirPath(target.AppDir), StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(Path.Combine(target.SunbirdHome, "locators.json")); } catch { }
                    try { File.Delete(Path.Combine(target.SunbirdHome, "native-locators.json")); } catch { }
                    try { File.Delete(Path.Combine(target.SunbirdHome, "unclean-starts")); } catch { }
                    WriteUtf8NoBom(buildFile, target.AppDir + "\n");
                }
            }
            catch { }
        }

        public static int RunAutoLaunch(
            string savedPath,
            bool minimized,
            bool noLaunchTest,
            int waitPid = 0,
            bool noRuntime = false,
            string[] forwardedArgs = null)
        {
            if (waitPid > 0)
            {
                ApcLauncher.WaitForProcessExit(waitPid, 15000);
            }

            DiscordInstall target = null;
            bool launcherMode = false;
            string homeDll = null;
            string launcherExe = null;

            using (var mutex = new Mutex(false, "Local\\EmberAutoGuard"))
            {
                bool locked = false;
                try
                {
                    try { locked = mutex.WaitOne(15000); }
                    catch (AbandonedMutexException) { locked = true; }
                    target = ResolveAutoGuardTarget(savedPath);
                    if (target != null)
                    {
                        launcherMode = ShouldUseLauncherMode(target);
                        if (launcherMode)
                        {
                            ClearLocatorsIfBuildChanged(target);
                            homeDll = EnsureHomePhoenixDllReady(target);
                            launcherExe = Path.Combine(target.SunbirdHome, "EmberLauncher.exe");
                            if (!File.Exists(launcherExe))
                            {
                                launcherExe = Assembly.GetExecutingAssembly().Location;
                            }
                            if (PePatcher.IsPatched(target.ExePath))
                            {
                                TryRecoverBackupFromCache(target, target.ExePath);
                                if (File.Exists(PePatcher.GetBackupPath(target.ExePath)))
                                {
                                    try
                                    {
                                        if (IsDiscordRunning(target)) CloseDiscordProcesses(target);
                                        PePatcher.Unpatch(target.ExePath);
                                    }
                                    catch { }
                                }
                            }
                        }
                        else
                        {
                            bool needPatch = !PePatcher.IsPatched(target.ExePath) ||
                                             !File.Exists(Path.Combine(target.AppDir, "phoenix.dll"));
                            if (needPatch)
                            {
                                if (IsDiscordRunning(target))
                                {
                                    CloseDiscordProcesses(target);
                                }
                                EnsureActiveBuildPatchedFast(target);
                                string autoExe = Path.Combine(target.SunbirdHome, "EmberAuto.exe");
                                if (File.Exists(autoExe))
                                {
                                    WireAutoStartEntries(target, autoExe);
                                    WrapDiscordShortcuts(target, autoExe);
                                }
                            }
                        }
                    }
                }
                catch { }
                finally
                {
                    if (locked) try { mutex.ReleaseMutex(); } catch { }
                }
            }

            if (!noLaunchTest && target != null)
            {
                if (launcherMode && !string.IsNullOrEmpty(homeDll) && File.Exists(homeDll))
                {
                    var finalArgs = new List<string>();
                    bool hasMinArg = false;
                    if (forwardedArgs != null)
                    {
                        foreach (string a in forwardedArgs)
                        {
                            if (string.IsNullOrEmpty(a)) continue;
                            if (string.Equals(a, "--start-minimized", StringComparison.OrdinalIgnoreCase)) hasMinArg = true;
                            finalArgs.Add(a);
                        }
                    }
                    if (minimized && !hasMinArg) finalArgs.Add("--start-minimized");

                    try
                    {
                        var runningPids = GetRunningDiscordPids(target);
                        if (runningPids.Count > 0)
                        {
                            bool loadedInAny = false;
                            foreach (int pid in runningPids)
                            {
                                if (ApcLauncher.HasLoadedModule(pid, "phoenix.dll"))
                                {
                                    loadedInAny = true;
                                    break;
                                }
                            }
                            if (loadedInAny && !noRuntime)
                            {
                                // 已在無損模式執行中：直接喚醒既有視窗或轉交連結參數
                                var sb = new StringBuilder();
                                for (int i = 0; i < finalArgs.Count; i++)
                                {
                                    if (i > 0) sb.Append(' ');
                                    sb.Append(ApcLauncher.QuoteWinArg(finalArgs[i]));
                                }
                                Process.Start(new ProcessStartInfo(target.ExePath)
                                {
                                    WorkingDirectory = target.AppDir,
                                    UseShellExecute = true,
                                    Arguments = sb.ToString()
                                });
                                return 0;
                            }
                            CloseDiscordProcesses(target);
                        }

                        ApcLauncher.LaunchWithApcInjection(
                            target.ExePath,
                            target.AppDir,
                            homeDll,
                            finalArgs.ToArray(),
                            launcherExe,
                            target.SavedPath,
                            noRuntime);
                    }
                    catch
                    {
                        try { LaunchChannelLauncher(target, minimized); } catch { }
                    }
                }
                else
                {
                    try { LaunchChannelLauncher(target, minimized); } catch { }
                }
            }
            return 0;
        }

        public static int RunBootSync(string savedPath, bool noLaunchTest)
        {
            using (var mutex = new Mutex(false, "Local\\EmberAutoGuard"))
            {
                bool locked = false;
                try
                {
                    try { locked = mutex.WaitOne(15000); }
                    catch (AbandonedMutexException) { locked = true; }
                    var target = ResolveAutoGuardTarget(savedPath);
                    if (target == null) return 0;

                    if (ShouldUseLauncherMode(target))
                    {
                        ClearLocatorsIfBuildChanged(target);
                        string launcherExe = Path.Combine(target.SunbirdHome, "EmberLauncher.exe");
                        if (File.Exists(launcherExe) && !HasEmberAutoRunEntry())
                        {
                            WireAutoStartEntries(target, launcherExe);
                            WrapDiscordShortcuts(target, launcherExe);
                        }
                        if (!noLaunchTest)
                        {
                            var runningPids = GetRunningDiscordPids(target);
                            if (runningPids.Count > 0)
                            {
                                bool loadedInAny = false;
                                foreach (int pid in runningPids)
                                {
                                    if (ApcLauncher.HasLoadedModule(pid, "phoenix.dll"))
                                    {
                                        loadedInAny = true;
                                        break;
                                    }
                                }
                                string homeDll = EnsureHomePhoenixDllReady(target);
                                if (!loadedInAny && !string.IsNullOrEmpty(homeDll))
                                {
                                    CloseDiscordProcesses(target);
                                    ApcLauncher.LaunchWithApcInjection(
                                        target.ExePath,
                                        target.AppDir,
                                        homeDll,
                                        null,
                                        File.Exists(launcherExe) ? launcherExe : Assembly.GetExecutingAssembly().Location,
                                        target.SavedPath,
                                        false);
                                }
                            }
                        }
                        return 0;
                    }

                    string autoExe = Path.Combine(target.SunbirdHome, "EmberAuto.exe");
                    bool needPatch = !PePatcher.IsPatched(target.ExePath) ||
                                     !File.Exists(Path.Combine(target.AppDir, "phoenix.dll"));
                    if (!needPatch)
                    {
                        if (File.Exists(autoExe) && !HasEmberAutoRunEntry())
                        {
                            WireAutoStartEntries(target, autoExe);
                            WrapDiscordShortcuts(target, autoExe);
                        }
                        return 0;
                    }

                    bool wasRunning = IsDiscordRunning(target);
                    if (wasRunning)
                    {
                        CloseDiscordProcesses(target);
                    }
                    EnsureActiveBuildPatchedFast(target);
                    if (File.Exists(autoExe))
                    {
                        WireAutoStartEntries(target, autoExe);
                        WrapDiscordShortcuts(target, autoExe);
                    }
                    if (!noLaunchTest && wasRunning)
                    {
                        try { LaunchChannelLauncher(target, false); } catch { }
                    }
                }
                catch { }
                finally
                {
                    if (locked) try { mutex.ReleaseMutex(); } catch { }
                }
            }
            return 0;
        }

        private static void RestoreLegacyElectronAutoStart(DiscordInstall install)
        {
            if (install != null && !string.IsNullOrEmpty(install.SunbirdHome))
            {
                RestoreDiscordShortcuts(install);
            }

            string channelLauncher = (install != null)
                ? (GetChannelLauncherPath(install) ?? Path.Combine(install.SavedPath, "Discord.exe"))
                : null;
            string bakPath = (install != null && !string.IsNullOrEmpty(install.SunbirdHome))
                ? Path.Combine(install.SunbirdHome, "run-backup.txt")
                : null;

            try
            {
                using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (runKey == null) return;
                    try { runKey.DeleteValue(EmberRunValueName, false); } catch { }
                    try { runKey.DeleteValue(EmberLauncherRunValueName, false); } catch { }

                    bool restoredFromBak = false;
                    if (!string.IsNullOrEmpty(bakPath) && File.Exists(bakPath))
                    {
                        string line = File.ReadAllText(bakPath, Encoding.UTF8).Trim();
                        int tab = line.IndexOf('\t');
                        if (tab > 0 && tab + 1 < line.Length)
                        {
                            string name = line.Substring(0, tab);
                            string origVal = line.Substring(tab + 1);
                            if (origVal.IndexOf("EmberAuto.exe", StringComparison.OrdinalIgnoreCase) < 0 &&
                                origVal.IndexOf("EmberLauncher.exe", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                runKey.SetValue(name, origVal, RegistryValueKind.String);
                                restoredFromBak = true;
                            }
                        }
                    }

                    // 安全兜底：無論是否有備份檔，都不能留下指向已刪除 EmberLauncher.exe / EmberAuto.exe 的開機項目喔
                    foreach (string name in runKey.GetValueNames())
                    {
                        string val = runKey.GetValue(name) as string;
                        if (string.IsNullOrEmpty(val)) continue;
                        if (val.IndexOf("EmberAuto.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            val.IndexOf("EmberLauncher.exe", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (!restoredFromBak && !string.IsNullOrEmpty(channelLauncher) && File.Exists(channelLauncher))
                            {
                                bool min = val.IndexOf("--start-minimized", StringComparison.OrdinalIgnoreCase) >= 0;
                                runKey.SetValue(name,
                                    min ? string.Format("\"{0}\" --start-minimized", channelLauncher) : string.Format("\"{0}\"", channelLauncher),
                                    RegistryValueKind.String);
                            }
                            else
                            {
                                runKey.DeleteValue(name, false);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        public static void Uninstall(DiscordInstall install, UiLang lang, Action<int, string> report)
        {
            bool zh = (lang == UiLang.ZhTW);
            report(15, zh ? "正在還原捷徑與開機啟動項目…" : "Restoring shortcuts and startup entries...");

            if (install != null)
            {
                CloseEmberAutoProcesses(install);
            }
            RestoreLegacyElectronAutoStart(install);

            report(32, zh ? "正在還原原始 Discord 主程式…" : "Restoring original Discord executable...");
            if (install != null)
            {
                // 一併檢查目前與舊版殘留的 phoenix-* 資料夾，徹底清除乾淨喔
                foreach (string buildDir in EnumerateBuildDirs(install))
                {
                    string exePath = FindPhoenixExe(buildDir) ?? Path.Combine(buildDir, Path.GetFileName(install.ExePath));
                    string bakPath = PePatcher.GetBackupPath(exePath);

                    if (PePatcher.IsPatched(exePath))
                    {
                        if (!File.Exists(bakPath))
                        {
                            TryRecoverBackupFromCache(install, exePath);
                        }
                        if (!File.Exists(bakPath))
                        {
                            // 絕對不能把還沒還原的主程式對應的 phoenix.dll 刪掉，否則 Discord 會開不起來呢！
                            throw new IOException(zh
                                ? "偵測到 Discord 主程式已套用補丁，但遺失了原始還原備份（.phxcord.bak）。為避免刪除 phoenix.dll 後導致 Discord 無法開啟，已暫停移除；請先執行一次官方 Discord 安裝檔覆蓋修復，再重新點擊移除。"
                                : "Discord.exe is still patched, but its original backup (.phxcord.bak) is missing. To avoid breaking Discord startup, removal was paused. Run the official Discord installer once to restore Discord.exe, then click Uninstall again.");
                        }
                        PePatcher.Unpatch(exePath);
                        if (PePatcher.IsPatched(exePath))
                        {
                            throw new IOException(zh
                                ? "Discord 主程式尚未成功還原，請確認 Discord 已完全結束後再重試。"
                                : "Could not restore Discord.exe. Please make sure Discord is completely closed and try again.");
                        }
                    }
                    else
                    {
                        // 主程式原本就是未修補狀態，只要把殘留的舊備份刪掉就好，絕不動到 Discord.exe 喔
                        DeleteFileRetry(bakPath);
                    }

                    foreach (string f in new[] { "phoenix.dll", "phoenix.dll.orig", "phoenix.dll.old", "phoenix.dll.new", "phxcord-version.txt", Path.GetFileName(bakPath) + ".tmp" })
                    {
                        string p = Path.Combine(buildDir, f);
                        if (File.Exists(p))
                        {
                            try
                            {
                                DeleteFileRetry(p);
                            }
                            catch
                            {
                                throw new IOException(zh
                                    ? "部分檔案仍被開啟中的 Discord 使用，請先完全關閉 Discord 再點一次移除。"
                                    : "Some files are locked by Discord. Please close Discord completely and try again.");
                            }
                        }
                    }
                }
            }

            report(62, zh ? "正在移除插件、主題與自動防護檔案…" : "Removing plugin, theme, and auto-guard files...");
            if (install != null && Directory.Exists(install.SunbirdHome))
            {
                try
                {
                    DeleteDirectoryRetry(install.SunbirdHome);
                }
                catch
                {
                    throw new IOException(zh
                        ? "無法完整刪除 Ember 設定資料夾（可能有檔案仍被防毒軟體或程式佔用），請關閉相關視窗後再點一次移除。"
                        : "Could not fully remove the Ember data folder (a file may still be locked). Close any open explorer/Discord windows and try Uninstall again.");
                }
            }

            report(84, zh ? "正在清理舊版捷徑與殘留項目…" : "Cleaning up legacy shortcuts and items...");
            CleanupLegacyShortcutsAndLauncher();
            RemoveLegacyPhxCordCerts();

            report(100, zh ? "已完整還原為官方原版 Discord！登入資料完全不受影響。" : "Restored to original Discord! Your account and login were not touched.");
        }

        public static void LaunchDiscord(DiscordInstall install)
        {
            if (install == null) throw new InvalidOperationException("No Discord installation selected.");
            if (IsLauncherModeInstalled(install))
            {
                string homeDll = Path.Combine(install.SunbirdHome, "phoenix.dll");
                string launcherExe = Path.Combine(install.SunbirdHome, "EmberLauncher.exe");
                ClearLocatorsIfBuildChanged(install);
                ApcLauncher.LaunchWithApcInjection(
                    install.ExePath,
                    install.AppDir,
                    homeDll,
                    null,
                    launcherExe,
                    install.SavedPath,
                    false);
                return;
            }
            // Fallback direct PE-patch mode: patched Discord.exe loads plugins automatically
            string target = GetChannelLauncherPath(install);
            Process.Start(new ProcessStartInfo
            {
                FileName = target,
                WorkingDirectory = Path.GetDirectoryName(target),
                UseShellExecute = true
            });
        }
    }

    internal static class SelfTest
    {
        public static int Run()
        {
            try
            {
                // 1. CRC32 & SHA256
                if (Crc32.Compute(Encoding.ASCII.GetBytes("123456789")) != 0xCBF43926u)
                {
                    Console.Error.WriteLine("FAIL: CRC32");
                    return 2;
                }
                if (CoreEngine.Sha256Hex(Encoding.ASCII.GetBytes("abc")) !=
                    "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")
                {
                    Console.Error.WriteLine("FAIL: SHA256");
                    return 3;
                }

                // 2. Embedded generic template + optional appearance helper
                var preset = CoreEngine.LoadPreset();
                string tpl = CoreEngine.LoadEmbeddedOrFile("CustomBackground.template.css", Path.Combine("payload", "themes", "CustomBackground.template.css"));
                string js0 = CoreEngine.LoadEmbeddedOrFile("ember-theme.js", Path.Combine("payload", "plugins", "ember-theme.js"));
                string js0Zh = CoreEngine.LocalizeJsPlugin(js0, UiLang.ZhTW);
                string js0En = CoreEngine.LocalizeJsPlugin(js0, UiLang.En);
                if (!tpl.Contains("{{IMAGE_FILE}}") || !tpl.Contains("{{PANEL}}") ||
                    !tpl.Contains("--interactive-background-selected") ||
                    !tpl.Contains("@shader background") ||
                    js0Zh.Contains("{{LANG}}") || js0Zh.Contains("{{DESC:") ||
                    js0En.Contains("{{LANG}}") || js0En.Contains("{{DESC:") ||
                    !js0Zh.Contains("const EMBER_LANG = \"zh\"") ||
                    !js0En.Contains("const EMBER_LANG = \"en\""))
                {
                    Console.Error.WriteLine("FAIL: public template/plugins check or localization failed");
                    return 4;
                }

                // 3. Test local image import + legacy Vencord CSS conversion + native @image sibling copy in temp sandbox
                string tmpHome = Path.Combine(Path.GetTempPath(), "phxcord-import-test-" + Process.GetCurrentProcess().Id);
                try
                {
                    Directory.CreateDirectory(tmpHome);
                    string fakePng = Path.Combine(tmpHome, "sample.png");
                    File.WriteAllBytes(fakePng, new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0 });
                    string active = CoreEngine.ImportCustomTheme(
                        tmpHome,
                        new ThemeImportChoice
                        {
                            Kind = ThemeImportKind.ImageFile,
                            FilePath = fakePng,
                            AccentHex = "#f472b6",
                            DimPercent = 36,
                            PanelPercent = 28
                        },
                        UiLang.ZhTW);
                    string outCss = File.ReadAllText(Path.Combine(tmpHome, "themes", active), Encoding.UTF8);
                    string[] bgImgs = Directory.GetFiles(Path.Combine(tmpHome, "themes"), "custom-bg-*.png");
                    if (active != "CustomBackground.theme.css" ||
                        !outCss.Contains("@image custom-bg-") ||
                        !outCss.Contains("@param dim number 0.36") ||
                        !outCss.Contains("@param panel number 0.28") ||
                        !outCss.Contains("@param accent color #f472b6") ||
                        bgImgs.Length != 1 ||
                        !File.Exists(Path.Combine(tmpHome, "themes.json")))
                    {
                        Console.Error.WriteLine("FAIL: image import sandbox verification");
                        return 5;
                    }

                    // Test legacy Vencord BasicBackground.theme.css parsing (with commented-out trap URL!)
                    string sampleVencordCss =
                        "/**\n * @name Sample_Vencord_Theme\n */\n" +
                        ":root {\n" +
                        "  /* --background: url('https://example.invalid/commented.jpg'); */\n" +
                        "  --transparencyalpha: 0.5;\n" +
                        "  --accentcolor: 214, 155, 184;\n" +
                        "  --background: url('https://example.invalid/real-wallpaper.jpg');\n" +
                        "}\n";
                    string parsedUrl = CoreEngine.ExtractLegacyBackgroundUrl(sampleVencordCss);
                    string converted = CoreEngine.ConvertLegacyThemeCss(sampleVencordCss, "BasicBackground", "sample-bg.jpg");
                    if (parsedUrl != "https://example.invalid/real-wallpaper.jpg" ||
                        !converted.Contains("@name Sample_Vencord_Theme") ||
                        !converted.Contains("@image sample-bg.jpg") ||
                        !converted.Contains("@param dim number 0.50") ||
                        !converted.Contains("@param accent color #d69bb8"))
                    {
                        Console.Error.WriteLine("FAIL: legacy Vencord CSS converter verification");
                        return 6;
                    }

                    // Test native Sunbird theme import copies sibling @image file
                    string nativeSrc = Path.Combine(tmpHome, "native-src");
                    Directory.CreateDirectory(nativeSrc);
                    File.WriteAllBytes(Path.Combine(nativeSrc, "mybg.jpg"), new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0 });
                    string nativeCssPath = Path.Combine(nativeSrc, "MyNative.theme.css");
                    File.WriteAllText(nativeCssPath, "@image mybg.jpg\n@shader background { fn main() {} }\n", Encoding.UTF8);
                    string nativeActive = CoreEngine.ImportCustomTheme(
                        tmpHome,
                        new ThemeImportChoice { Kind = ThemeImportKind.ThemeCssFile, FilePath = nativeCssPath },
                        UiLang.ZhTW);
                    if (nativeActive != "MyNative.theme.css" ||
                        !File.Exists(Path.Combine(tmpHome, "themes", "MyNative.theme.css")) ||
                        !File.Exists(Path.Combine(tmpHome, "themes", "mybg.jpg")))
                    {
                        Console.Error.WriteLine("FAIL: native theme sibling @image copy verification");
                        return 7;
                    }
                }
                finally
                {
                    try { Directory.Delete(tmpHome, true); } catch { }
                }

                // 4. Test PE64 static import patch + live phoenix.dll load + bit-for-bit Unpatch in temp sandbox
                string peTestDir = Path.Combine(Path.GetTempPath(), "phxcord-pe-selftest-" + Process.GetCurrentProcess().Id);
                string peLiveStatus = "SKIPPED_NO_DLL";
                try
                {
                    Directory.CreateDirectory(peTestDir);
                    string sysHostname = Path.Combine(Environment.SystemDirectory, "hostname.exe");
                    string testExe = Path.Combine(peTestDir, "hostname.exe");
                    File.Copy(sysHostname, testExe, true);
                    string origSha = CoreEngine.Sha256Hex(File.ReadAllBytes(testExe));

                    PePatcher.Patch(testExe);
                    if (!PePatcher.IsPatched(testExe) || !File.Exists(PePatcher.GetBackupPath(testExe)))
                    {
                        Console.Error.WriteLine("FAIL: PePatcher.Patch did not mark .sbimp / backup");
                        return 8;
                    }

                    // If phoenix.dll exists on disk, verify real Windows loader executes DllMain -> QueueUserAPC!
                    string dllCandidate = Path.Combine(CoreEngine.SunbirdBinDir, "phoenix.dll");
                    var foundInstallsForDll = CoreEngine.DetectInstalls();
                    if (foundInstallsForDll.Count > 0)
                    {
                        string cacheOrig = Path.Combine(foundInstallsForDll[0].SunbirdHome, "cache", "phoenix.dll.orig");
                        string origCand = Path.Combine(foundInstallsForDll[0].AppDir, "phoenix.dll.orig");
                        string homeLive = Path.Combine(foundInstallsForDll[0].SunbirdHome, "phoenix.dll");
                        string liveCand = Path.Combine(foundInstallsForDll[0].AppDir, "phoenix.dll");
                        if (File.Exists(cacheOrig)) dllCandidate = cacheOrig;
                        else if (File.Exists(origCand)) dllCandidate = origCand;
                        else if (!File.Exists(dllCandidate) && File.Exists(homeLive)) dllCandidate = homeLive;
                        else if (!File.Exists(dllCandidate) && File.Exists(liveCand)) dllCandidate = liveCand;
                    }
                    if (File.Exists(dllCandidate))
                    {
                        byte[] dllCopy = File.ReadAllBytes(dllCandidate);
                        // Verify NormalizeAccessGateHealthSeverity is idempotent (patched on first pass or already patched, false on second pass)
                        CoreEngine.NormalizeAccessGateHealthSeverity(dllCopy);
                        if (CoreEngine.NormalizeAccessGateHealthSeverity(dllCopy))
                        {
                            Console.Error.WriteLine("FAIL: NormalizeAccessGateHealthSeverity was not idempotent");
                            return 9;
                        }
                        // Verify PatchPhoenixDllSliderCompat (EN path) is idempotent too
                        bool enFixed1, enFixed2;
                        byte[] dllEnCompat = CoreEngine.PatchPhoenixDllSliderCompat(dllCopy, out enFixed1);
                        CoreEngine.PatchPhoenixDllSliderCompat(dllEnCompat, out enFixed2);
                        if (enFixed2)
                        {
                            Console.Error.WriteLine("FAIL: PatchPhoenixDllSliderCompat was not idempotent");
                            return 9;
                        }
                        // Verify LocalizePhoenixDllZh appends .ember/.emberx cleanly, is idempotent, and loads live via Windows PE loader
                        int zhSites;
                        byte[] dllZh = CoreEngine.LocalizePhoenixDllZh(dllCopy, out zhSites);
                        int zhSites2;
                        CoreEngine.LocalizePhoenixDllZh(dllZh, out zhSites2);
                        if (zhSites2 != 0)
                        {
                            Console.Error.WriteLine("FAIL: LocalizePhoenixDllZh was not idempotent");
                            return 9;
                        }
                        File.WriteAllBytes(Path.Combine(peTestDir, "phoenix.dll"), dllZh);
                        string testHome = Path.Combine(peTestDir, "sbhome");
                        Directory.CreateDirectory(testHome);
                        var psi = new ProcessStartInfo
                        {
                            FileName = testExe,
                            WorkingDirectory = peTestDir,
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };
                        psi.EnvironmentVariables["PHOENIX_HOME"] = testHome;
                        using (var proc = Process.Start(psi))
                        {
                            string stderr = proc.StandardError.ReadToEnd();
                            proc.WaitForExit(15000);
                            if (proc.ExitCode != 0 || stderr.IndexOf("[phoenix", StringComparison.OrdinalIgnoreCase) < 0)
                            {
                                Console.Error.WriteLine("FAIL: static import did not execute localized phoenix.dll (exit=" + proc.ExitCode + ")");
                                return 9;
                            }
                            peLiveStatus = "OK_LIVE_LOAD(ZH_SITES=" + zhSites + ")";
                        }
                    }

                    if (!PePatcher.Unpatch(testExe) || PePatcher.IsPatched(testExe))
                    {
                        Console.Error.WriteLine("FAIL: PePatcher.Unpatch failed");
                        return 10;
                    }
                    string restoredSha = CoreEngine.Sha256Hex(File.ReadAllBytes(testExe));
                    if (!string.Equals(origSha, restoredSha, StringComparison.Ordinal))
                    {
                        Console.Error.WriteLine("FAIL: Unpatch SHA256 mismatch");
                        return 11;
                    }

                    // 4b. Test Non-Modifying APC Injection against 100% untouched hostname.exe!
                    string localizedDllPath = Path.Combine(peTestDir, "phoenix.dll");
                    if (File.Exists(localizedDllPath))
                    {
                        string apcHome = Path.Combine(peTestDir, "sbhome-apc");
                        Directory.CreateDirectory(apcHome);
                        string apcErrFile = Path.Combine(peTestDir, "apc-stderr.log");
                        int apcExit = ApcLauncher.LaunchWithApcInjection(
                            testExe, peTestDir, localizedDllPath, null, null, peTestDir, false,
                            apcHome, apcErrFile, true);
                        string apcErr = File.Exists(apcErrFile) ? File.ReadAllText(apcErrFile, Encoding.UTF8) : "";
                        string afterApcSha = CoreEngine.Sha256Hex(File.ReadAllBytes(testExe));
                        if (apcExit != 0 ||
                            apcErr.IndexOf("[phoenix", StringComparison.OrdinalIgnoreCase) < 0 ||
                            !string.Equals(origSha, afterApcSha, StringComparison.Ordinal))
                        {
                            Console.Error.WriteLine("FAIL: Non-modifying APC injection test failed (exit=" + apcExit + ")");
                            return 13;
                        }
                        peLiveStatus += "+APC_LIVE";
                    }

                    // 驗證安全保護：未修補的主程式即使旁邊殘留舊備份檔，Unpatch 也絕不能誤覆寫它喔
                    byte[] fakeStaleBak = new byte[64];
                    File.WriteAllBytes(PePatcher.GetBackupPath(testExe), fakeStaleBak);
                    bool staleResult = PePatcher.Unpatch(testExe);
                    if (staleResult || File.Exists(PePatcher.GetBackupPath(testExe)) ||
                        !string.Equals(origSha, CoreEngine.Sha256Hex(File.ReadAllBytes(testExe)), StringComparison.Ordinal))
                    {
                        Console.Error.WriteLine("FAIL: Unpatch safety guard failed on unpatched exe with stale backup");
                        return 12;
                    }
                }
                finally
                {
                    try { Directory.Delete(peTestDir, true); } catch { }
                }

                // 5. Discord detection + read-only PE target validation + verify personal theme preserved
                var installs = CoreEngine.DetectInstalls();
                Console.WriteLine("SELF-TEST OK");
                Console.WriteLine("CRC32=OK SHA256=OK PUBLIC_TEMPLATE=OK IMAGE_IMPORT_TEST=OK VENCORD_CSS_CONVERT=OK NATIVE_THEME_IMPORT=OK PE_PATCH_RESTORE=OK PE_LIVE=" + peLiveStatus + " PRESET_WASM=" + preset.wasmPlugins.Count + " PRESET_JS=" + preset.jsPlugins.Count);
                Console.WriteLine("DETECTED_INSTALLS=" + installs.Count);
                foreach (var d in installs)
                {
                    Console.WriteLine("  APP=" + d.AppDir);
                    Console.WriteLine("  PE=" + PePatcher.ValidateTarget(d.ExePath));
                    Console.WriteLine("  HOME=" + d.SunbirdHome);
                    Console.WriteLine("  ACTIVE_THEME=" + (CoreEngine.GetActiveThemeFile(d) ?? "(none)"));
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAIL: " + ex);
                return 1;
            }
        }

        public static int RenderPreview(string outDir)
        {
            try
            {
                Directory.CreateDirectory(outDir);
                using (var picker = new LanguagePickerForm())
                {
                    picker.StartPosition = FormStartPosition.Manual;
                    picker.Location = new Point(-3000, -3000);
                    picker.Show();
                    Application.DoEvents();
                    using (var bmp = new Bitmap(picker.Width, picker.Height))
                    {
                        picker.DrawToBitmap(bmp, new Rectangle(0, 0, picker.Width, picker.Height));
                        bmp.Save(Path.Combine(outDir, "preview_lang_picker.png"), System.Drawing.Imaging.ImageFormat.Png);
                    }
                    picker.Close();
                }
                using (var form = new InstallerForm(UiLang.ZhTW))
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-3000, -3000);
                    form.Show();
                    Application.DoEvents();

                    form.SetLanguageForPreview(UiLang.ZhTW);
                    Application.DoEvents();
                    using (var bmp = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                        bmp.Save(Path.Combine(outDir, "preview_zh.png"), System.Drawing.Imaging.ImageFormat.Png);
                    }

                    form.SetLanguageForPreview(UiLang.En);
                    Application.DoEvents();
                    using (var bmp = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                        bmp.Save(Path.Combine(outDir, "preview_en.png"), System.Drawing.Imaging.ImageFormat.Png);
                    }

                    form.Close();
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("PREVIEW FAIL: " + ex);
                return 1;
            }
        }
    }

    internal sealed class RoundedButton : Button
    {
        public Color NormalBack { get; set; }
        public Color HoverBack { get; set; }
        public Color BorderCol { get; set; }
        public int CornerRadius { get; set; }
        public bool DrawGlobe { get; set; }

        private bool _hover;

        public RoundedButton()
        {
            CornerRadius = 10;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            var g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.FromArgb(20, 24, 31));

            var rect = new Rectangle(1, 1, Width - 3, Height - 3);
            Color fill = !Enabled
                ? Color.FromArgb(42, 48, 58)
                : (_hover ? HoverBack : NormalBack);

            using (var path = CreateRoundRect(rect, CornerRadius))
            using (var brush = new SolidBrush(fill))
            using (var pen = new Pen(Enabled ? BorderCol : Color.FromArgb(55, 62, 74), 1.2f))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            Color textCol = Enabled ? ForeColor : Color.FromArgb(120, 130, 145);
            if (DrawGlobe)
            {
                int gx = 12;
                int gy = (Height - 15) / 2;
                var gr = new Rectangle(gx, gy, 15, 15);
                using (var gp = new Pen(textCol, 1.35f))
                {
                    g.DrawEllipse(gp, gr);
                    g.DrawEllipse(gp, gx + 4, gy, 7, 15);
                    g.DrawLine(gp, gx + 1, gy + 7, gx + 14, gy + 7);
                    g.DrawLine(gp, gx + 2, gy + 4, gx + 13, gy + 4);
                    g.DrawLine(gp, gx + 2, gy + 11, gx + 13, gy + 11);
                }
                var textRect = new Rectangle(gx + 19, 1, Width - gx - 24, Height - 3);
                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    textRect,
                    textCol,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            else
            {
                TextRenderer.DrawText(
                    g,
                    Text,
                    Font,
                    rect,
                    textCol,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private static GraphicsPath CreateRoundRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class FlatProgressBar : Control
    {
        private int _value;
        public int Value
        {
            get { return _value; }
            set
            {
                _value = Math.Max(0, Math.Min(100, value));
                Invalidate();
            }
        }

        public FlatProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Height = 10;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Color.FromArgb(30, 35, 45)))
            {
                g.FillRectangle(bg, 0, 0, Width, Height);
            }
            if (_value > 0)
            {
                int w = (int)(Width * (_value / 100.0));
                if (w > 0)
                {
                    using (var fg = new SolidBrush(Color.FromArgb(249, 115, 22)))
                    {
                        g.FillRectangle(fg, 0, 0, w, Height);
                    }
                }
            }
        }
    }

    internal sealed class LangChoiceCard : Button
    {
        public string MainTitle { get; set; }
        public string SubTitle { get; set; }
        public Color NormalBack { get; set; }
        public Color HoverBack { get; set; }
        public Color BorderCol { get; set; }
        public Color TitleCol { get; set; }
        private bool _hover;

        public LangChoiceCard()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.FromArgb(18, 21, 28));

            var rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var path = new GraphicsPath())
            {
                int d = 24;
                path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                path.CloseFigure();

                using (var fill = new SolidBrush(_hover ? HoverBack : NormalBack))
                using (var pen = new Pen(_hover ? Color.FromArgb(251, 146, 60) : BorderCol, 1.6f))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(pen, path);
                }
            }

            using (var fMain = new Font("Microsoft JhengHei UI", 13f, FontStyle.Bold))
            using (var fSub = new Font("Microsoft JhengHei UI", 9f, FontStyle.Regular))
            {
                TextRenderer.DrawText(
                    g, MainTitle ?? "", fMain,
                    new Rectangle(8, 16, Width - 16, 30),
                    TitleCol,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(
                    g, SubTitle ?? "", fSub,
                    new Rectangle(8, 46, Width - 16, 22),
                    Color.FromArgb(154, 166, 184),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal sealed class LanguagePickerForm : Form
    {
        public UiLang SelectedLanguage { get; private set; }

        public LanguagePickerForm()
        {
            SelectedLanguage = UiLang.ZhTW;
            Text = "Ember";
            ClientSize = new Size(416, 212);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(18, 21, 28);
            ForeColor = Color.FromArgb(242, 246, 250);
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Regular);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var lblTitle = new Label
            {
                Text = "Ember",
                Location = new Point(20, 20),
                Size = new Size(376, 30),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft JhengHei UI", 15f, FontStyle.Bold),
                ForeColor = Color.FromArgb(242, 246, 250),
                UseMnemonic = false
            };
            Controls.Add(lblTitle);

            var lblSub = new Label
            {
                Text = "選擇語言  /  Language",
                Location = new Point(20, 52),
                Size = new Size(376, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft JhengHei UI", 9f, FontStyle.Regular),
                ForeColor = Color.FromArgb(154, 166, 184),
                UseMnemonic = false
            };
            Controls.Add(lblSub);

            var btnZh = new LangChoiceCard
            {
                Location = new Point(26, 92),
                Size = new Size(174, 82),
                MainTitle = "繁體中文",
                SubTitle = "CN",
                TitleCol = Color.FromArgb(251, 146, 60),
                NormalBack = Color.FromArgb(34, 28, 26),
                HoverBack = Color.FromArgb(46, 34, 28),
                BorderCol = Color.FromArgb(180, 96, 46)
            };
            btnZh.Click += delegate
            {
                SelectedLanguage = UiLang.ZhTW;
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btnZh);

            var btnEn = new LangChoiceCard
            {
                Location = new Point(216, 92),
                Size = new Size(174, 82),
                MainTitle = "English",
                SubTitle = "EN",
                TitleCol = Color.FromArgb(242, 246, 250),
                NormalBack = Color.FromArgb(26, 31, 41),
                HoverBack = Color.FromArgb(36, 43, 56),
                BorderCol = Color.FromArgb(66, 76, 94)
            };
            btnEn.Click += delegate
            {
                SelectedLanguage = UiLang.En;
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btnEn);
        }
    }

    internal sealed class InstallerForm : Form
    {
        private static readonly Color BgDark = Color.FromArgb(18, 21, 28);
        private static readonly Color CardBg = Color.FromArgb(26, 31, 41);
        private static readonly Color CardBorder = Color.FromArgb(44, 51, 64);
        private static readonly Color AccentEmber = Color.FromArgb(249, 115, 22);
        private static readonly Color AccentEmberHover = Color.FromArgb(251, 146, 60);
        private static readonly Color TextPrimary = Color.FromArgb(242, 246, 250);
        private static readonly Color TextMuted = Color.FromArgb(154, 166, 184);

        private UiLang _lang = UiLang.ZhTW;
        private List<DiscordInstall> _installs = new List<DiscordInstall>();
        private ThemeImportChoice _pendingThemeChoice;
        private bool _busy;

        private Label _lblTitle;
        private Label _lblSubtitle;
        private RoundedButton _btnLang;

        private Panel _cardStatus;
        private Label _lblStatusHeader;
        private Label _lblDiscordFound;
        private Label _lblModState;
        private ComboBox _cmbInstalls;
        private RoundedButton _btnBrowseDiscord;

        private Panel _cardBg;
        private Label _lblBgTitle;
        private Label _lblBgHint;
        private RoundedButton _btnUploadBg;
        private RoundedButton _btnClearBg;

        private Panel _cardOptions;
        private Label _lblOptionsHeader;
        private CheckBox _chkPlugins;
        private CheckBox _chkAutoGuard;
        private Label _lblOptionsHint;

        private FlatProgressBar _progress;
        private Label _lblProgressText;

        private RoundedButton _btnInstall;
        private RoundedButton _btnRepair;
        private RoundedButton _btnUninstall;
        private RoundedButton _btnLaunch;
        private LinkLabel _lnkOptimize;
        private LinkLabel _lnkDiagnose;
        private LinkLabel _lnkOpenFolder;
        private Label _lblFooterTip;
        private ToolTip _toolTip;

        public InstallerForm() : this(UiLang.ZhTW) { }

        public InstallerForm(UiLang initialLang)
        {
            _lang = initialLang;
            Text = "Ember";
            ClientSize = new Size(500, 436);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextPrimary;
            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Regular);

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUi();
            _toolTip = new ToolTip();
            RefreshDetection();
            ApplyLanguage();
        }

        // 安全在 UI 執行緒更新畫面，避免視窗關閉時發生例外喔
        private void SafeUi(Action action)
        {
            if (action == null || IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (!IsDisposed) action();
                });
            }
            catch { }
        }

        // 執行安裝或移除期間先保護視窗不被誤關，避免寫入主程式到一半出問題呢
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason == CloseReason.UserClosing)
            {
                bool zh = (_lang == UiLang.ZhTW);
                MessageBox.Show(
                    this,
                    zh ? "正在處理 Discord 主程式，請稍等完成後再關閉視窗喔！" : "Operation in progress. Please wait for it to finish before closing.",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        private Panel CreateCard(int x, int y, int w, int h)
        {
            var p = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = CardBg
            };
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (var pen = new Pen(CardBorder, 1f))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        private void BuildUi()
        {
            _lblTitle = new Label
            {
                Location = new Point(24, 16),
                Size = new Size(340, 30),
                Font = new Font("Microsoft JhengHei UI", 16f, FontStyle.Bold),
                ForeColor = TextPrimary,
                UseMnemonic = false
            };
            Controls.Add(_lblTitle);

            _lblSubtitle = new Label
            {
                Location = new Point(25, 48),
                Size = new Size(350, 20),
                Font = new Font("Microsoft JhengHei UI", 9f, FontStyle.Regular),
                ForeColor = TextMuted,
                UseMnemonic = false
            };
            Controls.Add(_lblSubtitle);

            _btnLang = new RoundedButton
            {
                Location = new Point(370, 18),
                Size = new Size(106, 30),
                Font = new Font("Microsoft JhengHei UI", 8.8f, FontStyle.Bold),
                ForeColor = AccentEmberHover,
                NormalBack = Color.FromArgb(34, 27, 25),
                HoverBack = Color.FromArgb(46, 34, 29),
                BorderCol = Color.FromArgb(148, 82, 42),
                CornerRadius = 14,
                DrawGlobe = true
            };
            _btnLang.Click += delegate
            {
                _lang = (_lang == UiLang.ZhTW) ? UiLang.En : UiLang.ZhTW;
                ApplyLanguage();
            };
            Controls.Add(_btnLang);

            // Card 1: Discord 自動偵測狀態
            _cardStatus = CreateCard(24, 76, 452, 70);
            _lblStatusHeader = new Label
            {
                Location = new Point(14, 10),
                Size = new Size(320, 18),
                Font = new Font("Microsoft JhengHei UI", 8.5f, FontStyle.Bold),
                ForeColor = AccentEmberHover,
                Visible = false,
                UseMnemonic = false
            };
            _lblDiscordFound = new Label
            {
                Location = new Point(16, 12),
                Size = new Size(334, 22),
                Font = new Font("Microsoft JhengHei UI", 9.8f, FontStyle.Bold),
                ForeColor = TextPrimary,
                UseMnemonic = false
            };
            _lblModState = new Label
            {
                Location = new Point(16, 38),
                Size = new Size(334, 20),
                Font = new Font("Microsoft JhengHei UI", 8.8f, FontStyle.Regular),
                ForeColor = TextMuted,
                UseMnemonic = false
            };
            _cmbInstalls = new ComboBox
            {
                Location = new Point(226, 10),
                Size = new Size(124, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgDark,
                ForeColor = TextPrimary,
                Visible = false
            };
            _cmbInstalls.SelectedIndexChanged += delegate { UpdateStatusText(); };

            _btnBrowseDiscord = new RoundedButton
            {
                Location = new Point(358, 19),
                Size = new Size(80, 32),
                Font = new Font("Microsoft JhengHei UI", 8.5f, FontStyle.Bold),
                ForeColor = TextPrimary,
                NormalBack = Color.FromArgb(36, 42, 54),
                HoverBack = Color.FromArgb(48, 56, 72),
                BorderCol = Color.FromArgb(72, 82, 102),
                CornerRadius = 8
            };
            _btnBrowseDiscord.Click += delegate { BrowseDiscordFolder(); };

            _cardStatus.Controls.Add(_lblStatusHeader);
            _cardStatus.Controls.Add(_lblDiscordFound);
            _cardStatus.Controls.Add(_lblModState);
            _cardStatus.Controls.Add(_cmbInstalls);
            _cardStatus.Controls.Add(_btnBrowseDiscord);
            Controls.Add(_cardStatus);

            // Card 2: 背景主題圖片一鍵上傳區，讓開拓者跟大家都能直接上傳喜歡的照片喔
            _cardBg = CreateCard(24, 154, 452, 66);
            _lblBgTitle = new Label
            {
                Location = new Point(16, 11),
                Size = new Size(320, 22),
                Font = new Font("Microsoft JhengHei UI", 9.3f, FontStyle.Bold),
                ForeColor = TextPrimary,
                AutoEllipsis = true,
                UseMnemonic = false
            };
            _lblBgHint = new Label
            {
                Location = new Point(16, 36),
                Size = new Size(320, 20),
                Font = new Font("Microsoft JhengHei UI", 8.3f, FontStyle.Regular),
                ForeColor = TextMuted,
                AutoEllipsis = true,
                UseMnemonic = false
            };
            _btnClearBg = new RoundedButton
            {
                Location = new Point(284, 17),
                Size = new Size(54, 32),
                Font = new Font("Microsoft JhengHei UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 168, 178),
                NormalBack = Color.FromArgb(48, 28, 34),
                HoverBack = Color.FromArgb(66, 36, 44),
                BorderCol = Color.FromArgb(128, 62, 74),
                CornerRadius = 8,
                Visible = false
            };
            _btnClearBg.Click += delegate { ClearBackgroundImage(); };

            _btnUploadBg = new RoundedButton
            {
                Location = new Point(344, 17),
                Size = new Size(94, 32),
                Font = new Font("Microsoft JhengHei UI", 8.6f, FontStyle.Bold),
                ForeColor = AccentEmberHover,
                NormalBack = Color.FromArgb(36, 28, 25),
                HoverBack = Color.FromArgb(50, 36, 30),
                BorderCol = Color.FromArgb(160, 88, 44),
                CornerRadius = 8
            };
            _btnUploadBg.Click += delegate { UploadBackgroundImage(); };

            _cardBg.Controls.Add(_lblBgTitle);
            _cardBg.Controls.Add(_lblBgHint);
            _cardBg.Controls.Add(_btnClearBg);
            _cardBg.Controls.Add(_btnUploadBg);
            Controls.Add(_cardBg);

            // 簡潔單行選項：內建背景與調色盤工具
            _cardOptions = new Panel { Visible = false };
            _lblOptionsHeader = new Label { Visible = false };
            _lblOptionsHint = new Label { Visible = false };
            _chkPlugins = new CheckBox
            {
                Location = new Point(26, 228),
                Size = new Size(450, 24),
                Checked = true,
                ForeColor = TextPrimary,
                BackColor = BgDark,
                UseMnemonic = false
            };
            Controls.Add(_chkPlugins);

            // 預設勾選「無損啟動模式」：不改寫 Discord.exe，完整保留原廠數位簽章與 Krisp AI 降噪！
            _chkAutoGuard = new CheckBox
            {
                Location = new Point(26, 254),
                Size = new Size(450, 24),
                Checked = true,
                ForeColor = TextPrimary,
                BackColor = BgDark,
                UseMnemonic = false
            };
            Controls.Add(_chkAutoGuard);

            // 進度條與狀態提示
            _progress = new FlatProgressBar
            {
                Location = new Point(24, 286),
                Size = new Size(452, 8),
                Value = 0
            };
            Controls.Add(_progress);

            _lblProgressText = new Label
            {
                Location = new Point(24, 300),
                Size = new Size(452, 20),
                Font = new Font("Microsoft JhengHei UI", 8.8f, FontStyle.Regular),
                ForeColor = TextMuted,
                UseMnemonic = false
            };
            Controls.Add(_lblProgressText);

            // 主要操作列（精簡為 3 顆清楚的按鈕）
            _btnInstall = new RoundedButton
            {
                Location = new Point(24, 332),
                Size = new Size(214, 42),
                Font = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 14, 10),
                NormalBack = AccentEmber,
                HoverBack = AccentEmberHover,
                BorderCol = AccentEmber,
                CornerRadius = 10
            };
            _btnInstall.Click += delegate
            {
                bool alreadyInstalled = CoreEngine.IsInstalled(SelectedInstall());
                RunInstall(alreadyInstalled);
            };
            Controls.Add(_btnInstall);

            _btnRepair = new RoundedButton { Visible = false };

            _btnLaunch = new RoundedButton
            {
                Location = new Point(248, 332),
                Size = new Size(124, 42),
                Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
                ForeColor = AccentEmberHover,
                NormalBack = Color.FromArgb(34, 27, 25),
                HoverBack = Color.FromArgb(46, 34, 29),
                BorderCol = Color.FromArgb(148, 82, 42),
                CornerRadius = 10
            };
            _btnLaunch.Click += delegate { LaunchDiscord(); };
            Controls.Add(_btnLaunch);

            _btnUninstall = new RoundedButton
            {
                Location = new Point(382, 332),
                Size = new Size(94, 42),
                Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 168, 178),
                NormalBack = Color.FromArgb(56, 30, 36),
                HoverBack = Color.FromArgb(74, 38, 46),
                BorderCol = Color.FromArgb(148, 68, 80),
                CornerRadius = 10
            };
            _btnUninstall.Click += delegate { RunUninstall(); };
            Controls.Add(_btnUninstall);

            // 底部提示與連結
            _lblFooterTip = new Label
            {
                Location = new Point(24, 394),
                Size = new Size(224, 20),
                Font = new Font("Microsoft JhengHei UI", 8.2f, FontStyle.Regular),
                ForeColor = TextMuted,
                AutoEllipsis = true,
                UseMnemonic = false
            };
            Controls.Add(_lblFooterTip);

            _lnkOptimize = new LinkLabel
            {
                Location = new Point(250, 394),
                Size = new Size(72, 20),
                TextAlign = ContentAlignment.MiddleRight,
                LinkColor = Color.FromArgb(132, 232, 186),
                ActiveLinkColor = AccentEmber,
                VisitedLinkColor = Color.FromArgb(132, 232, 186),
                Font = new Font("Microsoft JhengHei UI", 8.3f, FontStyle.Bold)
            };
            _lnkOptimize.LinkClicked += delegate { RunOptimizeDialog(); };
            Controls.Add(_lnkOptimize);

            _lnkDiagnose = new LinkLabel
            {
                Location = new Point(324, 394),
                Size = new Size(72, 20),
                TextAlign = ContentAlignment.MiddleRight,
                LinkColor = AccentEmberHover,
                ActiveLinkColor = AccentEmber,
                VisitedLinkColor = AccentEmberHover,
                Font = new Font("Microsoft JhengHei UI", 8.3f, FontStyle.Regular)
            };
            _lnkDiagnose.LinkClicked += delegate { RunDiagnosticsDialog(); };
            Controls.Add(_lnkDiagnose);

            _lnkOpenFolder = new LinkLabel
            {
                Location = new Point(398, 394),
                Size = new Size(78, 20),
                TextAlign = ContentAlignment.MiddleRight,
                LinkColor = AccentEmberHover,
                ActiveLinkColor = AccentEmber,
                VisitedLinkColor = AccentEmberHover,
                Font = new Font("Microsoft JhengHei UI", 8.3f, FontStyle.Regular)
            };
            _lnkOpenFolder.LinkClicked += delegate
            {
                var cur = SelectedInstall();
                if (cur != null && Directory.Exists(cur.SunbirdHome))
                {
                    try { Process.Start("explorer.exe", cur.SunbirdHome); } catch { }
                }
            };
            Controls.Add(_lnkOpenFolder);
        }

        private void BrowseDiscordFolder()
        {
            bool zh = (_lang == UiLang.ZhTW);
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = zh
                    ? "請選擇 Discord Phoenix 安裝資料夾（例如 %LOCALAPPDATA%\\Discord 或 phoenix-2.0.xxxxxx）"
                    : "Select your Discord Phoenix folder (e.g. %LOCALAPPDATA%\\Discord or phoenix-2.0.xxxxxx)";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                var custom = CoreEngine.TryCreateInstallFromFolder(dlg.SelectedPath);
                if (custom == null)
                {
                    MessageBox.Show(
                        this,
                        zh
                            ? "該資料夾中找不到 Discord Phoenix（需包含 discord_media.exe 或 phoenix-2.0.xxxxxx 子資料夾）。\n請確認你已安裝新版 Discord Phoenix（非舊版 Electron）。"
                            : "No Discord Phoenix installation found in that folder (needs discord_media.exe or a phoenix-2.0.xxxxxx subfolder).",
                        Text,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
                int idx = -1;
                for (int i = 0; i < _installs.Count; i++)
                {
                    if (string.Equals(_installs[i].AppDir, custom.AppDir, StringComparison.OrdinalIgnoreCase))
                    {
                        idx = i;
                        break;
                    }
                }
                if (idx < 0)
                {
                    _installs.Add(custom);
                    _cmbInstalls.Items.Add(custom);
                    idx = _installs.Count - 1;
                }
                _cmbInstalls.SelectedIndex = idx;
                _cmbInstalls.Visible = _installs.Count > 1;
                UpdateStatusText();
            }
        }

        private async void RunOptimizeDialog()
        {
            var cur = SelectedInstall();
            bool zh = (_lang == UiLang.ZhTW);
            if (cur == null) return;

            var ask = MessageBox.Show(
                this,
                zh
                    ? "即將為 Discord 與插件進行一鍵效能優化：\n\n• 安裝／啟用官方減負插件（阻擋遙測、減少動畫重繪、移除廣告與任務欄）\n• 安全清理過期媒體快取、舊輪替日誌與未使用的背景殘檔（絕不影響帳號與訊息）\n\n現在立即執行嗎？"
                    : "Run one-click Discord & plugin optimization?\n\n• Install/enable lightweight official plugins (no-telemetry, no-animations, no-ads)\n• Safely clean expired media cache, rotated logs, and unused wallpaper leftovers (account & messages untouched)\n\nProceed now?",
                zh ? "Ember 效能優化" : "Ember Optimize",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (ask != DialogResult.Yes) return;

            SetBusy(true);
            _progress.Value = 10;
            _lblProgressText.Text = zh ? "正在優化 Discord 與插件效能…" : "Optimizing Discord & plugins...";
            try
            {
                string summary = null;
                UiLang lang = _lang;
                await Task.Run(delegate
                {
                    summary = CoreEngine.OptimizeDiscordPerformance(cur, lang, false, delegate(int pct, string msg)
                    {
                        SafeUi(delegate
                        {
                            _progress.Value = pct;
                            _lblProgressText.Text = msg;
                        });
                    });
                });
                SetBusy(false);
                _progress.Value = 100;
                _lblProgressText.Text = zh ? "效能優化完成！重開 Discord 效果更明顯。" : "Optimization complete! Restart Discord for full effect.";
                MessageBox.Show(
                    this,
                    summary,
                    zh ? "Ember 效能優化" : "Ember Optimize",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                SetBusy(false);
                _progress.Value = 0;
                MessageBox.Show(this, CoreEngine.FormatFriendlyError(ex, _lang), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void RunDiagnosticsDialog()
        {
            var cur = SelectedInstall();
            bool zh = (_lang == UiLang.ZhTW);
            SetBusy(true);
            _lblProgressText.Text = zh ? "正在檢查系統與插件狀態…" : "Running environment diagnostics...";
            try
            {
                bool hasFixable = false;
                string report = null;
                await Task.Run(delegate
                {
                    report = CoreEngine.BuildDiagnosticsReport(cur, _lang, out hasFixable);
                });
                SetBusy(false);
                _lblProgressText.Text = zh ? "診斷完成" : "Diagnostics complete";

                if (hasFixable && cur != null)
                {
                    var ans = MessageBox.Show(
                        this,
                        report + "\n" + (zh ? "偵測到可自動修復的問題（如缺少背景相依插件或安全模式鎖定），要立即自動修復嗎？" : "Auto-fixable issues were found (e.g. missing theme plugins or Safe Mode lock). Fix them now?"),
                        zh ? "Ember 疑難排解" : "Ember Diagnostics",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);
                    if (ans == DialogResult.Yes)
                    {
                        SetBusy(true);
                        await Task.Run(delegate
                        {
                            CoreEngine.AutoFixDiagnosticsIssues(cur, _lang, delegate(int pct, string msg)
                            {
                                SafeUi(delegate
                                {
                                    _progress.Value = pct;
                                    _lblProgressText.Text = msg;
                                });
                            });
                        });
                        SetBusy(false);
                        _lblProgressText.Text = zh ? "已自動修復完成，重開 Discord 即可生效。" : "Auto-fix complete. Restart Discord.";
                        MessageBox.Show(
                            this,
                            zh ? "已完成自動修復！若 Discord 正在執行，請重開 Discord 生效。" : "Auto-fix complete! Restart Discord if it is currently open.",
                            Text,
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                }
                else
                {
                    MessageBox.Show(
                        this,
                        report,
                        zh ? "Ember 疑難排解" : "Ember Diagnostics",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                SetBusy(false);
                MessageBox.Show(this, CoreEngine.FormatFriendlyError(ex, _lang), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DiscordInstall SelectedInstall()
        {
            if (_installs.Count == 0) return null;
            if (_cmbInstalls.Visible && _cmbInstalls.SelectedIndex >= 0 && _cmbInstalls.SelectedIndex < _installs.Count)
            {
                return _installs[_cmbInstalls.SelectedIndex];
            }
            return _installs[0];
        }

        private void RefreshDetection()
        {
            var prev = SelectedInstall();
            string prevAppDir = prev != null ? prev.AppDir : null;

            _installs = CoreEngine.DetectInstalls();
            if (prev != null && !string.IsNullOrEmpty(prevAppDir))
            {
                bool exists = false;
                for (int i = 0; i < _installs.Count; i++)
                {
                    if (string.Equals(_installs[i].AppDir, prevAppDir, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists && Directory.Exists(prevAppDir))
                {
                    var rebuilt = CoreEngine.TryCreateInstallFromFolder(prevAppDir);
                    if (rebuilt != null) _installs.Add(rebuilt);
                }
            }

            _cmbInstalls.Items.Clear();
            int selectedIdx = 0;
            for (int i = 0; i < _installs.Count; i++)
            {
                _cmbInstalls.Items.Add(_installs[i]);
                if (!string.IsNullOrEmpty(prevAppDir) &&
                    string.Equals(_installs[i].AppDir, prevAppDir, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIdx = i;
                }
            }
            if (_installs.Count > 0) _cmbInstalls.SelectedIndex = selectedIdx;
            _cmbInstalls.Visible = _installs.Count > 1;
            UpdateStatusText();
        }

        internal void SetLanguageForPreview(UiLang lang)
        {
            _lang = lang;
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            bool zh = (_lang == UiLang.ZhTW);
            Text = "Ember";
            _lblTitle.Text = "Ember";
            _lblSubtitle.Text = zh
                ? "Discord Phoenix 一鍵外掛安裝器"
                : "Discord Phoenix one-click installer";
            _btnLang.Text = zh ? "切換 EN" : "切換中文";

            _chkPlugins.Text = zh
                ? "安裝內建背景與調色盤工具（/bg、/wallpaper）"
                : "Install wallpaper picker & color studio (/bg, /wallpaper)";
            _chkAutoGuard.Text = zh
                ? "保留原廠簽章與 Krisp 降噪（建議，不改寫 Discord 主程式）"
                : "Keep official Discord signature & Krisp (Recommended)";

            _btnUninstall.Text = zh ? "移除" : "Uninstall";
            _btnLaunch.Text = zh ? "開啟 Discord" : "Open Discord";
            _btnBrowseDiscord.Text = zh ? "選擇…" : "Browse...";
            _btnUploadBg.Text = zh ? "上傳圖片…" : "Upload...";
            _btnClearBg.Text = zh ? "清除" : "Clear";
            _lblBgHint.Text = zh
                ? "支援 PNG / JPG / BMP 圖片或 .theme.css 主題檔"
                : "Supports PNG / JPG / BMP images or .theme.css";
            _lnkOptimize.Text = zh ? "效能優化" : "Optimize";
            _lnkDiagnose.Text = zh ? "疑難排解" : "Diagnose";
            _lnkOpenFolder.Text = zh ? "設定資料夾" : "Folder";
            _lblFooterTip.Text = zh
                ? "裝完可在外觀主題點按鈕換圖"
                : "Customize in Themes or /bg";

            if (!_busy && _progress.Value == 0)
            {
                _lblProgressText.Text = zh ? "就緒" : "Ready";
            }

            UpdateStatusText();
        }

        private void UpdateStatusText()
        {
            bool zh = (_lang == UiLang.ZhTW);
            var cur = SelectedInstall();
            bool installed = CoreEngine.IsInstalled(cur);
            bool hasRemnant = CoreEngine.HasAnyRemnant(cur);

            // 多個安裝時縮短文字寬度，避免跟下拉選單重疊喔
            _lblDiscordFound.Width = _cmbInstalls.Visible ? 204 : 334;
            if (cur == null)
            {
                bool hasClassic = CoreEngine.HasLegacyElectronDiscord();
                _lblDiscordFound.Text = zh
                    ? (hasClassic ? "偵測到舊版 Discord（非 Phoenix）" : "找不到 Discord Phoenix")
                    : (hasClassic ? "Legacy Discord detected (not Phoenix)" : "Discord Phoenix not found");
                _lblDiscordFound.ForeColor = Color.FromArgb(255, 198, 112);
                _lblModState.Text = zh
                    ? (hasClassic ? "請更新至 Phoenix，或點右側「選擇…」" : "請先開啟一次 Phoenix，或點右側「選擇…」")
                    : "Upgrade to Phoenix or click Browse";
                _lblModState.ForeColor = TextMuted;
                if (_toolTip != null) _toolTip.SetToolTip(_lblDiscordFound, "");
            }
            else
            {
                _lblDiscordFound.Text = string.Format("✓ Discord Phoenix ({0})", string.IsNullOrEmpty(cur.Version) ? "latest" : cur.Version);
                _lblDiscordFound.ForeColor = Color.FromArgb(132, 232, 186);
                if (_toolTip != null) _toolTip.SetToolTip(_lblDiscordFound, cur.AppDir);

                if (installed)
                {
                    bool launcherOn = CoreEngine.IsLauncherModeInstalled(cur) && !PePatcher.IsPatched(cur.ExePath);
                    _lblModState.Text = launcherOn
                        ? (zh ? "已安裝（無損模式・保留原廠簽章與 Krisp 降噪）" : "Installed (non-modifying · signature & Krisp intact)")
                        : (zh ? "已安裝（相容寫入模式・點更新可升級無損 Krisp 模式）" : "Installed (direct patch · click Update for Krisp)");
                    _lblModState.ForeColor = AccentEmberHover;
                }
                else
                {
                    _lblModState.Text = zh
                        ? "尚未安裝"
                        : "Not installed";
                    _lblModState.ForeColor = TextMuted;
                }
            }

            _btnInstall.Text = installed
                ? (zh ? "更新 / 修復" : "Update / Repair")
                : (zh ? "一鍵安裝" : "Install");

            bool canAct = !_busy && cur != null;
            _btnInstall.Enabled = canAct;
            _btnRepair.Enabled = canAct;
            _btnUninstall.Enabled = !_busy && hasRemnant;
            _btnLaunch.Enabled = !_busy && cur != null;
            _btnUploadBg.Enabled = canAct;

            string activeTheme = (cur != null) ? CoreEngine.GetActiveThemeFile(cur) : null;
            bool hasPendingBg = (_pendingThemeChoice != null && _pendingThemeChoice.Kind != ThemeImportKind.None && !string.IsNullOrEmpty(_pendingThemeChoice.FilePath));
            bool hasBg = hasPendingBg || !string.IsNullOrEmpty(activeTheme);
            _btnClearBg.Visible = hasBg;
            _btnClearBg.Enabled = canAct && hasBg;
            int bgTextW = hasBg ? 260 : 320;
            _lblBgTitle.Width = bgTextW;
            _lblBgHint.Width = bgTextW;
            if (hasPendingBg)
            {
                string fn = Path.GetFileName(_pendingThemeChoice.FilePath);
                _lblBgTitle.Text = zh ? ("背景主題：待套用（" + fn + "）") : ("Background: Ready (" + fn + ")");
                _lblBgTitle.ForeColor = AccentEmberHover;
            }
            else if (!string.IsNullOrEmpty(activeTheme))
            {
                string shortName = activeTheme.EndsWith(".theme.css", StringComparison.OrdinalIgnoreCase)
                    ? activeTheme.Substring(0, activeTheme.Length - ".theme.css".Length)
                    : activeTheme;
                _lblBgTitle.Text = zh ? ("背景主題：" + shortName) : ("Background: " + shortName);
                _lblBgTitle.ForeColor = Color.FromArgb(132, 232, 186);
            }
            else
            {
                _lblBgTitle.Text = zh ? "背景主題：原版外觀（可上傳圖片）" : "Background: Default (upload image)";
                _lblBgTitle.ForeColor = TextPrimary;
            }

            _lnkOpenFolder.Visible = cur != null && Directory.Exists(cur.SunbirdHome);
            _lnkOptimize.Visible = cur != null;
            _lnkOptimize.Enabled = !_busy && cur != null;
            if (_lnkOpenFolder.Visible)
            {
                _lnkOptimize.Location = new Point(250, 394);
                _lnkDiagnose.Location = new Point(324, 394);
            }
            else
            {
                _lnkOptimize.Location = new Point(326, 394);
                _lnkDiagnose.Location = new Point(400, 394);
            }
        }

        private async void UploadBackgroundImage()
        {
            var cur = SelectedInstall();
            if (cur == null || _busy) return;
            bool zh = (_lang == UiLang.ZhTW);

            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = zh ? "選擇要上傳的背景圖片或主題檔" : "Select Background Image or Theme";
                dlg.Filter = zh
                    ? "背景圖片或主題檔 (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.theme.css)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.theme.css|背景圖片 (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|主題檔 (*.theme.css;*.css)|*.theme.css;*.css"
                    : "Images or Themes (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.theme.css)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.theme.css|Images (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Theme CSS (*.theme.css;*.css)|*.theme.css;*.css";
                dlg.CheckFileExists = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                string chosen = dlg.FileName;
                bool isCss = chosen.EndsWith(".css", StringComparison.OrdinalIgnoreCase);
                var choice = new ThemeImportChoice
                {
                    Kind = isCss ? ThemeImportKind.ThemeCssFile : ThemeImportKind.ImageFile,
                    FilePath = chosen,
                    AccentHex = "#f97316",
                    DimPercent = 48,
                    PanelPercent = 38
                };
                _chkPlugins.Checked = true;

                // 若尚未安裝 Ember，先記住這張圖片，等點「一鍵安裝」時一併套用喔
                if (!CoreEngine.IsInstalled(cur))
                {
                    _pendingThemeChoice = choice;
                    _lblProgressText.Text = zh
                        ? "已選好背景圖片，點擊「一鍵安裝」就會自動套用喔！"
                        : "Background selected! Click Install to apply it automatically.";
                    UpdateStatusText();
                    return;
                }

                // 若已安裝 Ember，立刻轉換最佳化並套用到 Discord 主題資料夾呢
                UiLang lang = _lang;
                SetBusy(true);
                _progress.Value = 25;
                _lblProgressText.Text = zh ? "正在上傳並最佳化背景圖片…" : "Uploading and optimizing background image...";
                try
                {
                    string appliedTheme = null;
                    await Task.Run(delegate
                    {
                        appliedTheme = CoreEngine.ApplyVisualStudioLive(cur, choice, lang);
                        CoreEngine.EnsurePluginsEnabled(cur, "desktop-themes", "shader-background", "ember-theme");
                        if (CoreEngine.GetMissingThemeComponents(cur).Count > 0)
                        {
                            CoreEngine.EnsureThemeSupportInstalled(cur, lang, delegate(int pct, string msg)
                            {
                                SafeUi(delegate
                                {
                                    _progress.Value = Math.Max(45, pct);
                                    _lblProgressText.Text = msg;
                                });
                            });
                        }
                    });
                    _pendingThemeChoice = null;
                    _progress.Value = 100;
                    _lblProgressText.Text = zh
                        ? "背景圖片已套用！之後也可在 Discord 內用 /bg 調整暗度與配色。"
                        : "Background applied! Fine-tune dimness & colors inside Discord via /bg.";
                    SetBusy(false);
                    MessageBox.Show(
                        this,
                        zh
                            ? "背景圖片已經上傳並套用完成！\n\n• 若 Discord 正在執行，重開 Discord（或在 使用者設定 → Ember 設定 → 外觀主題 切換開關）即可立即顯示。\n• 之後可隨時在「外觀主題」點「上傳背景」／「調色盤」，或在聊天中輸入 /bg 調整暗度、框體透明度與配色。"
                            : "Background image uploaded and applied!\n\n• If Discord is open, restart Discord (or toggle the theme in Settings -> Themes) to see it.\n• Customize dimness, opacity & colors anytime via Settings -> Themes, Plugins -> ember-theme, or /bg.",
                        Text,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    SetBusy(false);
                    _progress.Value = 0;
                    _lblProgressText.Text = zh ? "背景上傳失敗。" : "Background upload failed.";
                    MessageBox.Show(
                        this,
                        (zh ? "背景上傳失敗：\n" : "Background upload failed:\n") + CoreEngine.FormatFriendlyError(ex, _lang),
                        Text,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void ClearBackgroundImage()
        {
            var cur = SelectedInstall();
            bool zh = (_lang == UiLang.ZhTW);
            if (_pendingThemeChoice != null)
            {
                _pendingThemeChoice = null;
                _lblProgressText.Text = zh ? "已取消待套用的背景圖片。" : "Cleared pending background selection.";
                UpdateStatusText();
                return;
            }
            if (cur == null) return;
            try
            {
                CoreEngine.ClearActiveThemeLive(cur);
                _lblProgressText.Text = zh ? "已清除背景圖片，恢復 Discord 原版外觀。" : "Background cleared (restored default Discord appearance).";
                UpdateStatusText();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, CoreEngine.FormatFriendlyError(ex, _lang), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _chkPlugins.Enabled = !busy;
            _chkAutoGuard.Enabled = !busy;
            _cmbInstalls.Enabled = !busy;
            _btnBrowseDiscord.Enabled = !busy;
            _btnUploadBg.Enabled = !busy;
            _btnClearBg.Enabled = !busy;
            _lnkOptimize.Enabled = !busy && SelectedInstall() != null;
            _lnkDiagnose.Enabled = !busy;
            _btnLang.Enabled = !busy;
            UpdateStatusText();
        }

        private async void RunInstall(bool repair)
        {
            var cur = SelectedInstall();
            if (cur == null) return;
            bool zh = (_lang == UiLang.ZhTW);

            bool needCloseDiscord = CoreEngine.IsDiscordRunning(cur);
            if (needCloseDiscord)
            {
                var ans = MessageBox.Show(
                    this,
                    zh
                        ? "Discord 正在執行中，需要先關閉才能套用。\n立即關閉並繼續？"
                        : "Discord is running and must close before patching.\nClose Discord and continue?",
                    Text,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (ans != DialogResult.Yes) return;
            }

            bool wantAppearance = _chkPlugins.Checked;
            bool wantAutoGuard = _chkAutoGuard.Checked;
            var pendingTheme = _pendingThemeChoice ?? ThemeImportChoice.Empty();
            UiLang lang = _lang;

            SetBusy(true);
            _progress.Value = 2;

            try
            {
                await Task.Run(delegate
                {
                    if (needCloseDiscord || CoreEngine.IsDiscordRunning(cur))
                    {
                        SafeUi(delegate { _lblProgressText.Text = zh ? "正在關閉 Discord…" : "Closing Discord..."; });
                        CoreEngine.CloseDiscordProcesses(cur);
                    }
                    CoreEngine.Install(cur, pendingTheme, wantAppearance, repair, lang,
                        delegate(int pct, string msg)
                        {
                            SafeUi(delegate
                            {
                                _progress.Value = pct;
                                _lblProgressText.Text = msg;
                            });
                        },
                        wantAutoGuard);
                });

                _pendingThemeChoice = null;
                RefreshDetection();
                SetBusy(false);

                if (CoreEngine.HasLegacyPhxCordCert())
                {
                    var cleanCert = MessageBox.Show(
                        this,
                        zh
                            ? "偵測到舊版測試憑證，要順便移除嗎？"
                            : "Remove legacy local root certificate from older test?",
                        Text,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);
                    if (cleanCert == DialogResult.Yes)
                    {
                        CoreEngine.RemoveLegacyPhxCordCerts();
                    }
                }

                bool hasPalette = wantAppearance || !string.IsNullOrEmpty(CoreEngine.GetActiveThemeFile(cur));
                string modeNoteZh = wantAutoGuard
                    ? "已啟用無損模式：Discord 主程式保持官方原版簽章，Krisp AI 降噪完整可用；之後照常從桌面、開始功能表或工作列開啟 Discord 即可。\n\n"
                    : "已安裝完成（相容直接寫入模式）；之後直接開啟 Discord 即可。\n\n";
                string modeNoteEn = wantAutoGuard
                    ? "Non-modifying mode enabled: Discord.exe keeps its official signature and Krisp AI noise suppression. Launch Discord normally from your shortcut or taskbar.\n\n"
                    : "Installation complete (direct patch mode). Launch Discord normally.\n\n";
                string doneMsg = zh
                    ? modeNoteZh +
                      (hasPalette
                          ? "• 使用者設定 → Ember 設定 → 外觀主題（點「上傳背景」或「調色盤」），或輸入 /bg、/wallpaper：直接在 Discord 內換背景圖、開 2D 全彩調色盤與調整框體透明度（首次請點一次 Allow Native Code）。\n"
                          : "") +
                      "• 使用者設定 → Ember 設定：自由管理或安裝插件。"
                    : modeNoteEn +
                      (hasPalette
                          ? "• Use /bg, /wallpaper, or Plugins -> ember-theme to pick background images, open the 2D color picker & adjust UI box opacity inside Discord (click Allow Native Code once).\n"
                          : "") +
                      "• User Settings -> Ember Settings: manage or install plugins.";
                MessageBox.Show(this, doneMsg, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                SetBusy(false);
                _progress.Value = 0;
                _lblProgressText.Text = zh ? "安裝失敗。" : "Installation failed.";
                MessageBox.Show(
                    this,
                    (zh ? "安裝失敗：\n" : "Install failed:\n") + CoreEngine.FormatFriendlyError(ex, _lang),
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private async void RunUninstall()
        {
            var cur = SelectedInstall();
            bool zh = (_lang == UiLang.ZhTW);

            var confirm = MessageBox.Show(
                this,
                zh
                    ? "確定要移除 Ember 並還原原始 Discord 主程式？（不影響帳號登入）"
                    : "Uninstall Ember and restore original Discord? (Login data stays untouched.)",
                Text,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            UiLang lang = _lang;
            SetBusy(true);
            _progress.Value = 8;

            try
            {
                await Task.Run(delegate
                {
                    if (cur != null && CoreEngine.IsDiscordRunning(cur))
                    {
                        SafeUi(delegate { _lblProgressText.Text = zh ? "正在關閉 Discord…" : "Closing Discord..."; });
                        CoreEngine.CloseDiscordProcesses(cur);
                    }
                    CoreEngine.Uninstall(cur, lang, delegate(int pct, string msg)
                    {
                        SafeUi(delegate
                        {
                            _progress.Value = pct;
                            _lblProgressText.Text = msg;
                        });
                    });
                });

                _pendingThemeChoice = null;
                RefreshDetection();
                SetBusy(false);
                MessageBox.Show(
                    this,
                    zh ? "已完整還原為官方原版 Discord！" : "Uninstalled and restored original Discord!",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                SetBusy(false);
                _progress.Value = 0;
                _lblProgressText.Text = zh ? "移除失敗。" : "Uninstall failed.";
                MessageBox.Show(
                    this,
                    (zh ? "移除失敗：\n" : "Uninstall failed:\n") + CoreEngine.FormatFriendlyError(ex, _lang),
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LaunchDiscord()
        {
            var cur = SelectedInstall();
            if (cur == null) return;
            bool zh = (_lang == UiLang.ZhTW);
            if (CoreEngine.IsDiscordRunning(cur))
            {
                var ans = MessageBox.Show(
                    this,
                    zh
                        ? "Discord 正在執行，立即重新啟動？"
                        : "Discord is running. Restart now?",
                    Text,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (ans != DialogResult.Yes) return;
                CoreEngine.CloseDiscordProcesses(cur);
            }
            try
            {
                CoreEngine.LaunchDiscord(cur);
                _lblProgressText.Text = zh
                    ? "已開啟 Discord。"
                    : "Discord launched.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, CoreEngine.FormatFriendlyError(ex, _lang), Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
