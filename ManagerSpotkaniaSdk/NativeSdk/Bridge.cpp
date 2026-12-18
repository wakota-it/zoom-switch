#define WIN32
#define NOMINMAX
#include <windows.h>
#include <cfgmgr32.h>
#include <atomic>
#include <chrono>
#include <iostream>
#include <memory>
#include <string>
#include "ToolSuiteProxyInterface.h"

using namespace ZMToolSuiteProxy;
using namespace std::chrono;
#include "ZoomSdkListener.h"

template<class Ready>
bool WaitFor(Ready ready, milliseconds timeout)
{
    const auto deadline = steady_clock::now() + timeout;
    do {
        MSG msg;
        while (PeekMessageW(&msg, nullptr, 0, 0, PM_REMOVE)) {
            TranslateMessage(&msg);
            DispatchMessageW(&msg);
        }
        if (ready()) return true;
        MsgWaitForMultipleObjectsEx(0, nullptr, 10, QS_ALLINPUT, MWMO_INPUTAVAILABLE);
    } while (steady_clock::now() < deadline);
    return false;
}

template<class Result = BaseResult, class Call>
bool Measure(const char* label, Call call, bool* value = nullptr, milliseconds timeout = seconds(8))
{
    struct Response { std::atomic<int> code{-1}; bool value = false; };
    const auto response = std::make_shared<Response>();
    auto callback = [response](const Result& result) {
        if constexpr (std::is_same_v<Result, BoolValueResult>) response->value = result.bValue;
        response->code = result.error_code;
    };
    const auto start = steady_clock::now();
    if (!call(callback)) {
        std::cout << "@timing " << label << " rejected" << std::endl;
        return false;
    }
    if (!WaitFor([&] { return response->code != -1; }, timeout)) {
        std::cout << "@timing " << label << " timeout" << std::endl;
        return false;
    }
    if (value) *value = response->value;
    std::cout << "@timing " << label << " code=" << response->code << " ms="
              << duration_cast<milliseconds>(steady_clock::now() - start).count();
    if (value) std::cout << " value=" << response->value;
    std::cout << std::endl;
    return response->code == kZMToolSuiteProxyErrorsSuccess;
}


namespace {
using namespace meeting;

struct HostMeeting {
    IMeetingToolkit* meeting;
    IParticipantsToolkit* people;
    IAudioToolkit* audio;
    IVideoToolkit* video;
    std::wstring number;
    unsigned int hostId;

    bool Current() const {
        if (meeting->GetMeetingStatus() != MEETING_STATUS_INMEETING) return false;
        const auto me = people->GetMySelf();
        const auto current = meeting->GetMeetingProperty().strCurrentMeetingNum;
        return me.bHost && me.iUserID == hostId && current && number == current;
    }

    template<class Predicate>
    bool Verify(Predicate predicate, milliseconds timeout = seconds(4)) const {
        return WaitFor([&] { return Current() && predicate(people->GetMySelf()); }, timeout);
    }

    bool Permission(bool& enabled) const {
        return Current() && Measure<BoolValueResult>("Read unmute permission",
            [&](auto cb) { return people->IsParticipantsUnmuteSelfAllowed(cb); }, &enabled);
    }

    bool AllowUnmute(bool enabled) const {
        if (!Current() || !Measure("Set unmute permission",
             [&](auto cb) { return people->AllowParticipantsToUnmuteSelf(enabled, cb); })) return false;
        return WaitFor([&] {
            auto answer = std::make_shared<std::atomic<int>>(-1);
            if (!Current() || !people->IsParticipantsUnmuteSelfAllowed([answer](const BoolValueResult& result) {
                *answer = result.error_code == kZMToolSuiteProxyErrorsSuccess ? int(result.bValue) : 2;
            })) return false;
            WaitFor([&] { return *answer != -1; }, milliseconds(200));
            if (*answer != int(enabled)) Sleep(40);
            return *answer == int(enabled);
        }, seconds(4));
    }

    bool ConfirmParticipantLock() const {
        // MuteAllAudio can finish separately from the permission update.
        // Reassert the lock after all start actions, then check it once
        // Zoom has had time to apply any pending participant changes.
        for (int attempt = 0; attempt < 2; ++attempt) {
            if (!AllowUnmute(false)) continue;
            const auto deadline = steady_clock::now() + milliseconds(220);
            WaitFor([&] { return steady_clock::now() >= deadline; }, milliseconds(300));
            bool allowed = true;
            if (Permission(allowed) && !allowed) {
                std::cout << "@timing Participant unmute verified blocked" << std::endl;
                return true;
            }
        }
        return false;
    }

