// VpnWifiShare - network engine.
// Derived from Share VPN for Windows (Copyright (c) 2026 plaipa, MIT License; see LICENSE).
// Adapted: robust ICS migration for Wi-Fi Direct virtual adapters missing from legacy
// HNetCfg.HNetShare enumeration, registry/COM synchronization, kill switch and diagnostics.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;
using Windows.Networking.Connectivity;
using Windows.Networking.NetworkOperators;

namespace ShareVPN
{
    /// <summary>An error the UI can translate: Key is a key of Strings, Detail is extra technical text.</summary>
    public sealed class ShareException : Exception
    {
        public readonly string Key;
        public readonly string Detail;
        public ShareException(string key, string detail = "") : base(key + " " + detail) { Key = key; Detail = detail; }
    }

    public sealed class Adapter
    {
        public string Id;            // "{GUID}", upper case
        public string Name;
        public string Description;
        public string Ip;            // first IPv4 address, or null
        public int Index = -1;       // IPv4 interface index
        public bool Up;
        public bool HasGateway;
        public bool Hardware;
        public bool IsWifi;
        public bool IsEthernet;
        public bool IsHotspot;       // the virtual adapter the Windows hotspot runs on
        public bool IsVpn;
        public string Mac = "";      // lower-case hex, no separators
        public string Protocol = ""; // IKEv2, L2TP, WireGuard... when it can be recognised
    }

    public sealed class Snapshot
    {
        public List<Adapter> All = new List<Adapter>();
        public List<Adapter> Vpns = new List<Adapter>();
        public Adapter DetectedVpn;  // the VPN that carries the default route
        public Adapter Physical;     // the real internet connection (Wi-Fi, Ethernet, USB...)
        public List<Adapter> LanOutputs = new List<Adapter>();
        public bool HasWifi;

        public bool HotspotOn;
        public uint HotspotClients;
        public string Ssid = "";
        public string Passphrase = "";
        public string HotspotBand = "";   // TwoPointFourGigahertz / FiveGigahertz / Auto
        public string HotspotAuth = "";   // Wpa2 / Wpa3 / Wpa3TransitionMode
        public string HotspotAirBand = ""; // actual band broadcast on air ("2.4 GHz" / "5 GHz" / "6 GHz")
        public int HotspotAirChannel = 0;  // actual channel broadcast on air

        public List<string> DnsServers = new List<string>(); // DNS configured on active adapters (read-only)
        public string PhysicalDns = "";                      // DNS of the real internet adapter
        public string VpnDns = "";                           // DNS of the sharing VPN adapter
        public bool DnsLeak;                                 // physical/operator DNS reachable while VPN is shared

        public bool IcsReadable;     // false without administrator rights
        public string IcsPublicId;   // what Windows is really sharing right now
        public string IcsPrivateId;
        public int IcsPublicIndex = -1;
        public int IcsPrivateIndex = -1;

        public Adapter ById(string id)
        {
            return id == null ? null : All.FirstOrDefault(a => a.Id == id);
        }

        public Adapter HotspotAdapter
        {
            get { return All.FirstOrDefault(a => a.IsHotspot && a.Up && a.Ip != null); }
        }
    }

    public sealed class ShareRequest
    {
        public const string Auto = "auto";
        public const string Direct = "direct";
        public const string Hotspot = "hotspot";

        public string Route = Auto;      // auto | direct | adapter id
        public string Output = Hotspot;  // hotspot | adapter id
        public string Ssid;
        public string Passphrase;
        public string HotspotWifiId;     // preferred physical Wi-Fi card for the hotspot
        public bool KillSwitch;          // stop hotspot immediately when the VPN drops
    }

    public static class Engine
    {
        // Virtual adapters that are never a VPN.
        static readonly Regex NotVpn = new Regex(
            "hyper-v|vmware|virtualbox|wi-fi direct|bluetooth|loopback|wan miniport|npcap|teredo|isatap|6to4|kernel debug|hosted network|vethernet|wsl",
            RegexOptions.IgnoreCase);

        static readonly KeyValuePair<string, string>[] KnownProtocols =
        {
            new KeyValuePair<string, string>("wireguard", "WireGuard"),
            new KeyValuePair<string, string>("nordlynx", "WireGuard"),
            new KeyValuePair<string, string>("openvpn", "OpenVPN"),
            new KeyValuePair<string, string>("tap-", "OpenVPN / TAP"),
            new KeyValuePair<string, string>("wintun", "TUN"),
            new KeyValuePair<string, string>("tun", "TUN"),
        };

        // ------------------------------------------------------------------ snapshot

        public static Snapshot TakeSnapshot()
        {
            var s = new Snapshot();
            HashSet<string> hardware = HardwareAdapterIds();
            Dictionary<string, RasLink> ras = RasConnections();
            int best = BestInterfaceIndex();

            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                Adapter a = Describe(ni, hardware, ras);
                s.All.Add(a);
                if (a.IsVpn) s.Vpns.Add(a);
                if (a.Hardware && a.IsWifi) s.HasWifi = true;
            }

            Adapter route = best < 0 ? null : s.All.FirstOrDefault(a => a.Index == best);
            if (route != null && route.IsVpn) s.DetectedVpn = route;

            if (route != null && !route.IsVpn) s.Physical = route;
            else s.Physical = s.All.FirstOrDefault(a => a.Up && a.Hardware && a.HasGateway && a.Ip != null);

            // Optional: pin Mobile Hotspot to a chosen physical Wi-Fi card (e.g. a dedicated USB adapter).
            string wifiId = Settings.Get("hotspotWifi", null);
            if (!string.IsNullOrEmpty(wifiId))
            {
                Adapter pinned = s.All.FirstOrDefault(a => a.Id == wifiId && a.Up && a.Hardware && a.IsWifi);
                if (pinned != null) s.Physical = pinned;
            }

            s.LanOutputs = s.All.Where(a => a.Hardware && a.IsEthernet && a != s.Physical).ToList();

            ReadHotspot(s);
            ReadDns(s);
            ReadIcs(s);
            return s;
        }

        static Adapter Describe(NetworkInterface ni, HashSet<string> hardware, Dictionary<string, RasLink> ras)
        {
            var a = new Adapter
            {
                Id = NormalizeId(ni.Id),
                Name = ni.Name,
                Description = ni.Description ?? "",
                Up = ni.OperationalStatus == OperationalStatus.Up,
                IsWifi = ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211,
                IsEthernet = ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet
                          || ni.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet
                          || ni.NetworkInterfaceType == NetworkInterfaceType.FastEthernetT
                          || ni.NetworkInterfaceType == NetworkInterfaceType.FastEthernetFx,
            };
            a.Hardware = hardware.Contains(a.Id);
            a.IsHotspot = a.Description.IndexOf("Wi-Fi Direct Virtual Adapter", StringComparison.OrdinalIgnoreCase) >= 0;
            try
            {
                byte[] mac = ni.GetPhysicalAddress().GetAddressBytes();
                if (mac != null && mac.Length == 6)
                    a.Mac = BitConverter.ToString(mac).Replace("-", "").ToLowerInvariant();
            }
            catch (Exception) { }

            try
            {
                IPInterfaceProperties p = ni.GetIPProperties();
                UnicastIPAddressInformation ip = p.UnicastAddresses
                    .FirstOrDefault(u => u.Address.AddressFamily == AddressFamily.InterNetwork
                                      && !u.Address.ToString().StartsWith("169.254."));
                if (ip != null) a.Ip = ip.Address.ToString();
                a.HasGateway = p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork
                                                        && !g.Address.Equals(IPAddress.Any));
                IPv4InterfaceProperties v4 = p.GetIPv4Properties();
                if (v4 != null) a.Index = v4.Index;
            }
            catch (NetworkInformationException) { } // the adapter has no IPv4, or just went away

