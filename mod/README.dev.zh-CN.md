# SilkSong Key Extension Mod — 0.7.7

开发说明：简体中文 | [English](README.dev.en.md)

玩家使用说明：[简体中文](README.zh-CN.md) · [English](README.en.md)

以下保留配置细节、构建和测试说明，供维护时参考

## 原生键位查看和按项冲突提示（0.7.1）

F2 新增“游戏原生键位 / Native bindings”页，显示当前 HeroActions 中的游戏动作绑定，区分键盘和其他设备；只读，每半秒刷新。Configuration Manager 中也可在 Native bindings/GameBindings 查看，不受冲突提示开关影响

冲突检测生成结构化 BindingConflict，绑定通过稳定 Id 与配置项关联。独立窗口将冲突按键按钮标红，并在该项下显示冲突说明。相同动作主/备用键、已禁用功能及原生兼容绑定沿用原有过滤规则；改键或切换语言后刷新。关闭冲突提示会清空行内索引，恢复默认按钮样式。无需解析翻译后的报告文本

## 独立设置窗口（0.7.1）

默认 F2 打开/关闭内置设置窗口，不依赖 Configuration Manager。功能开关页仅显示开关及说明，扩展键位统一在按键绑定页修改。General/SettingsHotkey 可修改快捷键；按键按钮支持直接录入、None 和单项恢复默认，Esc 取消录入或关闭窗口

两个界面共用 ConfigFile，改动实时保存。窗口打开时，输入补丁为 HeroActions 提交中性状态，屏蔽键盘、鼠标和手柄的游戏动作；关闭后等输入松开再恢复，防止录入键泄漏到游戏。无需暂停即可使用鼠标。窗口打开且游戏处于前台时，`InputHandler.SetCursorVisible` 前置补丁让游戏保持光标可见并解除锁定。游戏世界仍会运行。焦点丢失时自动关闭并恢复鼠标可见性和锁定状态

`SettingsWindowStateTests.cs` 覆盖打开/关闭、等待按键松开、焦点关闭路径及重新打开的输入屏蔽状态

与仓库中的 C++ 独立 EXE 分开构建的 C# BepInEx 插件

## 安装

1. 退出游戏及独立按键扩展 EXE
2. 将 `bin/SilkSongKeyExtensionMod.dll` 复制到游戏目录的 `BepInEx/plugins/SilkSongKeyExtensionMod/`（新建此文件夹）
3. 启动游戏，在 `BepInEx/LogOutput.log` 中确认出现 `SilkSong Key Extension` 和 `Input-layer mod loaded`，且没有本插件的异常
4. 卸载时退出游戏，移走这个插件 DLL 即可

## 界面语言 / Interface language

在 **SilkSong Key Extension → 常规 / General → Language / 语言** 中选择：

- `Auto`（默认）：跟随游戏所选语言，`ZH`/`ZH_TW` 显示中文，其他语言显示英文。游戏语言尚未初始化时暂用英文
- `English`：固定英文
- `Chinese`：固定中文（当前为简体中文文本）

选择后实时切换，Auto 下修改游戏语言也会自动刷新（约半秒）。分组、设置名称、说明和冲突报告均支持中英文。Configuration Manager 自身按钮的语言不由本 Mod 修改

`.cfg` 中的分组/键名不翻译，旧配置无需迁移；配置注释为中英双语。手动编辑时使用 `[General] Language = Auto / English / Chinese` 中的一个值

Choose **General → Language / 语言** to use `Auto`, `English`, or `Chinese`. Auto follows the selected in-game language: Chinese for ZH/ZH_TW, English otherwise. Changes apply live. Existing keys and feature preferences are preserved; config IDs stay unchanged

## 默认按键