    bool ComputerAudio(bool enabled) const {
        if (!Current()) return false;
        const auto matches = [enabled](const ZMToolSuiteUser& me) {
            return enabled ? me.audioType == ZMToolSuiteAudioType_Voip : me.audioType == ZMToolSuiteAudioType_None;
        };
        if (matches(people->GetMySelf())) return true;
        if (!Measure(enabled ? "Join audio" : "Leave audio", [&](auto cb) {
            return enabled ? audio->JoinAudio(cb) : audio->LeaveAudio(cb);
        })) return false;
        // Zoom sometimes leaves GetMySelf() stale after joining audio while the meeting shows it connected,
        // so the host's entry in the participant list counts too.
        if (Verify([&](const ZMToolSuiteUser& me) { return matches(me) || matches(people->GetUserByUserID(hostId)); },
                   seconds(enabled ? 12 : 4))) return true; // some accounts confirm joined audio only after 4+ s
        std::cout << "@timing Audio not confirmed myself=" << people->GetMySelf().audioType
                  << " byId=" << people->GetUserByUserID(hostId).audioType << std::endl;
        return false;
    }

    bool Camera(bool enabled) const {
        const auto matches = [enabled](const ZMToolSuiteUser& me) { return me.bVideoOn == enabled; };
        // A delayed reply may still have applied the command. Confirm the
        // live state before issuing an explicit, idempotent second request.
        const int attempts = enabled ? 1 : 2;
        for (int attempt = 0; attempt < attempts; ++attempt) {
            if (!WaitFor([&] { return Current(); }, milliseconds(1200))) {
                std::cout << "@timing Camera host state not ready" << std::endl;
                continue;
            }
            if (matches(people->GetMySelf())) return true;
            const bool accepted = Measure(enabled ? "Camera on" : "Camera off", [&](auto cb) {
                return enabled ? video->UnMuteMyVideo(cb) : video->MuteMyVideo(cb);
            });
            if (accepted ? Verify(matches)
                         : WaitFor([&] { return Current() && matches(people->GetMySelf()); }, milliseconds(750)))
                return true;
            std::cout << "@timing Camera state not confirmed attempt=" << attempt + 1 << std::endl;
        }
        return false;
    }

    // A refused spotlight is reported but never fails the start/stop sequence; true when Zoom changed it.
    bool Spotlight(bool on) const {
        // Nothing to remove when my video was never spotlighted (e.g. no camera on this computer).
        if (!on && Current() && !people->GetMySelf().bSpotlighted) return false;
        if (Current() && Measure(on ? "Spotlight my video" : "Remove spotlight", [&](auto cb) {
            return on ? video->SpotlightMyVideo(cb) : video->UnSpotlightMyVideo(cb);
        })) return true;
        // Zoom's own reason: 1 too few users, 2 too many spotlighted, 3 user cannot be spotlighted, 4 video off, 5 no privilege, 6 not spotlighted.
        auto reason = std::make_shared<std::atomic<int>>(-1);
        if (Current() && (on ? video->CanSpotlight(hostId, [reason](const ZMToolSuiteProxyCanSpotlightResult& r) { *reason = r.result; })
                             : video->CanUnSpotlight(hostId, [reason](const ZMToolSuiteProxyCanUnSpotlightResult& r) { *reason = r.result; })))
            WaitFor([&] { return *reason != -1; }, milliseconds(1000));
        std::cout << "@timing Spotlight refused reason=" << *reason << " video=" << people->GetMySelf().bVideoOn << " participants="
                  << [&] { auto list = meeting->GetParticipantsList(); return list ? list->GetCount() : -1; }() << std::endl;
        std::cout << (*reason == ZMToolSuiteProxySpotResult_Fail_NotEnoughUsers ? "@spotlight-too-few" : "@spotlight-failed") << std::endl;
        return false;
    }

