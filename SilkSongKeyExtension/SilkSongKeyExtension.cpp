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
BYTE cast_vkey = VK_NUMPAD5;       // 技能
BYTE map_vkey = VK_TAB;            // 快速地图
BYTE super_dash_vkey = VK_RETURN;  // 飞针，游戏绑定为小键盘 Enter
// BYTE dream_nail_vkey = VK_ADD;  // 织忆弦针
BYTE item_vkey = 'R';       // 道具栏

// 回身转向的等待时间，单位ms；回身劈和冲刺通过状态机等待，不阻塞键盘钩子
// 延迟过低会导致游戏读取不到回身指令导致无法回身，延迟过高会导致回身劈反应迟缓
// 回身动作每次按下只启动一次，按住保持，松开结束
constexpr int back_delay_time = 20;
constexpr DWORD back_dash_min_hold = 16; // 极短点按也至少发送一次可检测的冲刺脉冲

bool silk_song_game_active = false;
DWORD last_window_check = 0;

// 前台窗口检测间隔，单位ms，用于检查前台窗口是否为Silk Song，可自行调整
// 间隔过低会频繁检测前台窗口，造成部分性能占用，高配机可忽略
// 间隔过高导致切出游戏后按键映射还继续存在，打字等操作可能会对其他软件造成干扰，如果你肯在切出后等待超过这个间隔时间再做其他事就不影响
constexpr DWORD window_check_interval = 400;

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
bool pad6 = false;  // 冲刺
bool Lshift = false;  // 冲刺
bool w = false;     // 实体上方向键
bool s = false;     // 实体下方向键
bool up_sent = false;
bool down_sent = false;
bool nail_sent = false;
bool cast_sent = false;
bool dash_sent = false;
bool f_pressed = false;
bool caps_pressed = false;
bool left_sent = false;
bool right_sent = false;
enum class BackDashPhase { Idle, Turning, Dashing };
BackDashPhase back_dash_phase = BackDashPhase::Idle;
int back_dash_direction = 0; // -1 左，1 右
DWORD back_dash_started = 0;
bool back_dash_sent = false;
bool q_pressed = false;
bool e_pressed = false;
enum class BackNailPhase { Idle, Turning, Attacking };
BackNailPhase back_nail_phase = BackNailPhase::Idle;
int back_nail_direction = 0;
DWORD back_nail_started = 0;
bool back_nail_sent = false;
constexpr DWORD back_nail_min_hold = 16;

bool a = false;
bool d = false;

// bool space; // 跳跃
// bool dream_nail_pressed = false; // 织忆弦针
bool map_pressed = false; // 快速地图
bool main_enter = false;
bool pad_enter = false;
bool left_ctrl = false;
bool needle_sent = false;

// 统一按键发送函数：自动补充硬件扫描码
void SendKey(BYTE vk, bool key_up) {
    BYTE sc = static_cast<BYTE>(MapVirtualKey(vk, MAPVK_VK_TO_VSC));
    DWORD flags = key_up ? KEYEVENTF_KEYUP : 0;
    // 两个回车共用 VK_RETURN 和扫描码 0x1C，小键盘 Enter 需要 E0 前缀。
    if (vk == VK_RETURN) flags |= KEYEVENTF_EXTENDEDKEY;
    keybd_event(vk, sc, flags, 0);
}

// 只在状态变化时发送，避免长按重复事件打断蓄力
void SyncKey(BYTE vk, bool held, bool& sent) {
    if (held != sent) {
        sent = held;
        SendKey(vk, !held);
    }
}

void sync_held_keys() {
    SyncKey(super_dash_vkey, main_enter || pad_enter || left_ctrl, needle_sent);
    const bool nail = pad4 || pad7 || pad0 || back_nail_sent;
    const bool cast = pad5 || pad8 || pad2;
    const bool up = w || pad7 || pad8;
    const bool down = s || pad0 || pad2 || pad3;
    const bool dash = pad6 || Lshift || pad3 || back_dash_sent;

    // 松开攻击时方向仍保持，供松键释放的剑技判断方向
    if (!nail) SyncKey(nail_vkey, false, nail_sent);
    if (!cast) SyncKey(cast_vkey, false, cast_sent);
    if (!dash) SyncKey(dash_vkey, false, dash_sent);
    SyncKey(up_vkey, up, up_sent);
    SyncKey(down_vkey, down, down_sent);
    if (nail) SyncKey(nail_vkey, true, nail_sent);
    if (cast) SyncKey(cast_vkey, true, cast_sent);
    if (dash) SyncKey(dash_vkey, true, dash_sent);
}