| 按键 | 行为 |
| --- | --- |
| 游戏左右键 | 移动；同时按住时，以后按下的方向为准 |
| 游戏上下键 | 上 / 下方向 |
| 小键盘 4 / 7 / 0 | 横劈 / 上劈 / 下劈，按住保持攻击，松开释放蓄力 |
| 游戏冲刺键或左 Shift | 冲刺，按住保持，松开结束 |
| 小键盘 3 | 向下冲刺 |
| 小键盘 5 / 8 / 2 | 技能 / 技能+上 / 技能+下 |
| Q / E | 向左 / 向右回身攻击；按住可蓄力 |
| CapsLock / F | 向左 / 向右回身冲刺 |
| 游戏飞针键或左 Ctrl | 飞针 |
| 游戏快速地图键或小键盘 9 | 快速地图 |
| 游戏物品栏键或 End | 打开或关闭物品栏 |

其他未列出的动作继续使用游戏原本的绑定。物品栏打开时只保留物品栏备用键，其他菜单、暂停和失焦时关闭映射，保留游戏原生菜单输入；本插件不修改或保存游戏键位设置

回身动作先提供方向，再等待默认 20ms 发出动作；等待通过游戏更新推进，不使用 Sleep。极短点按仍会产生至少 16ms 的动作输入。方向在攻击松开那一帧保留，供蓄力攻击读取，下一帧恢复实体方向

## 独立功能开关

在 **F1 → SilkSong Key Extension → Features** 中分别开启/关闭功能。所有开关默认开启，升级后沿用原本行为；修改实时生效，保存的 Keys 键位不会被清空

| 配置项 | 控制范围 |
| --- | --- |
| ExtraBindings | 普通扩展绑定：横劈、技能和冲刺、飞针、快速地图和物品栏的备用键；关闭后使用游戏原生绑定 |
| LastDirectionWins | 左右同时按住时以后按方向为准；关闭后保留左右两侧输入，让游戏处理，不强制某一侧 |
| DirectionalAttacks | 上劈/下劈组合键 |
| DirectionalSkills | 技能+上和技能+下 |
| DownDash | 下冲 |
| TurnAttack | 左右回身劈 |
| TurnDash | 左右回身冲刺 |

例如只想在原生操作上增加组合下劈：关闭 ExtraBindings、LastDirectionWins、DirectionalSkills、DownDash、TurnAttack、TurnDash，保留 DirectionalAttacks；再把 Keys/UpAttack 设为 None 即可只保留下劈

关闭回身功能会取消正在等待或保持的回身动作，恢复当前方向输入；已关闭功能的扩展键不再触发动作，也不参与冲突检查。同一个实体键若也是游戏原生绑定，它仍可触发原生动作

ExtraBindings 只控制额外绑定，游戏原生键盘输入始终有效；组合键/回身功能可单独使用。完全没有启用功能涉及的动作会直接交还原输入流程。LastDirectionWins 与回身动作相互独立，关闭左右优先级不会破坏回身动作的指定方向

## 自定义绑定和读取游戏键位

安装新版后启动一次游戏，会在 `BepInEx/config/io.github.misaka.silksongkeyextension.cfg` 中自动补充 `[Keys]` 配置；默认值就是上表按键，旧的 Enabled、TurnDelayMs 配置会保留

在现有 Configuration Manager 的界面中选择 **SilkSong Key Extension**，展开 **Keys**，即可为每个动作选择按键；支持实时修改。也可以退出游戏后编辑 cfg，例如：

```ini
[Keys]
DownAttack = J
NeedleAlternate = LeftControl
InventoryAlternate = End
UpAttack = U
DashAlternate = LeftShift
TurnAttackLeft = Q
TurnAttackRight = E
MapAlternate = None
```

`Keypad0` 表示小键盘 0，`Alpha0` 表示主键盘数字 0，`LeftControl` 是左 Ctrl。`None` 只禁用该扩展绑定，备用键可独立设置。每项为单个按键，不是多键快捷键。绑定相同按键的多个动作会一起触发

### 按键冲突提示

在 Configuration Manager 中展开 **SilkSong Key Extension → Binding conflicts → Report** 查看当前检测结果。例如把下劈和冲刺备用键都设为 J，会提示 `J: Mod/DownAttack ↔ Mod/DashAlternate`；把下劈设为空格，而游戏空格仍绑定跳跃，会提示与游戏 Jump 冲突

