## 改动说明

<!-- 简要说明解决了什么问题、怎么改的 -->

## 自查清单

- [ ] `build.ps1` 与 `build-installer.ps1` 均通过（`/warnaserror+`）
- [ ] 不修改 VPN、代理、DNS 或网络出口设置
- [ ] 无遥测、无外部网络请求，日志不记录热点密码
- [ ] `--diag` / `--apply` / `--render` 回归通过
- [ ] 涉及安装器时验证升级保留设置、日志与热点配置
- [ ] 新增文案已同步 `src/Strings.cs` 与 `installer/Localization.cs`
- [ ] 未提交构建产物、个人日志或含本机网络标识的诊断文件