void sync_horizontal_keys() {
    const int direction = back_dash_direction ? back_dash_direction : back_nail_direction;
    const bool left = direction ? direction < 0 :
        (a && (!d || moving_left));
    const bool right = direction ? direction > 0 :
        (d && (!a || moving_right));
    if (!left) SyncKey(left_vkey, false, left_sent);
    if (!right) SyncKey(right_vkey, false, right_sent);
    if (left) SyncKey(left_vkey, true, left_sent);
    if (right) SyncKey(right_vkey, true, right_sent);
}

void begin_back_dash(int direction) {
    // 不排队，也不打断已经按住的冲刺
    if (back_dash_phase != BackDashPhase::Idle || dash_sent ||
        back_nail_phase != BackNailPhase::Idle) return;
    back_dash_direction = direction;
    back_dash_phase = BackDashPhase::Turning;
    back_dash_started = GetTickCount();
    sync_horizontal_keys();
}

void update_back_dash() {
    const DWORD now = GetTickCount();
    if (back_dash_phase == BackDashPhase::Turning &&
        now - back_dash_started >= back_delay_time) {
        back_dash_phase = BackDashPhase::Dashing;
        back_dash_started = now;
        back_dash_sent = true;
        sync_held_keys();
    }
    const bool held = back_dash_direction < 0 ? caps_pressed : f_pressed;
    if (back_dash_phase == BackDashPhase::Dashing && !held &&
        now - back_dash_started >= back_dash_min_hold) {
        back_dash_sent = false;
        sync_held_keys(); // 先结束冲刺，再恢复原来的移动方向
        back_dash_phase = BackDashPhase::Idle;
        back_dash_direction = 0;
        sync_horizontal_keys();
    }
}

void begin_back_nail(int direction) {
    if (back_nail_phase != BackNailPhase::Idle || nail_sent ||
        back_dash_phase != BackDashPhase::Idle) return;
    back_nail_direction = direction;
    back_nail_phase = BackNailPhase::Turning;
    back_nail_started = GetTickCount();
    sync_horizontal_keys();
}

void update_back_nail() {
    const DWORD now = GetTickCount();
    if (back_nail_phase == BackNailPhase::Turning &&
        now - back_nail_started >= back_delay_time) {
        back_nail_phase = BackNailPhase::Attacking;
        back_nail_started = now;
        back_nail_sent = true;
        sync_held_keys();
    }
    const bool held = back_nail_direction < 0 ? q_pressed : e_pressed;
    if (back_nail_phase == BackNailPhase::Attacking && !held &&
        now - back_nail_started >= back_nail_min_hold) {
        back_nail_sent = false;
        sync_held_keys();
        back_nail_phase = BackNailPhase::Idle;
        back_nail_direction = 0;
        sync_horizontal_keys();
    }
}

void release_held_keys() {
    main_enter = pad_enter = left_ctrl = false;
    pad4 = pad7 = pad0 = pad5 = pad8 = pad2 = pad3 = pad6 = Lshift = false;
    f_pressed = caps_pressed = back_dash_sent = false;
    back_dash_phase = BackDashPhase::Idle;
    back_dash_direction = 0;
    q_pressed = e_pressed = back_nail_sent = false;
    back_nail_phase = BackNailPhase::Idle;
    back_nail_direction = 0;
    w = s = false;
    sync_held_keys();
    a = d = moving_left = moving_right = false;
    sync_horizontal_keys();
    if (map_pressed) SendKey(map_vkey, true);
    map_pressed = false;
}

// 前台窗口检测
void foreground_window_check() {
    DWORD current_time = GetTickCount();
    // 避免检查过于频繁
    if (current_time - last_window_check >= window_check_interval) {
        const bool was_active = silk_song_game_active;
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
        if (was_active && !silk_song_game_active) release_held_keys();
    }
}