    bool Microphone(bool muted) const {
        if (!Current() || people->GetMySelf().audioType == ZMToolSuiteAudioType_None) return false;
        if (people->GetMySelf().bAudioMuted == muted) return true;
        return Measure(muted ? "Mute host" : "Unmute host", [&](auto cb) {
            return muted ? audio->MuteMyAudio(cb) : audio->UnMuteMyAudio(cb);
        }) && Verify([muted](const auto& me) { return me.bAudioMuted == muted; });
    }
};

void Step(int index) { std::cout << "@step " << index << std::endl; }

// Zoom stalls screen sharing when video is on without a physical camera.
bool HasCamera() {
    GUID camera{0xE5323777, 0xF976, 0x4F5B, {0x9B, 0x55, 0xB9, 0x46, 0x99, 0xC4, 0x6E, 0x44}}; // KSCATEGORY_VIDEO_CAMERA
    ULONG size = 0;
    return CM_Get_Device_Interface_List_SizeW(&size, &camera, nullptr, CM_GET_DEVICE_INTERFACE_LIST_PRESENT) != CR_SUCCESS || size > 1;
}

int SetMode(const HostMeeting& host, bool start, bool spotlight) {
    if (!start) {
        Step(0);
        if (!host.Camera(false)) return 6;
        Step(1);
        if (!host.ComputerAudio(false)) return 6;
        Step(2);
        if (!host.AllowUnmute(true)) return 6;
        Step(3);
        host.Spotlight(false);
        return 0;
    }
    const auto original = host.people->GetMySelf();
    bool oldPermission = false;
    int step = 0;
    Step(step);
    if (!host.Permission(oldPermission)) return 6;
    auto rollback = [&] {
        host.Camera(original.bVideoOn);
        if (original.audioType == ZMToolSuiteAudioType_None) host.ComputerAudio(false);
        else if (original.audioType == ZMToolSuiteAudioType_Voip && host.ComputerAudio(true))
            host.Microphone(original.bAudioMuted);
        host.AllowUnmute(oldPermission);
    };
    auto next = [&step](auto action) { Step(++step); return action(); };
    if (host.AllowUnmute(false) &&
        next([&] { return host.Current() && Measure("Mute participants",
            [&](auto cb) { return host.audio->MuteAllAudio(cb); }); }) &&
        next([&] { return host.Current(); }) &&
        next([&] { return host.ComputerAudio(true); }) &&
        next([&] { if (HasCamera()) return host.Camera(true); std::cout << "@timing No camera, video left off" << std::endl; return true; }) &&
        next([&] { return host.Microphone(false); }) &&
        // With the Zoom tile on the presentation monitor the spotlight waits for the JW tile.
        next([&] { if (spotlight) host.Spotlight(true); else std::cout << "@timing Spotlight deferred to the JW tile" << std::endl; return true; })) {
        Step(++step);
        if (host.ConfirmParticipantLock()) return 0;
        rollback();
        return 12;
    }
    rollback();
    return 6;
}

bool KeepComputerAudioDisconnected(const HostMeeting& host) {
    // Zoom may apply an account's automatic audio connection just after
    // reporting that the meeting has opened.
    for (int attempt = 0; attempt < 2; ++attempt) {
        if (!host.ComputerAudio(false)) continue;
        const auto started = steady_clock::now();
        if (WaitFor([&] {
            return steady_clock::now() - started >= milliseconds(450);
        }, seconds(1)) && host.Current() &&
            host.people->GetMySelf().audioType == ZMToolSuiteAudioType_None) {
            std::cout << "@timing Startup audio verified disconnected" << std::endl;
            return true;
        }
    }
    return false;
}

std::wstring Wide(const std::string& value) {
    if (value.empty()) return {};
    const int size = MultiByteToWideChar(CP_UTF8, MB_ERR_INVALID_CHARS, value.data(), int(value.size()), nullptr, 0);
    if (!size) return {};
    std::wstring result(size, L'\0');
    MultiByteToWideChar(CP_UTF8, MB_ERR_INVALID_CHARS, value.data(), int(value.size()), result.data(), size);
    return result;
}

bool SameMeetingNumber(const wchar_t* actual, const std::wstring& expected) {
    if (!actual || expected.empty()) return false;
    std::wstring digits;
    for (const wchar_t* c = actual; *c; ++c) {
        if (*c >= L'0' && *c <= L'9') digits += *c;
        else if (*c != L' ' && *c != L'-' && *c != L'\u00A0' && *c != L'\u202F') return false;
    }
    return digits == expected;
}

struct PresentationMonitor {
    std::wstring device;

    bool Connected() const {
        if (device.empty()) return false;
        Match result{device, false};
        EnumDisplayMonitors(nullptr, nullptr, Check, reinterpret_cast<LPARAM>(&result));
        return result.found;
    }

private:
    struct Match { const std::wstring& name; bool found; };

