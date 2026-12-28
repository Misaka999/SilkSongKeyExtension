# SilkSong Key Extension

丝之歌按键扩展工具，为《Hollow Knight: Silksong》提供单键上劈、下劈、方向技能/工具和回身动作

简体中文 | [English](README.en.md)

## 功能介绍
一键下劈、上劈、方向技能/工具、下冲；
左右同时按住时以后按方向为准；
增加飞针、冲刺、快速地图的拓展按键；
可回身劈砍，回身冲刺。回身动作支持长按，松开后恢复当前移动方向

## 选择使用方式

| 方式 | 使用特点 | 设置方式 |
| --- | --- | --- |
| 独立 EXE | 直接运行程序，无需安装 Mod | 扩展键位固定，需要按下文设置游戏内键位 |
| BepInEx Mod | 保留游戏键位，自定义扩展绑定和功能 | 游戏内按 F2 打开设置窗口 |

**两种方式任选其一，不要同时运行**，以免重复输入


## BepInEx Mod

需要适用于丝之歌的 **BepInEx 5**，当前构建环境为 Windows x64

1. 退出游戏，并关闭独立 EXE
2. 将 `SilkSongKeyExtensionMod.dll` 放到游戏目录的 `BepInEx/plugins/SilkSongKeyExtensionMod/`，文件夹不存在时自行新建
3. 启动游戏，按 **F2** 打开设置，修改按键、功能开关或界面语言

Mod 自动读取游戏当前键位，**保留游戏原生绑定，Mod 按键仅作为额外绑定**，无需按照 EXE 的要求修改游戏键位

内置设置窗口不依赖 Configuration Manager，支持按键录入、恢复默认、查看原生键位以及红色冲突提示；界面默认跟随游戏语言，也可手动选择中文或英文

- [Mod 中文使用说明](mod/README.zh-CN.md)
- [Mod English guide](mod/README.en.md)
- [Mod 构建与测试说明](mod/README.dev.zh-CN.md)

从源码构建 Mod：

```powershell
.\mod\build.ps1 -GameDir '你的 Hollow Knight Silksong 游戏目录'
```

构建输出为 `mod/bin/SilkSongKeyExtensionMod.dll`

## 独立 EXE

1. 运行编译好的 `SilkSongKeyExtension.exe`
2. 在游戏控制设置中，将对应动作设为下表键位
3. 保持程序运行，切回游戏即可使用；退出程序后停止扩展映射

从源码构建：使用 Visual Studio 打开 `SilkSongKeyExtension.sln`，选择 **Release / x64** 并生成项目，再运行生成的 EXE

### 游戏内需要设置的键位

| 动作 | 游戏内绑定 |
| --- | --- |
| 上 / 左 / 下 / 右 | W / A / S / D |
| 攻击 | 小键盘 4 |
| 技能 | 小键盘 5 |
| 冲刺 | 小键盘 6 |
| 飞针 | 小键盘Enter|
| 快速地图 | Tab |
| 工具栏 | R |
其余键位按需设置，注意避开0, 1, 2, 3, 7, 8, 9, Enter, Caps, F, Q, E, LShift, LCtrl

### 扩展操作

**下表数字均指小键盘数字键**，需要开启 Num Lock

| 按键 | 功能 |
| --- | --- |
| 小键盘 4 / 7 / 0 | 横劈 / 上劈 / 下劈 |
| 小键盘 5 / 8 / 2 | 技能 / 技能+上 / 技能+下 |
| 小键盘 6 或左 Shift | 冲刺 |
| 小键盘 3 | 下冲 |
| 小键盘 Enter或左Ctrl | 飞针 |
| Tab 或小键盘 9 | 快速地图 |
| R 或 End | 工具栏 |
| Q / E | 向左 / 向右回身劈 |
| CapsLock / F | 向左 / 向右回身冲刺 |

独立 EXE 不会自动读取游戏键位，**如需修改固定映射，需要改源码并重新编译**


## 回身劈与回身冲刺怎么用

以下示例使用默认键位，A / D 分别为游戏内的向左 / 向右移动键

| 操作 | 效果 |
| --- | --- |
| 按住 A 向左移动，同时点按 E | 回身向右劈砍，松开 E 后继续向左移动 |
| 按住 D 向右移动，同时点按 Q | 回身向左劈砍，松开 Q 后继续向右移动 |
| 按住 A 向左移动，同时点按 F | 回身向右冲刺，松开 F 后恢复向左移动输入 |
| 按住 D 向右移动，同时点按 CapsLock | 回身向左冲刺，松开 CapsLock 后恢复向右移动输入 |

操作时保持移动键按住，只点按或松开回身动作键，无需手动切换方向

长按 Q / E 可保持攻击输入，供游戏处理蓄力，松开时释放；长按 CapsLock / F 可保持冲刺输入，松开时释放，实际蓄力、冲刺距离和动作可用性由游戏决定

Q / CapsLock 始终指定向左动作，E / F 始终指定向右动作，并非自动判断当前朝向；松开后恢复的是当前仍按住的移动方向，若已松开移动键则不会继续强制移动

## 致谢

本项目基于 [jackens-xzk/HollowKnightKeyExtension](https://github.com/jackens-xzk/HollowKnightKeyExtension) 修改，感谢原作者提供的空洞骑士按键扩展实现。
主要改动包括：
- 将原版《空洞骑士》的按键映射调整为适用于《丝之歌》
- 调整攻击与冲刺的按住、松开处理，支持蓄力及长按冲刺
- 改进回身劈、回身冲刺和方向恢复逻辑
- 新增 BepInEx Mod，保留独立 EXE 使用方式