// 连续处理左右移动覆盖；攻击组合键由钩子按实际按压时间处理
void keyboard_continue_proc() {
    // 前台窗口检测
    foreground_window_check();
    if (!silk_song_game_active) return;

    update_back_dash();
    update_back_nail();
    sync_horizontal_keys();
}

DWORD remaining_time(DWORD now, DWORD started, DWORD duration) {
    const DWORD elapsed = now - started;
    return elapsed >= duration ? 0 : duration - elapsed;
}

DWORD next_wait_time() {
    const DWORD now = GetTickCount();
    DWORD wait_ms = remaining_time(now, last_window_check, window_check_interval);
    if (!silk_song_game_active) return wait_ms;
    if (back_dash_phase == BackDashPhase::Turning) {
        const DWORD remaining = remaining_time(now, back_dash_started, back_delay_time);
        if (remaining < wait_ms) wait_ms = remaining;
    }
    else if (back_dash_phase == BackDashPhase::Dashing &&
        !(back_dash_direction < 0 ? caps_pressed : f_pressed)) {
        const DWORD remaining = remaining_time(now, back_dash_started, back_dash_min_hold);
        if (remaining < wait_ms) wait_ms = remaining;
    }
    if (back_nail_phase == BackNailPhase::Turning) {
        const DWORD remaining = remaining_time(now, back_nail_started, back_delay_time);
        if (remaining < wait_ms) wait_ms = remaining;
    }
    else if (back_nail_phase == BackNailPhase::Attacking &&
        !(back_nail_direction < 0 ? q_pressed : e_pressed)) {
        const DWORD remaining = remaining_time(now, back_nail_started, back_nail_min_hold);
        if (remaining < wait_ms) wait_ms = remaining;
    }
    return wait_ms;
}

DWORD source_key(const KBDLLHOOKSTRUCT& input) {
    // Shift/NumLock 会改变小键盘虚拟键值；按物理扫描码识别，避免松键匹配失败
    if (!(input.flags & LLKHF_EXTENDED)) {
        switch (input.scanCode) {
        case 0x52: return VK_NUMPAD0;
        case 0x50: return VK_NUMPAD2;
        case 0x51: return VK_NUMPAD3;
        case 0x4B: return VK_NUMPAD4;
        case 0x4C: return VK_NUMPAD5;
        case 0x4D: return VK_NUMPAD6;
        case 0x47: return VK_NUMPAD7;
        case 0x48: return VK_NUMPAD8;
        case 0x49: return VK_NUMPAD9;
        }
    }
    if (input.vkCode == VK_SHIFT && input.scanCode == 0x2A) return VK_LSHIFT;
    return input.vkCode;
}


