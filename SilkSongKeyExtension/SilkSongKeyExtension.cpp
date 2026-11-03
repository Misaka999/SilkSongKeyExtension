#include <windows.h>
#include <cstdio>

#include "Resource.h"

HWND hg_wnd;
HHOOK keyboard_hook;
WCHAR silk_song_text[256] = L"Hollow Knight Silksong";

// 游戏里设置的键位
BYTE left_vkey = 'A';
BYTE right_vkey = 'D';
BYTE up_vkey = 'W';
BYTE down_vkey = 'S';
// BYTE jump_vkey = VK_SPACE;       // 跳跃
BYTE nail_vkey = VK_NUMPAD4;       // 劈砍
BYTE dash_vkey = VK_NUMPAD6;       // 冲刺
//BYTE focus_vkey = VK_NUMPAD6;      // 回血
BYTE cast_vkey = VK_NUMPAD5;       // 技能
BYTE map_vkey = VK_TAB;     // 地图
BYTE super_dash_vkey = 'K'; // 飞针
// BYTE dream_nail_vkey = VK_ADD; // 织忆
BYTE item_vkey = 'R';       // 道具栏

// 微小延时，一般在劈砍发出和结束中间使用供游戏检测到劈砍，
// 如果游戏中按键映射无法劈砍可尝试调大此值，一般不用调整
// 算力低的设备可能需要调大此值
constexpr int tiny_delay_time = 1;

// 回身劈，回身冲刺的延迟，单位ms。 根据不同设备的反应速度，此值需要自行调整
// 延迟过低会导致游戏读取不到回身指令导致无法回身，延迟过高会导致回身劈反应迟缓
// 回身劈，回身冲只建议点按，长按会累积延迟导致松开后还会继续劈砍或冲刺一段时间
constexpr int back_delay_time = 20;

// 回血冲刺，在玩家回血时遇到紧急情况按下冲刺会自动停止回血然后冲刺
// 因为回血中断后存在后摇，所以这个需要的延迟比较大
constexpr int heal_delay_time = 250;

bool silk_song_game_active = false;
DWORD last_window_check = 0;

// 前台窗口检测间隔，单位ms，用于检查前台窗口是否为Silk Song，可自行调整
// 间隔过低会频繁检测前台窗口，造成部分性能占用，高配机可忽略
// 间隔过高导致切出游戏后按键映射还继续存在，打字等操作可能会对其他软件造成干扰，如果你肯在切出后等待超过这个间隔时间再做其他事就不影响。
constexpr DWORD window_check_interval = 200;

bool charge_mode = false; // 蓄力模式
bool moving_left = false; // 正在向左移动
bool moving_right = false; // 正在向右移动

//按键状态记录
bool pad7 = false;  // 上劈
bool pad4 = false;  // 横劈
bool pad0 = false;  // 下劈
bool pad5 = false;  // 技能
bool pad8 = false;  // 道具1
bool pad2 = false;  // 道具2
bool pad3 = false;  // 下冲
bool Lshift = false;  // 冲刺
//bool pad6 = false;

bool a = false;
bool d = false;

// bool space; // 跳跃
// bool dream_nail_pressed = false; // 织忆弦针
bool map_pressed = false; // 小地图

// 统一按键发送函数：自动补充硬件扫描码
void SendKey(BYTE vk, bool key_up) {
    BYTE sc = static_cast<BYTE>(MapVirtualKey(vk, MAPVK_VK_TO_VSC));
    DWORD flags = key_up ? KEYEVENTF_KEYUP : 0;
    keybd_event(vk, sc, flags, 0);
}

// 前台窗口检测
void foreground_window_check() {
    DWORD current_time = GetTickCount();
    // 避免检查过于频繁
    if (current_time - last_window_check > window_check_interval) {
        HWND foreground_window = GetForegroundWindow();
        if (foreground_window != nullptr) {
            WCHAR window_text_buff[256] = {};
            GetWindowTextW(foreground_window, window_text_buff, 255);
            silk_song_game_active = wcscmp(window_text_buff, silk_song_text) == 0;
        }
        else {
            silk_song_game_active = false;
        }
        last_window_check = current_time;
    }
}

