# 开发工具与校验

> 类型：活文档 ｜ 最后核对：2026-12-25
> 范围：编译校验、核心规则自检、Unity 编辑器实机调试与截图、DevPanel 跳屏、工程常见坑。改动规范见 `ui-style.md` 与 `README.md` 的维护约定。
> 代码：`.workbuddy/tools/`、`.workbuddy/coretest/`、`.workbuddy/artgen/`、`Assets/Editor/`

> `.workbuddy/` 被 `.gitignore` 忽略，属于本机开发工作区（工具、测试工程、生成缓存、截图、工作记忆）。它需要保留，不要清理；换机或新克隆时这些目录不随仓库恢复。

## 1. 改完代码的校验顺序

```bash
# 1) 编译校验（不需要开 Unity）
python .workbuddy/tools/shadowcheck.py

# 2) 规则自检（Core 改动必跑）
dotnet build .workbuddy/coretest -c Release
dotnet run --project .workbuddy/coretest -c Release --no-build -- all

# 3) 改到文档时
python .workbuddy/tools/docscheck.py
```

- 实机验证（Unity 编辑器）不是每次小改都必须；界面改动按 `ui-style.md` 第 9 节在关键节点实拍核对，小文案/数值微调用编译与自检即可。
- 提交前工作区只应包含本次改动；`ProjectSettings/ProjectSettings.asset` 常被编辑器自动改（如 `runInBackground`），不属于功能改动，不要顺手提交。

## 2. `shadowcheck.py`（静态编译校验）

- 用 `unity` 生成的 `Slime.Game.csproj` 里的引用路径组装一个临时工程 `.workbuddy/shadow/ShadowCheck.csproj`，按通配把 `Assets/Scripts/Core`、`Assets/Scripts/Game`、`Assets/Editor` 三层源码全部纳入编译，输出错误；不依赖编辑器是否在线，也不受 csproj 快照过期影响。
- 用法：`python .workbuddy/tools/shadowcheck.py`（只印错误）；加 `--warn` 同时印警告。
- 通过标准：`通过：0 错误，0 警告`。若失败按报错文件行号改，不要退回 `dotnet build` 原工程（原工程 csproj 只是编辑器快照，不能代表全量源码）。

## 3. `coretest`（纯 .NET 规则测试）

- 位置 `.workbuddy/coretest`，直接编译链接 `Assets/Scripts/Core` 的纯 C# 代码（Core 不引用 UnityEngine），所以无需 Unity 即可验证规则。
- 用法：

  ```bash
  dotnet build .workbuddy/coretest -c Release
  dotnet run --project .workbuddy/coretest -c Release --no-build -- <命令>
  ```

- 命令：`all` 为全量；分项有 `smoke / map / run / endless / battle / balance / duel / save / path / probe / power / synergy / glossary / role / quality / growth / exhaust / curse / summon / difficulty / hiddenboss / ban / starter`，定义见 `Program.cs` 的 `switch (command)`。
- 规则约定：
  - 改 `Glossary.cs` 词条必须与 `BattleSession` 行为一致，`glossary` 逐条校验；
  - 改存档字段（`MetaState.Serialize/Deserialize`）跑 `save`；
  - 新增机制给对应分项补断言，别只跑 `all` 不看细项。
- 输出以 `ALL OK` 结尾表示全过；新增代码要带中文注释说明规则意图。

## 4. `ucli.py`（编辑器实机调试与截图）

前提：本机 `PATH` 有 `unity` 命令、工程已安装 `com.unity.pipeline`、Unity 编辑器打开着当前工程。脚本只是把命令包成 JSON 传参，避免 shell 吃掉 C# 里的引号/分号。

| 命令 | 作用 |
| --- | --- |
| `python .workbuddy/tools/ucli.py eval "C#代码; return 值;"` | 在编辑器里执行一段 C# 并返回值 |
| `python .workbuddy/tools/ucli.py eval @.workbuddy/tmp/xx.cs` | 从文件读 C# 执行（多行、含引号的代码走这个） |
| `python .workbuddy/tools/ucli.py jump <key>` | 调用 `DevPanel.Jump(key)` 直接跳到某个测试状态 |
| `python .workbuddy/tools/ucli.py play` / `stop` | 进入 / 退出播放模式 |
| `python .workbuddy/tools/ucli.py shot <name>` | 截图存到 `.workbuddy/shots/<name>.png`（2 倍超采样） |
| `python .workbuddy/tools/ucli.py log [--level error] [--tail N]` | 读 Unity 控制台 |
| `python .workbuddy/tools/ucli.py status` | 查看编辑器状态 |
| `python .workbuddy/tools/ucli.py cmd <command.name> [参数]` | 透传 `unity command` 命令（如 `script.recompile`） |

改脚本后的实机流程：

```bash
python .workbuddy/tools/ucli.py stop
python .workbuddy/tools/ucli.py eval "UnityEditor.AssetDatabase.Refresh(UnityEditor.ImportAssetOptions.ForceUpdate); return 1;"
python .workbuddy/tools/ucli.py cmd script.recompile
# 等重编译完成后确认控制台无编译错误（log 输出里 compilationFailed 为 false）
python .workbuddy/tools/ucli.py play
python .workbuddy/tools/ucli.py jump rest      # 或 eval 直接打开目标屏
python .workbuddy/tools/ucli.py shot xxx
```

