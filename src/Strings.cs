// English / Persian texts of the app.
using System.Collections.Generic;

namespace ShareVPN
{
    public static class Strings
    {
        // Attribution is kept in LICENSE only; no upstream project link is shown in the UI.
        public const string ProjectUrl = "";
        public const string DownloadUrl = "";

        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "title", T("VpnWifiShare", "VpnWifiShare") },
            { "subtitle", T("Share this PC's VPN over Wi-Fi with Tails, phones and other devices",
                            "اشتراک VPN این کامپیوتر از طریق وای‌فای با Tails، گوشی و سایر دستگاه‌ها") },
            { "tab_settings", T("Settings", "تنظیمات") },
            { "tab_help", T("Help", "راهنما") },

            { "status", T("Status", "وضعیت") },
            { "vpn", T("VPN", "VPN") },
            { "vpn_none", T("Not connected", "وصل نیست") },
            { "vpn_split", T("Connected, but not the default route", "وصل است، ولی مسیر پیش‌فرض نیست") },
            { "source", T("Internet source", "منبع اینترنت") },
            { "source_none", T("No internet", "اینترنت نیست") },
            { "sharing", T("Sharing", "اشتراک") },
            { "sharing_off", T("Off", "خاموش") },
            { "sharing_on", T("On: {0}", "روشن: {0}") },
            { "sharing_lost", T("Interrupted: press Apply", "قطع شده: «اعمال» را بزنید") },
            { "clients", T("{0} connected", "{0} دستگاه وصل") },
            { "dns", T("DNS", "DNS") },
            { "dns_ok", T("VPN DNS", "DNS از VPN") },
            { "dns_leak", T("Operator DNS exposed", "DNS اپراتور در معرض") },

            { "from_box", T("Connection to share", "اتصالی که به اشتراک گذاشته می‌شود") },
            { "route_auto", T("VPN (auto-detect)", "VPN (تشخیص خودکار)") },
            { "route_direct", T("Direct, without VPN", "مستقیم، بدون VPN") },
            { "route_missing", T("not connected", "وصل نیست") },
            { "to_box", T("Share it with", "اشتراک با") },
            { "out_hotspot", T("Wi-Fi hotspot", "هات‌اسپات وای‌فای") },
            { "out_lan", T("LAN: {0}", "لن: {0}") },
            { "out_nocable", T("cable not connected", "کابل وصل نیست") },
            { "out_none", T("No Wi-Fi card or free LAN port found", "کارت وای‌فای یا پورت لن آزاد پیدا نشد") },
            { "ssid", T("Hotspot name", "نام هات‌اسپات") },
            { "pass", T("Password", "رمز") },
            { "auto", T("Apply again automatically when the VPN reconnects (while this app is open)",
                        "بعد از وصل شدن دوباره VPN خودکار اعمال شود (تا وقتی اپ باز است)") },
            { "adv_head", T("Advanced", "پیشرفته") },
            { "kill", T("Kill switch: stop the hotspot immediately when the VPN drops",
                        "کیل سوئیچ: هنگام قطع VPN هات‌اسپات بلافاصله خاموش شود") },
            { "wifi_head", T("Wi-Fi card used for the hotspot", "کارت وای‌فای مورد استفاده برای هات‌اسپات") },
            { "wifi_auto", T("Automatic", "خودکار") },
            { "band_status", T("Band on air", "باند پخش‌شده") },
            { "band_head", T("Hotspot band", "باند هات‌اسپات") },
            { "band_auto", T("Automatic", "خودکار") },
            { "band_24", T("2.4 GHz", "۲٫۴ گیگاهرتز") },
            { "band_5", T("5 GHz", "۵ گیگاهرتز") },
            { "band_off", T("Hotspot is off", "هات‌اسپات خاموش است") },
            { "band_ok", T("{0} · channel {1} (as requested)", "{0} · کانال {1} (طبق تنظیم)") },
            { "band_mismatch", T("Requested {0} · got {1} ch{2} (5 GHz uplink)", "درخواست {0} · پخش {1} کانال {2} (بالادست ۵ گیگاهرتز)") },
            { "band_unknown", T("Requested {0} · actual band not readable yet", "درخواست {0} · باند واقعی هنوز خوانده نشد") },
            { "band_fix", T("How to fix band", "نحوه رفع باند") },
            { "band_fix_none", T("Windows requested 2.4 GHz, but the Wi-Fi driver kept the hotspot on 5 GHz. The driver follows the band of the 5 GHz uplink while hosting the hotspot. Connect the PC's Wi-Fi to a 2.4 GHz network (or use a wired/USB uplink), then press Apply again. VpnWifiShare never changes your VPN, proxy or DNS.",
                                  "ویندوز ۲٫۴ گیگاهرتز درخواست کرد، اما درایور وای‌فای هات‌اسپات را روی ۵ گیگاهرتز نگه داشت. درایور هنگام اشتراک همزمان، باند اتصال بالادست ۵ گیگاهرتز را دنبال می‌کند. وای‌فای کامپیوتر را به شبکهٔ ۲٫۴ گیگاهرتز وصل کنید (یا از کابل/USB استفاده کنید) و دوباره «اعمال» را بزنید. VpnWifiShare هرگز VPN، پروکسی یا DNS را تغییر نمی‌دهد.") },
            { "band_reapplying", T("Applying the new band…", "اعمال باند جدید…") },
            { "watch", T("Watchdog: restore the hotspot and ICS automatically if Windows drops them",
                         "نگهبان: اگر ویندوز هات‌اسپات یا اشتراک را قطع کرد، خودکار آن را برگرداند") },
            { "log", T("Save diagnostic log (helps find why sharing fails)", "ذخیره گزارش تشخیصی (برای یافتن علت خطا)") },
            { "open_log", T("Open log", "باز کردن گزارش") },
            { "check_dns", T("Check DNS", "بررسی DNS") },
            { "dns_checked", T("DNS report saved to the log. Physical DNS: {0}", "گزارش DNS در لاگ ذخیره شد. DNS اینترنت: {0}") },
            { "kill_triggered", T("VPN dropped: hotspot stopped to prevent direct connection.", "VPN قطع شد: هات‌اسپات برای جلوگیری از اتصال مستقیم خاموش شد.") },

