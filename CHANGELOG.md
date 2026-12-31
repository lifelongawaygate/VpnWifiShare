# Changelog

## 1.2.0

- Renamed the project from `TailsShare` to `VpnWifiShare` so the name states what it does:
  share a Windows VPN connection over a Wi‑Fi hotspot. App, installer, repository, titles,
  logs and documentation are unified under the new name.
- Preserved full upgrade compatibility: existing `%LOCALAPPDATA%\TailsShare\settings.ini`
  and `HKCU\Software\ShareVPN` settings migrate automatically on first run to
  `%LOCALAPPDATA%\VpnWifiShare\settings.ini`; old logs are copied forward; the installer
  detects the legacy uninstall entry and installation directory for in-place upgrades.
- Added PR privacy/license gate (`tools/check_privacy.py`), `CODEOWNERS`, `SECURITY.md`,
  `MAINTAINERS.md` and `GOVERNANCE.md` for multi-reviewer governance.

## 1.1.5

- 修正路由后仅检查 WinRT 热点状态、未校验虚拟热点网卡是否存在的缺陷，避免热点丢失时仍报「Apply OK」导致连上即断网。
- 移除实测无效的强制 2.4 GHz / MediaTek 驱动参数功能，并将驱动参数还原为原值。
- 主程序与安装器界面统一为简约和谐风：浅灰底、纯白细边卡片、蓝色主色、无描边圆角按钮；修复按钮圆角残留与滚动条遮挡。
- 图标定为翡翠绿圆角方 + 白色开启的锁 + 绿色信号波，表达「解除 VPN 共享限制并安全广播」；安装器写入后刷新 Explorer 图标缓存。
- 修正锁梁与锁体不同心导致的视觉不对齐问题。

## 1.1.4

- 通过网卡 MAC 对应识别真正承载 Wi‑Fi Direct GO 的物理卡（`goHost=`），仅当承载卡为 MediaTek 时才允许写驱动参数，避免无效改写与重启网卡。

## 1.1.3

- 尝试通过 MediaTek P2P-GO 驱动参数强制 2.4 GHz（已验证无效，1.1.5 完整移除）。

## 1.1.2

- 使用 Windows 11 24H2+ 每会话热点配置 `TetheringOverStation`，每次启动强制重下发 AP 配置。
- 新增实际空口频段 / 信道检测与不符提示、修复指引。
- 下拉框滚轮防误触；所有选项即时保存到 `settings.ini` 并在重开时恢复。
- 安装器静默模式 `/S` 在已有全局安装时自动 UAC 提权。

## 1.1.1

- 自研单文件安装器完善：版本识别、原地升级、保留设置/日志/热点配置、SHA‑256 校验、失败回滚、卸载清理。
- 安装器窗口无级缩放与自适应，修复 `NullReferenceException` 与完成页、按钮外观问题。
- 强制管理员运行、本地日志可选开关、去上游品牌宣传。

## 1.0.0

- 基于 Share VPN for Windows（MIT）独立演化的首个版本：ICS 双校验、Kill Switch、看门狗、DNS 只读检测、热点网卡绑定。
