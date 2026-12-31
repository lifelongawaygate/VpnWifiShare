# VpnWifiShare — 许可与版权声明

VpnWifiShare（1.2.0 起，原名 TailsShare）以 MIT 许可分发。原版权与 MIT 许可文本完整保留于随附的 `LICENSE` 文件，
这是 MIT 许可对再分发的硬性条件，属于合规存档，不构成品牌关联、推荐或背书。

第三方权利存档（仅作合规记录）：
- 原项目：https://github.com/plaipa/windows-vpn-share
- 原版权：Copyright (c) 2026 plaipa, MIT License
- 未使用原项目的图标、安装器品牌标识或第三方素材；TailsShare 名称与图标为独立设计。
- 未使用 `Mygod/VPNHotspot`（Android）或 `selierlin/Share-SSR-V2ray` 的任何代码。
- 参考公开资料与开源社区做法（仅借鉴思路，未复制任何 GPL 代码）：
  Microsoft 官方 WinRT 文档 `NetworkOperatorTetheringSessionAccessPointConfiguration`（`TetheringOverStation`），
  以及 `sterger5/Advanced-Windows-Hotspot`（GPL-3.0）关于 `IsBandSupported` 与 `netsh wlan show wirelesscapabilities`
  的频段检测思路。以上仅借鉴公开思路，未复制任何第三方代码，本项目独立实现全部代码，保持 MIT 许可。

TailsShare 对外以独立品牌呈现：程序界面、帮助文案、安装器与“添加或删除程序”条目均只显示 TailsShare，
不宣传、不链接任何上游项目。

独立实现与改进：
1. 重写 ICS 迁移逻辑：在 Windows 11 的 `HNetCfg.HNetShare` 未枚举 Wi-Fi Direct 虚拟网卡时，
   同步 ICS 注册表接口索引并重启 SharedAccess 服务，消除 `Windows can't share this adapter`。
2. 修正 `icssvc` 首选公网接口锁定与路由后热点被停的问题，Apply 前切换首选公网接口、路由后复核并拉起热点。
3. 新增 Kill Switch：VPN 断开时立即停止热点，避免客户端回落到直连。
4. 新增可选热点物理网卡绑定（例如固定使用 USB 无线网卡）。
5. 新增 `--diag` 诊断输出与自动日志系统（可选开关，512 KB 轮转，不记录热点密码）。
6. 自研单文件安装器 `TailsShare-Setup-1.1.5.exe`（源码见 `installer/`，由 `build-installer.ps1` 构建）：
   内嵌主程序、MIT 许可与版权声明，支持中英双语、管理员提权、快捷方式、升级/修复/重装、静默安装与卸载、
   SHA-256 完整性校验；升级前先安全关闭共享与进程，保留用户设置、热点密码与日志；不捆绑任何第三方软件，
   不修改 VPN、代理或 DNS 设置。
7. 热点频段锁定为 2.4 GHz + WPA2（可选自动/5 GHz），提升 Tails 等 Linux 客户端的发现与连接兼容性。
8. 只读 DNS 暴露检测（状态行、Check DNS 按钮与 `--dns` 报告）：识别物理网卡仍指向运营商 DNS 的风险，
   不修改任何 DNS、代理或 VPN 设置。
9. 热点看门狗（UI 开关与 `--watch` 后台常驻模式）：Windows 意外停掉热点或 ICS 时自动恢复并复核。
10. 1.1.2：使用 Windows 11 24H2+ 每会话热点配置 `TetheringOverStation`，让驱动在必要时把 5 GHz 上行切换到 2.4 GHz
    而不是反过来把热点推到 5 GHz；每次启动强制重新下发 AP 配置；新增「实际广播频段 / 信道」检测与不符提示、
    「How to fix」修复指引；禁止滚轮误改下拉选项；所有选项自动保存到 `%LOCALAPPDATA%\TailsShare\settings.ini`
    （含窗口大小与标签页，迁移旧注册表设置，不保存热点密码）。
    实测结论：本机两张 Wi-Fi 网卡均由 5 GHz 上行连接驱动，Windows 已成功下发 2.4 GHz 与 `TetheringOverStation`
    会话，但驱动仍把热点广播在 5 GHz ch161；需在上游手机/路由器把 Wi-Fi 设为 2.4 GHz 或断开上行 Wi-Fi 后重新应用。
    安装器静默模式 `/S` 在已有全局安装时自动通过 UAC 提权，不修改 VPN、代理或 DNS 设置。

11. 1.1.3–1.1.4（已移除）：曾尝试通过 MediaTek P2P-GO 驱动参数强制 2.4 GHz；实机验证该方案无效，
    且重启无线网卡会导致上行断网、热点虚拟网卡丢失。1.1.4 通过 MAC 对应识别真实 GO 承载卡（`goHost=`）
    并加守卫。1.1.5 已完整删除强制 2.4 GHz 与驱动参数备份功能，并将驱动参数还原为原始值。

12. 1.1.5：修正路由后只检查 WinRT 热点状态、不检查虚拟热点网卡是否真实存在的缺陷，避免热点适配器丢失时
    仍报「Apply OK」导致手机连上即断网；主程序与安装器界面统一为简约和谐风格，修复按钮圆角残留与滚动条遮挡；
    图标最终定为翡翠绿圆角方 + 白色开启的锁 + 绿色信号波：表达「解除 VPN 共享限制并安全广播」；
    配色与扁平几何气质参考 `Mygod/VPNHotspot`（Apache-2.0）及安全盾牌/钥匙孔的通用语义，
    图形为本项目独立绘制，未复制任何第三方图标素材或代码；安装器写入后主动刷新 Explorer 图标缓存。
    本机实测结论：`netsh wlan show wirelesscapabilities` 显示 MediaTek MT7921 的 `Soft AP: Not supported`；
    Windows 将热点 GO 虚拟网卡绑定到具体物理卡，驱动在上行 5 GHz 时会跟随 5 GHz，软件无法绕过。可靠做法是将
    上行 Wi‑Fi 连到 2.4 GHz 网络，或使用有线/USB 上行。软件不做任何 VPN、代理或 DNS 改动。

13. 1.2.0：项目由 `TailsShare` 更名为 `VpnWifiShare`，使名称直接表达「把 VPN 通过 Wi‑Fi 热点共享」；
    软件、安装器、仓库、界面与文档统一新名，图标（开启的锁 + 信号波）保持不变。升级兼容：首次运行自动把
    `%LOCALAPPDATA%\TailsShare\settings.ini` 与旧注册表 `HKCU\Software\ShareVPN` 迁移到
    `%LOCALAPPDATA%\VpnWifiShare\settings.ini`，并复制旧日志；安装器识别旧卸载项与旧安装目录进行原地升级，
    保留设置、热点密码与日志。新增 PR 隐私/许可门禁、CODEOWNERS、SECURITY.md、MAINTAINERS.md 与 GOVERNANCE.md。
    上述 1.1.x 条目中的 `TailsShare-Setup-1.1.5.exe` 等名称均为当时历史名称。

MIT 许可允许使用、复制、修改、分发，只需保留原版权声明与许可文本，本程序遵守该条件。