// 键盘按键的连续处理函数 达成持续按压转按键连发 按键优先级覆盖等功能
void keyboard_continue_proc() {
    // 前台窗口检测
    foreground_window_check();
    if (!silk_song_game_active) return;

    // 移动控制
    // 左走
    if (a && !d) {
        moving_left = true;
        moving_right = false;
        SendKey(right_vkey, true);
        SendKey(left_vkey, false);
    }
    // 右走
    else if (!a && d) {
        moving_right = true;
        moving_left = false;
        SendKey(left_vkey, true);
        SendKey(right_vkey, false);
    }
    // ad都按下了，以后按下的方向为准
    else if (a && d) {
        if (moving_left) {
            SendKey(right_vkey, true);
            SendKey(left_vkey, false);
        }
        else if (moving_right) {
            SendKey(left_vkey, true);
            SendKey(right_vkey, false);
        }
    }
    // 不动，停止
    else if (!a && !d) {
        // 仅做一次抬起处理，否则静止时干预正常的左右方向键←→功能
        if (moving_left || moving_right) {
            moving_left = false;
            moving_right = false;
            SendKey(right_vkey, true);
            SendKey(left_vkey, true);
        }
    }

    if (pad7) {
        // 上劈
        if (charge_mode) {
            //蓄力模式
            SendKey(up_vkey, false);
            SendKey(nail_vkey, true);
            Sleep(tiny_delay_time); // 延时供游戏检测松开剑技
            SendKey(nail_vkey, false); // 不断连发延长旋风斩时间
            Sleep(tiny_delay_time); // 延时供游戏检测上劈状态
            SendKey(up_vkey, true);
        }
        else {
            // 普通模式
            SendKey(up_vkey, false);
            SendKey(nail_vkey, false);
            Sleep(tiny_delay_time); // 延时供游戏检测上劈状态
            SendKey(up_vkey, true);
            SendKey(nail_vkey, true);
        }
    }

    if (pad4) {
        // 横劈
        SendKey(nail_vkey, false);
        Sleep(tiny_delay_time);
        SendKey(nail_vkey, true);
    }

    if (pad0) {
        // 下劈
        SendKey(down_vkey, false);
        SendKey(nail_vkey, false);
        Sleep(tiny_delay_time); // 延时供游戏检测下劈状态
        SendKey(down_vkey, true);
        SendKey(nail_vkey, true);
    }

    if (pad8) {
        // 道具1
        SendKey(up_vkey, false);
        SendKey(cast_vkey, false);
        Sleep(tiny_delay_time);
        SendKey(up_vkey, true);
        SendKey(cast_vkey, true);
    }

    if (pad5) {
        // 技能
        SendKey(cast_vkey, false);
        Sleep(tiny_delay_time);
        SendKey(cast_vkey, true);
    }

     if (pad2) {
         // 道具2
         SendKey(down_vkey, false);
         SendKey(cast_vkey, false);
         Sleep(tiny_delay_time);
         SendKey(down_vkey, true);
         SendKey(cast_vkey, true);
     }
}


