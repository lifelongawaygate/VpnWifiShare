# Maintainers

## 当前维护者

- `@lifelongawaygate` — 仓库所有者，负责发布、分支保护、安全公告与最终合并。

## 职责

- 审阅 Pull Request：确认逻辑、隐私边界、许可合规与 CI 结果，不只做形式上的批准。
- 维护 `.github/CODEOWNERS` 与分支保护规则；邀请新的协作者 / maintainer。
- 处理 Security Advisory 与 Release 发布，确保安装包 SHA‑256 与 Release 说明一致。
- 在 Discussion / Issue 中保持讨论聚焦、友善，拒绝不符合项目边界的需求。

## 成为 maintainer

1. 有持续、被合并的贡献（功能、修复、文档或审阅皆可）；
2. 参与过至少若干次 PR 审阅，理解「不改 VPN/代理/DNS、零遥测、日志不记密码」的红线；
3. 由现有 maintainer 在 Issue 或 Discussion 中提名并邀请为 Collaborator（Write 权限），再视情况加入 `CODEOWNERS`。

## 审阅清单

- [ ] 两项 CI 检查（`Privacy & license gate`、`Build app & installer`）均为绿
- [ ] 未引入凭据、个人 SSID / IP / MAC / 网卡 GUID
- [ ] `LICENSE` 与 `NOTICE.md` 未被削弱，未引入 GPL / Apache 代码或素材
- [ ] 未改动 VPN、代理、DNS 或网络出口设置；无遥测或外部请求
- [ ] 热点失败时明确报错，不留无 VPN 保护的热点
- [ ] 文案同步中英（及波斯语）条目，升级保留设置与日志