    static BOOL CALLBACK Check(HMONITOR monitor, HDC, LPRECT, LPARAM data) {
        auto& match = *reinterpret_cast<Match*>(data);
        MONITORINFOEXW info{};
        info.cbSize = sizeof(info);
        if (!GetMonitorInfoW(monitor, &info) || (info.dwFlags & MONITORINFOF_PRIMARY) ||
            match.name != info.szDevice) return TRUE;
        match.found = true;
        return FALSE;
    }
};

int SharePresentation(const HostMeeting& host, const std::string& payload) {
    const PresentationMonitor target{Wide(payload)};
    if (!host.Current() || !target.Connected()) return 13;
    std::cout << "@timing Presentation monitor verified" << std::endl;

    auto sharing = GetShareToolkit();
    if (!sharing) return 14;
    auto shareStatus = [&](bool& active) {
        return Measure<BoolValueResult>("Read sharing status", [&](auto done) {
            return sharing->GetSharingStatus(host.hostId, [done](const GetSharingStatusResult& status) {
                BoolValueResult result;
                result.error_code = status.error_code;
                result.bValue = status.status == ZMToolSuiteShareStatus_Started;
                done(result);
            });
        }, &active, milliseconds(1200));
    };
    std::cout << "@timing Checking current share" << std::endl;
    bool alreadySharing = false;
    if (!shareStatus(alreadySharing) || alreadySharing) return 14;
    std::cout << "@timing Checking share options" << std::endl;
    const bool supportsSound = sharing->IsSupportShareComputerSound();
    const bool supportsVideo = sharing->IsSupportOptimizeForSharedVideo();
    const bool previousSound = supportsSound && sharing->IsShareComputerSoundFeatureOn();
    const bool previousVideo = supportsVideo && sharing->IsOptimizeForSharedVideoFeatureOn();
    auto enableSound = [&](bool on) {
        std::cout << "@timing Requesting shared computer sound=" << on << std::endl;
        return Measure("Set shared computer sound", [&](auto cb) {
            return sharing->EnableShareComputerSoundFeature(on, cb);
        }, nullptr, milliseconds(1800)) &&
            WaitFor([&] { return host.Current() && sharing->IsShareComputerSoundFeatureOn() == on; }, milliseconds(950));
    };
    auto optimizeVideo = [&](bool on) {
        std::cout << "@timing Requesting video optimization=" << on << std::endl;
        return Measure("Set video optimization", [&](auto cb) {
            return sharing->EnableOptimizeForSharedVideoFeature(on, cb);
        }, nullptr, milliseconds(1800)) &&
            WaitFor([&] { return host.Current() && sharing->IsOptimizeForSharedVideoFeatureOn() == on; }, milliseconds(950));
    };
    const auto restoreOptions = [&] {
        if (!host.Current()) return;
        if (supportsVideo && !previousVideo && sharing->IsOptimizeForSharedVideoFeatureOn()) optimizeVideo(false);
        if (supportsSound && !previousSound && sharing->IsShareComputerSoundFeatureOn()) enableSound(false);
    };
    if (supportsSound && !previousSound && host.Current()) enableSound(true);
    if (supportsVideo && !previousVideo && host.Current()) optimizeVideo(true);
    if (!host.Current() || !target.Connected()) {
        restoreOptions();
        return 13;
    }
    auto device = target.device; // Zoom expects the same UTF-16 device name used by GetMonitorInfoW.
    std::cout << "@timing Requesting whole-monitor sharing" << std::endl;
    bool requested = Measure("Start presentation monitor sharing", [&](auto cb) {
        return sharing->StartMonitorShare(device.data(), cb);
    }, nullptr, seconds(3));
    bool active = false;
    bool verified = false;
    bool statusKnown = false;
    for (int attempt = 0; attempt < 3 && host.Current(); ++attempt) {
        if (attempt > 0) WaitFor([] { return false; }, milliseconds(120));
        statusKnown = shareStatus(active);
        if (statusKnown && active) {
            verified = true;
            break;
        }
    }
    if (verified) {
        // Zoom can change the option states as the share switches to Started.
        if (supportsSound && host.Current() && !sharing->IsShareComputerSoundFeatureOn()) enableSound(true);
        if (supportsVideo && host.Current() && !sharing->IsOptimizeForSharedVideoFeatureOn()) optimizeVideo(true);
        if (!host.Current() || !shareStatus(active) || !active) return 17;
        const bool soundOn = supportsSound && sharing->IsShareComputerSoundFeatureOn();
        const bool videoOn = supportsVideo && sharing->IsOptimizeForSharedVideoFeatureOn();
        std::cout << "@timing Share confirmed sound=" << soundOn << " video=" << videoOn << std::endl;
        if (!soundOn || !videoOn) std::cout << "@share-options-unconfirmed" << std::endl;
        // During a share the host always gets the participants window; a refusal does not undo the share.
        auto controls = GetUIActionToolkit();
        if (controls && host.Current()) Measure("Show participants during share", [&](auto cb) {
            return controls->Switch2MeetingComponent({IPCMeetingComponentType_Participants, true}, cb);
        });
        return 0;
    }
    if (!statusKnown || requested || !host.Current()) return 17;
    restoreOptions();
    return 16;
}

int Run(const std::string& action, const std::string& payload) {
    const bool launching = action == "launch";
    if (launching) {
        WaitFor([] { return premeeting::GetPreMeetingToolkit() != nullptr; }, seconds(8));
        auto pre = premeeting::GetPreMeetingToolkit();
        if (!pre || payload.empty() || payload.size() > 11 ||
            payload.find_first_not_of("0123456789") != std::string::npos) return 7;
        if (!Measure("Start Zoom meeting", [&](auto cb) {
            return pre->StartMeeting({std::stoll(payload), true, true}, cb);
        })) return 7;
    }
    if (launching) {
        const auto expected = Wide(payload);
        if (!WaitFor([&] {
            auto meeting = GetMeetingToolkit();
            if (!meeting || meeting->GetMeetingStatus() != MEETING_STATUS_INMEETING) return false;
            const auto number = meeting->GetMeetingProperty().strCurrentMeetingNum;
            return SameMeetingNumber(number, expected);
        }, seconds(25))) return 7;
        std::cout << "@timing Startup meeting verified" << std::endl;
    }
    const bool sharingScreen = action == "share-presentation";
    if (sharingScreen) std::cout << "@timing Waiting for Zoom meeting tools" << std::endl;
    WaitFor([&] {
        return GetMeetingToolkit() && GetParticipantsToolkit() && GetAudioToolkit() && GetVideoToolkit() &&
               (action != "chat" || GetChatToolkit()) &&
               (!sharingScreen || GetShareToolkit());
    }, seconds(sharingScreen ? 3 : 8));
    auto meeting = GetMeetingToolkit();
    auto people = GetParticipantsToolkit();
    auto audio = GetAudioToolkit();
    auto video = GetVideoToolkit();
    if (!meeting || !people || !audio || !video) {
        std::cerr << "Zoom meeting toolkits unavailable." << std::endl;
        return 5;
    }
    if (!WaitFor([&] {
        if (meeting->GetMeetingStatus() != MEETING_STATUS_INMEETING) return false;
        const auto number = meeting->GetMeetingProperty().strCurrentMeetingNum;
        return number && *number && people->GetMySelf().bHost;
    }, seconds(sharingScreen ? 2 : 6))) {
        const auto me = people->GetMySelf();
        const auto number = meeting->GetMeetingProperty().strCurrentMeetingNum;
        std::cerr << "Zoom meeting status=" << meeting->GetMeetingStatus() << " host=" << me.bHost
                  << " meeting_number_available=" << bool(number && *number) << std::endl;
        return 5;
    }
    const auto number = meeting->GetMeetingProperty().strCurrentMeetingNum;
    if (!number || !*number) return 5;
    const HostMeeting host{meeting, people, audio, video, number, people->GetMySelf().iUserID};
    if (launching || action == "standby") {
        if (!SameMeetingNumber(host.number.c_str(), Wide(payload)) || !host.Current()) return 5;
        std::cout << "@startup-media" << std::endl;
        if (!KeepComputerAudioDisconnected(host)) return 10;
        if (!host.Camera(false)) return 11;
        if (launching) {
            std::cout << "@startup-panels" << std::endl;
            auto controls = GetUIActionToolkit();
            if (controls && host.Current() && Measure("Show participants through SDK", [&](auto cb) {
                return controls->Switch2MeetingComponent({IPCMeetingComponentType_Participants, true}, cb);
            })) std::cout << "@participants-open" << std::endl;
        }
        return 0;
    }
    // Read-only: an already running meeting counts as started when computer audio is
    // connected and participants cannot unmute themselves.
    if (action == "state") {
        bool allowed = true;
        if (!host.Current() || !host.Permission(allowed)) return 5;
        if (!allowed && host.people->GetMySelf().audioType == ZMToolSuiteAudioType_Voip) std::cout << "@meeting-active" << std::endl;
        if (host.people->GetMySelf().bSpotlighted) std::cout << "@spotlighted" << std::endl;
        return 0;
    }
    if (action == "share-window") {
        auto sharing = GetShareToolkit();
        if (!sharing || payload.empty()) return 14;
        auto window = reinterpret_cast<void*>(static_cast<uintptr_t>(std::stoull(payload)));
        if (!Measure("Start window share", [&](auto cb) { return sharing->StartAppShare(window, cb); }, nullptr, seconds(5))) return 16;
        // Zoom's floating video strip would otherwise sit at the screen edge and spill onto the presentation monitor.
        auto controls = GetUIActionToolkit();
        if (controls && host.Current()) Measure("Hide video strip during board", [&](auto cb) {
            return controls->Switch2MeetingComponent({IPCMeetingComponentType_ThumbnailVideo, false}, cb);
        });
        if (controls && host.Current()) Measure("Show participants during board", [&](auto cb) {
            return controls->Switch2MeetingComponent({IPCMeetingComponentType_Participants, true}, cb);
        });
        return 0;
    }
    if (action == "stop-share") {
        auto controls = GetUIActionToolkit();
        if (controls && host.Current()) Measure("Show video strip again", [&](auto cb) {
            return controls->Switch2MeetingComponent({IPCMeetingComponentType_ThumbnailVideo, true}, cb);
        });
        auto sharing = GetShareToolkit();
        return sharing && Measure("Stop share", [&](auto cb) { return sharing->StopShare(cb); }, nullptr, seconds(5)) ? 0 : 16;
    }
    if (sharingScreen) return SharePresentation(host, payload);
    if (action == "start" || action == "stop") return SetMode(host, action == "start", payload != "no-spotlight");
    if (action == "spotlight") { host.Spotlight(payload == "1"); return 0; }
    if (action == "chat") {
        const auto message = Wide(payload);
        auto chat = GetChatToolkit();
        if (!chat || message.empty() || !host.Current()) return 8;
        ZMToolSuiteChatInfo info{message.c_str(), 0, CHAT_MESSAGE_TYPE_TO_ALL};
        std::cout << "@sending" << std::endl;
        if (!Measure("Send chat to everyone", [&](auto cb) { return chat->SendChat(info, cb); })) return 8;
        std::cout << "@sent" << std::endl;
        return 0;
    }
    return 2;
}
}