// 键盘钩子函数 仅对 按下、持续按压、抬起 做基本的按键映射
LRESULT CALLBACK keyboard_proc(const int n_code, const WPARAM w_param, const LPARAM l_param) {
    // 忽略系统消息等其他事件
    if (n_code < 0) {
        return CallNextHookEx(keyboard_hook, n_code, w_param, l_param);
    }

    // 前台窗口检测
    foreground_window_check();

    // 比较窗口标题
    if (!silk_song_game_active) {
        return CallNextHookEx(keyboard_hook, n_code, w_param, l_param);
    }

    // 将 l_param 转回钩子结构体指针
    PKBDLLHOOKSTRUCT p = (PKBDLLHOOKSTRUCT)l_param; // NOLINT(performance-no-int-to-ptr)

    // 如果是我们自己注入的键盘事件（比如通过 keybd_event/SendInput 注入），
    // 则不要再次处理/吞掉，交给下一个钩子或系统处理。否则会导致注入的按键被本钩子拦截，目标程序收不到。
    // LLKHF_INJECTED 标志表示该事件为注入事件。
    if (p->flags & LLKHF_INJECTED) {
        return CallNextHookEx(keyboard_hook, n_code, w_param, l_param);
    }

    if (w_param == WM_KEYDOWN || w_param == WM_SYSKEYDOWN) {
        // 处理按键按下事件
        switch (p->vkCode) {
            // case ' ': // 跳跃
            //     SendKey(jump_vkey, false);
            //     return 1;

        case 'S': // 下  下看
            SendKey(down_vkey, false);
            return 1;

        case 'W': // 上  向上看、交互
            SendKey(up_vkey, false);
            return 1;

        case 'A': // 左移动
            a = true;
            moving_left = true;
            moving_right = false;
            return 1;

        case 'D': // 右移动
            d = true;
            moving_right = true;
            moving_left = false;
            return 1;

        //case VK_NUMPAD6: 
        //    SendKey(focus_vkey, false);
        //    return 1;

        case VK_NUMPAD7: // 上劈
            pad7 = true;
            return 1;

        case VK_NUMPAD4: // 横批
            pad4 = true;
            charge_mode = false;
            return 1;

        case VK_NUMPAD1: // 剑技蓄力
            SendKey(nail_vkey, true);
            Sleep(tiny_delay_time);
            SendKey(nail_vkey, false);
            charge_mode = true;
            return 1;

        case VK_NUMPAD0: // 下劈
            pad0 = true;
            return 1;

        case VK_NUMPAD8: // 道具1
            pad8 = true;
            return 1;

        case VK_NUMPAD5: // 技能
            pad5 = true;
            return 1;

         case VK_NUMPAD2: // 道具2
             pad2 = true;
             return 1;

         case VK_NUMPAD3: // 下冲 - 一次性触发下冲（发送按下+释放）
             // 发送向下 + 冲刺 的按下并立即释放，避免在 keyboard_continue_proc 中循环触发
             SendKey(down_vkey, false);
             SendKey(dash_vkey, false);
             Sleep(tiny_delay_time);
             SendKey(dash_vkey, true);
             SendKey(down_vkey, true);
             // 不设置 pad3 为 true，这样不会在循环中重复触发
             pad3 = false;
             return 1;

        case VK_NUMPAD9: // 小地图
        // case VK_DECIMAL: // 小地图
        case VK_TAB: // 小地图
            if (!map_pressed) {
                map_pressed = true;
                SendKey(map_vkey, false);
            }
            return 1;

        case VK_RETURN: // 飞针
		case VK_LSHIFT:
            SendKey('K', false);
            return 1;

        // case VK_ADD: // 小键盘加号 琴
        //     SendKey(dream_nail_vkey, false);
        //     return 1;

        case VK_END: // end对应 道具栏
        case 'R':
        // case VK_OEM_3: // `键对应 道具栏
            SendKey(item_vkey, false);
            return 1;

        case 'Q':
            SendKey(right_vkey, true);
            SendKey(left_vkey, false);
            Sleep(back_delay_time);
            SendKey(nail_vkey, false);
            Sleep(tiny_delay_time);
            SendKey(nail_vkey, true);
            SendKey(left_vkey, true);
            return 1;

        case 'E':
            SendKey(left_vkey, true);
            SendKey(right_vkey, false);
            Sleep(back_delay_time);
            SendKey(nail_vkey, false);
            Sleep(tiny_delay_time);
            SendKey(nail_vkey, true);
            SendKey(right_vkey, true);
            return 1;

        case VK_CAPITAL:
            SendKey(right_vkey, true);
            SendKey(left_vkey, false);
            Sleep(back_delay_time);
            SendKey(dash_vkey, false);
            Sleep(tiny_delay_time);
            SendKey(dash_vkey, true);
            SendKey(left_vkey, true);
            return 1;

        case 'F':
            SendKey(left_vkey, true);
            SendKey(right_vkey, false);
            Sleep(back_delay_time);
            SendKey(dash_vkey, false);
            Sleep(tiny_delay_time);
            SendKey(dash_vkey, true);
            SendKey(right_vkey, true);
            return 1;

        default: break;
        }
    }
    if (w_param == WM_KEYUP || w_param == WM_SYSKEYUP) {
        // 处理按键抬起事件
        switch (p->vkCode) {
            // case ' ':
            //     SendKey(jump_vkey, true);
            //     return 1;

            case 'S':
                SendKey(down_vkey, true);
                return 1;

            case 'W':
                SendKey(up_vkey, true);
                return 1;

            case 'A':
                a = false;
                return 1;

            case 'D':
                d = false;
                return 1;

            //case VK_NUMPAD6: 
            //    SendKey(focus_vkey, true);
            //    return 1;

            case VK_NUMPAD7: // 上劈
                pad7 = false;
                return 1;

            case VK_NUMPAD4: // 横批
                pad4 = false;
                return 1;

            case VK_NUMPAD1: // 剑技蓄力
                return 1;

            case VK_NUMPAD0: // 下劈
                pad0 = false;
                return 1;

            case VK_NUMPAD8: // 道具1
                pad8 = false;
                return 1;

            case VK_NUMPAD5: // 技能
                pad5 = false;
                return 1;

             case VK_NUMPAD2: // 道具2
                 pad2 = false;
                 return 1;

             case VK_NUMPAD3: // 下冲
                 pad3 = false;
                 return 1;

            case VK_NUMPAD9: //小地图
            // case VK_DECIMAL:
            case VK_TAB:
                map_pressed = false;
                SendKey(map_vkey, true);
                return 1;

            case VK_RETURN:
            case VK_LSHIFT:
                SendKey('K', true);
                return 1;

            case VK_END:
            // case VK_OEM_3:
            case 'R':
                SendKey(item_vkey, true);
                return 1;

            default: break;
        }
    }

    return CallNextHookEx(keyboard_hook, n_code, w_param, l_param);
}

