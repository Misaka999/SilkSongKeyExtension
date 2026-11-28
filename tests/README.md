# 按键保持逻辑测试

在 Visual Studio 的 x64 Native Tools Command Prompt 中，从仓库根目录执行：

```bat
cl /nologo /EHsc /utf-8 /DUNICODE /D_UNICODE tests\held_keys_test.cpp /Fo:tests\held_keys_test.obj /Fe:tests\held_keys_test.exe /link user32.lib gdi32.lib /SUBSYSTEM:CONSOLE
tests\held_keys_test.exe
```

测试直接调用实际键盘钩子，用记录函数替代系统按键注入，不会操作桌面或游戏。
覆盖组合键按下及释放顺序、长按重复事件、实体方向键与组合键重叠、共享攻击/方向/冲刺键、F/Caps 非阻塞回身冲刺、Q/E 非阻塞回身劈及松手恢复、临时 Shift 事件过滤、小键盘扫描码识别、窗口检查限频，以及失焦和退出清理。

游戏内仍需确认：短按 0 普通下劈，佩戴建筑师纹章时长按 0 后松开释放蓄力下劈；长按 4 蓄力后松开释放剑技。6/左 Shift 均控制冲刺，松开停止；F/Caps 每次按下只启动一次回身冲刺。回身仍预留 20ms 转向时间，极短点按至少保持 16ms 冲刺输入。窗口检测共用 400ms 间隔，切换窗口后映射启停也有相应延迟。

Q/E 与回身冲刺相同：按下转向，约 20ms 后按下攻击，按住保持攻击与回身方向（可蓄力），松开后先释放攻击再恢复实体 A/D 所需的方向；极短点按至少发送 16ms 攻击输入。不再循环点按或在钩子中 Sleep。

窗口查询只在主循环中执行；键盘钩子读取缓存状态。主循环优先处理输入，并按下次窗口检查/回身动作到期时间等待，新消息可立即唤醒，不再固定每 16ms 轮询。测试覆盖钩子不查询窗口，以及空闲和回身等待期限。
