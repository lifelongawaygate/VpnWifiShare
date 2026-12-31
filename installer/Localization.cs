using System.Collections.Generic;
using System.Globalization;

namespace VpnWifiShareInstaller
{
    internal static class Loc
    {
        public static string Lang = "en";

        static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "title", "VpnWifiShare Setup" },
            { "subtitle", "Share your VPN connection over a Wi-Fi hotspot" },
            { "welcome_head", "Welcome" },
            { "welcome_desc", "This installer installs VpnWifiShare {0} on your computer. VpnWifiShare shares a VPN (such as Mihomo / NymVPN / ProtonVPN) with devices connected to a Windows mobile hotspot, with a built-in kill switch and diagnostic log." },
            { "license_head", "License & attribution (MIT)" },
            { "license_desc", "VpnWifiShare is distributed under the MIT License. Original copyright and license text are preserved in the bundled LICENSE file. No third-party icons, installers or assets are bundled. No VPN, proxy or DNS settings are modified; no telemetry, no account, no data collection. Logs stay on this PC." },
            { "path_head", "Installation location" },
            { "path_desc", "Choose where VpnWifiShare will be installed. Administrator rights are used for Program Files and machine-wide shortcuts." },
            { "browse", "Browse..." },
            { "opt_desktop", "Create a desktop shortcut" },
            { "opt_startmenu", "Create a Start Menu shortcut" },
            { "opt_launch", "Launch VpnWifiShare after installation" },
            { "opt_purge", "Also delete settings and log files on uninstall" },
            { "install", "Install" },
            { "repair", "Reinstall / Repair" },
            { "update", "Update" },
            { "uninstall", "Uninstall" },
            { "close", "Close" },
            { "launch", "Launch VpnWifiShare" },
            { "back", "Back" },
            { "cancel", "Cancel" },
            { "already", "VpnWifiShare {0} is already installed at:\n{1}\nYou can reinstall (repair files and shortcuts) or uninstall." },
            { "already_update", "VpnWifiShare {0} is installed at:\n{1}\n\nUpdate available: {0} → {2}\nYour settings, hotspot password and logs will be preserved." },
            { "already_downgrade", "VpnWifiShare {0} is installed at:\n{1}\n\nThis package is older ({2}). Continuing will downgrade the installed version." },
            { "done_update", "Updated from {0} to {1} at:\n{2}\n\nSettings, hotspot password and logs were preserved." },
            { "state_stop_sharing", "Stopping active VPN sharing safely..." },
            { "err_scope", "A machine-wide installation was found. Administrator rights are required to update it; please allow the UAC prompt." },
            { "confirm_uninstall", "Uninstall VpnWifiShare from\n{0}?\n\nSettings and logs are kept by default so you can review past errors." },
            { "progress_head", "Please wait" },
            { "done_head", "Installation complete" },
            { "done_update_head", "Update complete" },
            { "done_desc", "VpnWifiShare {0} is installed at:\n{1}\n\nRun it as administrator, choose a VPN route and click Apply." },
            { "uninstall_done_head", "Uninstall complete" },
            { "uninstall_done_desc", "VpnWifiShare has been removed from this computer." },
            { "done_note", "No telemetry · Local log only · No VPN, proxy or DNS settings modified" },
            { "error_head", "Setup failed" },
            { "state_init", "Preparing..." },
            { "state_extract", "Extracting files..." },
            { "state_verify", "Verifying integrity (SHA-256)..." },
            { "state_shortcuts", "Creating shortcuts..." },
            { "state_registry", "Registering uninstall information..." },
            { "state_finish", "Finishing..." },
            { "state_uninstall", "Removing files, shortcuts and registry entries..." },
            { "state_stopping", "Stopping running VpnWifiShare process..." },
            { "err_hash", "Integrity check failed: the embedded VpnWifiShare.exe does not match the expected SHA-256." },
            { "err_running", "Could not stop the running VpnWifiShare process. Close it and try again." },
            { "err_dir", "Invalid installation directory. Choose a normal folder, not a drive root or Windows system folder." },
            { "footer", "MIT License · VpnWifiShare · No bundled third-party software" },
            { "silent_usage", "VpnWifiShare Setup /S [/D=<path>] [/NOICONS] [/NOSTART] [/U] [/PURGE] [/HELP]" },
            { "silent_ok", "VpnWifiShare installed to: " },
            { "silent_uninstall_ok", "VpnWifiShare uninstalled." },
            { "silent_fail", "VpnWifiShare setup failed: " },
            { "elevate", "Administrator rights are needed to install into Program Files and create machine-wide shortcuts.\n\nYes = request administrator rights (UAC)\nNo = install for your user account only\nCancel = exit" },
            { "warn_shortcuts", "Some shortcuts could not be created (security policy). You can still run VpnWifiShare.exe directly from the installation folder." }
        };

        static readonly Dictionary<string, string> Zh = new Dictionary<string, string>
        {
            { "title", "VpnWifiShare 安装程序" },
            { "subtitle", "把 VPN 网络通过 Wi-Fi 热点共享给其他设备" },
            { "welcome_head", "欢迎" },
            { "welcome_desc", "此安装程序将 VpnWifiShare {0} 安装到本机。VpnWifiShare 可把 VPN（如 Mihomo / NymVPN / ProtonVPN）通过 Windows 移动热点共享给 Tails 等设备，内置断线保护（Kill Switch）与诊断日志。" },
            { "license_head", "许可与来源（MIT）" },
            { "license_desc", "VpnWifiShare 以 MIT 许可分发，原版权与许可文本完整保留于随附的 LICENSE 文件。未捆绑任何第三方图标、安装器或素材；不修改任何 VPN、代理或 DNS 设置；无遥测、无账号、不收集数据，日志仅保存在本机。" },
            { "path_head", "安装位置" },
            { "path_desc", "选择 VpnWifiShare 的安装目录。安装到 Program Files 与创建全局快捷方式时需要管理员权限。" },
            { "browse", "浏览..." },
            { "opt_desktop", "创建桌面快捷方式" },
            { "opt_startmenu", "创建开始菜单快捷方式" },
            { "opt_launch", "安装完成后启动 VpnWifiShare" },
            { "opt_purge", "卸载时同时删除设置与日志文件" },
            { "install", "安装" },
            { "repair", "重新安装 / 修复" },
            { "update", "更新到新版" },
            { "uninstall", "卸载" },
            { "close", "关闭" },
            { "launch", "启动 VpnWifiShare" },
            { "back", "上一步" },
            { "cancel", "取消" },
            { "already", "检测到已安装 VpnWifiShare {0}：\n{1}\n可选择重新安装/修复，或卸载。" },
            { "already_update", "检测到已安装 VpnWifiShare {0}：\n{1}\n\n发现新版本：{0} → {2}\n更新会保留设置、热点密码与日志。" },
            { "already_downgrade", "检测到已安装 VpnWifiShare {0}：\n{1}\n\n此安装包较旧（{2}），继续将降级版本。" },
            { "done_update", "已从 {0} 更新到 {1}：\n{2}\n\n设置、热点密码与日志已保留。" },
            { "state_stop_sharing", "正在安全关闭当前 VPN 共享..." },
            { "err_scope", "检测到本机已有全局安装，更新需要管理员权限；请允许 UAC 提示。" },
            { "confirm_uninstall", "确定要从以下位置卸载 VpnWifiShare 吗？\n{0}\n\n默认保留设置与日志，方便排查历史错误。" },
            { "progress_head", "正在执行" },
            { "done_head", "安装完成" },
            { "done_update_head", "更新完成" },
            { "done_desc", "VpnWifiShare {0} 已安装到：\n{1}\n\n请以管理员身份运行，选择 VPN 出口后点击 Apply。" },
            { "uninstall_done_head", "卸载完成" },
            { "uninstall_done_desc", "VpnWifiShare 已从本机移除。" },
            { "done_note", "零遥测 · 日志仅保存在本机 · 不修改任何 VPN / 代理 / DNS 设置" },
            { "error_head", "安装失败" },
            { "state_init", "准备中..." },
            { "state_extract", "正在释放文件..." },
            { "state_verify", "正在校验完整性（SHA-256）..." },
            { "state_shortcuts", "正在创建快捷方式..." },
            { "state_registry", "正在写入卸载信息..." },
            { "state_finish", "正在收尾..." },
            { "state_uninstall", "正在删除文件、快捷方式与注册表项..." },
            { "state_stopping", "正在停止运行中的 VpnWifiShare 进程..." },
            { "err_hash", "完整性校验失败：内嵌的 VpnWifiShare.exe 与预期 SHA-256 不一致。" },
            { "err_running", "无法停止正在运行的 VpnWifiShare 进程，请手动关闭后重试。" },
            { "err_dir", "安装目录无效：请选择普通文件夹，不要选择磁盘根目录或 Windows 系统目录。" },
            { "footer", "MIT 许可 · VpnWifiShare · 不捆绑任何第三方软件" },
            { "silent_usage", "VpnWifiShare Setup /S [/D=<path>] [/NOICONS] [/NOSTART] [/U] [/PURGE] [/HELP]" },
            { "silent_ok", "VpnWifiShare 已安装到：" },
            { "silent_uninstall_ok", "VpnWifiShare 已卸载。" },
            { "silent_fail", "VpnWifiShare 安装失败：" },
            { "elevate", "安装到 Program Files 并创建全局快捷方式需要管理员权限。\n\n是 = 请求管理员权限（UAC）\n否 = 仅安装到当前用户\n取消 = 退出安装" },
            { "warn_shortcuts", "部分快捷方式因系统安全策略未能创建；仍可直接从安装目录运行 VpnWifiShare.exe。" }
        };

        public static void Detect()
        {
            string two = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            Lang = two == "zh" ? "zh" : "en";
        }

        public static string T(string key)
        {
            Dictionary<string, string> dict = Lang == "zh" ? Zh : En;
            string value;
            return dict.TryGetValue(key, out value) ? value : key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }
    }
}