// 窗口过程处理
LRESULT CALLBACK wnd_proc(const HWND hwnd, const UINT msg, const WPARAM w_param, const LPARAM l_param) {
    // 创建自定义字体
    static HFONT hFont = nullptr;
    if (hFont == nullptr) {
        hFont = CreateFontW(
            24, // 字体高度
            0, // 字体宽度
            0, // 文本倾斜角度
            0, // 字符基线倾斜角度
            FW_NORMAL, // 字体粗细
            FALSE, // 是否斜体
            FALSE, // 是否下划线
            FALSE, // 是否删除线
            DEFAULT_CHARSET, // 字符集
            OUT_DEFAULT_PRECIS, // 输出精度
            CLIP_DEFAULT_PRECIS, // 裁剪精度
            CLEARTYPE_QUALITY, // 输出质量 - 使用ClearType
            DEFAULT_PITCH, // 字符间距
            L"微软雅黑" // 字体名称
        );

        // 如果微软雅黑不可用，使用系统默认字体
        if (hFont == nullptr) {
            hFont = CreateFont(
                16, 0, 0, 0, FW_NORMAL, FALSE, FALSE, FALSE,
                DEFAULT_CHARSET, OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS,
                CLEARTYPE_QUALITY, DEFAULT_PITCH, nullptr
            );
        }
    }

    // 绘制提示文本
    static auto hint_text =
        L"丝之歌按键扩展（此工具免费）\n"
        L"首次使用前修改丝之歌按键键位为：\n"
        L"WASD 上左下右，空格跳跃，攻击4，技能5\n"
        L"飞针K，冲刺Lshift, 地图tap, 工具栏R\n"
        L"\n"
        L"使用：\n"
        L"横向移动添加覆盖功能,AD同时按住人物不会不动,会以后按的键的方向为准\n"
        L"\n"
        L"(以下数字均代指小键盘数字键,开启本程序时最好确保小键盘灯常量(数字模式))\n"
        L"4劈砍 7上劈 0下劈 (为此而生)\n"
        L"5技能 8道具1 2道具2\n"
        L"以上劈砍和魔法均可自动连发（配合快劈，快冲效果更佳）\n"
        L"按1蓄力剑技启动自动蓄力模式，按4普攻取消自动蓄力模式\n"
        L"1为自动蓄力剑技，蓄力完成后按1、7、0可释放对应剑技，释放后无缝自动蓄力下一次\n"
        L"3下冲\n"
        L"\n"
        L"按住D连点Q 保持右移同时左劈\n"
        L"按住A连点E 保持左移同时右劈\n"
        L"右走时按Caps左冲，左走时按F右冲\n"
        L"回身劈，回身冲只建议点按，长按会累积延迟导致松开后还会继续劈砍或冲刺一段时间\n"
        L"\n"
        L"\n"
        L"                                                                                             ------ made by jackens"
        L"\n"
        L"                                                                                             ------ modified by zsh";

    switch (msg) {
    case WM_PAINT: {
        PAINTSTRUCT ps;
        RECT rect;
        HDC hdc = BeginPaint(hwnd, &ps);
        GetClientRect(hwnd, &rect);

        // 选择自定义字体
        HFONT hOldFont = static_cast<HFONT>(SelectObject(hdc, hFont));

        // 设置文本背景模式为透明
        SetBkMode(hdc, TRANSPARENT);

        // 绘制文本
        DrawTextW(hdc, hint_text, -1, &rect, DT_LEFT | DT_TOP);

        // 恢复旧字体
        SelectObject(hdc, hOldFont);

        EndPaint(hwnd, &ps);
        return 0;
    }

    case WM_CLOSE:
        DestroyWindow(hwnd);
        break;

    case WM_DESTROY:
        // 删除字体资源
        if (hFont != nullptr) {
            DeleteObject(hFont);
            hFont = nullptr;
        }

        if (keyboard_hook) {
            UnhookWindowsHookEx(keyboard_hook);
            keyboard_hook = nullptr;
        }
        PostQuitMessage(0);
        break;

    default:
        return DefWindowProc(hwnd, msg, w_param, l_param);
    }
    return 0;
}