注意事项：

- `eval` 的内联代码用全限定名（`UnityEngine.RectTransform`、`Slime.Game.GameApp` 等）；多行/带引号的代码放 `.workbuddy/tmp/*.cs` 再用 `@文件`。
- 截图必须通过 `ScreenCapture.CaptureScreenshot(path, supersize)`（`shot` 已封装）。同步 `CaptureScreenshotAsTexture` 在 `eval` 阶段取会报 `failed to generate texture before the end of frame state`；`capture.game_view --save_path` 会把路径改写回 `Assets/`。
- `shot` 前需开启 `runInBackground`（`ucli.py shot` 会自动发 `editor.playmode.set_run_in_background --enable true`），否则编辑器在后台停帧会截到黑图。
- 本机编辑器游戏分辨率约 3080×1734（`Screen.width` 约 1540），与成品 1920×1080 画布缩放一致；核对 UI 时按画布坐标判断，不按截图像素。
- 改完脚本先 `stop` 再重编译；播放模式运行的是旧程序集，不在 Play 中热更新。
- 重编译刚结束立刻调 `eval` 可能遇到 `无 data（编辑器可能在重编译或重启服务）`，等编辑器就绪再调。

## 5. `DevPanel` 跳屏键

`Assets/Editor/DevPanel.cs` 的 `Jump(key)` 用于跳过前置流程直接构造状态（会改存档以准备对应状态，调试完可用设置里的清档复原）。常用键：

| 分组 | 键 |
| --- | --- |
| 启动 / 主界面 | `boot`、`login`、`login-idle`、`home`、`tutorial`、`festival`、`settings` |
| 战斗 | `battle`、`battle-elite`、`battle-boss`、`battle-demo`、`battle-danger`、`battle-full`、`battle-mech`、`drag-verbose`、`drag-status`、`drag-over`、`drag-blocked`、`drag-out`、`drag-play`、`summon` |
| 章节 / 节点 | `chapter`、`endless`、`treasure`、`rest`、`shop`、`event`、`reward`、`reward-elite`、`reward-full`、`reward-preview`、`hidden-boss` |
| 结算 | `result-win`、`result-lose` |
| 图鉴 | `codex`、`codex-cards`、`codex-enemies`、`codex-mech`、`codex-detail` |
| 新局配置 | `difficulty`、`starter`、`ban` |
| 其他 | `audio` |

- 完整清单以 `DevPanel.cs` 的 `case` 为准；新增界面时顺手加一个跳屏键。
- 没有跳屏键的屏（如 `ModeSelectScreen`）可用 `eval` 直接 `GameApp.I.Push(new XxxScreen())` 打开。
- 调试时可用 `eval` 读写 `GameApp.I.Director` / `GameApp.I.Meta`（如设金币、改牌组）构造场景，不要把这些调试入口写进正式界面逻辑。

## 6. 工具脚本目录说明

`.workbuddy/tools/` 下脚本很多，长期维护的入口只有：

- `shadowcheck.py`（编译校验）
- `ucli.py`（编辑器调试）
- `docscheck.py`（文档系统检查）
- `.workbuddy/coretest/`（规则测试工程）
- `.workbuddy/artgen/gen.py`、`metas.py`（美术生成）

其余一次性脚本（探针、商店截图、促销图、音效合成等）按需使用，不作为流程依赖；新增长期工具时在 `tooling.md` 登记并写清用法。

## 7. 工程常见坑

| 坑 | 规避 |
| --- | --- |
| Unity 在 Play 中跑旧程序集 | 改脚本先 `stop` → refresh → `script.recompile` → 确认无编译错误再 `play` |
| 用 MCP `execute_code` 触发 Android 构建会卡死（clang 子进程挂起） | 用 batchmode：`Unity.exe -batchmode -quit -executeMethod Slime.DevTools.CliBuild.Android`，见 `Assets/Editor/CliBuild.cs` 与 `release.md` |
| `Ui.Fixed` 某维给 0 导致节点不可见 | 两个维度都给实宽高；撑满用 `Ui.Stretch` |
| `GridLayoutGroup` 按子节点顺序排位 | 选牌网格补空位必须用 `HollowUi.PadCardGrid` 在卡牌全部添加后调用，不能提前加 Pad 节点 |
| 重绘残留旧节点，或重复建同区域 | 统一 `Ui.ClearChildren(parent)` 后重建，不增量复用旧节点改文案 |
| `ScreenLayoutBinder` 与 `GridLayoutGroup` 自动改 `sizeDelta` | 固定尺寸的容器用 `Ui.FixedSize` 明确尺寸；别在同一节点上混用自动布局与固定落位 |
| 索引色 PNG 调色板超 255 不透明色 | 生成时量化到 ≤255 色，见 `assets.md` 第 4 节 |
| 字体缺符号（`✓ ✗ ▶`） | 用 `√` 等字体已有字形，见 `ui-style.md` |
| `git mv / git rm / checkout / reset` 会动工作区，可能让被 `.gitignore` 忽略的大文件/目录整体消失 | 移动文件用 `mv`；删除前先移到 `.workbuddy/backup/<日期>/`；禁止链式 git 工作区命令，详见 `release.md` |
| 不清楚当前改动的屏长什么样 | 用 `DevPanel` 跳屏 + `ucli.py shot` 截图核对，不凭记忆判断 |