提示不会修改键位、阻止输入或弹出确认框。想保留时无需操作；想消除冲突可修改 Keys 或游戏原生键位，或将不需要的扩展绑定设为 None。`[General] ShowBindingConflicts = false` 可关闭提示

检查在游戏输入补丁之外每半秒执行一次，会跟随配置和游戏键位变化刷新。日志仅在冲突结果变化时输出警告，冲突解除后输出一条通知。同一动作的主/备用键重复，以及与扩展动作兼容的原生绑定不会误报。游戏原生的组合键会标注“同时满足时”，属于潜在冲突提示。主键盘数字和小键盘数字分开识别

游戏原生键盘绑定始终参与冲突检查。菜单专用动作不参与检查。本功能不扫描其他 Mod 的快捷键或操作系统快捷键。游戏输入初始化前只检查 Mod 内部绑定，界面会注明

每帧直接从当前 HeroActions 的键盘绑定源读取输入，包括游戏原有的多键绑定，不使用可能含 Mod 输出的上一帧动作状态。你在游戏设置中更改方向、攻击、冲刺、技能、飞针、快速地图后，新绑定会自动生效；**Keys 中的扩展绑定也继续生效**。不需要按玩家键位重新配置组合键的输出

“跟随游戏原生键位”开关已移除，旧配置中的值不再影响行为。Mod 绑定只作为额外输入，横劈和技能也始终保留原生键位。方向、冲刺、飞针、快速地图和物品栏的主键始终由游戏控制，旧版配置只保留存档值；鼠标、手柄、跳跃及其他未接管动作仍由游戏处理。Mod 不修改玩家保存的游戏键位。`InventoryAlternate` 直接触发 `HeroActions.OpenInventory`，当 `isInventoryOpen` 为真时仍可关闭物品栏。设为 `None` 可禁用备用键

`[General] Enabled` 控制总开关，`TurnDelayMs` 控制回身等待。修改这些配置不需要重新编译

## 构建和测试

不需要下载 NuGet 或安装新的 .NET SDK；使用本机 Visual Studio 的 C# 编译器和已安装游戏的引用程序集：

```powershell
.\mod\build.ps1 -GameDir 'D:\APP\Steam\steamapps\common\Hollow Knight Silksong'
```

输出在 `mod/bin/`。脚本只写当前仓库，**不会安装插件或改动游戏目录**。如自动定位 Visual Studio 失败，可用 `-Compiler` 指定 `csc.exe`

`InputModelTests.cs` 测试长按/松开、下劈释放方向、回身动作、方向覆盖及重置，以及原生和自定义输入合并、共享按键释放和原生输入更新，不启动游戏

`FeatureSetTests.cs` 覆盖各功能独立关闭、保留原生输入、关闭左右优先级、取消等待中/保持中的回身动作，以及全部关闭时交还原生输入流程

`LocalizationTests.cs` 覆盖游戏语言解析、手动覆盖、运行时语言切换、所有配置项的英文说明完整性及冲突提示双语格式

游戏内需验证：普通/建筑师蓄力下劈，游戏冲刺键和左 Shift 的短冲/长冲，Q/E/F/Caps 的转向与松开，以及菜单、切场景、失焦后恢复。与其他改动输入的插件可能存在冲突，需要实际排查。不要同时运行独立 EXE

## 输入接入方式

用 Harmony 对实际程序集中的 `InControl.PlayerAction.UpdateBindings` 加前置补丁，仅处理当前 `GameManager.inputHandler.inputActions`。普通操作保留游戏输入流程，扩展键按需补充动作，不再替换原生攻击和技能。仅当回身、左右后按优先生效时临时替换水平方向。原生键盘通过 `KeyBindingSource.GetState` 单独读取，避免被 `GetValue` 补丁屏蔽。原系统继续负责 `WasPressed`、`WasReleased`、移动轴及游戏动作限制。没有 Windows 全局键盘钩子、模拟按键、窗口标题查询或独立轮询线程

游戏更新后接口可能改变；重新构建只能验证引用兼容性，仍须启动游戏检查 Harmony 补丁和实际操作。DLL 不包含游戏代码或游戏依赖
