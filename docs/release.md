# 构建与发行

> 类型：活文档 ｜ 最后核对：2026-12-25
> 范围：应用身份、版本号、构建方式、上线口径、TapTap 配置与 git 纪律。玩法与规格见 `gameplay.md` / `specs/`。
> 代码：`ProjectSettings/ProjectSettings.asset`、`Assets/Editor/CliBuild.cs`、`Assets/Scripts/Game/Services/TapService.cs`、`Assets/Scripts/Game/Screens/HomeScreen.cs`

## 1. 应用身份

| 项 | 值 |
| --- | --- |
| 游戏名 | 第九张史莱姆牌（`productName`） |
| 发行渠道 | TapTap（仅此渠道） |
| 开发者 | TapTap 开发者 **275988**（个人 · 郭峰） |
| App ID | **818915** |
| 包名 | `com.govexun.dot`（`applicationIdentifier.Android`） |
| 线上版本 | **6.12.1 / 15**（`bundleVersion` = 6.12.1，`AndroidBundleVersionCode` = 15） |
| 游戏内显示版本 | 主界面右下角 `v7.0.0`（`HomeScreen.cs` 的版本 Label） |
| 下一节点 | 新春×一周年版本，目标上线 **2027-02-01**（见 `specs/spring-anniversary-plan.md`） |

- 包名与 App ID 已发布，**不可修改**。
- TapTap 商店简介/描述口径：登录依赖 TapTap SDK，不写「断网可玩」。`TapService.CanEnterGame = IsLoggedIn || LocalDebugMode`，`LocalDebugMode` 只用于本地无 SDK 调试。
- 成就通过 TapTap 成就接口上报（`TapService.ReportAchievement`，在 `GameApp.ReportAchievement` 里触发）。

## 2. 版本号

- `ProjectSettings/ProjectSettings.asset` 的 `bundleVersion`（语义版本）与 `AndroidBundleVersionCode`（整数，每次发版 +1）都要改。
- 改版本号时注意编辑器内存里的 `PlayerSettings` 与磁盘上的 `ProjectSettings.asset` 要一致：只改磁盘或只改内存都会被下一次保存覆盖，改完两个入口都要复核。
- 游戏内主界面显示的版本字符串在 `HomeScreen.cs`，与对外版本对齐（当前显示 v7.0.0，商店包版本仍是 6.12.1/15；发 7.0 包时同步两者）。
- `ProjectSettings/ProjectSettings.asset` 常被编辑器自动改动（如 `runInBackground`），非版本/包配置的自动差异不要混进功能提交。

## 3. 构建（Android / IL2CPP）

- 唯一构建场景：`Assets/GameRes/Scenes/Main.unity`（`EditorBuildSettings` 只启用它）。
- 编辑器菜单入口：`Tools/Build/Android (CLI)`（`Slime.DevTools.CliBuild.Android`）。命令行等价调用：

  ```bash
  Unity.exe -batchmode -quit -executeMethod Slime.DevTools.CliBuild.Android -logFile <log>
  ```

  构建进度看日志里的 `[CliBuild] result=... output=... sizeMB=... elapsed=...`；失败时 batchmode 退出码 1。
- 产物路径：`EditorUserBuildSettings.GetBuildLocation(BuildTarget.Android)`，当前为 `Builds/A/第九张史莱姆牌.apk`。
- 签名：只使用 Android 官方 debug keystore，口令 `android/android`，仅在构建进程内存里设置，不写回 `ProjectSettings`。
- **不要用 MCP 的 `execute_code` 触发 Android 构建**：MCP 触发时 bee 派发给 clang 的子进程会被挂起（CPU 为 0），构建卡在最后几个目标。走上面的 batchmode 命令。
- 构建脚本自身改动后先 `shadowcheck`；构建失败时读 `[CliBuild]` 与编译错误日志，先修编译再重跑。

## 4. TapTap 登录与后台配置

- SDK 位于 `Assets/TapSDK/`，登录入口在 `TapService`（`Assets/Scripts/Game/Services/TapService.cs`），登录态 `IsLoggedIn`。
- 本地调试：`LocalDebugMode` 可绕过登录（仅开发用），不要把它作为线上可用的登录口径写进商店文案。
- 商店素材生成脚本在 `.workbuddy/tools/`（`make_store_shots.ps1`、`make_square_promo*.ps1`、`store_art/`）；这些属于一次性/按需工具，不参与运行时。

## 5. git 纪律

- **只有用户明确说「push」才执行推送**。默认流程是本地提交、停下报告；提交前看 `git status`，别夹带编辑器自动改动。
- 提交范围按本次需求挑文件（`git add <具体路径>`），不用 `git add -A` 盲加。
- **禁止使用会重建工作区的 git 命令**：`git mv`、`git rm`、`git checkout --`、`git restore`、`git reset`。它们可能让被 `.gitignore` 忽略的大文件/目录从磁盘整体消失，且 git 无法恢复（工程历史有过 `assets/` 丢失）。规则：
  - 移动文件用普通 `mv`（bash）或资源管理器；
  - 删除文件先把文件移到 `.workbuddy/backup/<日期>/` 再决定是否清掉；
  - 需要确认磁盘状态时直接读文件系统，不靠 git 工作区。
- `.workbuddy/` 整体在 `.gitignore` 中（第 98 行）；`docs/` 则纳入版本管理，因此**长期知识写进 `docs/`**，不要留在 `.workbuddy/` 目录里。
- 推送前先确认远程连通性；若 `git push` 报 `schannel: failed to receive handshake`，说明是代理握手失败而非仓库/凭据问题：
  1. `git config --get http.proxy` 看配置的本地代理端口；
  2. 找当前监听的可用端口，用 `curl -s -x <proxy> -o /dev/null -w '%{http_code}' https://github.com/` 验证；
  3. 单条命令覆盖代理（不改用户全局 config）：`GIT_TERMINAL_PROMPT=0 git -c http.proxy=http://127.0.0.1:<port> -c https.proxy=http://127.0.0.1:<port> push origin main`；
  4. push 输出不可信，用 `git ls-remote origin`（或 `git ls-remote` 指定分支）确认远程实际提交。

## 6. 发版检查清单

1. `shadowcheck` 0 错 0 警；`coretest all` 为 `ALL OK`；`docscheck` 通过。
2. 版本号：`bundleVersion`、`AndroidBundleVersionCode`、主界面显示版本是否要一起更新，改后复核磁盘与编辑器内存一致。
3. 新增/改动的章节、模式、界面在实机上过一遍关键链路（参考 `tooling.md` 的跳屏键）。
4. 构建通过，产物路径与大小核对；用新包在真机验证登录、存档读写、首页、一局完整流程。
5. 更新 TapTap 商店资料（简介口径与版本一致：不写断网可玩）；`docs/` 对应活文档同步。