// 键盘钩子函数 仅对 按下、持续按压、抬起 做基本的按键映射
LRESULT CALLBACK keyboard_proc(const int n_code, const WPARAM w_param, const LPARAM l_param) {
    // 忽略系统消息等其他事件
    if (n_code < 0) {
        return CallNextHookEx(keyboard_hook, n_code, w_param, l_param);
    }

    // 将 l_param 转回钩子结构体指针
    PKBDLLHOOKSTRUCT p = (PKBDLLHOOKSTRUCT)l_param; // NOLINT(performance-no-int-to-ptr)

    // 如果是我们自己注入的键盘事件（比如通过 keybd_event/SendInput 注入），
    // 则不要再次处理/吞掉，交给下一个钩子或系统处理。否则会导致注入的按键被本钩子拦截，目标程序收不到
    // LLKHF_INJECTED 标志表示该事件为注入事件
    if (p->flags & LLKHF_INJECTED) {
        return CallNextHookEx(keyboard_hook, n_code, w_param, l_param);
    }

    // 钩子只读取缓存状态，窗口查询由主循环按间隔处理
    if (!silk_song_game_active) {
        return CallNextHookEx(keyboard_hook, n_code, w_param, l_param);
    }

    // NumLock 转换产生的临时 Shift 事件不是实体松手，不能结束/重启冲刺
    if ((p->vkCode == VK_SHIFT || p->vkCode == VK_LSHIFT || p->vkCode == VK_RSHIFT) &&
        (p->scanCode == 0x22A || p->scanCode == 0x236 ||
         ((p->flags & LLKHF_EXTENDED) && (p->scanCode == 0x2A || p->scanCode == 0x36)))) {
        return 1;
    }
    const DWORD vk = source_key(*p);
    if (vk == VK_RETURN || vk == VK_LCONTROL) {
        const bool pressed = w_param == WM_KEYDOWN || w_param == WM_SYSKEYDOWN;
        if (vk == VK_LCONTROL) left_ctrl = pressed;
        else if (p->flags & LLKHF_EXTENDED) pad_enter = pressed;
        else main_enter = pressed;
        sync_held_keys();
        return 1;
    }

    if (w_param == WM_KEYDOWN || w_param == WM_SYSKEYDOWN) {
        // 处理按键按下事件
        switch (vk) {
            // case ' ': // 跳跃
            //     SendKey(jump_vkey, false);
            //     return 1;

        case 'S': // 下  下看
            s = true;
            sync_held_keys();
            return 1;

        case 'W': // 上  向上看、交互
            w = true;
            sync_held_keys();
            return 1;

        case 'A': // 左移动
            if (!a) {
                a = true;
                moving_left = true;
                moving_right = false;
            }
            sync_horizontal_keys();
            return 1;

        case 'D': // 右移动
            if (!d) {
                d = true;
                moving_right = true;
                moving_left = false;
            }
            sync_horizontal_keys();
            return 1;

        case VK_NUMPAD6:  // 冲刺
            pad6 = true;
            sync_held_keys();
            return 1;

        case VK_LSHIFT:  // 冲刺
            Lshift = true;
            sync_held_keys();
            return 1;

        case VK_NUMPAD7: // 上劈
            pad7 = true;
            sync_held_keys();
            return 1;

        case VK_NUMPAD4: // 横劈
            pad4 = true;
            sync_held_keys();
            return 1;

        case VK_NUMPAD0: // 下劈
            pad0 = true;
            sync_held_keys();
            return 1;

        case VK_NUMPAD8: // 技能+上
            pad8 = true;
            sync_held_keys();
            return 1;

        case VK_NUMPAD5: // 技能/工具
            pad5 = true;
            sync_held_keys();
            return 1;

        case VK_NUMPAD2: // 技能+下
            pad2 = true;
            sync_held_keys();
            return 1;

        case VK_NUMPAD3: // 按住下冲，松开释放
            pad3 = true;
            sync_held_keys();
            return 1;

        case VK_NUMPAD9:    // 快速地图
        // case VK_DECIMAL: 
        case VK_TAB: 
            if (!map_pressed) {
                map_pressed = true;
                SendKey(map_vkey, false);
            }
            return 1;

        // case VK_ADD: // 小键盘加号
        //     SendKey(dream_nail_vkey, false);
        //     return 1;

        case VK_END: // 道具栏
        case 'R':
        // case VK_OEM_3: 
            SendKey(item_vkey, false);
            return 1;

        case 'Q':
            if (!q_pressed) {
                q_pressed = true;
                begin_back_nail(-1);
            }
            return 1;

        case 'E':
            if (!e_pressed) {
                e_pressed = true;
                begin_back_nail(1);
            }
            return 1;

        case VK_CAPITAL:
            if (!caps_pressed) {
                caps_pressed = true;
                begin_back_dash(-1);
            }
            return 1;

        case 'F':
            if (!f_pressed) {
                f_pressed = true;
                begin_back_dash(1);
            }
            return 1;
        default: break;
        }
    }
    if (w_param == WM_KEYUP || w_param == WM_SYSKEYUP) {
        // 处理按键抬起事件
        switch (vk) {
            // case ' ':
            //     SendKey(jump_vkey, true);
            //     return 1;

            case 'S':   // 下
                s = false;
                sync_held_keys();
                return 1;

            case 'W':   // 上
                w = false;
                sync_held_keys();
                return 1;

            case 'A':   // 左
                a = false;
                sync_horizontal_keys();
                return 1;

            case 'D':   // 右
                d = false;
                sync_horizontal_keys();
                return 1;

            case 'Q':  
                q_pressed = false;
                update_back_nail();
                return 1;

            case 'E':
                e_pressed = false;
                update_back_nail();
                return 1;

            case VK_NUMPAD6:  // 冲刺
                pad6 = false;
                sync_held_keys();
                return 1;

            case VK_LSHIFT:   // 冲刺
                Lshift = false;
                sync_held_keys();
                return 1;

            case VK_CAPITAL:
                caps_pressed = false;
                update_back_dash();
                return 1;

            case 'F':
                f_pressed = false;
                update_back_dash();
                return 1;

            case VK_NUMPAD7: // 上劈
                pad7 = false;
                sync_held_keys();
                return 1;

            case VK_NUMPAD4: // 横劈
                pad4 = false;
                sync_held_keys();
                return 1;

            case VK_NUMPAD0: // 下劈
                pad0 = false;
                sync_held_keys();
                return 1;

            case VK_NUMPAD8: // 技能+上
                pad8 = false;
                sync_held_keys();
                return 1;

            case VK_NUMPAD5: // 技能/工具
                pad5 = false;
                sync_held_keys();
                return 1;

            case VK_NUMPAD2: // 技能+下
                pad2 = false;
                sync_held_keys();
                return 1;

            case VK_NUMPAD3: // 下冲
                pad3 = false;
                sync_held_keys();
                return 1;

            case VK_NUMPAD9: // 快速地图
            // case VK_DECIMAL:
            case VK_TAB:
                map_pressed = false;
                SendKey(map_vkey, true);
                return 1;

            case VK_END:   // 工具栏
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
        L"丝之歌按键扩展\n"
        L"首次使用前修改丝之歌按键键位为：\n"
        L"WASD 上左下右，攻击4，技能5\n"
        L"飞针小键盘Enter，冲刺6，快速地图Tab，工具栏R\n"
        L"\n"
        L"使用：\n"
        L"(以下数字均代指小键盘数字键,开启本程序时最好确保小键盘灯常量(数字模式))\n"
        L"4横劈 7上劈 0下劈\n"
        L"5技能 8技能+上 2技能+下\n"
        L"6或左Shift冲刺，3下冲\n"
        L"Enter或左Ctrl使用飞针\n"
        L"Tab或9打开快速地图\n"
        L"R或End打开工具栏\n"
        L"\n"
        L"横向移动添加覆盖功能,AD同时按住人物不会不动,会以后按的键的方向为准\n"
        L"\n"
        L"Q向左回身劈，E向右回身劈；按住可蓄力，松开恢复原移动方向\n"
        L"右走时按Caps左冲，左走时按F右冲\n"
        L"回身劈和回身冲刺每次按下只启动一次，均支持长按\n"
        L"\n";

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
        release_held_keys();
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
        L"丝之歌按键扩展v2.0", // 指向窗口名称的指针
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

    // 不修改系统全局键盘重复速度和延时

    if (keyboard_hook == nullptr) {
        WCHAR text[256];
        swprintf_s(text, L"键盘监听失败！error : %d \n", GetLastError()); // NOLINT(cert-err33-c)
        MessageBoxW(hwnd, text, L"错误", MB_OK);
        return 1;
    }

    // 先处理输入消息；仅在窗口检查或回身状态到期时主动唤醒
    keyboard_continue_proc();
    bool quitting = false;
    while (!quitting) {
        // 分批处理，既优先响应输入，也避免消息繁忙时饿死回身定时处理
        for (int count = 0; count < 32 && PeekMessage(&msg, nullptr, 0, 0, PM_REMOVE); ++count) {
            if (msg.message == WM_QUIT) {
                quitting = true;
                break;
            }
            TranslateMessage(&msg);
            DispatchMessage(&msg);
        }
        if (quitting) break;
        keyboard_continue_proc();
        // 新输入会立即唤醒；空闲或普通长按不再每 16ms 轮询
        MsgWaitForMultipleObjectsEx(0, nullptr, next_wait_time(), QS_ALLINPUT, MWMO_INPUTAVAILABLE);
    }
    // 清理资源
    if (keyboard_hook) {
        UnhookWindowsHookEx(keyboard_hook);
    }

    return static_cast<int>(msg.wParam);
}
