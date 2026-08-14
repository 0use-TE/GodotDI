# DocFX 文档系统 — AI 工作提示词

本文档供复制给其他 AI，用于在本仓库或类似 .NET 项目中正确配置、维护 DocFX 文档。  
官方文档：https://dotnet.github.io/docfx/

## 一、给 AI 的总提示词（可直接复制）

配置 DocFX 文档时，必须遵循以下规则：

1. 严格采用 DocFX 官方推荐的目录结构，不要自创扁平结构或把多个版本混在一个 toc 里。
2. `docfx.json` 位于仓库根目录；所有路径相对 `docfx.json`。
3. 根 `toc.yml` 做顶部导航（Home / Documentation 版本下拉 / API）；Documentation 用 `dropdown: true`，子项 `href` 带末尾 `/`。
4. 版本切换放在根 `toc.yml` 的下拉框里，不要用 `docs/toc.yml`（避免顶栏与侧边栏重复）。
5. `docs/` 和 `api/` 必须各自有独立的 `dest` 输出目录，避免多个 `toc.yml` 生成到同一个 `toc.html` 互相覆盖。
6. `api/` 是 docfx metadata 构建产物，不要提交 Git；CI 每次 `docfx docfx.json` 会重新生成。
7. `_site/` 是最终站点输出，不要提交 Git。
8. dropdown 父节点只能有 `dropdown: true` + `items`，不能同时写 `href`（会 `/undefined`）。
9. 跨版本链接在 markdown 里用 `~/docs/v1.0/...` 绝对路径，不要用 `../v1.0/...`（在 tutorials 子目录会解析错误）。
10. 根目录 `index.md` 与 `docs/index.md` 不能同时存在（都会生成 `index.html`，并行构建会文件锁冲突）。
11. 分版本文档用 `docs/v1.0/` 文件夹隔离，每版有自己的 `toc.yml` 作为侧边栏。
12. API Reference 只在根 `toc.yml` 出现一次，不要嵌进某个版本的 docs toc 里。
13. 改完配置后必须运行 `docfx docfx.json` 验证 0 error，并检查 `_site/toc.json` 里 dropdown 子项都有有效 href。
14. 本地预览：`docfx serve _site --port 8080`；构建前若 `_site` 被占用，先关浏览器 tab 或删 `_site` 再构建。
15. 不要用 DocFX groups 做多版本；用文件夹分版本 + 顶栏 dropdown。
16. 实现原理集中写在 `docs/v1.0/architecture.md`；各教程末尾用「Further Reading」链接，不要重复大段原理。

## 二、本仓库（GodotDI / Ouse.Godot.DependencyInjection）

| 项目 | 值 |
|------|-----|
| NuGet | `Ouse.Godot.DependencyInjection` **1.0.0** |
| 当前文档 | `docs/v1.0/` |
| C# 项目 | `src/Ouse.Godot.DependencyInjection/Ouse.Godot.DependencyInjection.csproj` |
| 仓库 | https://github.com/0use-TE/GodotDI |
| 打包输出 | `artifacts/*.nupkg`（gitignore） |

### 常用命令

```bash
dotnet tool update -g docfx
docfx docfx.json
docfx serve _site --port 8080

dotnet pack src/Ouse.Godot.DependencyInjection/Ouse.Godot.DependencyInjection.csproj -c Release -o artifacts
```

更新自 Crystal.Avalonia DocFX 实践；本仓库首版为 **v1.0**（仅一个 Current 版本入口）。
