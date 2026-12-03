# 文档索引

仓库里的过程文档统一放在 `docs/`，根目录只保留 README、LICENSE、EULA 等入口文件。

## 审计与排查记录

- [安全审计 2026-11-03](audits/SECURITY-AUDIT-2026-11-03.md)
- [项目审计 2026-11-05](audits/PROJECT-AUDIT-2026-11-05.md)
- [性能审计 2026-11-13](audits/PERFORMANCE-AUDIT-2026-11-13.md)
- [启动优化与过度设计排查](启动优化与过度设计排查.md)

## 交付说明

- [AI 助手交付说明](AI助手交付说明.md)

## 法务与合规

- [隐私政策源文件](../PrivacyPolicy.txt)（唯一事实来源，中英对照）
- [隐私政策网页版](privacy-policy.html)——由 `scripts/build-privacy-html.ps1` 从源文件生成，**不要直接编辑**
- [最终用户许可协议（使用须知 / 网络与数据收集声明）](../EULA.txt)
- [开源许可 GPL-3.0](../LICENSE)

改了 `PrivacyPolicy.txt` 之后重新生成网页版并校验：

```powershell
pwsh scripts/build-privacy-html.ps1          # 重新生成 docs/privacy-policy.html
pwsh scripts/build-privacy-html.ps1 -Check   # 只校验两者是否一致（可挂 CI）
```