int main(int argc, char** argv) {
    if (argc != 2) return 2;
    if (std::string(argv[1]) == "--self-test") {
        return SameMeetingNumber(L"123 4567\u202F8901", L"12345678901") &&
            SameMeetingNumber(L"123-456-789", L"123456789") &&
            !SameMeetingNumber(L"Meeting 123-456-789", L"123456789") &&
            !SameMeetingNumber(L"123-456-789", L"123456788") &&
            !SameMeetingNumber(nullptr, L"123456789") &&
            !PresentationMonitor{L""}.Connected() &&
            !PresentationMonitor{L"invalid monitor"}.Connected() ? 0 : 1;
    }
    std::string token;
    std::getline(std::cin, token);
    std::string payload((std::istreambuf_iterator<char>(std::cin)), {});
    auto accessToken = Wide(token);
    if (accessToken.empty()) return 3;
    SecureZeroMemory(token.data(), token.size());
    ProbeListener listener;
    if (std::string(argv[1]) == "share-presentation")
        std::cout << "@timing Connecting to Zoom SDK" << std::endl;
    InitZMToolSuite();
    SetToolSuiteProxyListener(&listener);
    const auto started = steady_clock::now();
    const bool requested = StartToolSuiteAuth({accessToken.c_str(), L"https://zoom.us"});
    const bool ready = requested && WaitFor([&] {
        return listener.connected || (listener.auth >= 0 && listener.auth != AUTH_RESULT_SUCCESS);
    }, seconds(15)) && listener.connected;
    SecureZeroMemory(accessToken.data(), accessToken.size() * sizeof(wchar_t));
    std::cout << "@timing Connect ms=" << duration_cast<milliseconds>(steady_clock::now() - started).count() << std::endl;
    int result = 3;
    if (ready) {
        try { result = Run(argv[1], payload); }
        catch (...) { result = 9; }
    } else std::cerr << "Zoom SDK authentication status: " << listener.auth << std::endl;
    if (std::string(argv[1]) == "share-presentation")
        std::cout << "@timing Share command finished code=" << result << std::endl;
    SetToolSuiteProxyListener(nullptr);
    UninitZMToolSuite();
    return result;
}