            { "apply", T("Apply", "اعمال") },
            { "stop", T("Stop sharing", "توقف اشتراک") },
            { "refresh", T("Refresh", "تازه‌سازی") },
            { "working", T("Working…", "در حال انجام…") },

            { "ok_applied", T("Done: devices on {1} now go through {0}.", "انجام شد: دستگاه‌های {1} حالا از {0} عبور می‌کنند.") },
            { "ok_stopped", T("Done: sharing is off.", "انجام شد: اشتراک خاموش شد.") },
            { "ok_nothing", T("This app isn't sharing anything right now.", "این اپ الان چیزی را به اشتراک نگذاشته است.") },

            { "err_admin", T("Run the app as administrator.", "اپ را با دسترسی ادمین (Run as administrator) اجرا کنید.") },
            { "err_no_vpn", T("No VPN detected, so nothing was changed. Connect the VPN first, or pick its adapter or Direct.",
                              "VPN پیدا نشد و چیزی تغییر نکرد. اول VPN را وصل کنید، یا رابط آن یا «مستقیم» را انتخاب کنید.") },
            { "err_no_internet", T("This PC has no internet connection.", "این کامپیوتر به اینترنت وصل نیست.") },
            { "err_no_output", T("That LAN adapter isn't available. Choose another output.", "این رابط لن در دسترس نیست. خروجی دیگری انتخاب کنید.") },
            { "err_no_wifi", T("The hotspot needs a Wi-Fi card, and this PC doesn't have one turned on.", "هات‌اسپات به کارت وای‌فای روشن نیاز دارد و روی این کامپیوتر پیدا نشد.") },
            { "err_ssid", T("The hotspot name must be 1 to 32 characters (fewer in Persian).", "نام هات‌اسپات باید ۱ تا ۳۲ حرف باشد (با حروف فارسی کمتر).") },
            { "err_pass", T("The hotspot password must be 8 to 63 English letters, digits or symbols.", "رمز هات‌اسپات باید ۸ تا ۶۳ حرف انگلیسی، عدد یا نشانه باشد.") },
            { "err_hotspot_capability", T("Windows doesn't allow a hotspot on this connection.", "ویندوز روی این اتصال اجازهٔ هات‌اسپات نمی‌دهد.") },
            { "err_hotspot_start", T("Windows couldn't start the hotspot. Check that Wi-Fi is on.", "ویندوز نتوانست هات‌اسپات را روشن کند. روشن بودن وای‌فای را بررسی کنید.") },
            { "err_hotspot_stop", T("Windows couldn't turn the hotspot off.", "ویندوز نتوانست هات‌اسپات را خاموش کند.") },
            { "err_hotspot_adapter", T("The hotspot started but its adapter didn't appear.", "هات‌اسپات روشن شد ولی رابط شبکه‌اش پیدا نشد.") },
            { "err_ics_missing", T("Internet Connection Sharing isn't available on this Windows.", "قابلیت Internet Connection Sharing روی این ویندوز در دسترس نیست.") },
            { "err_ics_service", T("The Windows service \"Internet Connection Sharing (ICS)\" couldn't start. It may be disabled.", "سرویس «Internet Connection Sharing (ICS)» ویندوز اجرا نشد. شاید غیرفعال شده باشد.") },
            { "err_ics_adapter", T("Windows can't share this adapter:", "ویندوز نمی‌تواند این رابط را به اشتراک بگذارد:") },
            { "err_ics_enable", T("Windows refused to turn sharing on.", "ویندوز اشتراک را روشن نکرد.") },
            { "err_ics_verify", T("Windows accepted the settings but sharing didn't turn on.", "ویندوز تنظیمات را پذیرفت ولی اشتراک روشن نشد.") },
            { "err_unknown", T("Unexpected error.", "خطای غیرمنتظره.") },