int WINAPI WinMain(HINSTANCE hInstance, HINSTANCE hPrevInstance, LPSTR lpCmdLine, int nCmdShow) {
    WNDCLASSEXW wc;
    MSG msg;

    constexpr WCHAR sz_class_name[] = L"myWindowClass";

    // 1. 设置注册窗口结构体
    wc.cbSize = sizeof(WNDCLASSEX); // 注册窗口结构体的大小
    wc.style = CS_HREDRAW | CS_VREDRAW; // 窗口的样式
    wc.lpfnWndProc = wnd_proc; // 指向窗口处理过程的函数指针
    wc.cbClsExtra = 0; // 指定紧跟在窗口类结构后的附加字节数
    wc.cbWndExtra = 0; // 指定紧跟在窗口事例后的附加字节数
    wc.hInstance = hInstance; // 本模块的实例句柄
    wc.hIcon = LoadIcon(hInstance, MAKEINTRESOURCE(IDI_SILKSONGKEYEXTENSION)); // 图标的句柄
    wc.hCursor = LoadCursor(nullptr, IDC_ARROW); // 光标的句柄
    // ReSharper disable once CppFunctionalStyleCast
    wc.hbrBackground = HBRUSH(COLOR_WINDOW + 1); // 背景画刷的句柄  // NOLINT(performance-no-int-to-ptr)
    wc.lpszMenuName = nullptr; // 指向菜单的指针
    wc.lpszClassName = sz_class_name; // 指向类名称的指针
    wc.hIconSm = LoadIcon(hInstance, MAKEINTRESOURCE(IDI_SMALL)); // 和窗口类关联的小图标

    // 2. 使用【窗口结构体】注册窗口
    if (!RegisterClassExW(&wc)) {
        MessageBoxW(nullptr, L"窗口注册失败！", L"错误", MB_ICONEXCLAMATION | MB_OK);
        return 0;
    }

    // 3. 创建窗口
    const HWND hwnd = CreateWindowExW(
        WS_EX_CLIENTEDGE, // 窗口的扩展风格
        sz_class_name, // 指向注册类名的指针
        L"丝之歌按键扩展v1.0", // 指向窗口名称的指针
        WS_OVERLAPPEDWINDOW, // 窗口风格
        CW_USEDEFAULT, CW_USEDEFAULT, 720, 870, // 窗口的 x,y 坐标以及宽高
        nullptr, // 父窗口的句柄
        nullptr, // 菜单的句柄
        hInstance, // 应用程序实例的句柄
        nullptr // 指向窗口的创建数据
    );


    if (hwnd == nullptr) {
        MessageBoxW(nullptr, L"窗口创建失败", L"错误", MB_ICONEXCLAMATION | MB_OK);
        return 0;
    }

    // 4. 显示窗口
    ShowWindow(hwnd, nCmdShow);
    UpdateWindow(hwnd);

    // 设置键盘全局监听
    keyboard_hook = SetWindowsHookEx(
        WH_KEYBOARD_LL, // 监听类型【键盘】
        keyboard_proc, // 处理函数
        hInstance, // 当前实例句柄
        0 // 监听窗口句柄(NULL为全局监听)
    );

    //缩减键盘重复延时
    SystemParametersInfo(SPI_SETKEYBOARDDELAY, 0, 0, SPIF_SENDWININICHANGE);
    //加快按键重复速度
    SystemParametersInfo(SPI_SETKEYBOARDSPEED, 31, 0, SPIF_SENDWININICHANGE);

    if (keyboard_hook == nullptr) {
        WCHAR text[256];
        swprintf_s(text, L"键盘监听失败！error : %d \n", GetLastError()); // NOLINT(cert-err33-c)
        MessageBoxW(hwnd, text, L"错误", MB_OK);
        return 1;
    }

    // 5. 消息循环
    // while (GetMessage(&msg, nullptr, 0, 0) > 0) {
    //     TranslateMessage(&msg);
    //     DispatchMessage(&msg);
    // }

    // 兼容消息循环和按键事件处理
    while (true) {
        if (PeekMessage(&msg, nullptr, 0, 0, PM_REMOVE)) {
            if (msg.message == WM_QUIT) break;
            TranslateMessage(&msg);
            DispatchMessage(&msg);
        }
        else {
            // 消息循环外处理按键事件，防止事件阻塞
            keyboard_continue_proc();
            Sleep(16); // 防止CPU占用过高
        }
    }

    // 清理资源
    if (keyboard_hook) {
        UnhookWindowsHookEx(keyboard_hook);
    }

    return static_cast<int>(msg.wParam);
}
