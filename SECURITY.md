# Security Policy

## Supported versions

| Version | Supported |
|---|---|
| 1.1.x | Yes |
| < 1.1 | No |

## Reporting a vulnerability

请**不要**在公开 Issue、Discussion 或 Pull Request 中披露漏洞细节或 poc。
使用 GitHub 的 **Security → Report a vulnerability（Private vulnerability reporting）** 私下提交，内容包括：

- 受影响版本与 Windows 版本
- 复现步骤与影响范围（例如是否导致热点在无 VPN 保护下继续广播、是否泄露凭据或本机网络标识）
- 脱敏后的 `--diag` 输出（删除 SSID、网卡 GUID、IP、日志路径）

维护者会先确认与复现，再发布补丁和 Release，并在安全公告中致谢（可匿名）。

## Scope

- 属于本项目范围：ICS 绑定与 Kill Switch 失效、热点在无 VPN 保护时残留、日志泄露凭据或热点密码、安装器升级/回滚缺陷、供应链与构建脚本问题。
- 不属于本项目范围：VPN 服务本身、代理软件或 DNS 解析服务的配置与漏洞；本项目按设计**不修改** VPN、代理、DNS 或网络出口设置，也不会接受要求改动这些设置的「修复」。
