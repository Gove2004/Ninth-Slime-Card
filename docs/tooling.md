# 开发工具与校验

> 类型：活文档 ｜ 最后核对：2026-12-26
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
- 截图分辨率跟随编辑器 GameView 当前物理分辨率。核对手机布局时不要看默认窗口，用 `LayoutAudit.Sim(w, h)`（见第 5.1 节）切到手机分辨率，截图后用 `LayoutAudit.Reset()` 切回 1920×1080。
- 补间动画（如菜单淡入、遮罩渐暗）在刚 `Open` 后未播完时截图会抓到半透明中间帧，看起来像遮罩失效；排查透明度或位置问题时用 `eval` 读取组件数值（如 `Image.color.a`、`RectTransform.rect`、层级 `siblingIndex`）确认最终状态，或等补间结束后再截。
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

### 5.1 `LayoutAudit`（手机分辨率模拟与布局自动审计）

文件：`Assets/Editor/LayoutAudit.cs`（命名空间 `Slime.DevTools`，只在 Editor 程序集，不进包）。用于把编辑器 GameView 切到指定物理分辨率，并自动扫描当前屏与弹层的字号、重叠与缩放问题。

| 方法 | 作用 |
| --- | --- |
| `Sim(w, h)` / `SetGameViewSize(w, h)` | 把 GameView 切到 `(w, h)` 固定分辨率；没有对应预设时通过反射 `UnityEditor.GameViewSizes` 自动 `AddCustomSize`（`sim_<w>x<h>`） |
| `Reset()` | 切回 `1920×1080`（审计跑完务必调用） |
| `ScreenNow()` | 返回当前 `Screen.width×height`、Canvas `rect`、`scaleFactor`、`ScreenLayer` 尺寸与 `safeArea` |
| `Report(tag)` | 扫描 `GameApp.I.Current.Root` 与 `OverlayLayer`（排除 `FadeLayer`），输出报告到 `.workbuddy/tmp/audit_<tag>.txt`，返回摘要 `tag: minFont=... overlaps=... btnOver=... shrunk=...` |

原理与口径：

- 切换 GameView 走反射 `UnityEditor.GameViewSizes`（`ScriptableSingleton<GameViewSizes>.instance.currentGroup`）的 `GetTotalCount/GetGameViewSize/AddCustomSize` 与 `GameView.SizeSelectionCallback`。调用后 `Screen.width/height` 约需 **1–2 秒**才更新，切换后 sleep 2 秒再跳屏/截图。
- 字号报告给出 `fontSize(eff 有效pt) -> 物理px (~估算dp)`，其中有效字号含父级 `localScale`（如手牌 `HandScale=0.95`），dp 按 6.7 寸 2400×1080 高边约 382dpi 估算。
- 文字重叠按 `TMP_Text.ForceMeshUpdate()` + `characterInfo` 真实字块包围盒计算（排除祖孙关系），不用 RectTransform 外框，避免框大没字造成误报。按钮重叠排除祖孙与同父 `Hand` 下扇形叠牌。
- 自动过滤两类假阳性：① 被后绘制的不透明全屏面板（alpha ≥0.99、覆盖画布 ≥96%）盖住的底层对象（按最低公共祖先 + 直接子分支 `siblingIndex` 判断，支持弹层在 `Current.Root` 内的情况）；② 中心滚出祖先 `RectMask2D` 视口的行。
- `shrunk` 列出被 autoSize 压到 26 以下的文本，用来检查卡名/描述下限是否被触发。
- 推荐回归档位：`1920×1080`（16:9 基准）、`2400×1080`（20:9 主流手机）、`2560×1080`（21:9 超宽）。每档测常规屏 + Picker/替换/删牌弹层的**列表顶部与滚到底部**两个状态（滚到底部用 `eval` 设置全限定 `UnityEngine.UI.ScrollRect.verticalNormalizedPosition = 0f`）。
- 跑长批次 Python 驱动脚本时用 `python -u` 或及时 `flush` 分小批执行，避免单批跑数分钟后被外部终止导致 stdout 丢失（报告文件本身是逐次写盘的，中断后可从 `.workbuddy/tmp/audit_*.txt` 找回已测结果）。
- 截图配合 `ScreenCapture.CaptureScreenshot(path, 1)`（`supersize=1`，与物理像素 1:1），存到 `.workbuddy/shots/`。

调用示例（`eval @文件` 或内联全限定名）：

```csharp
Slime.DevTools.LayoutAudit.Sim(2400, 1080); // 等 2 秒后再执行跳屏
// ... 跳屏或打开弹层 ...
Slime.DevTools.LayoutAudit.Report("2400x1080_starter_top");
// 全部跑完
Slime.DevTools.LayoutAudit.Reset();
```

## 6. 工具脚本目录说明

`.workbuddy/tools/` 下脚本很多，长期维护的入口只有：

- `shadowcheck.py`（编译校验）
- `ucli.py`（编辑器调试）
- `docscheck.py`（文档系统检查）
- `Assets/Editor/LayoutAudit.cs`（手机分辨率模拟与布局自动审计，见第 5.1 节）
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
| `CanvasScaler` 用 `MatchWidthOrHeight=0.5` 时 20:9 手机逻辑高被压到约 966 | 固定用 `ScreenMatchMode.Expand`（逻辑高恒 1080、逻辑宽 ≥1920），横向多出的宽度用左右拉伸与右锚吸收，见 `architecture.md` |
| 写死 1920/1660 宽的通栏线、行底板、右侧文字在超宽屏断头或悬空 | 底线与行用 `Ui.Stretch`（左右锚），右侧读数/箭头用右锚；成组内容保持居中 |
| 竖排标题折成两列、页签数字折到下一行压分组头 | 竖排与单行页签加 `textWrappingMode = NoWrap`，收窄字距并给够框宽；页签用紧凑单行文案 |
| `Ui.VerticalScroll` 自定义行被压扁，或滚出视口的行挡住底部按钮点击 | 行挂 `LayoutElement` 给足高；视口必须挂 `ViewportRaycastFilter`（`Ui.VerticalScroll` 自带），`RectMask2D` 只裁画面不裁点击；网格选牌（`CardGrid`）直接放在 `content` 下即可，过滤器会自动按子格过滤而放过 Grid 容器 |
| `ScreenLayoutBinder` 把控件字号改小 | `HollowUi.Top/Bottom` 传入的 `baseFont` 参数必须与期望字号一致，Binder 会按 `H/1080` 重算 `baseFont` |
| `ucli.py eval` 里写 `ScrollRect` 报 `Code compilation failed`；`script.recompile_status` 返回 `candidates` | `eval` 内用全限定 `UnityEngine.UI.ScrollRect`；等编译结束用 `eval_file` 轮询 `UnityEditor.EditorApplication.isCompiling` |