            RasLink link;
            if (ni.NetworkInterfaceType == NetworkInterfaceType.Ppp)
            {
                // Windows' own VPN connections (IKEv2, L2TP, SSTP, PPTP) are PPP adapters, but so is PPPoE broadband.
                bool known = ras.TryGetValue(a.Name, out link);
                a.IsVpn = a.Up && a.Ip != null && (!known || link.DeviceType.Equals("vpn", StringComparison.OrdinalIgnoreCase));
                if (known) a.Protocol = link.Protocol;
            }
            else
            {
                string text = a.Name + " " + a.Description;
                a.IsVpn = a.Up && a.Ip != null && !a.Hardware && !NotVpn.IsMatch(text);
                if (a.IsVpn)
                {
                    foreach (KeyValuePair<string, string> k in KnownProtocols)
                        if (text.IndexOf(k.Key, StringComparison.OrdinalIgnoreCase) >= 0) { a.Protocol = k.Value; break; }
                }
            }
            return a;
        }

        static string NormalizeId(string id)
        {
            Guid g;
            return Guid.TryParse(id, out g) ? g.ToString("B").ToUpperInvariant() : (id ?? "").ToUpperInvariant();
        }

        static HashSet<string> HardwareAdapterIds()
        {
            var ids = new HashSet<string>();
            using (var q = new ManagementObjectSearcher(@"root\StandardCimv2",
                       "SELECT InterfaceGuid FROM MSFT_NetAdapter WHERE HardwareInterface = TRUE"))
            using (ManagementObjectCollection rows = q.Get())
                foreach (ManagementBaseObject row in rows)
                    using (row) ids.Add(NormalizeId(row["InterfaceGuid"] as string));
            return ids;
        }

        [DllImport("iphlpapi.dll")]
        static extern int GetBestInterface(uint destAddr, out int bestIfIndex);

        static int BestInterfaceIndex()
        {
            int index;
            uint dest = BitConverter.ToUInt32(new byte[] { 8, 8, 8, 8 }, 0); // only a route lookup, nothing is sent
            return GetBestInterface(dest, out index) == 0 ? index : -1;
        }

        // ------------------------------------------------------------------ Windows' own VPN connections (RAS)

        sealed class RasLink { public string DeviceType; public string Protocol; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 4)]
        struct RASCONN
        {
            public int dwSize;
            public IntPtr hrasconn;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 257)] public string szEntryName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 17)] public string szDeviceType;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 129)] public string szDeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szPhonebook;
            public int dwSubEntry;
            public Guid guidEntry;
            public int dwFlags;
            public long luid;
            public Guid guidCorrelationId;
        }

        [DllImport("rasapi32.dll", CharSet = CharSet.Unicode)]
        static extern int RasEnumConnections([In, Out] RASCONN[] conns, ref int size, out int count);

        static Dictionary<string, RasLink> RasConnections()
        {
            var found = new Dictionary<string, RasLink>(StringComparer.OrdinalIgnoreCase);
            int one = Marshal.SizeOf(typeof(RASCONN));
            var conns = new RASCONN[16];
            conns[0].dwSize = one;
            int size = one * conns.Length, count;
            if (RasEnumConnections(conns, ref size, out count) != 0) return found;
            for (int i = 0; i < count; i++)
            {
                Match m = Regex.Match(conns[i].szDeviceName ?? "", @"\((.+)\)"); // "WAN Miniport (IKEv2)"
                found[conns[i].szEntryName] = new RasLink
                {
                    DeviceType = conns[i].szDeviceType ?? "",
                    Protocol = m.Success ? m.Groups[1].Value : ""
                };
            }
            return found;
        }

        // ------------------------------------------------------------------ Mobile Hotspot

        /// <summary>The hotspot manager, always created on the physical connection: Windows often refuses VPN profiles.</summary>
        static NetworkOperatorTetheringManager HotspotManager(Adapter physical)
        {
            ConnectionProfile profile = null;
            if (physical != null)
            {
                foreach (ConnectionProfile p in NetworkInformation.GetConnectionProfiles())
                {
                    if (p.NetworkAdapter == null || NormalizeId(p.NetworkAdapter.NetworkAdapterId.ToString()) != physical.Id) continue;
                    if (p.GetNetworkConnectivityLevel() == NetworkConnectivityLevel.None) continue;
                    profile = p;
                    break;
                }
            }
            if (profile == null) profile = NetworkInformation.GetInternetConnectionProfile();
            if (profile == null) return null;
            TetheringCapability cap = NetworkOperatorTetheringManager.GetTetheringCapabilityFromConnectionProfile(profile);
            if (cap != TetheringCapability.Enabled) throw new ShareException("err_hotspot_capability", cap.ToString());
            return NetworkOperatorTetheringManager.CreateFromConnectionProfile(profile);
        }

        static void ReadHotspot(Snapshot s)
        {
            if (!s.HasWifi) return;
            try
            {
                NetworkOperatorTetheringManager tm = HotspotManager(s.Physical);
                if (tm == null) return;
                s.HotspotOn = tm.TetheringOperationalState == TetheringOperationalState.On;
                s.HotspotClients = tm.ClientCount;
                NetworkOperatorTetheringAccessPointConfiguration c = tm.GetCurrentAccessPointConfiguration();
                s.Ssid = c.Ssid;
                s.Passphrase = c.Passphrase;
                s.HotspotBand = c.Band.ToString();
                s.HotspotAuth = c.AuthenticationKind.ToString();
                ReadAirBand(s);
            }
            catch (ShareException) { }   // hotspot not available: Apply reports the reason
            catch (COMException) { }
            catch (UnauthorizedAccessException) { }
        }

        // Windows may report "2.4 GHz" in its profile while the Wi-Fi driver actually broadcasts on
        // 5 GHz (common when the card is simultaneously connected to a 5 GHz upstream network).
        // Reading the on-air BSS makes that mismatch visible instead of silently blaming the user.
        static DateTime lastAirScan = DateTime.MinValue;
        static string lastAirBand = "";
        static int lastAirChannel = 0;

        static void ReadAirBand(Snapshot s)
        {
            if (!s.HotspotOn || string.IsNullOrEmpty(s.Ssid)) return;
            if ((DateTime.UtcNow - lastAirScan).TotalSeconds < 25)
            {
                s.HotspotAirBand = lastAirBand;
                s.HotspotAirChannel = lastAirChannel;
                return;
            }
            try
            {
                ParseAirBand(s, NetshBssList(Encoding.UTF8));
                if (s.HotspotAirBand.Length == 0)
                    ParseAirBand(s, NetshBssList(Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage)));
            }
            catch (Exception e) { Log.Warn("ReadAirBand: " + e.Message); }
            if (s.HotspotAirBand.Length == 0 && s.HotspotAirChannel > 0)
                s.HotspotAirBand = s.HotspotAirChannel <= 14 ? "2.4 GHz"
                                 : s.HotspotAirChannel >= 180 ? "6 GHz" : "5 GHz";
            lastAirScan = s.HotspotAirBand.Length == 0 ? DateTime.UtcNow.AddSeconds(-20) : DateTime.UtcNow;
            lastAirBand = s.HotspotAirBand;
            lastAirChannel = s.HotspotAirChannel;
        }

        static string NetshBssList(Encoding encoding)
        {
            var psi = new ProcessStartInfo("netsh", "wlan show networks mode=bssid")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
                RedirectStandardError = true, StandardOutputEncoding = encoding
            };
            using (Process p = Process.Start(psi))
            {
                var read = System.Threading.Tasks.Task.Factory.StartNew(() => p.StandardOutput.ReadToEnd());
                var err = System.Threading.Tasks.Task.Factory.StartNew(() => p.StandardError.ReadToEnd());
                if (!p.WaitForExit(8000)) { try { p.Kill(); } catch (Exception) { } return ""; }
                string output = read.Result;
                if (output.Length == 0 && p.ExitCode != 0)
                    Log.Warn("ReadAirBand netsh failed exit=" + p.ExitCode + " " + err.Result.Trim());
                return output;
            }
        }

        static void ParseAirBand(Snapshot s, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            bool inTarget = false;
            foreach (string raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                Match m = Regex.Match(line, @"^(?:SSID\s*\d+|(?:\u7f51\u7edc\u540d\u79f0|SSID)\s*\d+)\s*:\s*(.+)$", RegexOptions.IgnoreCase);
                if (m.Success) { inTarget = string.Equals(m.Groups[1].Value.Trim(), s.Ssid, StringComparison.Ordinal); continue; }
                if (!inTarget) continue;
                m = Regex.Match(line, @"^(?:Band|\u6ce2\u6bb5)\s*:\s*(\d+(?:\.\d+)?)\s*GHz", RegexOptions.IgnoreCase);
                if (m.Success) { s.HotspotAirBand = m.Groups[1].Value + " GHz"; continue; }
                m = Regex.Match(line, @"^(?:Channel|\u9891\u9053)\s*:\s*(\d+)", RegexOptions.IgnoreCase);
                if (m.Success) s.HotspotAirChannel = int.Parse(m.Groups[1].Value);
            }
        }

        /// <summary>True when the requested band differs from the band actually broadcast on air.</summary>
        public static bool BandMismatch(Snapshot s)
        {
            if (!s.HotspotOn || string.IsNullOrEmpty(s.HotspotAirBand)) return false;
            string want = Settings.Get("hotspotBand", "2.4");
            string wantAir = want == "5" ? "5 GHz" : want == "2.4" ? "2.4 GHz" : "";
            return wantAir.Length > 0 && !s.HotspotAirBand.StartsWith(wantAir, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Read-only DNS inspection. Never modifies any DNS, proxy or VPN setting.</summary>
        static void ReadDns(Snapshot s)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Adapter a in s.All)
            {
                if (!a.Up || a.Ip == null) continue;
                try
                {
                    NetworkInterface ni = NetworkInterface.GetAllNetworkInterfaces()
                        .FirstOrDefault(n => n.Name == a.Name);
                    if (ni == null) continue;
                    IPAddressCollection dns = ni.GetIPProperties().DnsAddresses;
                    var list = new List<string>();
                    foreach (IPAddress ip in dns)
                    {
                        string text = ip.ToString();
                        if (text.StartsWith("fe80:", StringComparison.OrdinalIgnoreCase)) continue;
                        list.Add(text);
                        if (seen.Add(text)) s.DnsServers.Add(text);
                    }
                    string joined = string.Join(", ", list.ToArray());
                    if (a == s.Physical) s.PhysicalDns = joined;
                    if (a.IsVpn && (a == s.DetectedVpn || a.Id == State.Source)) s.VpnDns = joined;
                }
                catch (NetworkInformationException) { }
            }
            // A leak is flagged when the real internet adapter still points at an operator DNS
            // while a VPN is carrying the traffic: ICS can forward client DNS to that resolver.
            string[] phys = s.PhysicalDns.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in phys)
            {
                string ip = raw.Trim();
                IPAddress addr;
                if (!IPAddress.TryParse(ip, out addr)) continue;
                if (addr.AddressFamily != AddressFamily.InterNetwork) continue;
                if (IPAddress.IsLoopback(addr)) continue;
                if (ip.StartsWith("198.18.", StringComparison.Ordinal)) continue; // fake-ip / TUN
                if (ip.StartsWith("0.")) continue;
                if (State.Source != null || s.DetectedVpn != null) s.DnsLeak = true;
                break;
            }
        }

        static void CheckHotspotRequest(Snapshot s, ShareRequest r)
        {
            if (!s.HasWifi) throw new ShareException("err_no_wifi");
            if (s.Physical == null) throw new ShareException("err_no_internet");
            string ssid = (r.Ssid ?? "").Trim();
            string pass = r.Passphrase ?? "";
            if (ssid.Length == 0 || Encoding.UTF8.GetByteCount(ssid) > 32) throw new ShareException("err_ssid");
            if (pass.Length < 8 || pass.Length > 63 || pass.Any(ch => ch < 32 || ch > 126)) throw new ShareException("err_pass");
        }

        static void StartHotspot(Snapshot s, ShareRequest r)
        {
            string ssid = r.Ssid.Trim(), pass = r.Passphrase;
            NetworkOperatorTetheringManager tm = HotspotManager(s.Physical);
            if (tm == null) { Log.Error("StartHotspot: no tethering profile"); throw new ShareException("err_no_internet"); }
            Log.Info("StartHotspot ssid=" + ssid + " profile=" + (s.Physical == null ? "none" : s.Physical.Name + "#" + s.Physical.Index) +
                     " state=" + tm.TetheringOperationalState);
            // Start from a clean hotspot so an older routing is not left behind.
            if (tm.TetheringOperationalState != TetheringOperationalState.Off) StopHotspot(tm);

            NetworkOperatorTetheringAccessPointConfiguration c = tm.GetCurrentAccessPointConfiguration();
            // Lock 2.4 GHz + WPA2 by default: some Linux clients (Tails) cannot see 5/6 GHz or WPA3
            // Wi-Fi Direct hotspots, while phones usually can.
            string band = Settings.Get("hotspotBand", "2.4");
            TetheringWiFiBand wantBand = band == "5" ? TetheringWiFiBand.FiveGigahertz
                                       : band == "auto" ? TetheringWiFiBand.Auto
                                       : TetheringWiFiBand.TwoPointFourGigahertz;
            try { Log.Info("IsBandSupported(" + wantBand + ")=" + c.IsBandSupported(wantBand)); }
            catch (Exception) { }
            bool changed = c.Ssid != ssid || c.Passphrase != pass
                        || c.Band != wantBand || c.AuthenticationKind != TetheringWiFiAuthenticationKind.Wpa2;
            // Always re-apply the access point configuration after stopping the hotspot. Windows
            // caches the previous radio channel when ConfigureAccessPointAsync is skipped, so a
            // band change would otherwise appear to be "already set" and never reach the driver.
            c.Ssid = ssid;
            c.Passphrase = pass;
            c.Band = wantBand;
            c.AuthenticationKind = TetheringWiFiAuthenticationKind.Wpa2;
            Log.Info("ConfigureAccessPoint ssid=" + ssid + " wantBand=" + wantBand +
                     " auth=" + c.AuthenticationKind + " changed=" + changed);
            try
            {
                Windows.Foundation.IAsyncAction set = tm.ConfigureAccessPointAsync(c);
                Wait(set, 20000, "err_hotspot_start");
                set.GetResults();
                NetworkOperatorTetheringAccessPointConfiguration applied = tm.GetCurrentAccessPointConfiguration();
                Log.Info("ConfigureAccessPoint applied band=" + applied.Band + " auth=" + applied.AuthenticationKind);
                if (applied.Band != wantBand)
                    Log.Warn("Windows did not accept band " + wantBand + "; kept " + applied.Band);
            }
            catch (Exception e)
            {
                if (changed) throw;
                Log.Warn("ConfigureAccessPoint (unchanged settings) failed: " + e.Message);
            }
            // Windows 11 24H2+ per-session tethering: TetheringOverStation tells the Wi-Fi chipset
            // to prioritise the hotspot over the station link, so a 5 GHz upstream connection can
            // be moved to 2.4 GHz instead of forcing the hotspot onto 5 GHz.
            NetworkOperatorTetheringOperationResult done = default(NetworkOperatorTetheringOperationResult);
            bool sessionTried = false;
            if (wantBand != TetheringWiFiBand.Auto && PerSessionApiAvailable())
            {
                try
                {
                    var sc = new NetworkOperatorTetheringSessionAccessPointConfiguration();
                    sc.Ssid = ssid;
                    sc.Passphrase = pass;
                    sc.Band = wantBand;
                    sc.AuthenticationKind = TetheringWiFiAuthenticationKind.Wpa2;
                    sc.PerformancePriority = TetheringWiFiPerformancePriority.TetheringOverStation;
                    Log.Info("StartTetheringAsync(session) band=" + sc.Band + " priority=" + sc.PerformancePriority);
                    var sessionOp = tm.StartTetheringAsync(sc);
                    Wait(sessionOp, 40000, "err_hotspot_start");
                    done = sessionOp.GetResults();
                    sessionTried = true;
                    Log.Info("Session start result=" + done.Status + " " + done.AdditionalErrorMessage);
                }
                catch (Exception e) { Log.Warn("Per-session tethering unavailable: " + e.Message); }
            }
            if (!sessionTried || done.Status == TetheringOperationStatus.BandInterference)
            {
                var start = tm.StartTetheringAsync();
                Wait(start, 40000, "err_hotspot_start");
                done = start.GetResults();
            }
            Log.Info("StartHotspot result=" + done.Status + " " + done.AdditionalErrorMessage +
                     " band=" + tm.GetCurrentAccessPointConfiguration().Band);
            if (done.Status != TetheringOperationStatus.Success)
                throw new ShareException("err_hotspot_start", done.Status + " " + done.AdditionalErrorMessage);
            lastAirScan = DateTime.MinValue; // force a fresh on-air check after (re)starting
        }

        static bool PerSessionApiAvailable()
        {
            try { return Windows.Foundation.Metadata.ApiInformation.IsApiContractPresent("Windows.Foundation.UniversalApiContract", 19); }
            catch (Exception) { return false; }
        }

        static void StopHotspot(NetworkOperatorTetheringManager tm)
        {
            if (tm == null || tm.TetheringOperationalState == TetheringOperationalState.Off) return;
            Log.Info("StopHotspot from state=" + tm.TetheringOperationalState);
            var stop = tm.StopTetheringAsync();
            Wait(stop, 30000, "err_hotspot_stop");
            NetworkOperatorTetheringOperationResult done = stop.GetResults();
            Log.Info("StopHotspot result=" + done.Status + " " + done.AdditionalErrorMessage);
            if (done.Status != TetheringOperationStatus.Success)
                throw new ShareException("err_hotspot_stop", done.Status + " " + done.AdditionalErrorMessage);
        }

        /// <summary>Waits for a Windows Runtime operation. Polling keeps the build free of the Windows SDK, which AsTask() needs.</summary>
        static void Wait(Windows.Foundation.IAsyncInfo op, int milliseconds, string errorKey)
        {
            DateTime end = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (op.Status == Windows.Foundation.AsyncStatus.Started)
            {
                if (DateTime.UtcNow > end) { op.Cancel(); throw new ShareException(errorKey, "timeout"); }
                Thread.Sleep(100);
            }
            if (op.Status == Windows.Foundation.AsyncStatus.Error) throw new ShareException(errorKey, op.ErrorCode.Message);
            if (op.Status == Windows.Foundation.AsyncStatus.Canceled) throw new ShareException(errorKey, "canceled");
        }

        static Adapter TryHotspotAdapter(int polls)
        {
            HashSet<string> hardware = HardwareAdapterIds();
            var none = new Dictionary<string, RasLink>();
            for (int i = 0; i < polls; i++)
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    Adapter a = Describe(ni, hardware, none);
                    if (a.IsHotspot && a.Ip != null)
                    {
                        Log.Info("HotspotAdapter " + a.Name + "#" + a.Index + " ip=" + a.Ip);
                        return a;
                    }
                }
                Thread.Sleep(500);
            }
            return null;
        }

        /// <summary>Faster adapter wait: quick polling early, capped total time.</summary>
        static Adapter WaitForHotspotAdapter()
        {
            HashSet<string> hardware = HardwareAdapterIds();
            var none = new Dictionary<string, RasLink>();
            DateTime end = DateTime.UtcNow.AddSeconds(8);
            int polls = 0;
            while (DateTime.UtcNow <= end)
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    Adapter a = Describe(ni, hardware, none);
                    if (a.IsHotspot && a.Ip != null)
                    {
                        if (polls > 0) Log.Info("HotspotAdapter " + a.Name + "#" + a.Index + " ip=" + a.Ip + " polls=" + polls);
                        return a;
                    }
                }
                polls++;
                Thread.Sleep(polls <= 10 ? 200 : 400);
            }
            Log.Error("HotspotAdapter not found after 8s");
            throw new ShareException("err_hotspot_adapter");
        }

        // ------------------------------------------------------------------ Internet Connection Sharing (ICS)

        const int IcsPublic = 0, IcsPrivate = 1;

        sealed class IcsConnection
        {
            public string Id;
            public string Name;
            public object Config;   // INetSharingConfiguration
            public bool Shared { get { return (bool)Get(Config, "SharingEnabled"); } }
            public int Role { get { return Convert.ToInt32(Get(Config, "SharingConnectionType")); } }
            public void Enable(int role) { Call(Config, "EnableSharing", role); }
            public void Disable() { Call(Config, "DisableSharing"); }
        }

        static object Get(object com, string name, params object[] args)
        {
            return Invoke(com, name, BindingFlags.GetProperty, args);
        }

        static object Call(object com, string name, params object[] args)
        {
            return Invoke(com, name, BindingFlags.InvokeMethod, args);
        }

        static object Invoke(object com, string name, BindingFlags kind, object[] args)
        {
            try { return com.GetType().InvokeMember(name, kind, null, com, args); }
            catch (TargetInvocationException e) { throw e.InnerException ?? e; }
        }

        static List<IcsConnection> IcsConnections()
        {
            Type t = Type.GetTypeFromProgID("HNetCfg.HNetShare");
            if (t == null) throw new ShareException("err_ics_missing");
            object manager = Activator.CreateInstance(t);
            if (!(bool)Get(manager, "SharingInstalled")) throw new ShareException("err_ics_missing");
            var list = new List<IcsConnection>();
            foreach (object conn in (IEnumerable)Get(manager, "EnumEveryConnection"))
            {
                object props = Get(manager, "NetConnectionProps", conn);
                list.Add(new IcsConnection
                {
                    Id = NormalizeId(Get(props, "Guid") as string),
                    Name = Get(props, "Name") as string,
                    Config = Get(manager, "INetSharingConfigurationForINetConnection", conn)
                });
            }
            return list;
        }

        const string IcsRegPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\SharedAccess";
        const string IcsSvcPath = @"SYSTEM\CurrentControlSet\Services\icssvc\Settings";
        const string OrigPreferredKey = "origPreferredPublicHex";

        /// <summary>
        /// Windows Mobile Hotspot (icssvc) stores its preferred Internet source as a 16-byte
        /// little-endian GUID here. Windows 11 resets legacy ICS/COM changes back to this adapter,
        /// so the hotspot must be told to use the VPN as its public interface before starting.
        /// </summary>
        static byte[] ReadPreferredPublic()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(IcsSvcPath))
                {
                    byte[] v = k == null ? null : k.GetValue("PreferredPublicInterface") as byte[];
                    return v != null && v.Length == 16 ? v : null;
                }
            }
            catch (Exception) { return null; }
        }

        static string Hex(byte[] b)
        {
            return b == null ? "" : BitConverter.ToString(b).Replace("-", "");
        }

        static byte[] FromHex(string hex)
        {
            if (string.IsNullOrEmpty(hex) || hex.Length != 32) return null;
            var b = new byte[16];
            for (int i = 0; i < 16; i++) b[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return b;
        }

        static void SetPreferredPublic(Adapter vpn)
        {
            Guid g;
            if (vpn == null || !Guid.TryParse(vpn.Id, out g)) return;
            byte[] cur = ReadPreferredPublic();
            byte[] want = g.ToByteArray(); // .NET GUID bytes are little-endian, matching icssvc
            if (cur != null && Hex(cur) == Hex(want)) return;
            if (Settings.Get(OrigPreferredKey, null) == null && cur != null)
                Settings.Set(OrigPreferredKey, Hex(cur));
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey(IcsSvcPath, true))
            {
                if (k == null) throw new ShareException("err_ics_enable", "cannot open icssvc settings");
                k.SetValue("PreferredPublicInterface", want, RegistryValueKind.Binary);
                Log.Info("PreferredPublic " + Hex(cur) + " -> " + Hex(want) + " (" + vpn.Name + "#" + vpn.Index + ")");
            }
        }

        static void RestorePreferredPublic()
        {
            string saved = Settings.Get(OrigPreferredKey, null);
            byte[] orig = FromHex(saved);
            if (orig == null) return;
            try
            {
                using (RegistryKey k = Registry.LocalMachine.CreateSubKey(IcsSvcPath, true))
                    if (k != null) k.SetValue("PreferredPublicInterface", orig, RegistryValueKind.Binary);
                Log.Info("PreferredPublic restored -> " + Hex(orig));
            }
            catch (Exception e) { Log.Warn("PreferredPublic restore failed: " + e.Message); }
            Settings.Set(OrigPreferredKey, null);
        }

        static void ReadIcsRegistry(Snapshot s)
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(IcsRegPath))
                {
                    if (k == null) return;
                    object pub = k.GetValue("PublicIndex"), priv = k.GetValue("PrivateIndex");
                    if (pub is int) s.IcsPublicIndex = (int)pub;
                    if (priv is int) s.IcsPrivateIndex = (int)priv;
                }
            }
            catch (Exception) { }
        }

        static void WriteIcsRegistry(Adapter from, Adapter to)
        {
            using (RegistryKey k = Registry.LocalMachine.CreateSubKey(IcsRegPath, true))
            {
                if (k == null) throw new ShareException("err_ics_enable", "cannot open ICS registry key");
                k.SetValue("PublicIndex", from.Index, RegistryValueKind.DWord);
                k.SetValue("PrivateIndex", to.Index, RegistryValueKind.DWord);
            }
        }

        static void ReadIcs(Snapshot s)
        {
            ReadIcsRegistry(s);
            if (!IsAdmin()) return;
            try
            {
                foreach (IcsConnection c in IcsConnections())
                {
                    if (!c.Shared) continue;
                    Adapter a = Match(s, c);
                    string id = a != null ? a.Id : c.Id;
                    if (c.Role == IcsPublic) s.IcsPublicId = id; else s.IcsPrivateId = id;
                }
                s.IcsReadable = true;
            }
            catch (ShareException) { }
            catch (COMException) { }
        }

        static Adapter Match(Snapshot s, IcsConnection c)
        {
            return s.ById(c.Id) ?? s.All.FirstOrDefault(a => a.Name == c.Name);
        }

        static IcsConnection FindOrNull(List<IcsConnection> list, Adapter a)
        {
            return list.FirstOrDefault(x => x.Id == a.Id) ?? list.FirstOrDefault(x => x.Name == a.Name);
        }

        static IcsConnection Find(List<IcsConnection> list, Adapter a)
        {
            IcsConnection c = FindOrNull(list, a);
            if (c == null) throw new ShareException("err_ics_adapter", a.Name);
            return c;
        }

        static void ShareWithIcs(Adapter from, Adapter to)
        {
            EnsureSharingService(false);
            try { TryShare(from, to); }
            catch (COMException e) { throw new ShareException("err_ics_enable", "0x" + e.ErrorCode.ToString("X8") + " " + e.Message.Trim()); }
        }

        static string ComErr(COMException e)
        {
            return "0x" + e.ErrorCode.ToString("X8");
        }

        /// <summary>
        /// Enables ICS from the VPN to the hotspot adapter.
        /// Windows 11's legacy HNetCfg.HNetShare sometimes omits Wi-Fi Direct Virtual Adapters,
        /// and icssvc rewrites ICS indexes when its SharedAccess service restarts. We therefore
        /// restart before writing, then synchronize the ICS interface indexes directly.
        /// </summary>
        static void TryShare(Adapter from, Adapter to)
        {
            Log.Info("TryShare from=" + from.Name + "#" + from.Index + " to=" + to.Name + "#" + to.Index);
            List<IcsConnection> list = IcsConnections();
            Log.Info("ICS COM entries=" + list.Count + " [" +
                     string.Join("; ", list.Select(c => c.Name + "=" + c.Shared + "/" + c.Role)) + "]");
            string errors = "";
            foreach (IcsConnection c in list)
            {
                if (!c.Shared) continue; // Windows allows one shared connection at a time
                try { c.Disable(); Log.Info("ICS disable " + c.Name); }
                catch (COMException e) { errors += " disable:" + ComErr(e); Log.Warn("ICS disable " + c.Name + " failed " + ComErr(e)); }
            }

            IcsConnection src = FindOrNull(list, from);
            IcsConnection dst = FindOrNull(list, to);
            bool needRestart = false;
            Log.Info("ICS match src=" + (src == null ? "absent" : src.Name) + " dst=" + (dst == null ? "absent" : dst.Name));

            try
            {
                if (src != null) { src.Enable(IcsPublic); Log.Info("ICS enable public " + src.Name); }
                else needRestart = true;
            }
            catch (COMException e) { needRestart = true; errors += " src:" + ComErr(e); Log.Warn("ICS enable public failed " + ComErr(e)); }
            try
            {
                if (dst != null) { dst.Enable(IcsPrivate); Log.Info("ICS enable private " + dst.Name); }
                else needRestart = true;
            }
            catch (COMException e) { needRestart = true; errors += " dst:" + ComErr(e); Log.Warn("ICS enable private failed " + ComErr(e)); }

            // Never restart SharedAccess after writing the registry: the service clears the indexes on start.
            if (needRestart)
            {
                Log.Info("SharedAccess restart needed");
                EnsureSharingService(true);
                list = IcsConnections();
                src = FindOrNull(list, from);
                dst = FindOrNull(list, to);
                try { if (src != null) { src.Enable(IcsPublic); Log.Info("ICS enable public(2) " + src.Name); } }
                catch (COMException e) { errors += " src2:" + ComErr(e); Log.Warn("ICS enable public(2) failed " + ComErr(e)); }
                try { if (dst != null) { dst.Enable(IcsPrivate); Log.Info("ICS enable private(2) " + dst.Name); } }
                catch (COMException e) { errors += " dst2:" + ComErr(e); Log.Warn("ICS enable private(2) failed " + ComErr(e)); }
            }

            WriteIcsRegistry(from, to);
            Log.Info("ICS registry written " + from.Index + "/" + to.Index);
            // icssvc can settle the binding asynchronously right after tethering starts.
            var reg = new Snapshot();
            for (int i = 0; i < 8; i++)
            {
                ReadIcsRegistry(reg);
                if (reg.IcsPublicIndex == from.Index && reg.IcsPrivateIndex == to.Index) break;
                Thread.Sleep(250);
            }

            List<IcsConnection> check = IcsConnections();
            IcsConnection a = FindOrNull(check, from), b = FindOrNull(check, to);
            string detail = "COM=" + (a == null ? "absent" : a.Shared + "/" + a.Role) + "," + (b == null ? "absent" : b.Shared + "/" + b.Role) +
                            " REG=" + reg.IcsPublicIndex + "/" + reg.IcsPrivateIndex +
                            " WANT=" + from.Index + "/" + to.Index + errors;
            if (reg.IcsPublicIndex != from.Index || reg.IcsPrivateIndex != to.Index)
            {
                Log.Error("ICS verify failed " + detail);
                throw new ShareException("err_ics_verify", detail);
            }
            Log.Info("ICS verify OK " + detail);
        }

        static void EnsureSharingService(bool restart)
        {
            try
            {
                using (var svc = new ServiceController("SharedAccess"))
                {
                    if (restart && svc.Status == ServiceControllerStatus.Running && svc.CanStop)
                    {
                        Log.Info("SharedAccess stopping");
                        svc.Stop();
                        svc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20));
                        svc.Refresh();
                    }
                    if (svc.Status == ServiceControllerStatus.Stopped)
                    {
                        Log.Info("SharedAccess starting");
                        svc.Start();
                        svc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
                    }
                }
            }
            catch (InvalidOperationException e) { throw new ShareException("err_ics_service", Inner(e)); }
            catch (System.ServiceProcess.TimeoutException e) { throw new ShareException("err_ics_service", e.Message); }
        }

        static string Inner(Exception e) { return e.InnerException != null ? e.InnerException.Message : e.Message; }

        // ------------------------------------------------------------------ what the buttons do

        public static bool IsAdmin()
        {
            using (var id = System.Security.Principal.WindowsIdentity.GetCurrent())
                return new System.Security.Principal.WindowsPrincipal(id)
                    .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }

        public static Adapter ResolveRoute(Snapshot s, string route)
        {
            if (route == ShareRequest.Auto) return s.DetectedVpn;
            if (route == ShareRequest.Direct) return s.Physical;
            return s.Vpns.FirstOrDefault(v => v.Id == route);
        }

        /// <summary>
        /// True when the hotspot, its AP settings, ICS binding and preferred VPN source already
        /// match the request. Rebuilding a healthy session on this Windows 11 build requires a
        /// SharedAccess restart that drops the hotspot virtual adapter and costs ~30 seconds.
        /// </summary>
        static bool SameId(string a, string b) { return NormalizeId(a) == NormalizeId(b); }

        static bool AlreadySharing(Snapshot s, NetworkOperatorTetheringManager tm, Adapter from, Adapter spot, ShareRequest r)
        {
            if (tm == null || tm.TetheringOperationalState != TetheringOperationalState.On) return false;
            if (!s.HotspotOn || !s.IcsReadable || spot == null || spot.Ip == null) return false;
            if (s.Ssid != r.Ssid.Trim() || s.Passphrase != r.Passphrase) return false;
            string band = Settings.Get("hotspotBand", "2.4");
            TetheringWiFiBand wantBand = band == "5" ? TetheringWiFiBand.FiveGigahertz
                                       : band == "auto" ? TetheringWiFiBand.Auto
                                       : TetheringWiFiBand.TwoPointFourGigahertz;
            if (s.HotspotBand != wantBand.ToString()) return false;
            if (s.HotspotAuth != TetheringWiFiAuthenticationKind.Wpa2.ToString()) return false;
            // Registry must bind the exact VPN source to the hotspot adapter, and COM must
            // confirm the public side is that VPN. Windows 11 omits the private side from
            // HNetCfg.HNetShare on this hardware, so IcsPrivateId is allowed to be absent.
            if (s.IcsPublicIndex != from.Index || s.IcsPrivateIndex != spot.Index) return false;
            if (!SameId(s.IcsPublicId, from.Id)) return false;
            // icssvc must already prefer this VPN as the hotspot's Internet source.
            byte[] pref = ReadPreferredPublic();
            Guid g;
            if (!Guid.TryParse(from.Id, out g)) return false;
            return pref != null && Hex(pref) == Hex(g.ToByteArray());
        }

        /// <summary>
        /// Shares the chosen connection. If a VPN was asked for and none is connected, nothing is changed:
        /// devices are never moved to the direct connection by accident.
        /// </summary>
        public static void Apply(ShareRequest r, out Adapter from, out Adapter to)
        {
            if (!IsAdmin()) throw new ShareException("err_admin");
            Snapshot s = TakeSnapshot();
            bool direct = r.Route == ShareRequest.Direct;
            from = ResolveRoute(s, r.Route);
            Log.Info("Apply route=" + r.Route + " output=" + r.Output + " from=" + (from == null ? "none" : from.Name + "#" + from.Index) +
                     " physical=" + (s.Physical == null ? "none" : s.Physical.Name + "#" + s.Physical.Index) +
                     " wifiPin=" + (Settings.Get("hotspotWifi", "") ?? "auto"));
            if (from == null) { Log.Error("Apply aborted: no source"); throw new ShareException(direct ? "err_no_internet" : "err_no_vpn"); }

            if (r.Output == ShareRequest.Hotspot)
            {
                CheckHotspotRequest(s, r);
                // Idempotent fast path: if the hotspot, ICS binding and VPN source already
                // match the request, avoid tearing down and rebuilding a working session.
                // On this Windows 11 build every full rebuild needs a SharedAccess restart
                // that drops the hotspot adapter and costs ~30 seconds.
                Adapter activeSpot = s.All.FirstOrDefault(a => a.IsHotspot && a.Ip != null);
                if (!direct && from.IsVpn && AlreadySharing(s, HotspotManager(s.Physical), from, activeSpot, r))
                {
                    State.Save(from.Id, ShareRequest.Hotspot);
                    to = activeSpot;
                    Log.Info("Apply no-op: already sharing " + from.Name + "#" + from.Index + " -> " + to.Name + "#" + to.Index);
                    return;
                }
                // An old ICS pair would keep the hotspot from starting cleanly.
                foreach (IcsConnection c in IcsConnections()) if (c.Shared) c.Disable();
                // Point Mobile Hotspot's Internet source at the VPN before starting it.
                if (!direct && from.IsVpn) SetPreferredPublic(from);
                State.Save(from.Id, ShareRequest.Hotspot);
                try
                {
                    StartHotspot(s, r);
                    to = WaitForHotspotAdapter();
                    if (!direct)
                    {
                        ShareWithIcs(from, to);
                        // Restarting SharedAccess (or switching the ICS source) can make icssvc
                        // drop the hotspot or its virtual adapter even while WinRT still reports On.
                        // Verify the actual hotspot adapter before declaring success, otherwise a
                        // phone can connect and immediately lose internet.
                        bool ready = false;
                        for (int attempt = 0; attempt < 4; attempt++)
                        {
                            NetworkOperatorTetheringManager tm = HotspotManager(s.Physical);
                            Adapter spot = TryHotspotAdapter(4);
                            if (tm != null && tm.TetheringOperationalState == TetheringOperationalState.On
                                && spot != null && spot.Index == to.Index)
                            {
                                ready = true;
                                break;
                            }
                            Log.Info("Hotspot or its adapter dropped after routing, restarting (attempt " + (attempt + 1) +
                                     ") state=" + (tm == null ? "none" : tm.TetheringOperationalState.ToString()) +
                                     " adapter=" + (spot == null ? "none" : spot.Name + "#" + spot.Index));
                            try
                            {
                                StartHotspot(s, r);
                                spot = WaitForHotspotAdapter();
                                to = spot;
                                WriteIcsRegistry(from, to);
                            }
                            catch (ShareException e)
                            {
                                Log.Warn("Hotspot restart attempt " + (attempt + 1) + " failed: " + e.Message);
                            }
                            Thread.Sleep(800);
                        }
                        NetworkOperatorTetheringManager finalTm = HotspotManager(s.Physical);
                        if (finalTm == null || finalTm.TetheringOperationalState != TetheringOperationalState.On)
                            throw new ShareException("err_hotspot_start", "stopped after routing");
                        Adapter finalSpot = WaitForHotspotAdapter();
                        if (finalSpot.Index != to.Index)
                            throw new ShareException("err_hotspot_adapter",
                                "final adapter " + finalSpot.Name + "#" + finalSpot.Index + " != " + to.Name + "#" + to.Index);
                        if (!ready)
                            Log.Warn("Hotspot recovered after routing retries; adapter=" + finalSpot.Name + "#" + finalSpot.Index);
                        var reg = new Snapshot();
                        ReadIcsRegistry(reg);
                        if (reg.IcsPublicIndex != from.Index || reg.IcsPrivateIndex != to.Index)
                        {
                            WriteIcsRegistry(from, to);
                            ReadIcsRegistry(reg);
                            if (reg.IcsPublicIndex != from.Index || reg.IcsPrivateIndex != to.Index)
                                throw new ShareException("err_ics_verify",
                                    "after restart REG=" + reg.IcsPublicIndex + "/" + reg.IcsPrivateIndex +
                                    " WANT=" + from.Index + "/" + to.Index);
                        }
                    }
                }
                catch (Exception e)
                {
                    Log.Exception(e);
                    // Don't leave a hotspot running that bypasses the VPN.
                    try { Stop(); } catch (Exception) { } // the first error is the one worth reporting
                    throw;
                }
                Log.Info("Apply OK " + from.Name + "#" + from.Index + " -> " + to.Name + "#" + to.Index);
            }
            else
            {
                to = s.LanOutputs.FirstOrDefault(a => a.Id == r.Output);
                if (to == null) throw new ShareException("err_no_output");
                if (State.Output == ShareRequest.Hotspot && s.HotspotOn) StopHotspot(HotspotManager(s.Physical));
                State.Save(from.Id, to.Id);
                ShareWithIcs(from, to);
            }
        }

        /// <summary>Turns off what this app turned on. Sharing that was set up elsewhere is left alone.</summary>
        public static bool Stop()
        {
            if (!IsAdmin()) throw new ShareException("err_admin");
            string source = State.Source, output = State.Output;
            Log.Info("Stop source=" + (source ?? "none") + " output=" + (output ?? "none"));
            if (source == null || output == null) return false;
            Snapshot s = TakeSnapshot();
            foreach (IcsConnection c in IcsConnections())
            {
                if (!c.Shared) continue;
                Adapter a = Match(s, c);
                string id = a != null ? a.Id : c.Id;
                if (id == source || id == output || (output == ShareRequest.Hotspot && a != null && a.IsHotspot)) c.Disable();
            }
            if (output == ShareRequest.Hotspot && s.HasWifi && s.HotspotOn) StopHotspot(HotspotManager(s.Physical));
            // Clear stale ICS indexes so Windows never leaves a half-configured shared pair behind.
            try
            {
                using (RegistryKey k = Registry.LocalMachine.CreateSubKey(IcsRegPath, true))
                {
                    if (k != null)
                    {
                        k.SetValue("PublicIndex", unchecked((int)0xFFFFFFFF), RegistryValueKind.DWord);
                        k.SetValue("PrivateIndex", unchecked((int)0xFFFFFFFF), RegistryValueKind.DWord);
                    }
                }
            }
            catch (Exception) { }
            RestorePreferredPublic();
            State.Clear();
            return true;
        }

        /// <summary>True when Windows is really sharing the adapter this app was asked to share, and it is connected.</summary>
        public static bool IsActive(Snapshot s)
        {
            if (State.Source == null) return false;
            Adapter source = s.ById(State.Source);
            if (source == null || !source.Up) return false;
            if (State.Output == ShareRequest.Hotspot)
            {
                if (!s.HotspotOn) return false;
                if (!source.IsVpn) return s.IcsPublicIndex == -1 || s.IcsPublicIndex == source.Index;
                Adapter byReg = s.All.FirstOrDefault(a => a.Index == s.IcsPrivateIndex);
                bool regOk = s.IcsPublicIndex == source.Index && byReg != null && byReg.IsHotspot;
                if (regOk) return true;
                Adapter spot = s.ById(s.IcsPrivateId);
                return s.IcsPublicId == source.Id && spot != null && spot.IsHotspot;
            }
            return s.IcsPublicIndex == source.Index || (s.IcsPublicId == source.Id && s.IcsPrivateId == State.Output);
        }

        /// <summary>Diagnostics text for --snapshot: ICS COM table, registry indexes and hotspot state.</summary>
        public static string Diagnostics()
        {
            Snapshot s = TakeSnapshot();
            var b = new StringBuilder();
            b.AppendLine("admin=" + IsAdmin() + " icsComReadable=" + s.IcsReadable);
            b.AppendLine("icsRegistry public=" + s.IcsPublicIndex + " private=" + s.IcsPrivateIndex);
            byte[] pref = ReadPreferredPublic();
            b.AppendLine("preferredPublic=" + (pref == null ? "none" : Hex(pref)) +
                         " origSaved=" + (Settings.Get(OrigPreferredKey, null) ?? "none"));
            b.AppendLine("physical=" + (s.Physical == null ? "none" : s.Physical.Name + "#" + s.Physical.Index));
            Adapter goHost = GoHostAdapter(s);
            b.AppendLine("goHost=" + (goHost == null ? "unknown" : goHost.Name + " " + goHost.Description + " " + goHost.Mac));
            b.AppendLine("detectedVpn=" + (s.DetectedVpn == null ? "none" : s.DetectedVpn.Name + "#" + s.DetectedVpn.Index));
            b.AppendLine("hotspotOn=" + s.HotspotOn + " ssid=" + s.Ssid + " clients=" + s.HotspotClients +
                         " band=" + s.HotspotBand + " auth=" + s.HotspotAuth +
                         " wantBand=" + Settings.Get("hotspotBand", "2.4") +
                         " airBand=" + (s.HotspotAirBand.Length == 0 ? "unknown" : s.HotspotAirBand + " ch" + s.HotspotAirChannel) +
                         " mismatch=" + BandMismatch(s));
            b.AppendLine("dnsServers=" + string.Join(", ", s.DnsServers.ToArray()) +
                         " physicalDns=" + (s.PhysicalDns == "" ? "-" : s.PhysicalDns) +
                         " vpnDns=" + (s.VpnDns == "" ? "-" : s.VpnDns) +
                         " dnsLeakRisk=" + s.DnsLeak);
            if (IsAdmin())
            {
                try
                {
                    foreach (IcsConnection c in IcsConnections())
                        b.AppendLine("  ICS: " + c.Name + " | " + c.Id + " | shared=" + c.Shared + " role=" + c.Role);
                }
                catch (Exception e) { b.AppendLine("  ICS enumeration error: " + e.Message); }
            }
            foreach (Adapter a in s.All)
                b.AppendLine("  ADAPTER: " + a.Name + " | " + a.Description + " | idx=" + a.Index + " up=" + a.Up + " ip=" + (a.Ip ?? "-"));
            return b.ToString();
        }

        /// <summary>Read-only DNS exposure report; never modifies DNS, proxy or VPN settings.</summary>
        public static string DnsReport()
        {
            Snapshot s = TakeSnapshot();
            Adapter src = State.Source == null ? null : s.ById(State.Source);
            var b = new StringBuilder();
            b.AppendLine("Sharing source: " + (src == null ? "none" : src.Name + "#" + src.Index));
            b.AppendLine("Physical adapter: " + (s.Physical == null ? "none" : s.Physical.Name + "#" + s.Physical.Index));
            b.AppendLine("Physical DNS: " + (s.PhysicalDns.Length == 0 ? "(none)" : s.PhysicalDns));
            b.AppendLine("VPN DNS: " + (s.VpnDns.Length == 0 ? "(none)" : s.VpnDns));
            b.AppendLine("All adapter DNS: " + (s.DnsServers.Count == 0 ? "(none)" : string.Join(", ", s.DnsServers.ToArray())));
            b.AppendLine(s.DnsLeak
                ? "RISK: an operator DNS is configured on the internet adapter; ICS can forward hotspot DNS to it."
                : "OK: no operator DNS found on the internet adapter.");
            return b.ToString();
        }

        /// <summary>One watchdog pass: restore sharing that this app owns if Windows dropped it.</summary>
        public static string WatchdogTick()
        {
            if (State.Source == null) return "idle";
            Snapshot s = TakeSnapshot();
            Adapter src = s.ById(State.Source);
            if (src == null || !src.Up) return "source-gone";
            if (IsActive(s)) return "ok";
            var r = new ShareRequest
            {
                Route = State.Source,
                Output = State.Output,
                Ssid = s.Ssid.Length > 0 ? s.Ssid : "fenpig",
                Passphrase = s.Passphrase,
                HotspotWifiId = Settings.Get("hotspotWifi", ""),
                KillSwitch = Settings.Get("killSwitch", "1") == "1"
            };
            Log.Info("Watchdog: sharing lost, restoring " + State.Source + " -> " + State.Output);
            Adapter from, to;
            Apply(r, out from, out to);
            return "restored " + from.Name + "#" + from.Index + " -> " + to.Name + "#" + to.Index;
        }

        /// <summary>The physical Wi-Fi card that actually hosts the Wi-Fi Direct GO virtual adapter.
        /// Windows derives the GO MAC from the host card's MAC (usually last byte + 1).</summary>
        public static Adapter GoHostAdapter(Snapshot s)
        {
            Adapter v = s.All.FirstOrDefault(a => a.IsHotspot && a.Mac.Length == 12);
            if (v == null) return null;
            byte[] go = Enumerable.Range(0, 6).Select(i => Convert.ToByte(v.Mac.Substring(i * 2, 2), 16)).ToArray();
            foreach (Adapter a in s.All.Where(x => x.Hardware && x.IsWifi && x.Mac.Length == 12))
            {
                byte[] mac = Enumerable.Range(0, 6).Select(i => Convert.ToByte(a.Mac.Substring(i * 2, 2), 16)).ToArray();
                bool sameFirst5 = true;
                for (int i = 0; i < 5; i++) if (mac[i] != go[i]) sameFirst5 = false;
                if (!sameFirst5) continue;
                int diff = Math.Abs((int)go[5] - (int)mac[5]);
                if (diff <= 8 || diff >= 248) return a;
            }
            return null;
        }

    }

    /// <summary>Remembers what the app turned on, so Stop and the uninstaller undo exactly that.</summary>
    public static class State
    {
        public static string Source { get { return Settings.Get("activeSource", null); } }
        public static string Output { get { return Settings.Get("activeOutput", null); } }
        public static void Save(string source, string output)
        {
            Settings.Set("activeSource", source);
            Settings.Set("activeOutput", output);
        }
        public static void Clear() { Settings.Set("activeSource", null); Settings.Set("activeOutput", null); }
    }

    /// <summary>
    /// Settings live in %LOCALAPPDATA%\VpnWifiShare\settings.ini so they always belong to the same
    /// Windows user profile and survive UAC elevation, updates and reinstalls. Legacy values in
    /// %LOCALAPPDATA%\TailsShare\settings.ini and HKCU\Software\ShareVPN are migrated once on first
    /// run. Hotspot passwords are never stored here.
    /// </summary>
    public static class Settings
    {
        const string RegPath = @"Software\ShareVPN";
        static readonly object Sync = new object();
        static Dictionary<string, string> cache;

        public static string FilePath
        {
            get
            {
                return System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "VpnWifiShare", "settings.ini");
            }
        }

        static Dictionary<string, string> Load()
        {
            if (cache != null) return cache;
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string path = FilePath;
            try
            {
                if (System.IO.File.Exists(path))
                {
                    foreach (string raw in System.IO.File.ReadAllLines(path, Encoding.UTF8))
                    {
                        string line = raw.TrimEnd('\r', '\n');
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1);
                    }
                }
                else
                {
                    // One-time migration from the legacy 1.1.x settings folder.
                    string legacy = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "TailsShare", "settings.ini");
                    if (System.IO.File.Exists(legacy))
                    {
                        foreach (string raw in System.IO.File.ReadAllLines(legacy, Encoding.UTF8))
                        {
                            string line = raw.TrimEnd('\r', '\n');
                            int eq = line.IndexOf('=');
                            if (eq <= 0) continue;
                            values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1);
                        }
                    }
                    else
                    {
                        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RegPath))
                        {
                            if (k != null)
                                foreach (string name in k.GetValueNames())
                                {
                                    string v = k.GetValue(name) as string;
                                    if (v != null) values[name] = v;
                                }
                        }
                    }
                    Save(values);
                }
            }
            catch (Exception) { }
            cache = values;
            return cache;
        }

        static void Save(Dictionary<string, string> values)
        {
            string path = FilePath;
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            string tmp = path + ".tmp";
            var sb = new StringBuilder();
            foreach (var kv in values.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
                sb.Append(kv.Key).Append('=').Append(kv.Value).Append("\r\n");
            System.IO.File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
            if (System.IO.File.Exists(path)) System.IO.File.Replace(tmp, path, null);
            else System.IO.File.Move(tmp, path);
        }

        public static string Get(string name, string fallback)
        {
            lock (Sync)
            {
                string v;
                return Load().TryGetValue(name, out v) ? v : fallback;
            }
        }

        public static void Set(string name, string value)
        {
            lock (Sync)
            {
                var values = Load();
                if (value == null) values.Remove(name);
                else values[name] = value;
                try { Save(values); }
                catch (Exception) { } // settings must never prevent sharing from working
            }
        }
    }
}
