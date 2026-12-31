// VpnWifiShare Setup — single-file installer/uninstaller for VpnWifiShare.
// MIT License; derived installer UI code is original to this project.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VpnWifiShareInstaller
{
    internal sealed class SetupException : Exception
    {
        public readonly string MessageKey;
        public SetupException(string key, string detail = null) : base(detail ?? Loc.T(key)) { MessageKey = key; }
    }

    internal sealed class Options
    {
        public bool Silent, Uninstall, NoIcons, NoStart, Purge, Help, FromTemp, PerUser, RenderDone;
        public string Dir, Render, RenderLang;
        public int RenderW, RenderH;

        public static Options Parse(string[] args)
        {
            Options o = new Options();
            foreach (string raw in args)
            {
                string a = raw ?? "";
                if (a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("-S", StringComparison.OrdinalIgnoreCase) || a.Equals("/SILENT", StringComparison.OrdinalIgnoreCase)) o.Silent = true;
                else if (a.Equals("/U", StringComparison.OrdinalIgnoreCase) || a.Equals("-U", StringComparison.OrdinalIgnoreCase) || a.Equals("/UNINSTALL", StringComparison.OrdinalIgnoreCase)) o.Uninstall = true;
                else if (a.Equals("/NOICONS", StringComparison.OrdinalIgnoreCase)) o.NoIcons = true;
                else if (a.Equals("/NOSTART", StringComparison.OrdinalIgnoreCase)) o.NoStart = true;
                else if (a.Equals("/PURGE", StringComparison.OrdinalIgnoreCase)) o.Purge = true;
                else if (a.Equals("/PERUSER", StringComparison.OrdinalIgnoreCase)) o.PerUser = true;
                else if (a.Equals("/HELP", StringComparison.OrdinalIgnoreCase) || a.Equals("-H", StringComparison.OrdinalIgnoreCase)) o.Help = true;
                else if (a.Equals("/_FROMTEMP", StringComparison.OrdinalIgnoreCase)) o.FromTemp = true;
                else if (a.StartsWith("/D=", StringComparison.OrdinalIgnoreCase)) o.Dir = a.Substring(3).Trim().Trim('"');
                else if (a.StartsWith("/RENDER=", StringComparison.OrdinalIgnoreCase)) o.Render = a.Substring(8).Trim().Trim('"');
                else if (a.Equals("/RENDERDONE", StringComparison.OrdinalIgnoreCase)) o.RenderDone = true;
                else if (a.StartsWith("/LANG=", StringComparison.OrdinalIgnoreCase)) o.RenderLang = a.Substring(6).Trim().ToLowerInvariant();
                else if (a.StartsWith("/W=", StringComparison.OrdinalIgnoreCase)) int.TryParse(a.Substring(3), out o.RenderW);
                else if (a.StartsWith("/H=", StringComparison.OrdinalIgnoreCase)) int.TryParse(a.Substring(3), out o.RenderH);
            }
            return o;
        }

        public string Serialize()
        {
            List<string> parts = new List<string>();
            if (Silent) parts.Add("/S");
            if (Uninstall) parts.Add("/U");
            if (NoIcons) parts.Add("/NOICONS");
            if (NoStart) parts.Add("/NOSTART");
            if (Purge) parts.Add("/PURGE");
            if (PerUser) parts.Add("/PERUSER");
            if (!string.IsNullOrEmpty(Dir)) parts.Add("/D=\"" + Dir + "\"");
            return string.Join(" ", parts.ToArray());
        }
    }

    internal sealed class InstalledInfo
    {
        public string Dir, Version, UninstallString;
        public bool Machine;
    }

    internal static class Engine
    {
        public const string AppName = "VpnWifiShare";
        public const string AppExe = "VpnWifiShare.exe";
        public const string StateFile = "install-state.ini";
        public const string UninstallerExe = "Uninstall.exe";
        const string UninstallSubKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VpnWifiShare";
        // Legacy 1.1.x identity: recognized for in-place upgrade and removed on uninstall.
        const string LegacyAppName = "TailsShare";
        const string LegacyAppExe = "TailsShare.exe";
        const string LegacyUninstallSubKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\TailsShare";

        public static bool IsAdmin()
        {
            WindowsIdentity id = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }

        public static bool MachineScope(Options o)
        {
            return !o.PerUser && IsAdmin();
        }

        public static string DefaultDir(bool machine)
        {
            if (machine) return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), AppName);
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName);
        }

        public static string NormalizeDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) throw new SetupException("err_dir");
            string full = Path.GetFullPath(dir.Trim().Trim('"'));
            string root = Path.GetPathRoot(full);
            if (string.Equals(full.TrimEnd('\\', '/'), root.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
                throw new SetupException("err_dir");
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\');
            if (full.StartsWith(win + "\\", StringComparison.OrdinalIgnoreCase)) throw new SetupException("err_dir");
            return full.TrimEnd('\\');
        }

        static RegistryKey KeyRoot(bool machine)
        {
            return RegistryKey.OpenBaseKey(machine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Default);
        }

        public static int CompareVersions(string a, string b)
        {
            int[] x = ParseVersion(a), y = ParseVersion(b);
            for (int i = 0; i < 3; i++)
                if (x[i] != y[i]) return x[i] < y[i] ? -1 : 1;
            return 0;
        }

        static int[] ParseVersion(string v)
        {
            int[] r = new int[3];
            if (string.IsNullOrEmpty(v)) return r;
            string[] p = v.Split('.');
            for (int i = 0; i < 3 && i < p.Length; i++)
            {
                int n;
                if (int.TryParse(p[i], out n)) r[i] = n;
            }
            return r;
        }

        public static bool[] ReadInstalledOptions(string dir)
        {
            bool[] result = new bool[] { true, true };
            if (string.IsNullOrEmpty(dir)) return result;
            string state = Path.Combine(dir, StateFile);
            if (!File.Exists(state)) return result;
            if (ReadState(state, "Desktop") == "0") result[0] = false;
            if (ReadState(state, "StartMenu") == "0") result[1] = false;
            return result;
        }

        static InstalledInfo FindBySubKey(bool machine, string subKey, string exeName)
        {
            using (RegistryKey root = KeyRoot(machine))
            using (RegistryKey k = root.OpenSubKey(subKey))
            {
                if (k == null) return null;
                string dir = k.GetValue("InstallLocation") as string;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
                if (!File.Exists(Path.Combine(dir, exeName))) return null;
                return new InstalledInfo
                {
                    Dir = dir,
                    Version = k.GetValue("DisplayVersion") as string ?? "",
                    UninstallString = k.GetValue("UninstallString") as string ?? "",
                    Machine = machine
                };
            }
        }

        public static InstalledInfo FindInstalled()
        {
            InstalledInfo best = null;
            foreach (bool machine in new[] { true, false })
            {
                foreach (string[] pair in new[] {
                    new[] { UninstallSubKey, AppExe },
                    new[] { LegacyUninstallSubKey, LegacyAppExe } })
                {
                    InstalledInfo candidate = FindBySubKey(machine, pair[0], pair[1]);
                    if (candidate == null) continue;
                    if (best == null || CompareVersions(candidate.Version, best.Version) >= 0) best = candidate;
                }
            }
            if (best != null) return best;
            // Fall back to a state file next to the running uninstaller.
            string state = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, StateFile);
            if (File.Exists(state))
            {
                string dir = ReadState(state, "InstallDir");
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    return new InstalledInfo { Dir = dir, Version = ReadState(state, "Version"), Machine = ReadState(state, "Scope") == "Machine" };
            }
            return null;
        }

        static string ReadState(string path, string key)
        {
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                int eq = line.IndexOf('=');
                if (eq > 0 && line.Substring(0, eq).Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                    return line.Substring(eq + 1).Trim();
            }
            return null;
        }

        static void WriteState(string path, string dir, bool machine, bool desktop, bool startMenu)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[" + AppName + "]");
            sb.AppendLine("Version=" + BuildInfo.Version);
            sb.AppendLine("InstallDir=" + dir);
            sb.AppendLine("Scope=" + (machine ? "Machine" : "User"));
            sb.AppendLine("Desktop=" + (desktop ? "1" : "0"));
            sb.AppendLine("StartMenu=" + (startMenu ? "1" : "0"));
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        public static byte[] Resource(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new SetupException("err_hash", "Missing embedded resource: " + name);
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        public static Image Logo()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.png"))
                {
                    if (s == null) return null;
                    return Image.FromStream(s);
                }
            }
            catch { return null; }
        }

        static string Sha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        public static bool StopRunningApp(bool stopSharing = true)
        {
            var list = new List<Process>();
            list.AddRange(Process.GetProcessesByName(AppName));
            list.AddRange(Process.GetProcessesByName(LegacyAppName));
            Process[] procs = list.ToArray();
            if (procs.Length == 0) return true;
            if (stopSharing)
            {
                // Ask the app to turn off the hotspot and ICS first, so an update never leaves
                // an unencrypted hotspot active while files are being replaced.
                foreach (Process p in procs)
                {
                    try
                    {
                        string exe = p.MainModule.FileName;
                        if (!File.Exists(exe)) continue;
                        Process stop = Process.Start(new ProcessStartInfo(exe, "--stop")
                        {
                            UseShellExecute = true,
                            Verb = "runas",
                            WindowStyle = ProcessWindowStyle.Hidden
                        });
                        if (stop != null) stop.WaitForExit(20000);
                    }
                    catch { }
                }
            }
            bool ok = true;
            foreach (Process p in procs)
            {
                try
                {
                    bool closed = p.CloseMainWindow();
                    if (!closed || !p.WaitForExit(3000)) p.Kill();
                    p.WaitForExit(3000);
                }
                catch { ok = false; }
            }
            return ok;
        }

        public static void Install(string dir, bool machine, bool desktop, bool startMenu,
                                   bool launch, Action<string> progress, out string warnings)
        {
            warnings = "";
            dir = NormalizeDir(dir);
            // Upgrade from a 1.1.x install: move to the new directory name.
            if (string.Equals(Path.GetFileName(dir), LegacyAppName, StringComparison.OrdinalIgnoreCase))
                dir = NormalizeDir(Path.Combine(Path.GetDirectoryName(dir), AppName));
            bool update = File.Exists(Path.Combine(dir, AppExe));
            string prevVersion = "";
            string prevState = Path.Combine(dir, StateFile);
            if (File.Exists(prevState)) prevVersion = ReadState(prevState, "Version") ?? "";
            if (Process.GetProcessesByName(AppName).Length > 0) progress(Loc.T("state_stop_sharing"));
            progress(Loc.T("state_stopping"));
            if (!StopRunningApp(true)) throw new SetupException("err_running");

            progress(Loc.T("state_extract"));
            Directory.CreateDirectory(dir);

            byte[] appBytes = Resource(AppExe);
            byte[] licBytes = Resource("LICENSE");
            byte[] noticeBytes = Resource("NOTICE.md");

            progress(Loc.T("state_verify"));
            if (!Sha256(appBytes).Equals(BuildInfo.AppSha256, StringComparison.OrdinalIgnoreCase))
                throw new SetupException("err_hash");

            var targetBytes = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            targetBytes[Path.Combine(dir, AppExe)] = appBytes;
            targetBytes[Path.Combine(dir, "LICENSE")] = licBytes;
            targetBytes[Path.Combine(dir, "NOTICE.md")] = noticeBytes;

            string self = Assembly.GetExecutingAssembly().Location;
            string uninstaller = Path.Combine(dir, UninstallerExe);
            if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(uninstaller), StringComparison.OrdinalIgnoreCase))
                targetBytes[uninstaller] = File.ReadAllBytes(self);

            var backup = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            var created = new List<string>();
            try
            {
                foreach (var kv in targetBytes)
                {
                    if (File.Exists(kv.Key)) backup[kv.Key] = File.ReadAllBytes(kv.Key);
                    else created.Add(kv.Key);
                    File.WriteAllBytes(kv.Key, kv.Value);
                }
                if (!Sha256(File.ReadAllBytes(Path.Combine(dir, AppExe))).Equals(BuildInfo.AppSha256, StringComparison.OrdinalIgnoreCase))
                    throw new SetupException("err_hash");
                WriteState(Path.Combine(dir, StateFile), dir, machine, desktop, startMenu);

                progress(Loc.T("state_shortcuts"));
                List<string> warn = new List<string>();
                if (startMenu)
                {
                    string sm = StartMenuDir(machine);
                    try
                    {
                        CreateShortcut(Path.Combine(sm, AppName + ".lnk"), Path.Combine(dir, AppExe), "", dir, Path.Combine(dir, AppExe));
                        CreateShortcut(Path.Combine(sm, (Loc.Lang == "zh" ? "卸载 " : "Uninstall ") + AppName + ".lnk"),
                            uninstaller, "/U", dir, uninstaller);
                    }
                    catch (Exception ex) { warn.Add("Start Menu: " + ex.Message); }
                }
                if (desktop)
                {
                    try { CreateShortcut(Path.Combine(DesktopDir(), AppName + ".lnk"), Path.Combine(dir, AppExe), "", dir, Path.Combine(dir, AppExe)); }
                    catch (Exception ex) { warn.Add("Desktop: " + ex.Message); }
                }
                warnings = string.Join("; ", warn.ToArray());
                if (warn.Count > 0) WriteSetupLog("[WARN] Shortcut creation failed: " + warnings);

                progress(Loc.T("state_registry"));
                WriteRegistry(machine, dir, uninstaller, Path.Combine(dir, AppExe));
                CleanupLegacyInstallation();
            }
            catch
            {
                foreach (string p in created) { try { File.Delete(p); } catch { } }
                foreach (var kv in backup) { try { File.WriteAllBytes(kv.Key, kv.Value); } catch { } }
                throw;
            }

            progress(Loc.T("state_finish"));
            RefreshShellIcons();
            WriteSetupLog((update ? "[UPDATE] " : "[INSTALL] ") + prevVersion + " -> " + BuildInfo.Version + " at " + dir);
            if (launch)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(Path.Combine(dir, AppExe)) { WorkingDirectory = dir, UseShellExecute = true });
                }
                catch { }
            }
        }

        // Ask Explorer to drop cached icons for the updated exe / shortcuts.
        [DllImport("shell32.dll")]
        static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        static void RefreshShellIcons()
        {
            try { SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero); } // SHCNE_ASSOCCHANGED
            catch { }
        }

        static void WriteRegistry(bool machine, string dir, string uninstaller, string appExe)
        {
            // Remove stale entries from the opposite scope and the legacy 1.1.x name.
            foreach (bool m in new[] { true, false })
            {
                using (RegistryKey root = KeyRoot(m))
                {
                    try { root.DeleteSubKeyTree(UninstallSubKey, false); } catch { }
                    try { root.DeleteSubKeyTree(LegacyUninstallSubKey, false); } catch { }
                }
            }

            using (RegistryKey root = KeyRoot(machine))
            using (RegistryKey k = root.CreateSubKey(UninstallSubKey, true))
            {
                k.SetValue("DisplayName", AppName);
                k.SetValue("DisplayVersion", BuildInfo.Version);
                k.SetValue("Publisher", "VpnWifiShare");
                k.SetValue("InstallLocation", dir);
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("UninstallString", "\"" + uninstaller + "\" /U");
                k.SetValue("QuietUninstallString", "\"" + uninstaller + "\" /U /S");
                k.SetValue("DisplayIcon", appExe);
                k.SetValue("EstimatedSize", (int)(new FileInfo(appExe).Length / 1024 + 20), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 0, RegistryValueKind.DWord);
                k.SetValue("Comments", "MIT License; attribution preserved in LICENSE");
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHGetFolderPath(IntPtr hwndOwner, int nFolder, IntPtr hToken, uint dwFlags, StringBuilder pszPath);

        static string DesktopDir()
        {
            StringBuilder sb = new StringBuilder(260);
            if (SHGetFolderPath(IntPtr.Zero, 0, IntPtr.Zero, 0, sb) == 0 && sb.Length > 0) return sb.ToString();
            return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        }

        static string StartMenuDir(bool machine)
        {
            string baseDir = machine
                ? Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
                : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(baseDir, "Microsoft", "Windows", "Start Menu", "Programs", AppName);
        }

        public static void RemoveShortcuts(string dir, bool machine)
        {
            string[] paths = new string[]
            {
                Path.Combine(DesktopDir(), AppName + ".lnk"),
                Path.Combine(StartMenuDir(true), AppName + ".lnk"),
                Path.Combine(StartMenuDir(false), AppName + ".lnk"),
                Path.Combine(StartMenuDir(true), "Uninstall " + AppName + ".lnk"),
                Path.Combine(StartMenuDir(true), "卸载 " + AppName + ".lnk"),
                Path.Combine(StartMenuDir(false), "Uninstall " + AppName + ".lnk"),
                Path.Combine(StartMenuDir(false), "卸载 " + AppName + ".lnk")
            };
            foreach (string p in paths) { try { File.Delete(p); } catch { } }
            foreach (bool m in new[] { true, false })
            {
                string sm = StartMenuDir(m);
                try { if (Directory.Exists(sm) && Directory.GetFileSystemEntries(sm).Length == 0) Directory.Delete(sm); } catch { }
            }
            RemoveLegacyShortcuts();
        }

        static void RemoveLegacyShortcuts()
        {
            string desktop = DesktopDir();
            string[] dirs = new string[]
            {
                desktop,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "Microsoft", "Windows", "Start Menu", "Programs", LegacyAppName),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Microsoft", "Windows", "Start Menu", "Programs", LegacyAppName)
            };
            foreach (string d in dirs)
            {
                try
                {
                    if (!Directory.Exists(d)) continue;
                    foreach (string f in Directory.GetFiles(d, "*" + LegacyAppName + "*.lnk"))
                        try { File.Delete(f); } catch { }
                    if (!string.Equals(d, desktop, StringComparison.OrdinalIgnoreCase)
                        && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d);
                }
                catch { }
            }
        }

        // Remove the legacy 1.1.x installation leftovers after a successful rename-upgrade.
        static void CleanupLegacyInstallation()
        {
            foreach (bool m in new[] { true, false })
            {
                using (RegistryKey root = KeyRoot(m))
                    try { root.DeleteSubKeyTree(LegacyUninstallSubKey, false); } catch { }
                string legacyDir = Path.Combine(m
                    ? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
                    LegacyAppName);
                foreach (string name in new[] { LegacyAppExe, "LICENSE", "NOTICE.md", StateFile, UninstallerExe })
                    try { File.Delete(Path.Combine(legacyDir, name)); } catch { }
                try
                {
                    if (Directory.Exists(legacyDir) && Directory.GetFileSystemEntries(legacyDir).Length == 0)
                        Directory.Delete(legacyDir);
                }
                catch { }
            }
            RemoveLegacyShortcuts();
        }

        // Returns true if execution was handed off to a temporary copy (caller should exit).
        public static bool Uninstall(InstalledInfo info, Options o, Action<string> progress)
        {
            string dir = NormalizeDir(info != null && !string.IsNullOrEmpty(info.Dir) ? info.Dir : DefaultDir(MachineScope(o)));
            string self = Assembly.GetExecutingAssembly().Location;
            if (!o.FromTemp && string.Equals(Path.GetDirectoryName(Path.GetFullPath(self)), dir, StringComparison.OrdinalIgnoreCase))
            {
                string temp = Path.Combine(Path.GetTempPath(), "VpnWifiShare-Uninstall-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
                File.Copy(self, temp, true);
                Options child = new Options
                {
                    Silent = o.Silent, Uninstall = true, Purge = o.Purge,
                    PerUser = o.PerUser, Dir = dir, FromTemp = true
                };
                Process.Start(new ProcessStartInfo(temp, child.Serialize() + " /_FROMTEMP") { UseShellExecute = false });
                return true;
            }

            progress(Loc.T("state_stopping"));
            StopRunningApp();
            progress(Loc.T("state_uninstall"));
            RemoveShortcuts(dir, info != null && info.Machine);

            foreach (bool m in new[] { true, false })
            {
                using (RegistryKey root = KeyRoot(m))
                {
                    try { root.DeleteSubKeyTree(UninstallSubKey, false); } catch { }
                    try { root.DeleteSubKeyTree(LegacyUninstallSubKey, false); } catch { }
                }
            }

            foreach (string name in new[] { AppExe, "LICENSE", "NOTICE.md", StateFile, UninstallerExe })
            {
                try { File.Delete(Path.Combine(dir, name)); } catch { }
            }
            try
            {
                if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
            }
            catch { }
            CleanupLegacyInstallation();

            if (o.Purge)
            {
                try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\ShareVPN", false); } catch { }
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                try { Directory.Delete(Path.Combine(local, AppName), true); } catch { }
                try { Directory.Delete(Path.Combine(local, LegacyAppName), true); } catch { }
            }

            if (o.FromTemp) ScheduleSelfDelete(self);
            return false;
        }

        public static void WriteSetupLog(string line)
        {
            try
            {
                string log = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName, "Setup.log");
                Directory.CreateDirectory(Path.GetDirectoryName(log));
                File.AppendAllText(log, DateTime.Now.ToString("s") + " " + line + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }

        static void ScheduleSelfDelete(string path)
        {
            try
            {
                string cmd = "/c ping -n 3 127.0.0.1 >nul & del /f /q \"" + path + "\"";
                Process.Start(new ProcessStartInfo("cmd.exe", cmd)
                {
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
            catch { }
        }

        static void CreateShortcut(string lnkPath, string target, string args, string workDir, string iconPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(lnkPath));
            try
            {
                IShellLinkW link = (IShellLinkW)new ShellLink();
                link.SetPath(target);
                link.SetArguments(args);
                link.SetWorkingDirectory(workDir);
                link.SetIconLocation(iconPath, 0);
                ((IPersistFile)link).Save(lnkPath, true);
            }
            catch
            {
                // Some non-interactive sessions deny IShellLink::Save; write the MS-SHLLINK
                // binary directly so shortcuts are still created reliably.
                WriteLnkBinary(lnkPath, target, args, workDir, iconPath);
            }
        }

        static void WriteLnkString(BinaryWriter w, string s)
        {
            if (s == null) s = "";
            w.Write((ushort)s.Length);
            w.Write(Encoding.Unicode.GetBytes(s));
        }

        static void WriteLnkBinary(string lnkPath, string target, string args, string workDir, string iconPath)
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter w = new BinaryWriter(ms, Encoding.Unicode))
            {
                w.Write((uint)0x4C); // HeaderSize
                w.Write(new byte[] { 0x01, 0x14, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0xC0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x46 }); // CLSID
                const uint flags = 0x08 | 0x10 | 0x20 | 0x40 | 0x80; // HasRelativePath | WorkingDir | Arguments | IconLocation | IsUnicode
                w.Write(flags);
                w.Write((uint)0); // FileAttributes
                w.Write((ulong)0); w.Write((ulong)0); w.Write((ulong)0); // Creation / Access / Write time
                w.Write((uint)0); // FileSize
                w.Write((uint)0); // IconIndex
                w.Write((uint)1); // ShowCommand = SW_SHOWNORMAL
                w.Write((ushort)0); // HotKey
                w.Write((ushort)0); w.Write((uint)0); w.Write((uint)0); // Reserved
                WriteLnkString(w, target);     // RelativePath (full path to the executable)
                WriteLnkString(w, workDir);    // WorkingDir
                WriteLnkString(w, args ?? ""); // CommandLineArguments
                WriteLnkString(w, iconPath);   // IconLocation
                w.Write((uint)0);              // TerminalBlock
                File.WriteAllBytes(lnkPath, ms.ToArray());
            }
        }

        public static bool TryElevate(Options o)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, o.Serialize());
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                Process.Start(psi);
                return true;
            }
            catch { return false; }
        }
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    internal class ShellLink { }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, out IntPtr pfd, uint fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Loc.Detect();
            Options o = Options.Parse(args);

            if (o.Help)
            {
                MessageBox.Show(Loc.T("silent_usage"), Loc.T("title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }

            if (!string.IsNullOrEmpty(o.Render))
            {
                if (o.RenderLang == "zh" || o.RenderLang == "en") Loc.Lang = o.RenderLang;
                using (SetupForm f = new SetupForm(o))
                {
                    if (o.RenderW > 0 && o.RenderH > 0) f.ClientSize = new Size(o.RenderW, o.RenderH);
                    f.Show();
                    if (o.RenderDone) f.PreviewDone();
                    Application.DoEvents();
                    f.RenderTo(o.Render);
                }
                return 0;
            }

            if (o.Silent)
            {
                try
                {
                    // Silent upgrade of an existing machine-scope install also needs elevation.
                    // Re-launch once via UAC so /S works from a non-elevated shell.
                    InstalledInfo silentPre = Engine.FindInstalled();
                    if (!Engine.IsAdmin() && silentPre != null && silentPre.Machine && Engine.TryElevate(o))
                        return 0;

                    if (o.Uninstall)
                    {
                        InstalledInfo info = Engine.FindInstalled();
                        if (info == null && !string.IsNullOrEmpty(o.Dir))
                            info = new InstalledInfo { Dir = o.Dir, Machine = Engine.MachineScope(o) };
                        if (info == null) return 0;
                        Engine.Uninstall(info, o, delegate { });
                    }
                    else
                    {
                        InstalledInfo installed = Engine.FindInstalled();
                        bool machine = string.IsNullOrEmpty(o.Dir) && installed != null
                            ? installed.Machine : Engine.MachineScope(o);
                        if (string.IsNullOrEmpty(o.Dir) && installed != null && installed.Machine && !Engine.IsAdmin())
                            throw new SetupException("err_scope");
                        string dir = Engine.NormalizeDir(string.IsNullOrEmpty(o.Dir)
                            ? (installed != null && !string.IsNullOrEmpty(installed.Dir) ? installed.Dir : Engine.DefaultDir(machine))
                            : o.Dir);
                        bool[] saved = installed != null && string.IsNullOrEmpty(o.Dir)
                            ? Engine.ReadInstalledOptions(dir) : new bool[] { true, true };
                        string warnings;
                        Engine.Install(dir, machine, !o.NoIcons && saved[0], !o.NoIcons && saved[1], false, delegate { }, out warnings);
                    }
                    return 0;
                }
                catch (Exception ex)
                {
                    Engine.WriteSetupLog("[ERROR] " + ex);
                    return 1;
                }
            }

            InstalledInfo preInstalled = Engine.FindInstalled();
            if (!Engine.IsAdmin() && preInstalled != null && preInstalled.Machine)
            {
                if (MessageBox.Show(Loc.T("err_scope"), Loc.T("title"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return 0;
                if (Engine.TryElevate(o)) return 0;
                MessageBox.Show(Loc.T("err_scope"), Loc.T("title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
            if (!Engine.IsAdmin() && !o.PerUser)
            {
                DialogResult r = MessageBox.Show(Loc.T("elevate"), Loc.T("title"), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Yes)
                {
                    if (Engine.TryElevate(o)) return 0;
                }
                else if (r == DialogResult.Cancel) return 0;
                else o.PerUser = true;
            }

            Application.Run(new SetupForm(o));
            return 0;
        }
    }
}
