# 参与贡献

欢迎提交 Issue 和 Pull Request。请遵守以下约定，让改动能被可靠地审查与合并。

## 开发前须知

- 项目使用 Windows 自带 .NET Framework 4.8 `csc.exe` 构建，**不依赖 Visual Studio 或 NuGet**。
- 编译器版本较旧：避免使用 C# 6+ 语法（字典索引初始化器、`nameof`、字符串插值、表达式体成员等）；WinForms 中也不存在 `FontStyle.SemiBold`。提交前请实际运行 `build.ps1` 与 `build-installer.ps1` 确认零警告通过（脚本开启 `/warnaserror+`）。
- 全部代码位于 `src/`（主程序）与 `installer/`（安装器），`assets/` 存放图标与 `gen_icon.py`；`installer/BuildInfo.cs` 由构建脚本自动生成，请勿手改。

## 不可逾越的边界

1. **不修改 VPN、代理、DNS 或系统网络出口设置**。DNS 相关功能只做只读检测与提示。
2. **零遥测**：不新增任何上报、外部请求或云端依赖。
3. **日志不得记录热点密码或用户凭据**；默认 512 KB 轮转。
4. `LICENSE` 中的原 MIT 版权声明与 `NOTICE.md` 合规记录必须保留；不引入 GPL/Apache 代码或第三方素材，参考思路请在 `NOTICE.md` 登记。

## 提交 PR 前的自查

- [ ] `powershell -ExecutionPolicy Bypass -File build.ps1` 与 `build-installer.ps1` 均成功
- [ ] `VpnWifiShare.exe --diag <file>` 运行正常，输出中无个人网络信息泄露到文档或测试文件
- [ ] `VpnWifiShare.exe --apply` 后 ICS 注册表与虚拟热点网卡索引一致，失败时明确报错而不是假成功
- [ ] `VpnWifiShare.exe --render <file.png>` 检查主界面与 `help` 页无遮挡、无圆角残边
- [ ] 涉及安装器的改动：验证升级保留 `settings.ini`、日志与热点配置，且回滚路径有效
- [ ] 涉及选项的改动：确认自动保存到 `%LOCALAPPDATA%\VpnWifiShare\settings.ini` 且重开恢复
- [ ] 新增文案同步更新 `src/Strings.cs` 与 `installer/Localization.cs` 的语言条目

## 报告问题

使用 Bug report 模板，尽量附上脱敏后的 `--diag` 输出（删除 SSID、网卡 GUID、IP、日志中的本机路径）与 `VpnWifiShare.log` 相关片段。涉及界面问题时请附截图。

## 审核与合并流程

- 每个 PR 自动触发两项 CI：`Privacy & license gate`（凭据、个人网络标识、许可与边界检查）与 `Build app & installer`（编译与 SHA‑256 输出）。两项必须全绿。
- `.github/CODEOWNERS` 会自动请求维护者审阅；欢迎任何人在 PR 中提出审查意见，不只限于维护者。
- 合并要求见 [`GOVERNANCE.md`](GOVERNANCE.md) 与 [`MAINTAINERS.md`](MAINTAINERS.md)：单人维护期由 owner 审阅合并；有 ≥2 位 maintainer 后启用分支保护，要求至少 1 人批准且不可自批。
- 漏洞请勿公开提交，按 [`SECURITY.md`](SECURITY.md) 走私有安全公告。

## 提交规范

提交信息使用简洁的祈使句，例如 `Fix ICS verify after routing`、`Add 2.4 GHz band mismatch hint`。一个 PR 聚焦一件事。
