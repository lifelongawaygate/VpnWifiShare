# VpnWifiShare

> Share a Windows VPN connection over Wi‑Fi hotspot — zero telemetry, no DNS/proxy changes.

VpnWifiShare 是一个 Windows 桌面工具，把本机已连接的 VPN（TUN / 虚拟网卡）通过 Windows 移动热点共享给 Tails、手机或其他设备。它只操作 Windows ICS 与热点配置，**不修改任何 VPN、代理、DNS 或网络出口设置**。

## 功能

- **一键共享与自动校验**：切换 `icssvc` 首选公网接口，启动热点，COM + 注册表双校验 ICS 绑定；路由后重新确认虚拟热点网卡与 ICS 索引，失败即报错并停掉热点，不留无保护的热点。
- **Kill Switch**：VPN 断开时立即停止热点，避免客户端回落到直连。
- **看门狗**：UI 开关或 `--watch` 后台常驻，热点/ICS 被系统意外停止时自动恢复。
- **DNS 暴露只读检测**：状态行、`Check DNS` 与 `--dns` 报告，发现物理网卡仍指向运营商 DNS 时给出提示，但**从不擅自改 DNS**。
- **频段与空口检测**：可选 2.4 / 5 GHz + WPA2，显示实际广播频段与信道；读取空口扫描结果判断是否与请求一致。
- **设置记忆**：语言、来源/热点网卡、频段、开关、窗口大小与标签页保存在 `%LOCALAPPDATA%\VpnWifiShare\settings.ini`；热点密码只留在 Windows 热点配置中，不复制到该文件。
- **本地日志**：默认开启、可关闭，512 KB 轮转，不记录热点密码。
- **单文件安装器**：管理员提权、升级/修复/重装、静默安装 `/S`、卸载、SHA‑256 完整性校验，升级保留设置、日志与热点配置；中英双语。

## 系统要求

- Windows 10 / 11（部分每会话热点能力需要 11 24H2+）
- .NET Framework 4.8（Windows 自带，无需安装 SDK）
- 管理员权限（主程序与安装器均强制 `requireAdministrator`）

## 构建

在仓库根目录运行（只需 Windows 自带 `csc.exe`，无需 Visual Studio）：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File build-installer.ps1
```

产物为 `dist\VpnWifiShare.exe` 与 `dist\VpnWifiShare-Setup-<VERSION>.exe`。
`build.ps1 -Test` 会构建不带管理员提示的 `dist-test\VpnWifiShare.exe`，方便调试界面。
可选 `-Thumbprint <id>` 使用 Windows 证书库中的代码签名证书签名。

## 命令行

| 参数 | 说明 |
|---|---|
| `--apply` | 应用当前设置、启动共享 |
| `--stop` | 停止热点并恢复 ICS |
| `--diag <file>` | 输出适配器、ICS、热点、空口频段与 DNS 诊断 |
| `--dns <file>` | 输出 DNS 暴露只读报告 |
| `--watch [interval] [--once]` | 看门狗常驻（可指定轮询秒数或只跑一轮） |
| `--render <file.png> [help] [fa]` | 渲染界面截图（开发调试用） |

安装器参数：`/S` 静默安装或升级、`/U` 卸载、`/D=<path>` 指定目录、`/NOICONS`、`/NOSTART`、`/PURGE`、`/HELP`。

## 已知硬件限制

部分 USB Wi‑Fi 驱动在 STA+AP 并发时会让热点跟随上行频段：当上行连在 5 GHz 时，即使 Windows 已成功下发 2.4 GHz 请求，热点仍可能广播在 5 GHz。此时可靠做法是把上行 Wi‑Fi 连到 2.4 GHz 网络，或使用有线 / USB 上行。可用 `--diag` 的 `airBand=` 与 `mismatch=` 确认实际空口状态。软件无法、也不会通过改写驱动参数绕过这一限制。

## 隐私边界

- 零遥测、无网络上报；日志仅写入本机 `%LOCALAPPDATA%\VpnWifiShare\VpnWifiShare.log`。
- 不修改 VPN、代理、DNS 或系统网络出口设置；DNS 检测为只读。
- 提交 Issue 时请先检查 `--diag` 输出，去掉本机 SSID、网卡 GUID、IP 等个人网络信息。

## 参与、治理与安全

欢迎 Issue 与 PR，请先读 [`CONTRIBUTING.md`](CONTRIBUTING.md)。审核与合并规则见 [`GOVERNANCE.md`](GOVERNANCE.md)、维护者职责见 [`MAINTAINERS.md`](MAINTAINERS.md)；漏洞请按 [`SECURITY.md`](SECURITY.md) 私有报告。每个 PR 都会自动运行隐私/许可门禁（`tools/check_privacy.py`）与双构建 CI。

## 许可与致谢

以 MIT 许可分发，完整版权与许可文本见 [`LICENSE`](LICENSE)。第三方权利、参考来源与独立实现说明见 [`NOTICE.md`](NOTICE.md)。

> 源码中保留 `namespace ShareVPN` 与 `HKCU\Software\ShareVPN` 迁移键，仅用于兼容旧版用户设置的一次性迁移，不是品牌关联。
