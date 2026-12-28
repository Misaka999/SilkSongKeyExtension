// Compile with UNICODE/_UNICODE, then link user32.lib and gdi32.lib
// Exercise the real hook without installing it or injecting system input
#include <windows.h>
#include <cassert>
#include <vector>
#include <utility>
#include <cwchar>

using Event = std::pair<BYTE, bool>;
std::vector<Event> events;
bool game_foreground = true;
DWORD test_time = 1000;
int window_checks = 0;
DWORD WINAPI TestTickCount() { return test_time; }

void WINAPI RecordKey(BYTE vk, BYTE scan, DWORD flags, ULONG_PTR) {
    if (vk == VK_RETURN) assert(scan == 0x1C && (flags & KEYEVENTF_EXTENDEDKEY));
    events.emplace_back(vk, (flags & KEYEVENTF_KEYUP) != 0);
}
HWND WINAPI TestForeground() {
    ++window_checks;
    return reinterpret_cast<HWND>(1);
}
int WINAPI TestWindowText(HWND, LPWSTR text, int size) {
    const wchar_t* title = game_foreground ? L"Hollow Knight Silksong" : L"Other app";
    wcscpy_s(text, size, title);
    return static_cast<int>(wcslen(text));
}

#define keybd_event RecordKey
#define GetForegroundWindow TestForeground
#define GetWindowTextW TestWindowText
#define GetTickCount TestTickCount
#include "../SilkSongKeyExtension/SilkSongKeyExtension.cpp"
#undef keybd_event
#undef GetForegroundWindow
#undef GetWindowTextW
#undef GetTickCount

void key(DWORD vk, bool up = false, DWORD scan = 0, DWORD flags = 0) {
    KBDLLHOOKSTRUCT input = {};
    input.vkCode = vk;
    input.scanCode = scan;
    input.flags = flags;
    keyboard_proc(HC_ACTION, up ? WM_KEYUP : WM_KEYDOWN,
                  reinterpret_cast<LPARAM>(&input));
}
void expect(std::initializer_list<Event> expected) {
    assert(events == std::vector<Event>(expected));
    events.clear();
}