            { "developer", T("Developer", "توسعه‌دهنده") },
            { "download", T("Download latest version", "دانلود آخرین نسخه") },
            { "github", T("GitHub", "گیت‌هاب") },

            // installer
            { "setup_title", T("VpnWifiShare Setup", "نصب VpnWifiShare") },
            { "setup_intro", T("Share your PC's VPN over a Wi-Fi hotspot with Tails, phones, LAN devices or a PlayStation.", "VPN کامپیوترتان را از طریق هات‌اسپات وای‌فای با Tails، گوشی، دستگاه‌های لن یا پلی‌استیشن به اشتراک بگذارید.") },
            { "setup_folder", T("Install folder", "پوشهٔ نصب") },
            { "setup_desktop", T("Create a desktop shortcut", "ساخت میانبر روی دسکتاپ") },
            { "setup_install", T("Install", "نصب") },
            { "setup_open", T("Open VpnWifiShare", "باز کردن VpnWifiShare") },
            { "setup_close", T("Close", "بستن") },
            { "setup_done", T("VpnWifiShare is installed. You can find it in the Start menu.", "VpnWifiShare نصب شد. از منوی Start می‌توانید بازش کنید.") },
            { "setup_running", T("VpnWifiShare is open. Close it, then try again.", "VpnWifiShare باز است. آن را ببندید و دوباره امتحان کنید.") },
            { "setup_remove_ask", T("Turn off sharing and remove VpnWifiShare from this PC?", "اشتراک خاموش و VpnWifiShare از این کامپیوتر حذف شود؟") },
            { "setup_removed", T("VpnWifiShare was removed.", "VpnWifiShare حذف شد.") },
            { "setup_stop_failed", T("Sharing couldn't be turned off, so nothing was removed. Open VpnWifiShare and press Stop sharing first.", "اشتراک خاموش نشد، برای همین چیزی حذف نشد. اول VpnWifiShare را باز کنید و «توقف اشتراک» را بزنید.") },
            { "setup_failed", T("Setup couldn't finish:", "نصب کامل نشد:") },
        };

        static string[] T(string en, string fa) { return new[] { en, fa }; }

        public static string Get(string key, bool fa)
        {
            string[] v;
            return Table.TryGetValue(key, out v) ? v[fa ? 1 : 0] : key;
        }

        /// <summary>Help tab: heading, body, heading, body...</summary>
        public static string[] Help(bool fa) { return fa ? HelpFa : HelpEn; }

        static readonly string[] HelpEn =
        {
            "What it does",
            "Devices that get internet from this PC normally may not use its VPN. VpnWifiShare makes Windows share the VPN connection itself, so a PlayStation, a computer on the cable or phones on the hotspot go through the VPN.",
            "How to use",
            "1. Connect your VPN on this PC, with any app or with Windows' own VPN settings.\n2. Under \"Connection to share\", leave VPN (auto-detect) or pick the adapter.\n3. Under \"Share it with\", choose the Wi-Fi hotspot or a LAN port.\n4. Press Apply.\n5. Connect the device: join the hotspot, or plug in the cable and leave its network on automatic (DHCP).",
            "Which directions work?",
            "• Wi-Fi internet → LAN port\n• LAN internet → Wi-Fi hotspot\n• Wi-Fi internet → Wi-Fi hotspot, if the Wi-Fi card supports both at once (most do)\n• USB phone internet → LAN port or hotspot\n\nWindows can share with one output at a time. The port the internet comes in on can't also be the output.",
            "Which VPNs work?",
            "Any VPN that creates a network adapter: IKEv2, L2TP, SSTP and PPTP from Windows settings, WireGuard, OpenVPN, and V2Ray-type apps in TUN mode. VpnWifiShare shares a VPN that is already connected; it doesn't connect the VPN for you. Apps that only set a proxy can't be shared this way.",
            "WireGuard",
            "If shared devices get no internet, open the tunnel in the WireGuard app, choose Edit and turn off \"Block untunneled traffic (kill-switch)\". That option also blocks the devices you share with.",
            "Split tunnel",
            "If the VPN covers only some addresses, auto-detect won't choose it. Pick its adapter from the list instead.",
            "DNS on shared devices",
            "Some VPNs route traffic but leave DNS pointing at the internet provider's resolver. A DNS leak test on a connected phone can then show a local operator DNS (for example 120.210.248.x). VpnWifiShare only detects and reports this: it never changes any DNS, proxy or VPN setting. To fix it, enable DNS hijacking / TUN DNS in your VPN client (for Mihomo/Clash: DNS with fake-ip and a TUN DNS listener), then press Check DNS to confirm the operator DNS is gone. Check DNS writes a read-only report to the diagnostic log.",
            "Tails / Linux cannot find the hotspot",
            "Use 2.4 GHz + WPA2 for compatibility (the default). Keep the laptop 1–2 m from this PC. If the Wi-Fi menu still doesn't list the hotspot, connect directly from a terminal on Tails:\n  nmcli dev wifi connect <SSID> password <password>\nWindows Wi-Fi Direct hotspots are sometimes filtered out of graphical scan lists even though they accept connections. If that also fails, check 'nmcli radio wifi', 'rfkill list' and 'iw dev' on the Tails laptop.",
            "Hotspot band and saved settings",
            "Changing the band or Wi-Fi card while sharing is on restarts the hotspot with the new setting. All options are saved automatically in %LOCALAPPDATA%\\VpnWifiShare\\settings.ini and restored next time; the hotspot password stays in Windows' own hotspot profile and is never copied into that file.\n\nThe 'Band on air' row shows what the Wi-Fi card actually broadcasts. If it differs from the requested band, Windows sent the 2.4 GHz request (including the TetheringOverStation session API on Windows 11 24H2+), but the Wi-Fi driver followed the 5 GHz uplink instead. Windows binds the Wi-Fi Direct GO virtual adapter to one physical card (see 'goHost=' in --diag); the 'Hotspot Wi-Fi card' setting only selects the tethering profile and does not move that virtual adapter. No Windows API can force a different GO channel on a driver that doesn't expose it. The reliable fixes are to connect the PC's Wi-Fi uplink to a 2.4 GHz network, use a 2.4 GHz-capable hotspot adapter, or use a non-Wi-Fi uplink (USB/Ethernet) so the card isn't tied to a 5 GHz STA link. VpnWifiShare never changes your VPN, proxy or DNS.",
            "Notes",
            "• If the VPN drops, shared devices should lose internet, but this isn't verified in every situation. Don't rely on it as a kill switch.\n• Sharing stays on after you close the app. Press Stop sharing to turn it off.\n• After a restart, open the app and press Apply again.\n• Windows turns the hotspot off after a few minutes with no device connected.\n• The shared LAN port gets the address 192.168.137.1 while sharing is on.\n• A PlayStation's NAT type will likely be Strict (Type 3). If it's slow, set its MTU to 1280.",
            "Legal and privacy",
            "VpnWifiShare doesn't provide a VPN service and collects no data. It only changes network settings on this PC. Using a VPN or sharing a connection may be restricted by law, by your VPN provider's terms or by your network's rules; you are responsible for complying with them. Provided as is, without warranty (MIT license). PlayStation, Windows, WireGuard and OpenVPN are trademarks of their owners; this project is not affiliated with them.",
        };

        static readonly string[] HelpFa =
        {
            "چه کار می‌کند؟",
            "دستگاه‌هایی که از این کامپیوتر اینترنت می‌گیرند معمولاً از VPN آن رد نمی‌شوند. VpnWifiShare کاری می‌کند که ویندوز خود اتصال VPN را به اشتراک بگذارد، تا پلی‌استیشن، کامپیوتر روی کابل شبکه یا گوشی روی هات‌اسپات از VPN رد شوند.",
            "طرز استفاده",
            "۱. VPN را روی همین کامپیوتر وصل کنید؛ با هر اپی یا با تنظیمات VPN خود ویندوز.\n۲. در «اتصالی که به اشتراک گذاشته می‌شود» گزینهٔ VPN (تشخیص خودکار) را نگه دارید یا رابط آن را انتخاب کنید.\n۳. در «اشتراک با» هات‌اسپات وای‌فای یا یک پورت لن را انتخاب کنید.\n۴. «اعمال» را بزنید.\n۵. دستگاه را وصل کنید: به هات‌اسپات وصل شوید، یا کابل را بزنید و شبکه‌اش را روی خودکار (DHCP) بگذارید.",
            "کدام حالت‌ها کار می‌کند؟",
            "• اینترنت از وای‌فای، خروجی به پورت لن\n• اینترنت از لن، خروجی به هات‌اسپات وای‌فای\n• اینترنت از وای‌فای، خروجی به هات‌اسپات وای‌فای، اگر کارت وای‌فای هر دو را همزمان پشتیبانی کند (بیشترشان می‌کنند)\n• اینترنت گوشی با USB، خروجی به لن یا هات‌اسپات\n\nویندوز هر بار فقط با یک خروجی اشتراک می‌گذارد. پورتی که اینترنت از آن می‌آید نمی‌تواند خروجی هم باشد.",
            "با کدام VPNها کار می‌کند؟",
            "هر VPN که رابط شبکه بسازد: IKEv2، L2TP، SSTP و PPTP در تنظیمات ویندوز، WireGuard، OpenVPN و اپ‌های نوع V2Ray در حالت TUN. این اپ VPNی را که از قبل وصل است به اشتراک می‌گذارد و خودش VPN را وصل نمی‌کند. اپ‌هایی که فقط پروکسی تنظیم می‌کنند به این روش قابل اشتراک نیستند.",
            "WireGuard",
            "اگر دستگاه‌ها اینترنت نداشتند، در اپ WireGuard تونل را Edit کنید و گزینهٔ «Block untunneled traffic (kill-switch)» را خاموش کنید. این گزینه دستگاه‌های اشتراکی را هم مسدود می‌کند.",
            "Split tunnel",
            "اگر VPN فقط بخشی از آدرس‌ها را بپوشاند، تشخیص خودکار آن را انتخاب نمی‌کند. رابط آن را از لیست انتخاب کنید.",
            "DNS روی دستگاه‌های اشتراکی",
            "بعضی VPNها ترافیک را می‌فرستند ولی DNS هنوز به سمت اپراتور اینترنت می‌رود؛ در این صورت تست نشتی DNS روی گوشی، DNS اپراتور محلی (مثلاً 120.210.248.x) را نشان می‌دهد. VpnWifiShare فقط این وضعیت را تشخیص و گزارش می‌کند و هیچ تنظیم DNS، پروکسی یا VPN را عوض نمی‌کند. برای رفع آن، ربودن DNS / TUN DNS را در اپ VPN خود فعال کنید و سپس «بررسی DNS» را بزنید.",
            "تails / لینوکس هات‌اسپات را پیدا نمی‌کند",
            "برای سازگاری از ۲٫۴ گیگاهرتز و WPA2 استفاده کنید (پیش‌فرض). لپ‌تاپ را ۱ تا ۲ متر از این کامپیوتر نگه دارید. اگر هنوز در فهرست وای‌فای دیده نشد، از ترمینال Tails مستقیم وصل شوید:\n  nmcli dev wifi connect <SSID> password <password>\nهات‌اسپات‌های Wi-Fi Direct ویندوز گاهی از فهرست گرافیکی فیلتر می‌شوند، در حالی که اتصال را می‌پذیرند.",
            "باند هات‌اسپات و ذخیرهٔ تنظیمات",
            "تغییر باند یا کارت وای‌فای هنگام اشتراک‌گذاری، هات‌اسپات را با تنظیم جدید دوباره راه‌اندازی می‌کند. همهٔ گزینه‌ها خودکار در %LOCALAPPDATA%\\VpnWifiShare\\settings.ini ذخیره و در باز کردن بعدی برگردانده می‌شوند؛ رمز هات‌اسپات فقط در نمایهٔ خود ویندوز می‌ماند و به این فایل کپی نمی‌شود.\n\nردیف «باند پخش‌شده» نشان می‌دهد کارت وای‌فای واقعاً روی کدام باند پخش می‌کند. اگر با باند درخواستی فرق داشت، درایور کارت هنگام اتصال همزمان به وای‌فای بالادست همان باند، تنظیم ویندوز را نادیده می‌گیرد. «امتحان کارت وای‌فای دیگر» را امتحان کنید، یا آن کارت را از وای‌فای جدا کنید / به شبکهٔ ۲٫۴ گیگاهرتز وصل کنید.",
            "نکته‌ها",
            "• با قطع VPN اینترنت دستگاه‌های اشتراکی باید قطع شود، ولی این در همهٔ شرایط تأیید نشده است. به‌عنوان kill switch روی آن حساب نکنید.\n• با بستن اپ، اشتراک روشن می‌ماند. برای خاموش کردن «توقف اشتراک» را بزنید.\n• بعد از ری‌استارت، اپ را باز کنید و دوباره «اعمال» را بزنید.\n• اگر چند دقیقه دستگاهی وصل نباشد، ویندوز هات‌اسپات را خاموش می‌کند.\n• تا وقتی اشتراک روشن است، آدرس پورت لن خروجی 192.168.137.1 می‌شود.\n• نوع NAT پلی‌استیشن احتمالاً Strict (Type 3) می‌شود. اگر کند بود، MTU آن را روی ۱۲۸۰ بگذارید.",
            "نکات حقوقی و حریم خصوصی",
            "این اپ سرویس VPN ارائه نمی‌دهد و هیچ داده‌ای جمع نمی‌کند؛ فقط تنظیمات شبکهٔ همین کامپیوتر را عوض می‌کند. استفاده از VPN یا اشتراک اتصال ممکن است طبق قانون، شرایط ارائه‌دهندهٔ VPN یا قوانین شبکه محدود باشد و رعایت آن‌ها بر عهدهٔ شماست. بدون ضمانت و «همان‌طور که هست» ارائه می‌شود (لایسنس MIT). PlayStation، Windows، WireGuard و OpenVPN علامت تجاری صاحبان خودشان هستند و این پروژه وابسته به آن‌ها نیست.",
        };
    }
}