int main() {
    foreground_window_check();
    assert(next_wait_time() == window_check_interval);
    for (DWORD source : {VK_RETURN, VK_LCONTROL}) {
        key(source);
        key(source);
        expect({{VK_RETURN, false}});
        key(source, true);
        expect({{VK_RETURN, true}});
    }
    key(VK_RETURN, false, 0x1C, LLKHF_EXTENDED);
    key(VK_LCONTROL);
    key(VK_RETURN, true, 0x1C, LLKHF_EXTENDED);
    expect({{VK_RETURN, false}});
    release_held_keys();
    expect({{VK_RETURN, true}});
    // Every mapped combination follows actual down/up, including release order
    const struct { DWORD source; BYTE direction; BYTE action; } mappings[] = {
        {VK_NUMPAD0, 'S', VK_NUMPAD4}, {VK_NUMPAD7, 'W', VK_NUMPAD4},
        {VK_NUMPAD4, 0, VK_NUMPAD4},
        {VK_NUMPAD8, 'W', VK_NUMPAD5}, {VK_NUMPAD2, 'S', VK_NUMPAD5},
        {VK_NUMPAD5, 0, VK_NUMPAD5}, {VK_NUMPAD3, 'S', VK_NUMPAD6},
        {VK_NUMPAD6, 0, VK_NUMPAD6}, {VK_LSHIFT, 0, VK_NUMPAD6}
    };
    for (const auto& mapping : mappings) {
        key(mapping.source);
        if (mapping.direction) expect({{mapping.direction, false}, {mapping.action, false}});
        else expect({{mapping.action, false}});
        key(mapping.source); // OS auto-repeat must not restart/release a charge
        sync_held_keys();
        expect({});
        key(mapping.source, true);
        if (mapping.direction) expect({{mapping.action, true}, {mapping.direction, true}});
        else expect({{mapping.action, true}});
    }

    key('S');
    key(VK_NUMPAD0);
    key(VK_NUMPAD0, true);
    expect({{'S', false}, {VK_NUMPAD4, false}, {VK_NUMPAD4, true}});
    key('S', true);
    expect({{'S', true}});

    key(VK_NUMPAD0);
    key('S');
    key('S', true); // Physical release must not cancel the combo's direction
    expect({{'S', false}, {VK_NUMPAD4, false}});
    key(VK_NUMPAD0, true);
    expect({{VK_NUMPAD4, true}, {'S', true}});

    key(VK_NUMPAD0);
    key(VK_NUMPAD2);
    key(VK_NUMPAD0, true); // Shared direction remains held for the skill
    expect({{'S', false}, {VK_NUMPAD4, false}, {VK_NUMPAD5, false}, {VK_NUMPAD4, true}});
    key(VK_NUMPAD2, true);
    expect({{VK_NUMPAD5, true}, {'S', true}});

    key(VK_NUMPAD4);
    key(VK_NUMPAD0);
    key(VK_NUMPAD4, true); // Shared attack remains held
    expect({{VK_NUMPAD4, false}, {'S', false}});
    key(VK_NUMPAD0, true);
    expect({{VK_NUMPAD4, true}, {'S', true}});

    // Both normal dash bindings share one output and never release each other
    key(VK_NUMPAD6);
    key(VK_LSHIFT);
    key(VK_NUMPAD6, true);
    expect({{VK_NUMPAD6, false}});
    key(VK_LSHIFT, true);
    expect({{VK_NUMPAD6, true}});

    // Windows' temporary Shift transitions must not split a long dash
    key(VK_SHIFT, false, 0x2A);
    expect({{VK_NUMPAD6, false}});
    for (int i = 0; i < 100; ++i) {
        key(VK_LSHIFT, true, 0x22A);
        key(VK_LSHIFT, false, 0x22A);
        key(VK_SHIFT, true, 0x2A, LLKHF_EXTENDED);
        key(VK_SHIFT, false, 0x2A, LLKHF_EXTENDED);
        key(VK_LSHIFT, false, 0x2A);
        keyboard_continue_proc();
    }
    expect({});
    assert(Lshift && dash_sent);
    key(VK_SHIFT, true, 0x2A);
    expect({{VK_NUMPAD6, true}});

    // Shift+keypad may arrive as a navigation VK; the physical key is still 6
    key(VK_RIGHT, false, 0x4D);
    key(VK_NUMPAD6, true, 0x4D);
    expect({{VK_NUMPAD6, false}, {VK_NUMPAD6, true}});
    assert(source_key(KBDLLHOOKSTRUCT{VK_RIGHT, 0x4D, LLKHF_EXTENDED}) == VK_RIGHT);
    key(VK_LSHIFT);
    key(VK_NUMPAD3);
    key(VK_NUMPAD3, true);
    expect({{VK_NUMPAD6, false}, {'S', false}, {'S', true}});
    key(VK_LSHIFT, true);
    expect({{VK_NUMPAD6, true}});

    // Turn right while holding A: no blocked hook and no repeated dash edges
    key('A');
    expect({{'A', false}});
    key('F');
    key('F');
    expect({{'A', true}, {'D', false}});
    assert(next_wait_time() == back_delay_time);
    test_time += back_delay_time - 1;
    update_back_dash();
    expect({});
    assert(next_wait_time() == 1);
    ++test_time;
    update_back_dash();
    expect({{VK_NUMPAD6, false}});
    test_time += 100;
    for (int i = 0; i < 100; ++i) { key('F'); keyboard_continue_proc(); }
    expect({});
    key('F', true);
    expect({{VK_NUMPAD6, true}, {'D', true}, {'A', false}});
    key('A', true);
    expect({{'A', true}});

    // A tap released before turning finishes still produces exactly one pulse
    key('D');
    key(VK_CAPITAL);
    key(VK_CAPITAL, true);
    expect({{'D', false}, {'D', true}, {'A', false}});
    test_time += back_delay_time;
    update_back_dash();
    expect({{VK_NUMPAD6, false}});
    test_time += back_dash_min_hold;
    update_back_dash();
    expect({{VK_NUMPAD6, true}, {'A', true}, {'D', false}});
    update_back_dash();
    expect({});
    key('D', true);
    expect({{'D', true}});

    // Q/E use nonblocking turn/hold/release, with no backlog from auto-repeat
    for (const bool to_left : {false, true}) {
        const BYTE movement = to_left ? 'D' : 'A';
        const BYTE turn_key = to_left ? 'Q' : 'E';
        const BYTE turn_movement = to_left ? 'A' : 'D';
        key(movement);
        expect({{movement, false}});
        key(turn_key);
        key(turn_key);
        expect({{movement, true}, {turn_movement, false}});
        test_time += back_delay_time;
        keyboard_continue_proc();
        expect({{VK_NUMPAD4, false}});
        for (int i = 0; i < 100; ++i) {
            test_time += 16;
            key(turn_key);
            keyboard_continue_proc();
        }
        expect({});
        key(turn_key, true);
        expect({{VK_NUMPAD4, true}, {turn_movement, true}, {movement, false}});
        key(movement, true);
        expect({{movement, true}});
        keyboard_continue_proc();
        expect({});
    }

    // Releasing movement during a held turnaround must not restore a stale A
    key('A');
    key('E');
    test_time += back_delay_time;
    keyboard_continue_proc();
    key('A', true);
    test_time += back_nail_min_hold;
    key('E', true);
    expect({{'A', false}, {'A', true}, {'D', false}, {VK_NUMPAD4, false},
            {VK_NUMPAD4, true}, {'D', true}});

    key('Q');
    key('Q', true); // Very short tap still delivers one attack, then releases
    expect({{'A', false}});
    test_time += back_delay_time;
    keyboard_continue_proc();
    expect({{VK_NUMPAD4, false}});
    test_time += back_nail_min_hold;
    keyboard_continue_proc();
    expect({{VK_NUMPAD4, true}, {'A', true}});

    // Even an expired window cache must not cause a query inside the hook
    const int before = window_checks;
    test_time += window_check_interval;
    for (int i = 0; i < 100; ++i) key('S');
    assert(window_checks == before);
    key('S', true);
    expect({{'S', false}, {'S', true}});
    keyboard_continue_proc();
    assert(window_checks == before + 1);
    assert(next_wait_time() == window_check_interval);

    key(VK_NUMPAD0);
    expect({{'S', false}, {VK_NUMPAD4, false}});
    game_foreground = false;
    test_time += window_check_interval;
    foreground_window_check();
    expect({{VK_NUMPAD4, true}, {'S', true}});
    assert(!pad0 && !down_sent && !nail_sent);
    game_foreground = true;
    test_time += window_check_interval;
    keyboard_continue_proc();
    key(VK_NUMPAD0);
    expect({{'S', false}, {VK_NUMPAD4, false}});
    release_held_keys(); // Exit cleanup follows the same release order
    expect({{VK_NUMPAD4, true}, {'S', true}});

    // Focus loss cancels a pending turnaround instead of firing it later
    key('F');
    expect({{'D', false}});
    game_foreground = false;
    test_time += window_check_interval;
    keyboard_continue_proc();
    expect({{'D', true}});
    assert(back_dash_phase == BackDashPhase::Idle && !f_pressed);
    test_time += back_delay_time;
    update_back_dash();
    expect({});

    game_foreground = true;
    test_time += window_check_interval;
    keyboard_continue_proc();
    key('Q');
    expect({{'A', false}});
    game_foreground = false;
    test_time += window_check_interval;
    keyboard_continue_proc();
    expect({{'A', true}});
    assert(back_nail_phase == BackNailPhase::Idle && !q_pressed);
    update_back_nail();
    expect({});
    std::puts("Held-key tests passed.");
}
