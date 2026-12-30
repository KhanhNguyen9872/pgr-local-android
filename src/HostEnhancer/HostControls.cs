using System;
using System.IO;
using System.Reflection;
using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Provider;
using Android.Text;
using Android.Views;
using Android.Widget;
using IoPath = System.IO.Path;
using GfxPath = Android.Graphics.Path;
using AndroidUri = Android.Net.Uri;
using AndroidProcess = Android.OS.Process;

namespace PgrPhoneHost
{
    public static partial class HostControls
    {
        private const string RepoUrl = "https://github.com/KhanhNguyen9872/pgr-local-android";
        private const string GmWebUrl = "http://127.0.0.1:32750/gm";

        // Integer translation keys (avoids string-switch ComputeStringHash / <PrivateImplementationDetails>)
        private const int K_LANGUAGE = 1;
        private const int K_SERVER_STATUS = 2;
        private const int K_LBL_PROCESS = 3;
        private const int K_LBL_PORTS = 4;
        private const int K_LBL_AFFINITY = 5;
        private const int K_LBL_OVERLAY = 6;
        private const int K_LBL_CDN = 7;
        private const int K_LBL_EVENTS = 8;
        private const int K_PROC_RUNNING = 9;
        private const int K_PROC_STARTING = 10;
        private const int K_PROC_STOPPED = 11;
        private const int K_PORT_BINDING = 12;
        private const int K_PORT_INACTIVE = 13;
        private const int K_OV_HIDDEN = 14;
        private const int K_OV_GRANTED = 15;
        private const int K_OV_NOT_GRANTED = 16;
        private const int K_CDN_KURO_SHORT = 17;
        private const int K_CDN_KHANH_SHORT = 18;
        private const int K_EV_FORCE_SHORT = 19;
        private const int K_EV_DEFAULT_SHORT = 20;
        private const int K_BTN_REFRESH_STATUS = 21;
        private const int K_BTN_OPEN_GM = 22;
        private const int K_BTN_HIDE_OV = 23;
        private const int K_BTN_SHOW_OV = 24;
        private const int K_BTN_STOP_SRV = 25;
        private const int K_BTN_START_SRV = 26;
        private const int K_CDN_HEADING = 27;
        private const int K_CDN_KURO_INFO = 28;
        private const int K_CDN_KHANH_INFO = 29;
        private const int K_CDN_TO_KHANH = 30;
        private const int K_CDN_TO_KURO = 31;
        private const int K_CDN_HINT = 32;
        private const int K_EV_HEADING = 33;
        private const int K_EV_ON_INFO_70 = 34;
        private const int K_EV_OFF_INFO_70 = 35;
        private const int K_EV_ON_INFO_49 = 36;
        private const int K_EV_OFF_INFO_49 = 37;
        private const int K_EV_DISABLE = 38;
        private const int K_EV_ENABLE = 39;
        private const int K_EV_HINT = 40;
        private const int K_ACC_SAVES = 41;
        private const int K_BTN_REFRESH_SAVES = 42;
        private const int K_BTN_SAVE_MGR = 43;
        private const int K_SM_TITLE = 44;
        private const int K_SM_IMPORT = 45;
        private const int K_SM_EXPORT = 46;
        private const int K_SM_SELECT_CHAR = 47;
        private const int K_SM_EXPORT_BAK = 48;
        private const int K_SM_RESET = 49;
        private const int K_RESET_TITLE = 50;
        private const int K_RESET_MSG = 51;
        private const int K_RESET_HINT = 52;
        private const int K_RESET_POS = 53;
        private const int K_CANCEL = 54;
        private const int K_HIDE_TITLE = 55;
        private const int K_HIDE_MSG = 56;
        private const int K_HIDE_POS = 57;
        private const int K_HIDE_NEG = 58;
        private const int K_GM_HEADING = 59;
        private const int K_GM_OBJ_ID = 60;
        private const int K_GM_QTY_LVL = 61;
        private const int K_GM_QTY = 62;
        private const int K_GM_TARGET_LVL = 63;
        private const int K_GM_EXECUTE = 64;
        private const int K_RESULT_HEADING = 65;
        private const int K_RESULT_READY = 66;
        private const int K_OP_ITEM = 67;
        private const int K_OP_CONSTRUCT = 68;
        private const int K_OP_EQUIP = 69;
        private const int K_OP_COATING = 70;
        private const int K_OP_SCENES = 71;
        private const int K_OP_LEVEL = 72;
        private const int K_OP_STAGE = 73;
        private const int K_TOAST_OV_HIDDEN = 74;
        private const int K_TOAST_OV_SHOWN = 75;
        private const int K_TOAST_START_FIRST = 76;
        private const int K_TOAST_SRV_STOPPED = 77;
        private const int K_TOAST_SRV_STARTING = 78;
        private const int K_TOAST_CDN_KURO = 79;
        private const int K_TOAST_CDN_KHANH = 80;
        private const int K_TOAST_EV_ON = 81;
        private const int K_TOAST_EV_OFF = 82;
        private const int K_TOAST_RESET_CANCEL = 83;
        private const int K_TOAST_RESET_DONE = 84;
        private const int K_TOAST_SM_UNAVAIL = 85;
        private const int K_GH_DESC = 86;
        private const int K_TOAST_BROWSER_ERR = 87;
        private const int K_TOAST_START_ERR = 88;
        private const int K_TOAST_SAVE_ERR = 89;
        private const int K_TOAST_RESET_ERR = 90;
        private const int K_UPD_HEADING = 91;
        private const int K_UPD_CHECKING = 92;
        private const int K_UPD_UP_TO_DATE = 93;
        private const int K_UPD_SRV_AVAIL = 94;
        private const int K_UPD_APK_AVAIL = 95;
        private const int K_UPD_BOTH_AVAIL = 96;
        private const int K_UPD_DOWNLOADING = 97;
        private const int K_UPD_VERIFYING = 98;
        private const int K_UPD_EXTRACTING = 99;
        private const int K_UPD_INSTALLING = 100;
        private const int K_UPD_OFFLINE = 101;
        private const int K_UPD_SHA_MISMATCH = 102;
        private const int K_UPD_INSTALL_ERR = 103;
        private const int K_UPD_BTN_CHECK = 104;
        private const int K_UPD_BTN_SRV = 105;
        private const int K_UPD_BTN_APK = 106;
        private const int K_UPD_ALLOW_INSTALL = 107;
        private const int K_UPD_OTA_APPLIED = 108;
        private const int K_UPD_OTA_ROLLBACK = 109;
        private const int K_UPD_LBL_APK = 110;
        private const int K_UPD_LBL_SRV = 111;
        private const int K_UPD_SRC_OTA = 112;
        private const int K_UPD_SRC_BUNDLED = 113;
        private const int K_UPD_HINT_70 = 114;
        private const int K_UPD_HINT_49 = 115;
        private const int K_P2P_HEADING = 116;
        private const int K_P2P_LBL = 117;
        private const int K_P2P_SHORT_OFF = 118;
        private const int K_P2P_SHORT_WAIT = 119;
        private const int K_P2P_SHORT_CONN = 120;
        private const int K_P2P_INFO_OFF = 121;
        private const int K_P2P_INFO_WAIT = 122;
        private const int K_P2P_INFO_CONN = 123;
        private const int K_P2P_BTN_ON = 124;
        private const int K_P2P_BTN_OFF = 125;
        private const int K_P2P_HINT = 126;
        private const int K_P2P_TOAST_ON = 127;
        private const int K_P2P_TOAST_OFF = 128;
        private const int K_UPD_BTN_DL_SRV = 129;
        private const int K_UPD_SRV_MISSING = 130;
        private const int K_UPD_SRC_INSTALLED = 131;
        private const int K_PROC_DL_CORE = 132;
        private const int K_PROC_NEED_CORE = 133;

        private static WeakReference<Activity>? _activityRef;
        private static WeakReference<LinearLayout>? _rootRef;
        private static WeakReference<TextView>? _statusRef;
        private static WeakReference<Button>? _overlayBtnRef;
        private static WeakReference<Button>? _stopStartBtnRef;
        private static WeakReference<Button>? _openGmBtnRef;
        private static WeakReference<TextView>? _langLabelRef;
        private static WeakReference<Spinner>? _langSpinnerRef;
#if !NO_CDN_CARD
        private static WeakReference<TextView>? _cdnHeadingRef;
        private static WeakReference<TextView>? _cdnInfoRef;
        private static WeakReference<Button>? _cdnSwitchBtnRef;
        private static WeakReference<TextView>? _cdnHintRef;
#endif
        private static WeakReference<TextView>? _evHeadingRef;
        private static WeakReference<TextView>? _eventsInfoRef;
        private static WeakReference<Button>? _eventsToggleBtnRef;
        private static WeakReference<TextView>? _evHintRef;
        private static WeakReference<EditText>? _resetInputRef;

        // Captured original MainActivity controls for instant live localization
        private static bool _baseViewsIndexed;
        private static WeakReference<TextView>? _lblServerStatusRef;
        private static WeakReference<Button>? _btnRefreshStatusRef;
        private static WeakReference<TextView>? _lblAccountSavesRef;
        private static WeakReference<Button>? _btnRefreshSavesRef;
        private static WeakReference<Button>? _btnSaveManagerRef;
        private static WeakReference<TextView>? _lblGmControlsRef;
        private static WeakReference<TextView>? _lblObjectIdRef;
        private static WeakReference<TextView>? _lblQtyLevelRef;
        private static WeakReference<EditText>? _editObjectIdRef;
        private static WeakReference<EditText>? _editQtyLevelRef;
        private static WeakReference<Button>? _btnExecuteRef;
        private static WeakReference<TextView>? _lblResultRef;
        private static WeakReference<TextView>? _txtResultRef;
        private static WeakReference<Spinner>? _opSpinnerRef;
        private static string? _lastAppliedOpLang;

        private static string? _currentLang;
        private static bool _ignoreLangEvent;
        private static Array? _orig491Entries;
        private static bool _applied491ForCurrentRun;
        private static bool _serviceStoppedByUser;
        private static bool _serviceStarting;
        private static bool _saveMenuHasPrev;
        private static Handler? _uiHandler;
        private static Java.Lang.Runnable? _refreshRunnable;
        private static Java.Lang.Runnable? _hintSyncRunnable;
        private static int _burstRemaining;

        private static string GetHideFlagPath()
        {
            string baseDir = Application.Context.FilesDir!.AbsolutePath;
            return IoPath.Combine(baseDir, "hide_overlay.flag");
        }

        private static string GetCdnModePath()
        {
            string baseDir = Application.Context.FilesDir!.AbsolutePath;
            return IoPath.Combine(baseDir, "server49", "Configs", "Offline", "cdn_mode.txt");
        }

        private static string GetForceOpenEventsPath()
        {
            string baseDir = Application.Context.FilesDir!.AbsolutePath;
            return IoPath.Combine(baseDir, "server49", "Configs", "Offline", "force_open_events.txt");
        }

        private static string GetLangPath()
        {
            string baseDir = Application.Context.FilesDir!.AbsolutePath;
            return IoPath.Combine(baseDir, "app_lang.txt");
        }

        private static string NormalizeLang(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "en";
            string s = raw.Trim().ToLowerInvariant();
            if (s.StartsWith("vi", StringComparison.Ordinal)) return "vi";
            if (s.StartsWith("id", StringComparison.Ordinal) || s.StartsWith("in", StringComparison.Ordinal)) return "id";
            if (s.StartsWith("zh", StringComparison.Ordinal)) return "zh";
            if (s.StartsWith("ja", StringComparison.Ordinal)) return "ja";
            return "en";
        }

        private static bool IsSupportedLang(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string s = raw.Trim().ToLowerInvariant();
            return s == "en" || s == "vi" || s == "id" || s == "zh" || s == "ja";
        }

        private static string DetectSystemLang()
        {
            try
            {
                string? code = Java.Util.Locale.Default?.Language;
                if (!string.IsNullOrEmpty(code))
                {
                    return NormalizeLang(code);
                }
            }
            catch
            {
            }
            try
            {
                string? iso = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                if (!string.IsNullOrEmpty(iso))
                {
                    return NormalizeLang(iso);
                }
            }
            catch
            {
            }
            return "en";
        }

        public static string GetLanguage()
        {
            if (_currentLang != null)
            {
                return _currentLang;
            }
            try
            {
                string path = GetLangPath();
                if (File.Exists(path))
                {
                    string raw = File.ReadAllText(path).Trim().ToLowerInvariant();
                    if (IsSupportedLang(raw))
                    {
                        _currentLang = raw;
                        return raw;
                    }
                }
            }
            catch
            {
            }
            string sys = DetectSystemLang();
            _currentLang = sys;
            return sys;
        }

        public static void SetLanguage(string code)
        {
            string norm = NormalizeLang(code);
            _currentLang = norm;
            try
            {
                File.WriteAllText(GetLangPath(), norm);
            }
            catch
            {
            }
        }

        private static int LangToIndex(string code)
        {
            if (code == "vi") return 1;
            if (code == "id") return 2;
            if (code == "zh") return 3;
            if (code == "ja") return 4;
            return 0;
        }

        private static string IndexToLang(int index)
        {
            if (index == 1) return "vi";
            if (index == 2) return "id";
            if (index == 3) return "zh";
            if (index == 4) return "ja";
            return "en";
        }

        private static string Tr(int k)
        {
            string lang = GetLanguage();
            if (lang == "vi") return TrVi(k);
            if (lang == "id") return TrId(k);
            if (lang == "zh") return TrZh(k);
            if (lang == "ja") return TrJa(k);
            return TrEn(k);
        }

        private static string TrEn(int k)
        {
            switch (k)
            {
                case K_LANGUAGE: return "Language";
                case K_SERVER_STATUS: return "Server Status";
                case K_LBL_PROCESS: return "Process";
                case K_LBL_PORTS: return "Ports";
                case K_LBL_AFFINITY: return "Affinity";
                case K_LBL_OVERLAY: return "Overlay";
                case K_LBL_CDN: return "CDN";
                case K_LBL_EVENTS: return "Events";
                case K_PROC_RUNNING: return "Running";
                case K_PROC_STARTING: return "Starting...";
                case K_PROC_STOPPED: return "Stopped";
                case K_PORT_BINDING: return "Binding...";
                case K_PORT_INACTIVE: return "Inactive";
                case K_OV_HIDDEN: return "Hidden (floating button off)";
                case K_OV_GRANTED: return "Granted · Keep-alive active";
                case K_OV_NOT_GRANTED: return "Not granted";
                case K_CDN_KURO_SHORT: return "Kuro Official (7.0.10)";
                case K_CDN_KHANH_SHORT: return "KhanhNguyen9872 (Recommended)";
                case K_EV_FORCE_SHORT: return "Force Open (2026 Dated)";
                case K_EV_DEFAULT_SHORT: return "Default (Vanilla)";
                case K_BTN_REFRESH_STATUS: return "Refresh Status";
                case K_BTN_OPEN_GM: return "Open GM Web in Browser";
                case K_BTN_HIDE_OV: return "Hide Floating Button";
                case K_BTN_SHOW_OV: return "Show Floating Button";
                case K_BTN_STOP_SRV: return "Stop Server";
                case K_BTN_START_SRV: return "Start Server";
                case K_CDN_HEADING: return "Resource CDN";
                case K_CDN_KURO_INFO: return "Active: Kuro Official CDN (7.0.10)\nDirect Akamai/Aliyun servers pinned to 7.0.10.\nFaster speed, vanilla resources (no built-in Lua mods).";
                case K_CDN_KHANH_INFO: return "Active: KhanhNguyen9872 CDN (Recommended)\nPreserved mirror (7.0.11) with built-in Lua mods:\nHidden Coatings, AscNet Menu, Arena Forge, Mod List.";
                case K_CDN_TO_KHANH: return "Switch to KhanhNguyen9872 CDN (Recommended)";
                case K_CDN_TO_KURO: return "Switch to Kuro CDN (Official 7.0.10)";
                case K_CDN_HINT: return "Restart the game after switching CDN. No server restart needed.";
                case K_EV_HEADING: return "Event Schedule";
                case K_EV_ON_INFO_70: return "Active: Force Open Dated Events (ON)\nForces expired 2026 event windows in 7.0.0 tables open.\nSkips removed SignIn banners & old Battle Passes safely.";
                case K_EV_OFF_INFO_70: return "Active: Default Schedule (OFF)\nUses standard 7.0.0 event schedules.\nEnable to unlock expired 2026 event windows still in 7.0.0.";
                case K_EV_ON_INFO_49: return "Active: Force Open Dated Events (ON)\nForces expired 2026 event windows in 4.9.1 tables open.\nSkips old SignIn banners & old Battle Passes safely.";
                case K_EV_OFF_INFO_49: return "Active: Default Schedule (OFF)\nUses standard 4.9.1 event schedules.\nEnable to unlock expired 2026 event windows still in 4.9.1.";
                case K_EV_DISABLE: return "Disable Force Open Dated Events";
                case K_EV_ENABLE: return "Enable Force Open Dated Events";
                case K_EV_HINT: return "Relogin in the game after toggling. No server restart needed.";
                case K_ACC_SAVES: return "Account & Saves";
                case K_BTN_REFRESH_SAVES: return "Refresh Saves";
                case K_BTN_SAVE_MGR: return "Save Manager";
                case K_SM_TITLE: return "Save Manager";
                case K_SM_IMPORT: return "Import PC Save (asc_net.db)";
                case K_SM_EXPORT: return "Export Current Save";
                case K_SM_SELECT_CHAR: return "Select Offline Login Character";
                case K_SM_EXPORT_BAK: return "Export Pre-Import Backup";
                case K_SM_RESET: return "Reset Current Save";
                case K_RESET_TITLE: return "Reset Current Save?";
                case K_RESET_MSG: return "Exit the game first. This erases your current local save so you can start fresh (a safety backup is saved to Pre-Import Backup, and your app settings are kept).\n\nType CONFIRM below, then reopen PGR Local Server after it closes to finish resetting.";
                case K_RESET_HINT: return "Type CONFIRM";
                case K_RESET_POS: return "Reset Save";
                case K_CANCEL: return "Cancel";
                case K_HIDE_TITLE: return "Hide Floating Button?";
                case K_HIDE_MSG: return "The floating overlay helps keep PGR Local Server alive in the background.\n\nIf you hide it, Android or your phone's battery manager may kill the local server while you play (you can re-enable it anytime here).\n\nHide the floating button anyway?";
                case K_HIDE_POS: return "Yes, Hide";
                case K_HIDE_NEG: return "No, Keep";
                case K_GM_HEADING: return "GM Controls";
                case K_GM_OBJ_ID: return "Object ID";
                case K_GM_QTY_LVL: return "Quantity / Level";
                case K_GM_QTY: return "Quantity";
                case K_GM_TARGET_LVL: return "Target Level";
                case K_GM_EXECUTE: return "Execute";
                case K_RESULT_HEADING: return "Result";
                case K_RESULT_READY: return "Ready…";
                case K_OP_ITEM: return "Grant Item";
                case K_OP_CONSTRUCT: return "Grant Construct";
                case K_OP_EQUIP: return "Grant Equipment";
                case K_OP_COATING: return "Unlock Coating";
                case K_OP_SCENES: return "Unlock All Lobby Scenes";
                case K_OP_LEVEL: return "Set Level";
                case K_OP_STAGE: return "Clear Stage";
                case K_TOAST_OV_HIDDEN: return "Floating GM button hidden.";
                case K_TOAST_OV_SHOWN: return "Floating GM button shown.";
                case K_TOAST_START_FIRST: return "Start the server first to open GM Web.";
                case K_TOAST_SRV_STOPPED: return "Server stopped.";
                case K_TOAST_SRV_STARTING: return "Starting PGR Local Server...";
                case K_TOAST_CDN_KURO: return "Switched to Kuro CDN (7.0.10). Restart the game to apply.";
                case K_TOAST_CDN_KHANH: return "Switched to KhanhNguyen9872 CDN (Recommended). Restart the game to apply.";
                case K_TOAST_EV_ON: return "Force Open Dated Events enabled. Relogin in-game to apply.";
                case K_TOAST_EV_OFF: return "Force Open Dated Events disabled. Relogin in-game to apply.";
                case K_TOAST_RESET_CANCEL: return "Reset cancelled: please type CONFIRM.";
                case K_TOAST_RESET_DONE: return "Save reset! Reopen PGR Local Server to start fresh.";
                case K_TOAST_SM_UNAVAIL: return "Save Manager is unavailable right now.";
                case K_GH_DESC: return "Open GitHub Repository";
                case K_TOAST_BROWSER_ERR: return "Could not open browser: ";
                case K_TOAST_START_ERR: return "Start failed: ";
                case K_TOAST_SAVE_ERR: return "Save action failed: ";
                case K_TOAST_RESET_ERR: return "Reset failed: ";
                case K_UPD_HEADING: return "App Updates";
                case K_UPD_CHECKING: return "Checking for updates...";
                case K_UPD_UP_TO_DATE: return "Everything is up to date.";
                case K_UPD_SRV_AVAIL: return "Server Core update available!";
                case K_UPD_APK_AVAIL: return "App update (APK) available!";
                case K_UPD_BOTH_AVAIL: return "App & Server Core updates available!";
                case K_UPD_DOWNLOADING: return "Downloading... ";
                case K_UPD_VERIFYING: return "Verifying SHA-256...";
                case K_UPD_EXTRACTING: return "Applying Server Core update...";
                case K_UPD_INSTALLING: return "Launching Android installer...";
                case K_UPD_OFFLINE: return "Update check failed (offline or unreachable).";
                case K_UPD_SHA_MISMATCH: return "SHA-256 check failed! Update cancelled.";
                case K_UPD_INSTALL_ERR: return "Update failed: ";
                case K_UPD_BTN_CHECK: return "Check for Updates";
                case K_UPD_BTN_SRV: return "Update Server Core";
                case K_UPD_BTN_APK: return "Update App (APK)";
                case K_UPD_ALLOW_INSTALL: return "Allow installing unknown apps, then tap Update again.";
                case K_UPD_OTA_APPLIED: return "Server Core updated! Reopen PGR Local Server to apply.";
                case K_UPD_OTA_ROLLBACK: return "Previous OTA failed to boot; rolled back safely.";
                case K_UPD_LBL_APK: return "App SHA-256";
                case K_UPD_LBL_SRV: return "Server Core";
                case K_UPD_SRC_OTA: return "OTA";
                case K_UPD_SRC_BUNDLED: return "Bundled";
                case K_UPD_HINT_70: return "Server Core updates keep your save & avoid reinstalling the APK.";
                case K_UPD_HINT_49: return "Verified by SHA-256 before launching Android's installer.";
                case K_P2P_HEADING: return "Online P2P (Multiplayer)";
                case K_P2P_LBL: return "P2P";
                case K_P2P_SHORT_OFF: return "Off";
                case K_P2P_SHORT_WAIT: return "Connecting...";
                case K_P2P_SHORT_CONN: return "Connected";
                case K_P2P_INFO_OFF: return "Disabled (Offline solo mode).\nEnable to connect with other players on the InfiniteLoop P2P network.";
                case K_P2P_INFO_WAIT: return "Connecting to P2P network (port 2336)...\nRequires internet access.";
                case K_P2P_INFO_CONN: return "Connected · Peers online: ";
                case K_P2P_BTN_ON: return "Enable Online P2P";
                case K_P2P_BTN_OFF: return "Disable Online P2P";
                case K_P2P_HINT: return "Joins the shared InfiniteLoop P2P network for World/Recruit chat, Friends, Guild, Rankings, BigWorld & Relink Co-op.";
                case K_P2P_TOAST_ON: return "Online P2P enabled. Connecting...";
                case K_P2P_TOAST_OFF: return "Online P2P disabled.";
                case K_UPD_BTN_DL_SRV: return "Download Server Core";
                case K_UPD_SRV_MISSING: return "Server Core not installed. Tap Download Server Core.";
                case K_UPD_SRC_INSTALLED: return "Installed";
                case K_PROC_DL_CORE: return "Downloading Core... ";
                case K_PROC_NEED_CORE: return "Core not installed";
                default: return "";
            }
        }

        private static string TrVi(int k)
        {
            switch (k)
            {
                case K_LANGUAGE: return "Ngôn ngữ";
                case K_SERVER_STATUS: return "Trạng thái máy chủ";
                case K_LBL_PROCESS: return "Tiến trình";
                case K_LBL_PORTS: return "Cổng";
                case K_LBL_AFFINITY: return "Ưu tiên";
                case K_LBL_OVERLAY: return "Nút nổi";
                case K_LBL_CDN: return "CDN";
                case K_LBL_EVENTS: return "Sự kiện";
                case K_PROC_RUNNING: return "Đang chạy";
                case K_PROC_STARTING: return "Đang khởi động...";
                case K_PROC_STOPPED: return "Đã dừng";
                case K_PORT_BINDING: return "Đang mở cổng...";
                case K_PORT_INACTIVE: return "Không hoạt động";
                case K_OV_HIDDEN: return "Đã ẩn (tắt nút nổi)";
                case K_OV_GRANTED: return "Đã cấp · Đang giữ chạy nền";
                case K_OV_NOT_GRANTED: return "Chưa cấp quyền";
                case K_CDN_KURO_SHORT: return "Kuro chính thức (7.0.10)";
                case K_CDN_KHANH_SHORT: return "KhanhNguyen9872 (Khuyên dùng)";
                case K_EV_FORCE_SHORT: return "Mở lại sự kiện 2026";
                case K_EV_DEFAULT_SHORT: return "Mặc định";
                case K_BTN_REFRESH_STATUS: return "Làm mới trạng thái";
                case K_BTN_OPEN_GM: return "Mở GM Web trên trình duyệt";
                case K_BTN_HIDE_OV: return "Ẩn nút nổi";
                case K_BTN_SHOW_OV: return "Hiện nút nổi";
                case K_BTN_STOP_SRV: return "Dừng máy chủ";
                case K_BTN_START_SRV: return "Chạy máy chủ";
                case K_CDN_HEADING: return "Nguồn tải dữ liệu (CDN)";
                case K_CDN_KURO_INFO: return "Đang dùng: Kuro CDN chính thức (7.0.10)\nTải trực tiếp từ máy chủ gốc.\nTốc độ nhanh, dữ liệu gốc (không kèm mod Lua).";
                case K_CDN_KHANH_INFO: return "Đang dùng: KhanhNguyen9872 CDN (Khuyên dùng)\nBản lưu trữ (7.0.11) kèm sẵn mod Lua:\nHidden Coatings, AscNet Menu, Arena Forge, Mod List.";
                case K_CDN_TO_KHANH: return "Chuyển sang KhanhNguyen9872 CDN (Khuyên dùng)";
                case K_CDN_TO_KURO: return "Chuyển sang Kuro CDN (Chính thức 7.0.10)";
                case K_CDN_HINT: return "Khởi động lại game sau khi đổi CDN. Không cần khởi động lại máy chủ.";
                case K_EV_HEADING: return "Lịch sự kiện";
                case K_EV_ON_INFO_70: return "Đang bật: Mở lại sự kiện 2026 (ON)\nMở các sự kiện năm 2026 còn trong dữ liệu 7.0.0.\nTự bỏ qua banner điểm danh & Battle Pass cũ để tránh lỗi.";
                case K_EV_OFF_INFO_70: return "Đang tắt: Lịch mặc định (OFF)\nDùng lịch sự kiện chuẩn của bản 7.0.0.\nBật để mở lại các sự kiện năm 2026 đã hết hạn.";
                case K_EV_ON_INFO_49: return "Đang bật: Mở lại sự kiện 2026 (ON)\nMở các sự kiện năm 2026 còn trong dữ liệu 4.9.1.\nTự bỏ qua banner điểm danh & Battle Pass cũ để tránh lỗi.";
                case K_EV_OFF_INFO_49: return "Đang tắt: Lịch mặc định (OFF)\nDùng lịch sự kiện chuẩn của bản 4.9.1.\nBật để mở lại các sự kiện năm 2026 đã hết hạn.";
                case K_EV_DISABLE: return "Tắt mở lại sự kiện 2026";
                case K_EV_ENABLE: return "Bật mở lại sự kiện 2026";
                case K_EV_HINT: return "Đăng nhập lại game sau khi bật/tắt. Không cần khởi động lại máy chủ.";
                case K_ACC_SAVES: return "Tài khoản & Save";
                case K_BTN_REFRESH_SAVES: return "Làm mới save";
                case K_BTN_SAVE_MGR: return "Quản lý save";
                case K_SM_TITLE: return "Quản lý save";
                case K_SM_IMPORT: return "Nhập save từ PC (asc_net.db)";
                case K_SM_EXPORT: return "Xuất save hiện tại";
                case K_SM_SELECT_CHAR: return "Chọn nhân vật đăng nhập offline";
                case K_SM_EXPORT_BAK: return "Xuất bản sao lưu trước khi nhập";
                case K_SM_RESET: return "Đặt lại save hiện tại";
                case K_RESET_TITLE: return "Đặt lại save hiện tại?";
                case K_RESET_MSG: return "Hãy thoát game trước. Thao tác này sẽ xóa save hiện tại để chơi lại từ đầu (hệ thống tự lưu bản sao lưu an toàn và giữ nguyên cài đặt ứng dụng).\n\nNhập CONFIRM bên dưới, sau đó mở lại PGR Local Server để hoàn tất.";
                case K_RESET_HINT: return "Nhập CONFIRM";
                case K_RESET_POS: return "Đặt lại save";
                case K_CANCEL: return "Hủy";
                case K_HIDE_TITLE: return "Ẩn nút nổi?";
                case K_HIDE_MSG: return "Nút nổi giúp giữ PGR Local Server chạy ổn định dưới nền.\n\nNếu ẩn nút nổi, Android hoặc trình quản lý pin có thể tắt máy chủ khi bạn đang chơi (có thể bật lại bất cứ lúc nào).\n\nBạn vẫn muốn ẩn nút nổi?";
                case K_HIDE_POS: return "Vẫn ẩn";
                case K_HIDE_NEG: return "Giữ lại";
                case K_GM_HEADING: return "Điều khiển GM";
                case K_GM_OBJ_ID: return "ID vật phẩm";
                case K_GM_QTY_LVL: return "Số lượng / Cấp";
                case K_GM_QTY: return "Số lượng";
                case K_GM_TARGET_LVL: return "Cấp mục tiêu";
                case K_GM_EXECUTE: return "Thực hiện";
                case K_RESULT_HEADING: return "Kết quả";
                case K_RESULT_READY: return "Sẵn sàng…";
                case K_OP_ITEM: return "Thêm vật phẩm";
                case K_OP_CONSTRUCT: return "Thêm nhân vật";
                case K_OP_EQUIP: return "Thêm trang bị";
                case K_OP_COATING: return "Mở khóa trang phục";
                case K_OP_SCENES: return "Mở khóa mọi bối cảnh sảnh";
                case K_OP_LEVEL: return "Đặt cấp độ";
                case K_OP_STAGE: return "Qua màn";
                case K_TOAST_OV_HIDDEN: return "Đã ẩn nút nổi GM.";
                case K_TOAST_OV_SHOWN: return "Đã hiện nút nổi GM.";
                case K_TOAST_START_FIRST: return "Hãy chạy máy chủ trước khi mở GM Web.";
                case K_TOAST_SRV_STOPPED: return "Đã dừng máy chủ.";
                case K_TOAST_SRV_STARTING: return "Đang khởi động PGR Local Server...";
                case K_TOAST_CDN_KURO: return "Đã chuyển sang Kuro CDN (7.0.10). Khởi động lại game để áp dụng.";
                case K_TOAST_CDN_KHANH: return "Đã chuyển sang KhanhNguyen9872 CDN (Khuyên dùng). Khởi động lại game để áp dụng.";
                case K_TOAST_EV_ON: return "Đã bật mở lại sự kiện 2026. Đăng nhập lại game để áp dụng.";
                case K_TOAST_EV_OFF: return "Đã tắt mở lại sự kiện 2026. Đăng nhập lại game để áp dụng.";
                case K_TOAST_RESET_CANCEL: return "Đã hủy đặt lại: vui lòng nhập CONFIRM.";
                case K_TOAST_RESET_DONE: return "Đã đặt lại save! Hãy mở lại PGR Local Server.";
                case K_TOAST_SM_UNAVAIL: return "Quản lý save hiện không khả dụng.";
                case K_GH_DESC: return "Mở trang GitHub";
                case K_TOAST_BROWSER_ERR: return "Không thể mở trình duyệt: ";
                case K_TOAST_START_ERR: return "Khởi động thất bại: ";
                case K_TOAST_SAVE_ERR: return "Thao tác save thất bại: ";
                case K_TOAST_RESET_ERR: return "Đặt lại thất bại: ";
                case K_UPD_HEADING: return "Cập nhật ứng dụng";
                case K_UPD_CHECKING: return "Đang kiểm tra cập nhật...";
                case K_UPD_UP_TO_DATE: return "Đang ở phiên bản mới nhất.";
                case K_UPD_SRV_AVAIL: return "Có bản cập nhật lõi máy chủ!";
                case K_UPD_APK_AVAIL: return "Có bản cập nhật ứng dụng (APK)!";
                case K_UPD_BOTH_AVAIL: return "Có bản cập nhật APK & lõi máy chủ!";
                case K_UPD_DOWNLOADING: return "Đang tải... ";
                case K_UPD_VERIFYING: return "Đang kiểm tra SHA-256...";
                case K_UPD_EXTRACTING: return "Đang áp dụng cập nhật lõi máy chủ...";
                case K_UPD_INSTALLING: return "Đang mở trình cài đặt Android...";
                case K_UPD_OFFLINE: return "Không thể kiểm tra cập nhật (mất mạng?).";
                case K_UPD_SHA_MISMATCH: return "Sai mã SHA-256! Đã hủy cập nhật.";
                case K_UPD_INSTALL_ERR: return "Cập nhật thất bại: ";
                case K_UPD_BTN_CHECK: return "Kiểm tra cập nhật";
                case K_UPD_BTN_SRV: return "Cập nhật lõi máy chủ";
                case K_UPD_BTN_APK: return "Cập nhật ứng dụng (APK)";
                case K_UPD_ALLOW_INSTALL: return "Hãy bật quyền cài ứng dụng không rõ nguồn gốc rồi bấm Cập nhật lại.";
                case K_UPD_OTA_APPLIED: return "Đã cập nhật lõi máy chủ! Mở lại PGR Local Server để áp dụng.";
                case K_UPD_OTA_ROLLBACK: return "Bản OTA trước lỗi khởi động; đã tự khôi phục an toàn.";
                case K_UPD_LBL_APK: return "SHA-256 app";
                case K_UPD_LBL_SRV: return "Lõi máy chủ";
                case K_UPD_SRC_OTA: return "OTA";
                case K_UPD_SRC_BUNDLED: return "Mặc định";
                case K_UPD_HINT_70: return "Cập nhật lõi máy chủ giữ nguyên save và không cần cài lại APK.";
                case K_UPD_HINT_49: return "Tự kiểm tra SHA-256 trước khi mở trình cài đặt Android.";
                case K_P2P_HEADING: return "Online P2P (Chơi chung)";
                case K_P2P_LBL: return "P2P";
                case K_P2P_SHORT_OFF: return "Tắt";
                case K_P2P_SHORT_WAIT: return "Đang kết nối...";
                case K_P2P_SHORT_CONN: return "Đã kết nối";
                case K_P2P_INFO_OFF: return "Đang tắt (Chơi offline một mình).\nBật để kết nối với người chơi khác qua mạng P2P InfiniteLoop.";
                case K_P2P_INFO_WAIT: return "Đang kết nối mạng P2P (cổng 2336)...\nCần bật kết nối mạng.";
                case K_P2P_INFO_CONN: return "Đã kết nối · Người chơi online: ";
                case K_P2P_BTN_ON: return "Bật Online P2P";
                case K_P2P_BTN_OFF: return "Tắt Online P2P";
                case K_P2P_HINT: return "Kết nối mạng P2P chung với InfiniteLoop cho chat World/Recruit, Bạn bè, Guild, Bảng xếp hạng, BigWorld & Relink Co-op.";
                case K_P2P_TOAST_ON: return "Đã bật Online P2P. Đang kết nối...";
                case K_P2P_TOAST_OFF: return "Đã tắt Online P2P.";
                case K_UPD_BTN_DL_SRV: return "Tải lõi máy chủ";
                case K_UPD_SRV_MISSING: return "Chưa có lõi máy chủ. Bấm Tải lõi máy chủ.";
                case K_UPD_SRC_INSTALLED: return "Đã cài";
                case K_PROC_DL_CORE: return "Đang tải lõi... ";
                case K_PROC_NEED_CORE: return "Chưa có lõi";
                default: return TrEn(k);
            }
        }

        private static string TrId(int k)
        {
            switch (k)
            {
                case K_LANGUAGE: return "Bahasa";
                case K_SERVER_STATUS: return "Status Server";
                case K_LBL_PROCESS: return "Proses";
                case K_LBL_PORTS: return "Port";
                case K_LBL_AFFINITY: return "Prioritas";
                case K_LBL_OVERLAY: return "Overlay";
                case K_LBL_CDN: return "CDN";
                case K_LBL_EVENTS: return "Event";
                case K_PROC_RUNNING: return "Berjalan";
                case K_PROC_STARTING: return "Memulai...";
                case K_PROC_STOPPED: return "Berhenti";
                case K_PORT_BINDING: return "Mengikat...";
                case K_PORT_INACTIVE: return "Tidak aktif";
                case K_OV_HIDDEN: return "Disembunyikan (tombol mati)";
                case K_OV_GRANTED: return "Diizinkan · Keep-alive aktif";
                case K_OV_NOT_GRANTED: return "Belum diizinkan";
                case K_CDN_KURO_SHORT: return "Resmi Kuro (7.0.10)";
                case K_CDN_KHANH_SHORT: return "KhanhNguyen9872 (Disarankan)";
                case K_EV_FORCE_SHORT: return "Paksa Buka (Event 2026)";
                case K_EV_DEFAULT_SHORT: return "Bawaan";
                case K_BTN_REFRESH_STATUS: return "Segarkan Status";
                case K_BTN_OPEN_GM: return "Buka GM Web di Browser";
                case K_BTN_HIDE_OV: return "Sembunyikan Tombol";
                case K_BTN_SHOW_OV: return "Tampilkan Tombol";
                case K_BTN_STOP_SRV: return "Hentikan Server";
                case K_BTN_START_SRV: return "Jalankan Server";
                case K_CDN_HEADING: return "CDN Resource";
                case K_CDN_KURO_INFO: return "Aktif: Kuro Official CDN (7.0.10)\nUnduh langsung dari server resmi.\nLebih cepat, resource asli (tanpa mod Lua).";
                case K_CDN_KHANH_INFO: return "Aktif: KhanhNguyen9872 CDN (Disarankan)\nMirror (7.0.11) dengan mod Lua bawaan:\nHidden Coatings, AscNet Menu, Arena Forge, Mod List.";
                case K_CDN_TO_KHANH: return "Pindah ke KhanhNguyen9872 CDN (Disarankan)";
                case K_CDN_TO_KURO: return "Pindah ke Kuro CDN (Resmi 7.0.10)";
                case K_CDN_HINT: return "Mulai ulang game setelah ganti CDN. Tidak perlu restart server.";
                case K_EV_HEADING: return "Jadwal Event";
                case K_EV_ON_INFO_70: return "Aktif: Paksa Buka Event 2026 (ON)\nMembuka event 2026 yang masih ada di data 7.0.0.\nOtomatis melewati banner SignIn & Battle Pass lama.";
                case K_EV_OFF_INFO_70: return "Aktif: Jadwal Bawaan (OFF)\nMenggunakan jadwal event standar 7.0.0.\nAktifkan untuk membuka event 2026 yang telah berakhir.";
                case K_EV_ON_INFO_49: return "Aktif: Paksa Buka Event 2026 (ON)\nMembuka event 2026 yang masih ada di data 4.9.1.\nOtomatis melewati banner SignIn & Battle Pass lama.";
                case K_EV_OFF_INFO_49: return "Aktif: Jadwal Bawaan (OFF)\nMenggunakan jadwal event standar 4.9.1.\nAktifkan untuk membuka event 2026 yang telah berakhir.";
                case K_EV_DISABLE: return "Matikan Paksa Buka Event 2026";
                case K_EV_ENABLE: return "Aktifkan Paksa Buka Event 2026";
                case K_EV_HINT: return "Login ulang di game setelah mengganti. Tidak perlu restart server.";
                case K_ACC_SAVES: return "Akun & Save";
                case K_BTN_REFRESH_SAVES: return "Segarkan Save";
                case K_BTN_SAVE_MGR: return "Kelola Save";
                case K_SM_TITLE: return "Kelola Save";
                case K_SM_IMPORT: return "Impor Save PC (asc_net.db)";
                case K_SM_EXPORT: return "Ekspor Save Saat Ini";
                case K_SM_SELECT_CHAR: return "Pilih Karakter Login Offline";
                case K_SM_EXPORT_BAK: return "Ekspor Cadangan Sebelum Impor";
                case K_SM_RESET: return "Reset Save Saat Ini";
                case K_RESET_TITLE: return "Reset Save Saat Ini?";
                case K_RESET_MSG: return "Tutup game terlebih dahulu. Ini menghapus save lokal saat ini untuk mulai dari awal (cadangan otomatis disimpan, pengaturan aplikasi tetap aman).\n\nKetik CONFIRM di bawah, lalu buka kembali PGR Local Server untuk menyelesaikan reset.";
                case K_RESET_HINT: return "Ketik CONFIRM";
                case K_RESET_POS: return "Reset Save";
                case K_CANCEL: return "Batal";
                case K_HIDE_TITLE: return "Sembunyikan Tombol Melayang?";
                case K_HIDE_MSG: return "Tombol overlay membantu menjaga PGR Local Server tetap berjalan di latar belakang.\n\nJika disembunyikan, Android dapat menghentikan server saat bermain (bisa diaktifkan kembali kapan saja).\n\nTetap sembunyikan tombol?";
                case K_HIDE_POS: return "Ya, Sembunyikan";
                case K_HIDE_NEG: return "Tidak, Simpan";
                case K_GM_HEADING: return "Kontrol GM";
                case K_GM_OBJ_ID: return "ID Objek";
                case K_GM_QTY_LVL: return "Jumlah / Level";
                case K_GM_QTY: return "Jumlah";
                case K_GM_TARGET_LVL: return "Level Target";
                case K_GM_EXECUTE: return "Jalankan";
                case K_RESULT_HEADING: return "Hasil";
                case K_RESULT_READY: return "Siap…";
                case K_OP_ITEM: return "Tambah Item";
                case K_OP_CONSTRUCT: return "Tambah Karakter";
                case K_OP_EQUIP: return "Tambah Equipment";
                case K_OP_COATING: return "Buka Coating";
                case K_OP_SCENES: return "Buka Semua Latar Lobi";
                case K_OP_LEVEL: return "Atur Level";
                case K_OP_STAGE: return "Selesaikan Stage";
                case K_TOAST_OV_HIDDEN: return "Tombol GM melayang disembunyikan.";
                case K_TOAST_OV_SHOWN: return "Tombol GM melayang ditampilkan.";
                case K_TOAST_START_FIRST: return "Jalankan server terlebih dahulu untuk membuka GM Web.";
                case K_TOAST_SRV_STOPPED: return "Server dihentikan.";
                case K_TOAST_SRV_STARTING: return "Memulai PGR Local Server...";
                case K_TOAST_CDN_KURO: return "Beralih ke Kuro CDN (7.0.10). Mulai ulang game untuk menerapkan.";
                case K_TOAST_CDN_KHANH: return "Beralih ke KhanhNguyen9872 CDN (Disarankan). Mulai ulang game untuk menerapkan.";
                case K_TOAST_EV_ON: return "Paksa buka event diaktifkan. Login ulang di game untuk menerapkan.";
                case K_TOAST_EV_OFF: return "Paksa buka event dimatikan. Login ulang di game untuk menerapkan.";
                case K_TOAST_RESET_CANCEL: return "Reset dibatalkan: silakan ketik CONFIRM.";
                case K_TOAST_RESET_DONE: return "Save direset! Buka kembali PGR Local Server.";
                case K_TOAST_SM_UNAVAIL: return "Kelola Save tidak tersedia saat ini.";
                case K_GH_DESC: return "Buka Repositori GitHub";
                case K_TOAST_BROWSER_ERR: return "Gagal membuka browser: ";
                case K_TOAST_START_ERR: return "Gagal memulai: ";
                case K_TOAST_SAVE_ERR: return "Aksi save gagal: ";
                case K_TOAST_RESET_ERR: return "Reset gagal: ";
                case K_UPD_HEADING: return "Pembaruan Aplikasi";
                case K_UPD_CHECKING: return "Memeriksa pembaruan...";
                case K_UPD_UP_TO_DATE: return "Semua sudah versi terbaru.";
                case K_UPD_SRV_AVAIL: return "Pembaruan Inti Server tersedia!";
                case K_UPD_APK_AVAIL: return "Pembaruan Aplikasi (APK) tersedia!";
                case K_UPD_BOTH_AVAIL: return "Pembaruan APK & Inti Server tersedia!";
                case K_UPD_DOWNLOADING: return "Mengunduh... ";
                case K_UPD_VERIFYING: return "Memverifikasi SHA-256...";
                case K_UPD_EXTRACTING: return "Menerapkan pembaruan Inti Server...";
                case K_UPD_INSTALLING: return "Membuka installer Android...";
                case K_UPD_OFFLINE: return "Gagal memeriksa pembaruan (offline?).";
                case K_UPD_SHA_MISMATCH: return "SHA-256 tidak cocok! Pembaruan dibatalkan.";
                case K_UPD_INSTALL_ERR: return "Pembaruan gagal: ";
                case K_UPD_BTN_CHECK: return "Cek Pembaruan";
                case K_UPD_BTN_SRV: return "Perbarui Inti Server";
                case K_UPD_BTN_APK: return "Perbarui Aplikasi (APK)";
                case K_UPD_ALLOW_INSTALL: return "Izinkan instalasi aplikasi tidak dikenal, lalu tekan Perbarui lagi.";
                case K_UPD_OTA_APPLIED: return "Inti Server diperbarui! Buka ulang PGR Local Server.";
                case K_UPD_OTA_ROLLBACK: return "OTA sebelumnya gagal; kembali ke bawaan dengan aman.";
                case K_UPD_LBL_APK: return "SHA-256 App";
                case K_UPD_LBL_SRV: return "Inti Server";
                case K_UPD_SRC_OTA: return "OTA";
                case K_UPD_SRC_BUNDLED: return "Bawaan";
                case K_UPD_HINT_70: return "Pembaruan Inti Server menjaga save tanpa instal ulang APK.";
                case K_UPD_HINT_49: return "Diverifikasi SHA-256 sebelum membuka installer Android.";
                case K_P2P_HEADING: return "Online P2P (Multipemain)";
                case K_P2P_LBL: return "P2P";
                case K_P2P_SHORT_OFF: return "Mati";
                case K_P2P_SHORT_WAIT: return "Menghubungkan...";
                case K_P2P_SHORT_CONN: return "Terhubung";
                case K_P2P_INFO_OFF: return "Nonaktif (Mode offline solo).\nAktifkan untuk terhubung ke jaringan P2P InfiniteLoop.";
                case K_P2P_INFO_WAIT: return "Menghubungkan ke jaringan P2P (port 2336)...\nMemerlukan koneksi internet.";
                case K_P2P_INFO_CONN: return "Terhubung · Pemain online: ";
                case K_P2P_BTN_ON: return "Aktifkan Online P2P";
                case K_P2P_BTN_OFF: return "Matikan Online P2P";
                case K_P2P_HINT: return "Bergabung ke jaringan P2P InfiniteLoop untuk chat World/Recruit, Teman, Guild, Peringkat, BigWorld & Relink Co-op.";
                case K_P2P_TOAST_ON: return "Online P2P diaktifkan. Menghubungkan...";
                case K_P2P_TOAST_OFF: return "Online P2P dimatikan.";
                case K_UPD_BTN_DL_SRV: return "Unduh Inti Server";
                case K_UPD_SRV_MISSING: return "Inti Server belum terpasang. Tekan Unduh Inti Server.";
                case K_UPD_SRC_INSTALLED: return "Terpasang";
                case K_PROC_DL_CORE: return "Mengunduh inti... ";
                case K_PROC_NEED_CORE: return "Belum terpasang";
                default: return TrEn(k);
            }
        }

        private static string TrZh(int k)
        {
            switch (k)
            {
                case K_LANGUAGE: return "语言";
                case K_SERVER_STATUS: return "服务器状态";
                case K_LBL_PROCESS: return "进程";
                case K_LBL_PORTS: return "端口";
                case K_LBL_AFFINITY: return "调度组";
                case K_LBL_OVERLAY: return "悬浮球";
                case K_LBL_CDN: return "CDN";
                case K_LBL_EVENTS: return "活动";
                case K_PROC_RUNNING: return "运行中";
                case K_PROC_STARTING: return "正在启动...";
                case K_PROC_STOPPED: return "已停止";
                case K_PORT_BINDING: return "正在绑定...";
                case K_PORT_INACTIVE: return "未激活";
                case K_OV_HIDDEN: return "已隐藏（悬浮球已关闭）";
                case K_OV_GRANTED: return "已授权 · 后台保活中";
                case K_OV_NOT_GRANTED: return "未授权";
                case K_CDN_KURO_SHORT: return "库洛官方 (7.0.10)";
                case K_CDN_KHANH_SHORT: return "KhanhNguyen9872 (推荐)";
                case K_EV_FORCE_SHORT: return "强制开启 (2026活动)";
                case K_EV_DEFAULT_SHORT: return "默认";
                case K_BTN_REFRESH_STATUS: return "刷新状态";
                case K_BTN_OPEN_GM: return "在浏览器中打开 GM 网页";
                case K_BTN_HIDE_OV: return "隐藏悬浮球";
                case K_BTN_SHOW_OV: return "显示悬浮球";
                case K_BTN_STOP_SRV: return "停止服务器";
                case K_BTN_START_SRV: return "启动服务器";
                case K_CDN_HEADING: return "资源 CDN";
                case K_CDN_KURO_INFO: return "当前：库洛官方 CDN (7.0.10)\n直连官方服务器。\n下载更快，纯原版资源（无内置 Lua 模组）。";
                case K_CDN_KHANH_INFO: return "当前：KhanhNguyen9872 CDN (推荐)\n保存镜像 (7.0.11)，内置 Lua 模组：\n隐藏涂装、AscNet 菜单、Arena Forge、模组列表。";
                case K_CDN_TO_KHANH: return "切换至 KhanhNguyen9872 CDN (推荐)";
                case K_CDN_TO_KURO: return "切换至库洛官方 CDN (7.0.10)";
                case K_CDN_HINT: return "切换 CDN 后请重启游戏，无需重启服务器。";
                case K_EV_HEADING: return "活动日程";
                case K_EV_ON_INFO_70: return "当前：强制开启活动 (ON)\n重新开启 7.0.0 数据中已过期的 2026 年活动。\n自动跳过已移除的签到与旧通行证，防止卡死。";
                case K_EV_OFF_INFO_70: return "当前：默认日程 (OFF)\n使用 7.0.0 标准活动时间表。\n开启后可解锁 7.0.0 中已过期的 2026 年活动。";
                case K_EV_ON_INFO_49: return "当前：强制开启活动 (ON)\n重新开启 4.9.1 数据中已过期的 2026 年活动。\n自动跳过旧签到与旧通行证，防止登录卡死。";
                case K_EV_OFF_INFO_49: return "当前：默认日程 (OFF)\n使用 4.9.1 标准活动时间表。\n开启后可解锁 4.9.1 中已过期的 2026 年活动。";
                case K_EV_DISABLE: return "关闭强制开启活动";
                case K_EV_ENABLE: return "开启强制开启活动";
                case K_EV_HINT: return "切换后重新登录游戏即可生效，无需重启服务器。";
                case K_ACC_SAVES: return "账号与存档";
                case K_BTN_REFRESH_SAVES: return "刷新存档";
                case K_BTN_SAVE_MGR: return "存档管理";
                case K_SM_TITLE: return "存档管理";
                case K_SM_IMPORT: return "导入 PC 存档 (asc_net.db)";
                case K_SM_EXPORT: return "导出当前存档";
                case K_SM_SELECT_CHAR: return "选择离线登录角色";
                case K_SM_EXPORT_BAK: return "导出导入前备份";
                case K_SM_RESET: return "重置当前存档";
                case K_RESET_TITLE: return "重置当前存档？";
                case K_RESET_MSG: return "请先退出游戏。此操作会清除当前存档以重新开始（将自动保存安全备份，并保留应用设置）。\n\n请在下方输入 CONFIRM，关闭后重新打开 PGR Local Server 完成重置。";
                case K_RESET_HINT: return "输入 CONFIRM";
                case K_RESET_POS: return "确认重置";
                case K_CANCEL: return "取消";
                case K_HIDE_TITLE: return "隐藏悬浮球？";
                case K_HIDE_MSG: return "悬浮球有助于保持 PGR Local Server 在后台稳定运行。\n\n隐藏后，Android 系统可能会在游玩时清理后台服务（随时可在此重新开启）。\n\n确定要隐藏吗？";
                case K_HIDE_POS: return "仍然隐藏";
                case K_HIDE_NEG: return "保留显示";
                case K_GM_HEADING: return "GM 控制";
                case K_GM_OBJ_ID: return "对象 ID";
                case K_GM_QTY_LVL: return "数量 / 等级";
                case K_GM_QTY: return "数量";
                case K_GM_TARGET_LVL: return "目标等级";
                case K_GM_EXECUTE: return "执行";
                case K_RESULT_HEADING: return "结果";
                case K_RESULT_READY: return "就绪…";
                case K_OP_ITEM: return "添加道具";
                case K_OP_CONSTRUCT: return "添加角色";
                case K_OP_EQUIP: return "添加装备";
                case K_OP_COATING: return "解锁涂装";
                case K_OP_SCENES: return "解锁全部大厅场景";
                case K_OP_LEVEL: return "设置等级";
                case K_OP_STAGE: return "通关关卡";
                case K_TOAST_OV_HIDDEN: return "已隐藏 GM 悬浮球。";
                case K_TOAST_OV_SHOWN: return "已显示 GM 悬浮球。";
                case K_TOAST_START_FIRST: return "请先启动服务器再打开 GM 网页。";
                case K_TOAST_SRV_STOPPED: return "服务器已停止。";
                case K_TOAST_SRV_STARTING: return "正在启动 PGR Local Server...";
                case K_TOAST_CDN_KURO: return "已切换至库洛官方 CDN (7.0.10)，重启游戏生效。";
                case K_TOAST_CDN_KHANH: return "已切换至 KhanhNguyen9872 CDN (推荐)，重启游戏生效。";
                case K_TOAST_EV_ON: return "已开启强制活动，重新登录游戏生效。";
                case K_TOAST_EV_OFF: return "已关闭强制活动，重新登录游戏生效。";
                case K_TOAST_RESET_CANCEL: return "已取消重置：请输入 CONFIRM。";
                case K_TOAST_RESET_DONE: return "存档已重置！请重新打开 PGR Local Server。";
                case K_TOAST_SM_UNAVAIL: return "存档管理当前不可用。";
                case K_GH_DESC: return "打开 GitHub 仓库";
                case K_TOAST_BROWSER_ERR: return "无法打开浏览器：";
                case K_TOAST_START_ERR: return "启动失败：";
                case K_TOAST_SAVE_ERR: return "存档操作失败：";
                case K_TOAST_RESET_ERR: return "重置失败：";
                case K_UPD_HEADING: return "应用更新";
                case K_UPD_CHECKING: return "正在检查更新...";
                case K_UPD_UP_TO_DATE: return "当前已是最新版本。";
                case K_UPD_SRV_AVAIL: return "发现服务端核心更新！";
                case K_UPD_APK_AVAIL: return "发现应用 (APK) 更新！";
                case K_UPD_BOTH_AVAIL: return "发现应用与服务端核心更新！";
                case K_UPD_DOWNLOADING: return "正在下载... ";
                case K_UPD_VERIFYING: return "正在校验 SHA-256...";
                case K_UPD_EXTRACTING: return "正在应用服务端核心更新...";
                case K_UPD_INSTALLING: return "正在启动 Android 安装器...";
                case K_UPD_OFFLINE: return "检查更新失败（网络不可用？）。";
                case K_UPD_SHA_MISMATCH: return "SHA-256 校验失败！已取消更新。";
                case K_UPD_INSTALL_ERR: return "更新失败：";
                case K_UPD_BTN_CHECK: return "检查更新";
                case K_UPD_BTN_SRV: return "更新服务端核心";
                case K_UPD_BTN_APK: return "更新应用 (APK)";
                case K_UPD_ALLOW_INSTALL: return "请先允许安装未知应用，然后再次点击更新。";
                case K_UPD_OTA_APPLIED: return "服务端核心已更新！请重新打开 PGR Local Server。";
                case K_UPD_OTA_ROLLBACK: return "上次 OTA 启动失败，已自动回滚。";
                case K_UPD_LBL_APK: return "应用 SHA-256";
                case K_UPD_LBL_SRV: return "服务端核心";
                case K_UPD_SRC_OTA: return "OTA";
                case K_UPD_SRC_BUNDLED: return "内置";
                case K_UPD_HINT_70: return "服务端核心更新会保留存档，无需重新安装 APK。";
                case K_UPD_HINT_49: return "安装前自动通过 SHA-256 校验安装包完整性。";
                case K_P2P_HEADING: return "联机 P2P (多人)";
                case K_P2P_LBL: return "P2P";
                case K_P2P_SHORT_OFF: return "关闭";
                case K_P2P_SHORT_WAIT: return "连接中...";
                case K_P2P_SHORT_CONN: return "已连接";
                case K_P2P_INFO_OFF: return "已关闭（单人离线模式）。\n开启后可加入 InfiniteLoop 共享 P2P 网络联机。";
                case K_P2P_INFO_WAIT: return "正在连接 P2P 网络（端口 2336）...\n需要联网。";
                case K_P2P_INFO_CONN: return "已连接 · 在线节点：";
                case K_P2P_BTN_ON: return "开启联机 P2P";
                case K_P2P_BTN_OFF: return "关闭联机 P2P";
                case K_P2P_HINT: return "加入 InfiniteLoop 共享 P2P 网络，支持世界/招募聊天、好友、工会、排行榜、大世界及 Relink 联机。";
                case K_P2P_TOAST_ON: return "已开启联机 P2P，正在连接...";
                case K_P2P_TOAST_OFF: return "已关闭联机 P2P。";
                case K_UPD_BTN_DL_SRV: return "下载服务端核心";
                case K_UPD_SRV_MISSING: return "未安装服务端核心，请点击下载服务端核心。";
                case K_UPD_SRC_INSTALLED: return "已安装";
                case K_PROC_DL_CORE: return "正在下载核心... ";
                case K_PROC_NEED_CORE: return "未安装核心";
                default: return TrEn(k);
            }
        }

        private static string TrJa(int k)
        {
            switch (k)
            {
                case K_LANGUAGE: return "言語";
                case K_SERVER_STATUS: return "サーバーステータス";
                case K_LBL_PROCESS: return "プロセス";
                case K_LBL_PORTS: return "ポート";
                case K_LBL_AFFINITY: return "優先度";
                case K_LBL_OVERLAY: return "オーバーレイ";
                case K_LBL_CDN: return "CDN";
                case K_LBL_EVENTS: return "イベント";
                case K_PROC_RUNNING: return "稼働中";
                case K_PROC_STARTING: return "起動中...";
                case K_PROC_STOPPED: return "停止";
                case K_PORT_BINDING: return "バインド中...";
                case K_PORT_INACTIVE: return "非アクティブ";
                case K_OV_HIDDEN: return "非表示（ボタン無効）";
                case K_OV_GRANTED: return "許可済み · 常駐中";
                case K_OV_NOT_GRANTED: return "未許可";
                case K_CDN_KURO_SHORT: return "Kuro 公式 (7.0.10)";
                case K_CDN_KHANH_SHORT: return "KhanhNguyen9872 (推奨)";
                case K_EV_FORCE_SHORT: return "強制開催 (2026イベント)";
                case K_EV_DEFAULT_SHORT: return "デフォルト";
                case K_BTN_REFRESH_STATUS: return "状態を更新";
                case K_BTN_OPEN_GM: return "ブラウザで GM Web を開く";
                case K_BTN_HIDE_OV: return "ボタンを隠す";
                case K_BTN_SHOW_OV: return "ボタンを表示";
                case K_BTN_STOP_SRV: return "サーバー停止";
                case K_BTN_START_SRV: return "サーバー起動";
                case K_CDN_HEADING: return "リソース CDN";
                case K_CDN_KURO_INFO: return "現在: Kuro 公式 CDN (7.0.10)\n公式サーバーから直接ダウンロード。\n高速・標準リソース（内蔵 Lua Mod なし）。";
                case K_CDN_KHANH_INFO: return "現在: KhanhNguyen9872 CDN (推奨)\n保存ミラー (7.0.11)、内蔵 Lua Mod 付き：\nHidden Coatings, AscNet Menu, Arena Forge, Mod List。";
                case K_CDN_TO_KHANH: return "KhanhNguyen9872 CDN に切替 (推奨)";
                case K_CDN_TO_KURO: return "Kuro 公式 CDN に切替 (7.0.10)";
                case K_CDN_HINT: return "CDN 切替後にゲームを再起動してください（サーバー再起動は不要）。";
                case K_EV_HEADING: return "イベント日程";
                case K_EV_ON_INFO_70: return "現在: 期限切れイベント強制開催 (ON)\n7.0.0 内の期限切れ 2026 イベントを再開します。\n削除済みログイン画面・旧パスは自動で除外されます。";
                case K_EV_OFF_INFO_70: return "現在: デフォルト日程 (OFF)\n7.0.0 の標準スケジュールを使用します。\n有効にすると期限切れの 2026 イベントを開放できます。";
                case K_EV_ON_INFO_49: return "現在: 期限切れイベント強制開催 (ON)\n4.9.1 内の期限切れ 2026 イベントを再開します。\n旧ログイン画面・旧パスは自動で除外されます。";
                case K_EV_OFF_INFO_49: return "現在: デフォルト日程 (OFF)\n4.9.1 の標準スケジュールを使用します。\n有効にすると期限切れの 2026 イベントを開放できます。";
                case K_EV_DISABLE: return "強制開催をオフにする";
                case K_EV_ENABLE: return "強制開催をオンにする";
                case K_EV_HINT: return "切替後にゲームへ再ログインしてください（サーバー再起動は不要）。";
                case K_ACC_SAVES: return "アカウントとセーブ";
                case K_BTN_REFRESH_SAVES: return "セーブ更新";
                case K_BTN_SAVE_MGR: return "セーブ管理";
                case K_SM_TITLE: return "セーブ管理";
                case K_SM_IMPORT: return "PC セーブをインポート (asc_net.db)";
                case K_SM_EXPORT: return "現在のセーブをエクスポート";
                case K_SM_SELECT_CHAR: return "オフラインログインキャラ選択";
                case K_SM_EXPORT_BAK: return "インポート前バックアップ出力";
                case K_SM_RESET: return "現在のセーブをリセット";
                case K_RESET_TITLE: return "セーブをリセットしますか？";
                case K_RESET_MSG: return "先にゲームを終了してください。現在のセーブを削除して最初からやり直します（自動バックアップを保存し、設定は保持されます）。\n\n下に CONFIRM と入力し、アプリ終了後に再度開いて完了してください。";
                case K_RESET_HINT: return "CONFIRM と入力";
                case K_RESET_POS: return "リセット";
                case K_CANCEL: return "キャンセル";
                case K_HIDE_TITLE: return "ボタンを隠しますか？";
                case K_HIDE_MSG: return "オーバーレイは PGR Local Server のバックグラウンド維持に役立ちます。\n\n非表示にすると、プレイ中に Android がサーバーを終了する場合があります（いつでも再表示できます）。\n\n非表示にしますか？";
                case K_HIDE_POS: return "非表示にする";
                case K_HIDE_NEG: return "表示したまま";
                case K_GM_HEADING: return "GM コントロール";
                case K_GM_OBJ_ID: return "対象 ID";
                case K_GM_QTY_LVL: return "数量 / レベル";
                case K_GM_QTY: return "数量";
                case K_GM_TARGET_LVL: return "目標レベル";
                case K_GM_EXECUTE: return "実行";
                case K_RESULT_HEADING: return "結果";
                case K_RESULT_READY: return "準備完了…";
                case K_OP_ITEM: return "アイテム付与";
                case K_OP_CONSTRUCT: return "キャラ付与";
                case K_OP_EQUIP: return "装備付与";
                case K_OP_COATING: return "塗装解放";
                case K_OP_SCENES: return "ロビー背景を全解放";
                case K_OP_LEVEL: return "レベル設定";
                case K_OP_STAGE: return "ステージクリア";
                case K_TOAST_OV_HIDDEN: return "GM フローティングボタンを隠しました。";
                case K_TOAST_OV_SHOWN: return "GM フローティングボタンを表示しました。";
                case K_TOAST_START_FIRST: return "先にサーバーを起動してください。";
                case K_TOAST_SRV_STOPPED: return "サーバーを停止しました。";
                case K_TOAST_SRV_STARTING: return "PGR Local Server を起動中...";
                case K_TOAST_CDN_KURO: return "Kuro CDN (7.0.10) に切替ました。ゲームを再起動してください。";
                case K_TOAST_CDN_KHANH: return "KhanhNguyen9872 CDN (推奨) に切替ました。ゲームを再起動してください。";
                case K_TOAST_EV_ON: return "イベント強制開催をオンにしました。再ログインで反映されます。";
                case K_TOAST_EV_OFF: return "イベント強制開催をオフにしました。再ログインで反映されます。";
                case K_TOAST_RESET_CANCEL: return "キャンセルしました：CONFIRM と入力してください。";
                case K_TOAST_RESET_DONE: return "リセット完了！PGR Local Server を再度開いてください。";
                case K_TOAST_SM_UNAVAIL: return "セーブ管理は現在利用できません。";
                case K_GH_DESC: return "GitHub リポジトリを開く";
                case K_TOAST_BROWSER_ERR: return "ブラウザを開けませんでした：";
                case K_TOAST_START_ERR: return "起動に失敗しました：";
                case K_TOAST_SAVE_ERR: return "セーブ操作に失敗しました：";
                case K_TOAST_RESET_ERR: return "リセットに失敗しました：";
                case K_UPD_HEADING: return "アプリ更新";
                case K_UPD_CHECKING: return "更新を確認中...";
                case K_UPD_UP_TO_DATE: return "すべて最新です。";
                case K_UPD_SRV_AVAIL: return "サーバーコアの更新があります！";
                case K_UPD_APK_AVAIL: return "アプリ (APK) の更新があります！";
                case K_UPD_BOTH_AVAIL: return "アプリとサーバーコアの更新があります！";
                case K_UPD_DOWNLOADING: return "ダウンロード中... ";
                case K_UPD_VERIFYING: return "SHA-256 を検証中...";
                case K_UPD_EXTRACTING: return "サーバーコアを更新中...";
                case K_UPD_INSTALLING: return "Android インストーラーを起動中...";
                case K_UPD_OFFLINE: return "更新を確認できませんでした（オフライン？）。";
                case K_UPD_SHA_MISMATCH: return "SHA-256 不一致のため更新を中止しました。";
                case K_UPD_INSTALL_ERR: return "更新に失敗しました：";
                case K_UPD_BTN_CHECK: return "更新を確認";
                case K_UPD_BTN_SRV: return "サーバーコアを更新";
                case K_UPD_BTN_APK: return "アプリを更新 (APK)";
                case K_UPD_ALLOW_INSTALL: return "不明なアプリのインストールを許可し、再度更新を押してください。";
                case K_UPD_OTA_APPLIED: return "サーバーコア更新完了！アプリを開き直してください。";
                case K_UPD_OTA_ROLLBACK: return "前回の OTA が起動失敗したため安全に復元しました。";
                case K_UPD_LBL_APK: return "アプリ SHA-256";
                case K_UPD_LBL_SRV: return "サーバーコア";
                case K_UPD_SRC_OTA: return "OTA";
                case K_UPD_SRC_BUNDLED: return "内蔵";
                case K_UPD_HINT_70: return "サーバーコア更新はセーブを保持し、APK 再インストール不要です。";
                case K_UPD_HINT_49: return "インストール前に SHA-256 で自動検証します。";
                case K_P2P_HEADING: return "オンライン P2P (マルチ)";
                case K_P2P_LBL: return "P2P";
                case K_P2P_SHORT_OFF: return "オフ";
                case K_P2P_SHORT_WAIT: return "接続中...";
                case K_P2P_SHORT_CONN: return "接続済み";
                case K_P2P_INFO_OFF: return "無効（オフラインソロ）。\n有効にすると InfiniteLoop 共有 P2P ネットワークへ接続します。";
                case K_P2P_INFO_WAIT: return "P2P ネットワークに接続中（ポート 2336）...\nインターネット接続が必要です。";
                case K_P2P_INFO_CONN: return "接続済み · オンライン人数: ";
                case K_P2P_BTN_ON: return "オンライン P2P を有効化";
                case K_P2P_BTN_OFF: return "オンライン P2P を無効化";
                case K_P2P_HINT: return "共有 InfiniteLoop P2P ネットワークに参加し、チャット、フレンド、ギルド、ランキング、大世界、Relink 協力に対応します。";
                case K_P2P_TOAST_ON: return "オンライン P2P を有効にしました。接続中...";
                case K_P2P_TOAST_OFF: return "オンライン P2P を無効にしました。";
                case K_UPD_BTN_DL_SRV: return "サーバーコアをダウンロード";
                case K_UPD_SRV_MISSING: return "サーバーコア未導入です。下のボタンから取得してください。";
                case K_UPD_SRC_INSTALLED: return "導入済み";
                case K_PROC_DL_CORE: return "コア取得中... ";
                case K_PROC_NEED_CORE: return "コア未導入";
                default: return TrEn(k);
            }
        }

        private static bool IsDefaultReadyText(string? txt)
        {
            if (string.IsNullOrEmpty(txt)) return true;
            return txt == "Ready…" || txt == "Ready..." || txt == "Sẵn sàng…" || txt == "Siap…" || txt == "就绪…" || txt == "準備完了…";
        }

        public static bool IsOverlayHidden()
        {
            try
            {
                return File.Exists(GetHideFlagPath());
            }
            catch
            {
                return false;
            }
        }

        private static void SetOverlayHidden(bool hidden)
        {
            try
            {
                string path = GetHideFlagPath();
                if (hidden)
                {
                    File.WriteAllText(path, "1");
                }
                else if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        public static string GetCdnMode()
        {
            try
            {
                string path = GetCdnModePath();
                if (File.Exists(path))
                {
                    string raw = File.ReadAllText(path).Trim();
                    if (string.Equals(raw, "kuro", StringComparison.OrdinalIgnoreCase))
                    {
                        return "kuro";
                    }
                }
            }
            catch
            {
            }
            return "khanh";
        }

        private static void SetCdnMode(string mode)
        {
            try
            {
                string path = GetCdnModePath();
                string? dir = IoPath.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, mode == "kuro" ? "kuro" : "khanh");
            }
            catch
            {
            }
        }

        public static bool IsForceOpenEventsEnabled()
        {
            try
            {
                string path = GetForceOpenEventsPath();
                if (File.Exists(path))
                {
                    string raw = File.ReadAllText(path).Trim();
                    return string.Equals(raw, "1", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(raw, "on", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
            }
            return false;
        }

        private static bool IsExcluded491(long id, string source)
        {
            if (id == 716L || id == 717L || id == 49110L || id == 49904L
                || id == 50301L || id == 50911L || id == 50912L || id == 50922L)
            {
                return true;
            }
            return source.Contains("SignIn", StringComparison.OrdinalIgnoreCase)
                || source.Contains("PassportActivity", StringComparison.OrdinalIgnoreCase)
                || source.Contains("TransfiniteActivity", StringComparison.OrdinalIgnoreCase)
                || source.Contains("bounded-superseded", StringComparison.OrdinalIgnoreCase)
                || source.Contains("rank-reward-after-parent-end", StringComparison.OrdinalIgnoreCase)
                || source.Contains("TempBan", StringComparison.OrdinalIgnoreCase);
        }

        private static void ApplyForceOpenEvents491(bool enabled)
        {
            if (!IsServiceReady())
            {
                return;
            }
            try
            {
                Type? svcType = Type.GetType("AscNet.GameServer.Game.ActivityScheduleService, AscNet.GameServer");
                PropertyInfo? allProp = svcType?.GetProperty("All", BindingFlags.Static | BindingFlags.Public);
                object? allObj = allProp?.GetValue(null);
                if (allObj is not Array arr || arr.Length == 0)
                {
                    return;
                }
                Type? entryType = arr.GetType().GetElementType();
                if (entryType == null)
                {
                    return;
                }
                if (_orig491Entries == null || _orig491Entries.Length != arr.Length)
                {
                    Array snap = Array.CreateInstance(entryType, arr.Length);
                    for (int i = 0; i < arr.Length; i++)
                    {
                        snap.SetValue(arr.GetValue(i), i);
                    }
                    _orig491Entries = snap;
                }
                if (!enabled)
                {
                    for (int i = 0; i < arr.Length; i++)
                    {
                        arr.SetValue(_orig491Entries.GetValue(i), i);
                    }
                    _applied491ForCurrentRun = true;
                    return;
                }
                PropertyInfo? pId = entryType.GetProperty("Id");
                PropertyInfo? pEnd = entryType.GetProperty("EndTime");
                PropertyInfo? pSource = entryType.GetProperty("Source");
                if (pId == null || pEnd == null || pSource == null)
                {
                    return;
                }
                for (int i = 0; i < arr.Length; i++)
                {
                    object? orig = _orig491Entries.GetValue(i);
                    if (orig == null)
                    {
                        continue;
                    }
                    long id = (long)pId.GetValue(orig)!;
                    long endTime = (long)pEnd.GetValue(orig)!;
                    string src = (pSource.GetValue(orig) as string) ?? string.Empty;
                    if (endTime > 0L && endTime != 32503680000L && !IsExcluded491(id, src))
                    {
                        object[] ctorArgs = new object[4];
                        ctorArgs[0] = id;
                        ctorArgs[1] = 0L;
                        ctorArgs[2] = 32503680000L;
                        ctorArgs[3] = src + ":force-open";
                        object? patched = Activator.CreateInstance(entryType, ctorArgs);
                        if (patched != null)
                        {
                            arr.SetValue(patched, i);
                        }
                    }
                    else
                    {
                        arr.SetValue(orig, i);
                    }
                }
                _applied491ForCurrentRun = true;
            }
            catch
            {
            }
        }

        private static void SetForceOpenEventsEnabled(bool enabled)
        {
            try
            {
                string path = GetForceOpenEventsPath();
                string? dir = IoPath.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, enabled ? "1" : "0");
            }
            catch
            {
            }

            try
            {
#if !NO_CDN_CARD
                if (!_otaActive)
                {
                    return;
                }
#endif
                Type? svcType = Type.GetType("AscNet.GameServer.Game.ActivityScheduleService, AscNet.GameServer");
                MethodInfo? setter = svcType?.GetMethod("SetForceOpenDatedEvents", BindingFlags.Static | BindingFlags.Public);
                if (setter != null)
                {
                    object[] args = new object[1];
                    args[0] = enabled;
                    setter.Invoke(null, args);
                }
                else
                {
                    ApplyForceOpenEvents491(enabled);
                }
            }
            catch
            {
            }
        }

        private static Type? FindHostType(string fullName)
        {
            return typeof(HostControls).Assembly.GetType(fullName);
        }

        private static Service? GetServiceInstance()
        {
            try
            {
                Type? svcType = FindHostType("PgrPhoneHost.LocalServerService");
                FieldInfo? field = svcType?.GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                return field?.GetValue(null) as Service;
            }
            catch
            {
                return null;
            }
        }

        private static bool IsServiceReady()
        {
            try
            {
                Type? svcType = FindHostType("PgrPhoneHost.LocalServerService");
                FieldInfo? field = svcType?.GetField("Ready", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                object? val = field?.GetValue(null);
                return val is bool b && b;
            }
            catch
            {
                return false;
            }
        }

        private static void EnsureHandler()
        {
            if (_uiHandler == null)
            {
                Looper? looper = Looper.MainLooper;
                if (looper != null)
                {
                    _uiHandler = new Handler(looper);
                }
            }
            if (_refreshRunnable == null)
            {
                _refreshRunnable = new Java.Lang.Runnable(new Action(OnScheduledRefreshTick));
            }
            if (_hintSyncRunnable == null)
            {
                _hintSyncRunnable = new Java.Lang.Runnable(new Action(SyncQtyHint));
            }
        }

        private static void SyncQtyHint()
        {
            try
            {
                int selOp = 0;
                if (_opSpinnerRef != null)
                {
                    Spinner? opSp = null;
                    _opSpinnerRef.TryGetTarget(out opSp);
                    if (opSp != null && opSp.SelectedItemPosition >= 0)
                    {
                        selOp = opSp.SelectedItemPosition;
                    }
                }
                if (_editQtyLevelRef != null)
                {
                    EditText? e2 = null;
                    _editQtyLevelRef.TryGetTarget(out e2);
                    if (e2 != null)
                    {
                        e2.Hint = selOp == 5 ? Tr(K_GM_TARGET_LVL) : Tr(K_GM_QTY);
                    }
                }
            }
            catch
            {
            }
        }

        private static void OnScheduledRefreshTick()
        {
            RefreshAllControls();
            if (_burstRemaining <= 1)
            {
                _burstRemaining = 0;
                return;
            }
            bool ready = GetServiceInstance() != null && !_serviceStoppedByUser && IsServiceReady();
            bool stopped = _serviceStoppedByUser && GetServiceInstance() == null;
            if (ready || stopped)
            {
                _burstRemaining = 0;
                return;
            }
            _burstRemaining--;
            try
            {
                if (_uiHandler != null && _refreshRunnable != null)
                {
                    _uiHandler.PostDelayed(_refreshRunnable, 1000L);
                }
            }
            catch
            {
            }
        }

        private static void ScheduleStatusBurst(bool starting)
        {
            try
            {
                EnsureHandler();
                if (_uiHandler == null || _refreshRunnable == null) return;
                _uiHandler.RemoveCallbacks(_refreshRunnable);
                _burstRemaining = starting ? 45 : 6;
                _uiHandler.PostDelayed(_refreshRunnable, starting ? 800L : 500L);
            }
            catch
            {
            }
        }

        public static void HideAllOverlays()
        {
            try
            {
                Type? foType = FindHostType("PgrPhoneHost.FloatingOverlay");
                MethodInfo? remCurrent = foType?.GetMethod("RemoveCurrent", BindingFlags.Static | BindingFlags.Public);
                remCurrent?.Invoke(null, null);
            }
            catch
            {
            }

            try
            {
                Type? maType = FindHostType("PgrPhoneHost.MainActivity");
                FieldInfo? kaField = maType?.GetField("keepAlive", BindingFlags.Static | BindingFlags.NonPublic);
                object? ka = kaField?.GetValue(null);
                if (ka != null)
                {
                    ka.GetType().GetMethod("Remove", BindingFlags.Instance | BindingFlags.Public)?.Invoke(ka, null);
                    kaField?.SetValue(null, null);
                }
            }
            catch
            {
            }

            try
            {
                Service? svc = GetServiceInstance();
                if (svc != null)
                {
                    FieldInfo? ovField = svc.GetType().GetField("overlay", BindingFlags.Instance | BindingFlags.NonPublic);
                    object? ov = ovField?.GetValue(svc);
                    if (ov != null)
                    {
                        ov.GetType().GetMethod("Remove", BindingFlags.Instance | BindingFlags.Public)?.Invoke(ov, null);
                        ovField?.SetValue(svc, null);
                    }
                }
            }
            catch
            {
            }
        }

        private static void ShowAllOverlays(Activity activity)
        {
            try
            {
                Service? svc = GetServiceInstance();
                if (svc != null)
                {
                    svc.GetType().GetMethod("EnsureOverlay", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(svc, null);
                }
            }
            catch
            {
            }

            try
            {
                activity.GetType().GetMethod("EnsureKeepAliveBubble", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(activity, null);
            }
            catch
            {
            }
        }

        private static int Dp(Context ctx, int value)
        {
            float density = ctx.Resources!.DisplayMetrics!.Density;
            return (int)Math.Round(value * density);
        }

        private static Button MakeButton(Context ctx, string text, string bgHex, string? strokeHex, string textHex)
        {
            Button btn = new Button(ctx);
            btn.Text = text;
            btn.TextSize = 12f;
            btn.SetAllCaps(false);
            btn.SetTextColor(Color.ParseColor(textHex));
            GradientDrawable gd = new GradientDrawable();
            gd.SetCornerRadius(Dp(ctx, 10));
            gd.SetColor(Color.ParseColor(bgHex));
            if (strokeHex != null)
            {
                gd.SetStroke(Dp(ctx, 1), Color.ParseColor(strokeHex));
            }
            btn.Background = gd;
            btn.SetPadding(Dp(ctx, 10), Dp(ctx, 10), Dp(ctx, 10), Dp(ctx, 10));
            return btn;
        }

        private static void StyleButton(Context ctx, Button btn, string text, string bgHex, string? strokeHex, string textHex)
        {
            btn.Text = text;
            btn.SetTextColor(Color.ParseColor(textHex));
            GradientDrawable gd = new GradientDrawable();
            gd.SetCornerRadius(Dp(ctx, 10));
            gd.SetColor(Color.ParseColor(bgHex));
            if (strokeHex != null)
            {
                gd.SetStroke(Dp(ctx, 1), Color.ParseColor(strokeHex));
            }
            btn.Background = gd;
        }

        private static string ReadCgroupGroup()
        {
            try
            {
                string[] lines = File.ReadAllLines("/proc/self/cgroup");
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line.Contains("cpuset", StringComparison.OrdinalIgnoreCase))
                    {
                        int idx = line.LastIndexOf(':');
                        if (idx >= 0 && idx + 1 < line.Length)
                        {
                            return line.Substring(idx + 1).Trim();
                        }
                    }
                }
            }
            catch
            {
            }
            return "unknown";
        }

        private static bool IsOverlayPermGranted(Context ctx)
        {
            if ((int)Build.VERSION.SdkInt >= 23)
            {
                return Settings.CanDrawOverlays(ctx);
            }
            return true;
        }

        private static void IndexBaseViews(ViewGroup group)
        {
            for (int i = 0; i < group.ChildCount; i++)
            {
                View? child = group.GetChildAt(i);
                if (child == null) continue;
                if (child is Button btn)
                {
                    string t = btn.Text ?? string.Empty;
                    if (t == "Refresh Status") _btnRefreshStatusRef = new WeakReference<Button>(btn);
                    else if (t == "Refresh Saves") _btnRefreshSavesRef = new WeakReference<Button>(btn);
                    else if (t == "Save Manager") _btnSaveManagerRef = new WeakReference<Button>(btn);
                    else if (t == "Execute") _btnExecuteRef = new WeakReference<Button>(btn);
                }
                else if (child is EditText et)
                {
                    string h = et.Hint ?? string.Empty;
                    if (h == "Object ID") _editObjectIdRef = new WeakReference<EditText>(et);
                    else if (h == "Quantity" || h == "Quantity / Level" || h == "Target Level") _editQtyLevelRef = new WeakReference<EditText>(et);
                }
                else if (child is Spinner sp)
                {
                    Spinner? langSp = null;
                    if (_langSpinnerRef != null) _langSpinnerRef.TryGetTarget(out langSp);
                    if (sp != langSp && sp.Adapter != null && sp.Adapter.Count == 7)
                    {
                        _opSpinnerRef = new WeakReference<Spinner>(sp);
                    }
                }
                else if (child is TextView tv)
                {
                    string t = tv.Text ?? string.Empty;
                    if (t == "Server Status") _lblServerStatusRef = new WeakReference<TextView>(tv);
                    else if (t == "Account & Saves") _lblAccountSavesRef = new WeakReference<TextView>(tv);
                    else if (t == "GM Controls") _lblGmControlsRef = new WeakReference<TextView>(tv);
                    else if (t == "Object ID") _lblObjectIdRef = new WeakReference<TextView>(tv);
                    else if (t == "Quantity / Level") _lblQtyLevelRef = new WeakReference<TextView>(tv);
                    else if (t == "Result") _lblResultRef = new WeakReference<TextView>(tv);
                    else if (t == "Ready…" || t == "Ready...") _txtResultRef = new WeakReference<TextView>(tv);
                }
                else if (child is ViewGroup sub)
                {
                    IndexBaseViews(sub);
                }
            }
        }

        private static void SetTvText(WeakReference<TextView>? wr, string text)
        {
            if (wr == null) return;
            TextView? tv = null;
            wr.TryGetTarget(out tv);
            if (tv != null) tv.Text = text;
        }

        private static void SetBtnText(WeakReference<Button>? wr, string text)
        {
            if (wr == null) return;
            Button? btn = null;
            wr.TryGetTarget(out btn);
            if (btn != null) btn.Text = text;
        }

        private static void ApplyBaseViewTranslations(Activity act)
        {
            if (!_baseViewsIndexed && _rootRef != null)
            {
                LinearLayout? root = null;
                _rootRef.TryGetTarget(out root);
                if (root != null && root.ChildCount >= 5)
                {
                    IndexBaseViews(root);
                    if (_lblResultRef != null)
                    {
                        _baseViewsIndexed = true;
                    }
                }
            }

            SetTvText(_langLabelRef, Tr(K_LANGUAGE));
            SetTvText(_lblServerStatusRef, Tr(K_SERVER_STATUS));
            SetBtnText(_btnRefreshStatusRef, Tr(K_BTN_REFRESH_STATUS));
            SetTvText(_lblAccountSavesRef, Tr(K_ACC_SAVES));
            SetBtnText(_btnRefreshSavesRef, Tr(K_BTN_REFRESH_SAVES));
            SetBtnText(_btnSaveManagerRef, Tr(K_BTN_SAVE_MGR));
            SetTvText(_lblGmControlsRef, Tr(K_GM_HEADING));
            SetTvText(_lblObjectIdRef, Tr(K_GM_OBJ_ID));
            SetTvText(_lblQtyLevelRef, Tr(K_GM_QTY_LVL));
            SetBtnText(_btnExecuteRef, Tr(K_GM_EXECUTE));
            SetTvText(_lblResultRef, Tr(K_RESULT_HEADING));

            if (_txtResultRef != null)
            {
                TextView? rt = null;
                _txtResultRef.TryGetTarget(out rt);
                if (rt != null && IsDefaultReadyText(rt.Text))
                {
                    rt.Text = Tr(K_RESULT_READY);
                }
            }

            if (_editObjectIdRef != null)
            {
                EditText? e1 = null;
                _editObjectIdRef.TryGetTarget(out e1);
                if (e1 != null) e1.Hint = Tr(K_GM_OBJ_ID);
            }

            string lang = GetLanguage();
            int selOp = 0;
            if (_opSpinnerRef != null)
            {
                Spinner? opSp = null;
                _opSpinnerRef.TryGetTarget(out opSp);
                if (opSp != null)
                {
                    selOp = opSp.SelectedItemPosition;
                    if (selOp < 0) selOp = 0;
                    if (_lastAppliedOpLang != lang)
                    {
                        string[] opLabels = new string[7];
                        opLabels[0] = Tr(K_OP_ITEM);
                        opLabels[1] = Tr(K_OP_CONSTRUCT);
                        opLabels[2] = Tr(K_OP_EQUIP);
                        opLabels[3] = Tr(K_OP_COATING);
                        opLabels[4] = Tr(K_OP_SCENES);
                        opLabels[5] = Tr(K_OP_LEVEL);
                        opLabels[6] = Tr(K_OP_STAGE);
                        ArrayAdapter<string> adapter = new ArrayAdapter<string>(act, 17367048, opLabels);
                        adapter.SetDropDownViewResource(17367049);
                        opSp.Adapter = adapter;
                        if (selOp < 7) opSp.SetSelection(selOp, false);
                        _lastAppliedOpLang = lang;
                        EnsureHandler();
                        if (_uiHandler != null && _hintSyncRunnable != null)
                        {
                            _uiHandler.RemoveCallbacks(_hintSyncRunnable);
                            _uiHandler.PostDelayed(_hintSyncRunnable, 150L);
                        }
                    }
                }
            }

            if (_editQtyLevelRef != null)
            {
                EditText? e2 = null;
                _editQtyLevelRef.TryGetTarget(out e2);
                if (e2 != null)
                {
                    e2.Hint = selOp == 5 ? Tr(K_GM_TARGET_LVL) : Tr(K_GM_QTY);
                }
            }
        }

        private static void UpdateStatusTextOnly(Activity activity, TextView statusText)
        {
            try
            {
                bool hasSvc = GetServiceInstance() != null && !_serviceStoppedByUser;
                bool ready = hasSvc && IsServiceReady();
                if (ready)
                {
                    _serviceStarting = false;
#if !NO_CDN_CARD
                    MarkOtaBootSucceeded();
#else
                    if (!_applied491ForCurrentRun && IsForceOpenEventsEnabled())
                    {
                        ApplyForceOpenEvents491(true);
                    }
#endif
                }
                string cgroup = ReadCgroupGroup();
                bool perm = IsOverlayPermGranted(activity);
                bool hidden = IsOverlayHidden();

                string procStr = ready ? Tr(K_PROC_RUNNING) : (hasSvc || _serviceStarting ? Tr(K_PROC_STARTING) : Tr(K_PROC_STOPPED));
#if !NO_CDN_CARD
                if (!ready && !IsServerCoreInstalled())
                {
                    if (_updState == 4 && _updBusy != 0)
                    {
                        procStr = _updProgress >= 0 ? (Tr(K_PROC_DL_CORE) + _updProgress.ToString() + "%") : Tr(K_PROC_DL_CORE);
                    }
                    else if (_updState == 5)
                    {
                        procStr = Tr(K_UPD_VERIFYING);
                    }
                    else if (_updState == 6)
                    {
                        procStr = Tr(K_UPD_EXTRACTING);
                    }
                    else
                    {
                        procStr = Tr(K_PROC_NEED_CORE);
                    }
                }
#endif
                string portStr = ready ? "32750 / 2335" : (hasSvc || _serviceStarting ? Tr(K_PORT_BINDING) : Tr(K_PORT_INACTIVE));
                string ovStr = hidden ? Tr(K_OV_HIDDEN) : (perm ? Tr(K_OV_GRANTED) : Tr(K_OV_NOT_GRANTED));
                string evStr = IsForceOpenEventsEnabled() ? Tr(K_EV_FORCE_SHORT) : Tr(K_EV_DEFAULT_SHORT);
#if !NO_CDN_CARD
                string cdnMode = GetCdnMode();
                string cdnStr = cdnMode == "kuro" ? Tr(K_CDN_KURO_SHORT) : Tr(K_CDN_KHANH_SHORT);
                statusText.Text =
                    Tr(K_LBL_PROCESS) + "      " + procStr + "\n" +
                    Tr(K_LBL_PORTS) + "        " + portStr + "\n" +
                    Tr(K_LBL_AFFINITY) + "     " + cgroup + "\n" +
                    Tr(K_LBL_OVERLAY) + "      " + ovStr + "\n" +
                    Tr(K_LBL_CDN) + "          " + cdnStr + "\n" +
                    Tr(K_LBL_EVENTS) + "       " + evStr + "\n" +
                    Tr(K_P2P_LBL) + "          " + GetP2PShortStatus();
#else
                statusText.Text =
                    Tr(K_LBL_PROCESS) + "      " + procStr + "\n" +
                    Tr(K_LBL_PORTS) + "        " + portStr + "\n" +
                    Tr(K_LBL_AFFINITY) + "     " + cgroup + "\n" +
                    Tr(K_LBL_OVERLAY) + "      " + ovStr + "\n" +
                    Tr(K_LBL_EVENTS) + "       " + evStr;
#endif

                bool warn = !ready || cgroup.Contains("background", StringComparison.OrdinalIgnoreCase);
                statusText.SetTextColor(Color.ParseColor(warn ? "#E8B23A" : "#4ED68C"));
            }
            catch
            {
            }
        }

        public static void UpdateStatusView(Activity activity, TextView statusText)
        {
            _activityRef = new WeakReference<Activity>(activity);
            _statusRef = new WeakReference<TextView>(statusText);
            RefreshAllControls();
        }

        private static void RefreshAllControls()
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            ApplyBaseViewTranslations(act);

            TextView? st = null;
            if (_statusRef != null) _statusRef.TryGetTarget(out st);
            if (st != null) UpdateStatusTextOnly(act, st);

            Button? ovBtn = null;
            if (_overlayBtnRef != null) _overlayBtnRef.TryGetTarget(out ovBtn);
            if (ovBtn != null)
            {
                bool hidden = IsOverlayHidden();
                if (hidden)
                {
                    StyleButton(act, ovBtn, Tr(K_BTN_SHOW_OV), "#20242E", "#4ED68C", "#4ED68C");
                }
                else
                {
                    StyleButton(act, ovBtn, Tr(K_BTN_HIDE_OV), "#20242E", "#252A34", "#ECECF0");
                }
            }

            Button? ssBtn = null;
            if (_stopStartBtnRef != null) _stopStartBtnRef.TryGetTarget(out ssBtn);
            bool svcActive = (GetServiceInstance() != null && !_serviceStoppedByUser) || _serviceStarting;
            if (ssBtn != null)
            {
                if (svcActive)
                {
                    StyleButton(act, ssBtn, Tr(K_BTN_STOP_SRV), "#D83E3E", null, "#FFFFFF");
                }
                else
                {
                    StyleButton(act, ssBtn, Tr(K_BTN_START_SRV), "#2D7A53", null, "#FFFFFF");
                }
            }

            Button? gmBtn = null;
            if (_openGmBtnRef != null) _openGmBtnRef.TryGetTarget(out gmBtn);
            if (gmBtn != null)
            {
                bool ready = GetServiceInstance() != null && !_serviceStoppedByUser && IsServiceReady();
                if (ready)
                {
                    StyleButton(act, gmBtn, Tr(K_BTN_OPEN_GM), "#20242E", "#4ED68C", "#4ED68C");
                }
                else
                {
                    StyleButton(act, gmBtn, Tr(K_BTN_OPEN_GM), "#20242E", "#252A34", "#8A8F9C");
                }
            }

#if !NO_CDN_CARD
            SetTvText(_cdnHeadingRef, Tr(K_CDN_HEADING));
            SetTvText(_cdnHintRef, Tr(K_CDN_HINT));
            string cdnMode = GetCdnMode();
            TextView? cdnInfo = null;
            if (_cdnInfoRef != null) _cdnInfoRef.TryGetTarget(out cdnInfo);
            if (cdnInfo != null)
            {
                if (cdnMode == "kuro")
                {
                    cdnInfo.Text = Tr(K_CDN_KURO_INFO);
                    cdnInfo.SetTextColor(Color.ParseColor("#E8B23A"));
                }
                else
                {
                    cdnInfo.Text = Tr(K_CDN_KHANH_INFO);
                    cdnInfo.SetTextColor(Color.ParseColor("#4ED68C"));
                }
            }

            Button? cdnBtn = null;
            if (_cdnSwitchBtnRef != null) _cdnSwitchBtnRef.TryGetTarget(out cdnBtn);
            if (cdnBtn != null)
            {
                if (cdnMode == "kuro")
                {
                    StyleButton(act, cdnBtn, Tr(K_CDN_TO_KHANH), "#20242E", "#4ED68C", "#4ED68C");
                }
                else
                {
                    StyleButton(act, cdnBtn, Tr(K_CDN_TO_KURO), "#20242E", "#252A34", "#ECECF0");
                }
            }
#endif

            SetTvText(_evHeadingRef, Tr(K_EV_HEADING));
            SetTvText(_evHintRef, Tr(K_EV_HINT));
            bool forceEvents = IsForceOpenEventsEnabled();
            TextView? evInfo = null;
            if (_eventsInfoRef != null) _eventsInfoRef.TryGetTarget(out evInfo);
            if (evInfo != null)
            {
                if (forceEvents)
                {
#if NO_CDN_CARD
                    evInfo.Text = Tr(K_EV_ON_INFO_49);
#else
                    evInfo.Text = Tr(K_EV_ON_INFO_70);
#endif
                    evInfo.SetTextColor(Color.ParseColor("#4ED68C"));
                }
                else
                {
#if NO_CDN_CARD
                    evInfo.Text = Tr(K_EV_OFF_INFO_49);
#else
                    evInfo.Text = Tr(K_EV_OFF_INFO_70);
#endif
                    evInfo.SetTextColor(Color.ParseColor("#ECECF0"));
                }
            }

            Button? evBtn = null;
            if (_eventsToggleBtnRef != null) _eventsToggleBtnRef.TryGetTarget(out evBtn);
            if (evBtn != null)
            {
                if (forceEvents)
                {
                    StyleButton(act, evBtn, Tr(K_EV_DISABLE), "#20242E", "#4ED68C", "#4ED68C");
                }
                else
                {
                    StyleButton(act, evBtn, Tr(K_EV_ENABLE), "#20242E", "#252A34", "#ECECF0");
                }
            }

#if !NO_CDN_CARD
            RefreshP2PUi(act);
#endif
            RefreshUpdaterUi(act);
        }

        private static void OnLanguageSelected(object? sender, AdapterView.ItemSelectedEventArgs e)
        {
            if (_ignoreLangEvent) return;
            string picked = IndexToLang(e.Position);
            if (picked == GetLanguage()) return;
            SetLanguage(picked);
            RefreshAllControls();
        }

        private static void OnConfirmHideOverlay(object? sender, DialogClickEventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            SetOverlayHidden(true);
            HideAllOverlays();
            Toast.MakeText(act, Tr(K_TOAST_OV_HIDDEN), ToastLength.Short)?.Show();
            RefreshAllControls();
        }

        private static void OnToggleOverlayClick(object? sender, EventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            if (!IsOverlayHidden())
            {
                try
                {
                    AlertDialog.Builder builder = new AlertDialog.Builder(act);
                    builder.SetTitle(Tr(K_HIDE_TITLE));
                    builder.SetMessage(Tr(K_HIDE_MSG));
                    builder.SetPositiveButton(Tr(K_HIDE_POS), new EventHandler<DialogClickEventArgs>(OnConfirmHideOverlay));
                    builder.SetNegativeButton(Tr(K_HIDE_NEG), (EventHandler<DialogClickEventArgs>?)null);
                    builder.SetCancelable(true);
                    builder.Show();
                }
                catch
                {
                    SetOverlayHidden(true);
                    HideAllOverlays();
                    Toast.MakeText(act, Tr(K_TOAST_OV_HIDDEN), ToastLength.Short)?.Show();
                    RefreshAllControls();
                }
                return;
            }

            SetOverlayHidden(false);
            ShowAllOverlays(act);
            Toast.MakeText(act, Tr(K_TOAST_OV_SHOWN), ToastLength.Short)?.Show();
            RefreshAllControls();
        }

        private static void OpenUrlInBrowser(Activity act, string url)
        {
            try
            {
                Intent intent = new Intent(Intent.ActionView, AndroidUri.Parse(url));
                intent.AddFlags(ActivityFlags.NewTask);
                act.StartActivity(intent);
            }
            catch (Exception ex)
            {
                Toast.MakeText(act, Tr(K_TOAST_BROWSER_ERR) + ex.Message, ToastLength.Short)?.Show();
            }
        }

        private static void OnOpenGmWebClick(object? sender, EventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            if (GetServiceInstance() == null || _serviceStoppedByUser || !IsServiceReady())
            {
                Toast.MakeText(act, Tr(K_TOAST_START_FIRST), ToastLength.Short)?.Show();
                return;
            }
            OpenUrlInBrowser(act, GmWebUrl);
        }

        private static void OnOpenRepoClick(object? sender, EventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;
            OpenUrlInBrowser(act, RepoUrl);
        }

        private static Bitmap CreateGithubBitmap(int sizePx)
        {
            Bitmap bmp = Bitmap.CreateBitmap(sizePx, sizePx, Bitmap.Config.Argb8888!);
            Canvas canvas = new Canvas(bmp);
            float s = sizePx / 24f;

            Paint paint = new Paint(PaintFlags.AntiAlias);
            paint.Color = Color.White;
            paint.SetStyle(Paint.Style.Fill);

            GfxPath p = new GfxPath();
            p.MoveTo(12f * s, 1.5f * s);
            p.CubicTo(6.14f * s, 1.5f * s, 1.4f * s, 6.24f * s, 1.4f * s, 12.1f * s);
            p.CubicTo(1.4f * s, 16.79f * s, 4.44f * s, 20.76f * s, 8.66f * s, 22.16f * s);
            p.CubicTo(9.19f * s, 22.26f * s, 9.38f * s, 21.93f * s, 9.38f * s, 21.65f * s);
            p.CubicTo(9.38f * s, 21.4f * s, 9.37f * s, 20.73f * s, 9.37f * s, 19.85f * s);
            p.CubicTo(6.41f * s, 20.49f * s, 5.79f * s, 18.42f * s, 5.79f * s, 18.42f * s);
            p.CubicTo(5.31f * s, 17.19f * s, 4.61f * s, 16.87f * s, 4.61f * s, 16.87f * s);
            p.CubicTo(3.65f * s, 16.21f * s, 4.68f * s, 16.22f * s, 4.68f * s, 16.22f * s);
            p.CubicTo(5.75f * s, 16.3f * s, 6.31f * s, 17.32f * s, 6.31f * s, 17.32f * s);
            p.CubicTo(7.25f * s, 18.94f * s, 8.79f * s, 18.47f * s, 9.4f * s, 18.2f * s);
            p.CubicTo(9.5f * s, 17.51f * s, 9.77f * s, 17.04f * s, 10.08f * s, 16.77f * s);
            p.CubicTo(7.72f * s, 16.5f * s, 5.24f * s, 15.59f * s, 5.24f * s, 11.53f * s);
            p.CubicTo(5.24f * s, 10.37f * s, 5.65f * s, 9.43f * s, 6.33f * s, 8.69f * s);
            p.CubicTo(6.22f * s, 8.42f * s, 5.86f * s, 7.34f * s, 6.43f * s, 5.88f * s);
            p.CubicTo(6.43f * s, 5.88f * s, 7.32f * s, 5.6f * s, 9.35f * s, 6.97f * s);
            p.CubicTo(10.2f * s, 6.73f * s, 11.1f * s, 6.62f * s, 12f * s, 6.61f * s);
            p.CubicTo(12.9f * s, 6.62f * s, 13.8f * s, 6.73f * s, 14.65f * s, 6.97f * s);
            p.CubicTo(16.68f * s, 5.6f * s, 17.56f * s, 5.88f * s, 17.56f * s, 5.88f * s);
            p.CubicTo(18.14f * s, 7.34f * s, 17.78f * s, 8.42f * s, 17.67f * s, 8.69f * s);
            p.CubicTo(18.35f * s, 9.43f * s, 18.76f * s, 10.37f * s, 18.76f * s, 11.53f * s);
            p.CubicTo(18.76f * s, 15.6f * s, 16.27f * s, 16.5f * s, 13.91f * s, 16.76f * s);
            p.CubicTo(14.29f * s, 17.09f * s, 14.63f * s, 17.74f * s, 14.63f * s, 18.73f * s);
            p.CubicTo(14.63f * s, 20.15f * s, 14.62f * s, 21.3f * s, 14.62f * s, 21.65f * s);
            p.CubicTo(14.62f * s, 21.93f * s, 14.81f * s, 22.27f * s, 15.35f * s, 22.16f * s);
            p.CubicTo(19.56f * s, 20.76f * s, 22.6f * s, 16.79f * s, 22.6f * s, 12.1f * s);
            p.CubicTo(22.6f * s, 6.24f * s, 17.86f * s, 1.5f * s, 12f * s, 1.5f * s);
            p.Close();
            canvas.DrawPath(p, paint);
            return bmp;
        }

        private static void OnStopStartServerClick(object? sender, EventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            Type? svcType = FindHostType("PgrPhoneHost.LocalServerService");
            if (svcType == null) return;

            bool running = (GetServiceInstance() != null && !_serviceStoppedByUser) || _serviceStarting;
            if (running)
            {
                _serviceStoppedByUser = true;
                _serviceStarting = false;
                _applied491ForCurrentRun = false;
                _orig491Entries = null;
#if !NO_CDN_CARD
                _bridgeStarted = false;
                InvokeP2PBridgeStop();
                StopP2PSidecar();
#endif
                HideAllOverlays();
                try
                {
                    Service? svc = GetServiceInstance();
                    if (svc != null)
                    {
                        try
                        {
                            if ((int)Build.VERSION.SdkInt >= 24)
                            {
                                svc.StopForeground(StopForegroundFlags.Remove);
                            }
                            else
                            {
#pragma warning disable CS0618
                                svc.StopForeground(true);
#pragma warning restore CS0618
                            }
                        }
                        catch
                        {
                        }
                        try { svc.StopSelf(); } catch { }
                    }
                }
                catch
                {
                }
                try { act.StopService(new Intent(act, svcType)); } catch { }
                Toast.MakeText(act, Tr(K_TOAST_SRV_STOPPED), ToastLength.Short)?.Show();
                ScheduleStatusBurst(false);
            }
            else
            {
                _serviceStoppedByUser = false;
                _serviceStarting = true;
                try
                {
#if !NO_CDN_CARD
                    if (_otaActive)
                    {
                        Type? cf = Type.GetType("AscNet.GameServer.Commands.CommandFactory, AscNet.GameServer");
                        object? cmds = cf?.GetField("commands", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
                        cmds?.GetType().GetMethod("Clear")?.Invoke(cmds, null);
                    }
#else
                    Type? cf = Type.GetType("AscNet.GameServer.Commands.CommandFactory, AscNet.GameServer");
                    object? cmds = cf?.GetField("commands", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
                    cmds?.GetType().GetMethod("Clear")?.Invoke(cmds, null);
#endif
                }
                catch
                {
                }
                try
                {
                    Intent intent = new Intent(act, svcType);
                    if ((int)Build.VERSION.SdkInt >= 26)
                    {
                        act.StartForegroundService(intent);
                    }
                    else
                    {
                        act.StartService(intent);
                    }
                    Toast.MakeText(act, Tr(K_TOAST_SRV_STARTING), ToastLength.Short)?.Show();
                    ScheduleStatusBurst(true);
                }
                catch (Exception ex)
                {
                    _serviceStarting = false;
                    Toast.MakeText(act, Tr(K_TOAST_START_ERR) + ex.Message, ToastLength.Long)?.Show();
                }
            }
            RefreshAllControls();
        }

#if !NO_CDN_CARD
        private static void OnSwitchCdnClick(object? sender, EventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            string current = GetCdnMode();
            string next = current == "kuro" ? "khanh" : "kuro";
            SetCdnMode(next);
            Toast.MakeText(act, next == "kuro" ? Tr(K_TOAST_CDN_KURO) : Tr(K_TOAST_CDN_KHANH), ToastLength.Long)?.Show();
            RefreshAllControls();
        }
#endif

        private static void OnToggleForceEventsClick(object? sender, EventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            bool next = !IsForceOpenEventsEnabled();
            SetForceOpenEventsEnabled(next);
            Toast.MakeText(act, next ? Tr(K_TOAST_EV_ON) : Tr(K_TOAST_EV_OFF), ToastLength.Long)?.Show();
            RefreshAllControls();
        }

        public static void AttachControls(Activity activity, LinearLayout rootLayout, LinearLayout statusCard, TextView statusText)
        {
            _activityRef = new WeakReference<Activity>(activity);
            _rootRef = new WeakReference<LinearLayout>(rootLayout);
            _statusRef = new WeakReference<TextView>(statusText);
            _baseViewsIndexed = false;
            _lastAppliedOpLang = null;

            // Wrap title TextView with a top-right GitHub repository icon button
            try
            {
                View? firstChild = rootLayout.GetChildAt(0);
                if (firstChild is TextView titleTv)
                {
                    rootLayout.RemoveViewAt(0);
                    LinearLayout headerRow = new LinearLayout(activity);
                    headerRow.Orientation = Orientation.Horizontal;
                    headerRow.SetGravity(GravityFlags.CenterVertical);

                    LinearLayout.LayoutParams titleLp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
                    headerRow.AddView(titleTv, titleLp);

                    int btnSize = Dp(activity, 40);
                    ImageButton ghBtn = new ImageButton(activity);
                    ghBtn.SetImageBitmap(CreateGithubBitmap(Dp(activity, 24)));
                    ghBtn.SetScaleType(ImageView.ScaleType.CenterInside);
                    ghBtn.ContentDescription = Tr(K_GH_DESC);
                    GradientDrawable ghBg = new GradientDrawable();
                    ghBg.SetCornerRadius(btnSize / 2f);
                    ghBg.SetColor(Color.ParseColor("#20242E"));
                    ghBg.SetStroke(Dp(activity, 1), Color.ParseColor("#252A34"));
                    ghBtn.Background = ghBg;
                    ghBtn.SetPadding(Dp(activity, 8), Dp(activity, 8), Dp(activity, 8), Dp(activity, 8));
                    ghBtn.Click += new EventHandler(OnOpenRepoClick);
                    LinearLayout.LayoutParams ghLp = new LinearLayout.LayoutParams(btnSize, btnSize);
                    ghLp.LeftMargin = Dp(activity, 10);
                    headerRow.AddView(ghBtn, ghLp);

                    rootLayout.AddView(headerRow, 0, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
                }
            }
            catch
            {
            }

            // Sleek Language dropdown bar right above Server Status card
            LinearLayout langBar = new LinearLayout(activity);
            langBar.Orientation = Orientation.Horizontal;
            langBar.SetGravity(GravityFlags.CenterVertical);
            langBar.SetPadding(Dp(activity, 14), Dp(activity, 8), Dp(activity, 12), Dp(activity, 8));
            GradientDrawable langBg = new GradientDrawable();
            langBg.SetColor(Color.ParseColor("#171A21"));
            langBg.SetCornerRadius(Dp(activity, 12));
            langBg.SetStroke(Dp(activity, 1), Color.ParseColor("#252A34"));
            langBar.Background = langBg;

            TextView langLabel = new TextView(activity);
            langLabel.Text = Tr(K_LANGUAGE);
            langLabel.TextSize = 13f;
            langLabel.SetTextColor(Color.ParseColor("#ECECF0"));
            langLabel.SetTypeface(null, TypefaceStyle.Bold);
            langBar.AddView(langLabel, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));
            _langLabelRef = new WeakReference<TextView>(langLabel);

            Spinner langSpinner = new Spinner(activity);
            GradientDrawable spBg = new GradientDrawable();
            spBg.SetColor(Color.ParseColor("#20242E"));
            spBg.SetCornerRadius(Dp(activity, 8));
            spBg.SetStroke(Dp(activity, 1), Color.ParseColor("#3A4152"));
            langSpinner.Background = spBg;
            langSpinner.SetPadding(Dp(activity, 8), Dp(activity, 4), Dp(activity, 8), Dp(activity, 4));
            string[] langNames = new string[5];
            langNames[0] = "English";
            langNames[1] = "Tiếng Việt";
            langNames[2] = "Bahasa Indonesia";
            langNames[3] = "中文";
            langNames[4] = "日本語";
            ArrayAdapter<string> langAdapter = new ArrayAdapter<string>(activity, 17367048, langNames);
            langAdapter.SetDropDownViewResource(17367049);
            langSpinner.Adapter = langAdapter;
            _ignoreLangEvent = true;
            langSpinner.SetSelection(LangToIndex(GetLanguage()), false);
            _ignoreLangEvent = false;
            langSpinner.ItemSelected += new EventHandler<AdapterView.ItemSelectedEventArgs>(OnLanguageSelected);
            langBar.AddView(langSpinner, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
            _langSpinnerRef = new WeakReference<Spinner>(langSpinner);

            LinearLayout.LayoutParams langBarLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            langBarLp.TopMargin = Dp(activity, 12);
            int preStatusIdx = rootLayout.IndexOfChild(statusCard);
            if (preStatusIdx >= 0)
            {
                rootLayout.AddView(langBar, preStatusIdx, langBarLp);
            }
            else
            {
                rootLayout.AddView(langBar, langBarLp);
            }

            // Open GM Web in Browser button inside Server Status card
            Button openGmBtn = MakeButton(activity, Tr(K_BTN_OPEN_GM), "#20242E", "#4ED68C", "#4ED68C");
            openGmBtn.Click += new EventHandler(OnOpenGmWebClick);
            LinearLayout.LayoutParams gmLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            gmLp.TopMargin = Dp(activity, 8);
            statusCard.AddView(openGmBtn, gmLp);
            _openGmBtnRef = new WeakReference<Button>(openGmBtn);

            // Row of two buttons inside Server Status card: [Hide Floating Button] [Stop Server]
            LinearLayout row = new LinearLayout(activity);
            row.Orientation = Orientation.Horizontal;

            Button overlayBtn = MakeButton(activity, Tr(K_BTN_HIDE_OV), "#20242E", "#252A34", "#ECECF0");
            overlayBtn.Click += new EventHandler(OnToggleOverlayClick);
            LinearLayout.LayoutParams leftLp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
            leftLp.RightMargin = Dp(activity, 6);
            row.AddView(overlayBtn, leftLp);
            _overlayBtnRef = new WeakReference<Button>(overlayBtn);

            Button stopStartBtn = MakeButton(activity, Tr(K_BTN_STOP_SRV), "#D83E3E", null, "#FFFFFF");
            stopStartBtn.Click += new EventHandler(OnStopStartServerClick);
            LinearLayout.LayoutParams rightLp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
            rightLp.LeftMargin = Dp(activity, 6);
            row.AddView(stopStartBtn, rightLp);
            _stopStartBtnRef = new WeakReference<Button>(stopStartBtn);

            LinearLayout.LayoutParams rowLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            rowLp.TopMargin = Dp(activity, 8);
            statusCard.AddView(row, rowLp);

            int statusIdx = rootLayout.IndexOfChild(statusCard);

#if !NO_CDN_CARD
            // Resource CDN card right below Server Status card
            LinearLayout cdnCard = new LinearLayout(activity);
            cdnCard.Orientation = Orientation.Vertical;
            cdnCard.SetPadding(Dp(activity, 16), Dp(activity, 14), Dp(activity, 16), Dp(activity, 16));
            GradientDrawable cardBg = new GradientDrawable();
            cardBg.SetColor(Color.ParseColor("#171A21"));
            cardBg.SetCornerRadius(Dp(activity, 14));
            cardBg.SetStroke(Dp(activity, 1), Color.ParseColor("#252A34"));
            cdnCard.Background = cardBg;

            TextView heading = new TextView(activity);
            heading.Text = Tr(K_CDN_HEADING);
            heading.TextSize = 12f;
            heading.SetTextColor(Color.ParseColor("#D83E3E"));
            heading.SetTypeface(null, TypefaceStyle.Bold);
            LinearLayout.LayoutParams hLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            hLp.BottomMargin = Dp(activity, 8);
            cdnCard.AddView(heading, hLp);
            _cdnHeadingRef = new WeakReference<TextView>(heading);

            TextView info = new TextView(activity);
            info.TextSize = 12f;
            info.SetLineSpacing(Dp(activity, 3), 1f);
            cdnCard.AddView(info);
            _cdnInfoRef = new WeakReference<TextView>(info);

            Button switchBtn = MakeButton(activity, Tr(K_CDN_TO_KURO), "#20242E", "#252A34", "#ECECF0");
            switchBtn.Click += new EventHandler(OnSwitchCdnClick);
            LinearLayout.LayoutParams btnLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            btnLp.TopMargin = Dp(activity, 10);
            cdnCard.AddView(switchBtn, btnLp);
            _cdnSwitchBtnRef = new WeakReference<Button>(switchBtn);

            TextView hint = new TextView(activity);
            hint.Text = Tr(K_CDN_HINT);
            hint.TextSize = 11f;
            hint.SetTextColor(Color.ParseColor("#8A8F9C"));
            LinearLayout.LayoutParams hintLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            hintLp.TopMargin = Dp(activity, 8);
            cdnCard.AddView(hint, hintLp);
            _cdnHintRef = new WeakReference<TextView>(hint);

            LinearLayout.LayoutParams cardLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            cardLp.TopMargin = Dp(activity, 14);
            if (statusIdx >= 0)
            {
                rootLayout.AddView(cdnCard, statusIdx + 1, cardLp);
            }
            else
            {
                rootLayout.AddView(cdnCard, cardLp);
            }
#endif

            // Event Schedule card (right below Resource CDN on 7.0.0, right below Server Status on 4.9.1)
            LinearLayout eventsCard = new LinearLayout(activity);
            eventsCard.Orientation = Orientation.Vertical;
            eventsCard.SetPadding(Dp(activity, 16), Dp(activity, 14), Dp(activity, 16), Dp(activity, 16));
            GradientDrawable evCardBg = new GradientDrawable();
            evCardBg.SetColor(Color.ParseColor("#171A21"));
            evCardBg.SetCornerRadius(Dp(activity, 14));
            evCardBg.SetStroke(Dp(activity, 1), Color.ParseColor("#252A34"));
            eventsCard.Background = evCardBg;

            TextView evHeading = new TextView(activity);
            evHeading.Text = Tr(K_EV_HEADING);
            evHeading.TextSize = 12f;
            evHeading.SetTextColor(Color.ParseColor("#D83E3E"));
            evHeading.SetTypeface(null, TypefaceStyle.Bold);
            LinearLayout.LayoutParams evHLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            evHLp.BottomMargin = Dp(activity, 8);
            eventsCard.AddView(evHeading, evHLp);
            _evHeadingRef = new WeakReference<TextView>(evHeading);

            TextView evInfo = new TextView(activity);
            evInfo.TextSize = 12f;
            evInfo.SetLineSpacing(Dp(activity, 3), 1f);
            eventsCard.AddView(evInfo);
            _eventsInfoRef = new WeakReference<TextView>(evInfo);

            Button evToggleBtn = MakeButton(activity, Tr(K_EV_ENABLE), "#20242E", "#252A34", "#ECECF0");
            evToggleBtn.Click += new EventHandler(OnToggleForceEventsClick);
            LinearLayout.LayoutParams evBtnLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            evBtnLp.TopMargin = Dp(activity, 10);
            eventsCard.AddView(evToggleBtn, evBtnLp);
            _eventsToggleBtnRef = new WeakReference<Button>(evToggleBtn);

            TextView evHint = new TextView(activity);
            evHint.Text = Tr(K_EV_HINT);
            evHint.TextSize = 11f;
            evHint.SetTextColor(Color.ParseColor("#8A8F9C"));
            LinearLayout.LayoutParams evHintLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            evHintLp.TopMargin = Dp(activity, 8);
            eventsCard.AddView(evHint, evHintLp);
            _evHintRef = new WeakReference<TextView>(evHint);

            LinearLayout.LayoutParams evCardLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            evCardLp.TopMargin = Dp(activity, 14);
            if (statusIdx >= 0)
            {
#if NO_CDN_CARD
                rootLayout.AddView(eventsCard, statusIdx + 1, evCardLp);
#else
                rootLayout.AddView(eventsCard, statusIdx + 2, evCardLp);
#endif
            }
            else
            {
                rootLayout.AddView(eventsCard, evCardLp);
            }

#if !NO_CDN_CARD
            LinearLayout p2pCard = AttachP2PCard(activity, rootLayout, eventsCard);
            AttachUpdaterCard(activity, rootLayout, p2pCard);
#else
            AttachUpdaterCard(activity, rootLayout, eventsCard);
#endif

            RefreshAllControls();
            if (!IsServiceReady())
            {
                ScheduleStatusBurst(true);
            }
            ScheduleAutoUpdateCheck();
        }

        public static void AttachSaveManager(Activity activity, LinearLayout row, Button button)
        {
            _activityRef = new WeakReference<Activity>(activity);
            try
            {
                Type? scType = Type.GetType("PgrRuntime.SaveControls, PgrRuntime");
                MethodInfo? attach = scType?.GetMethod("Attach", BindingFlags.Static | BindingFlags.Public);
                if (attach != null)
                {
                    object[] args = new object[3];
                    args[0] = activity;
                    args[1] = new LinearLayout(activity);
                    args[2] = new Button(activity);
                    attach.Invoke(null, args);
                }
            }
            catch
            {
            }

            button.Click += new EventHandler(OnSaveManagerClick);
            row.AddView(button);
        }

        private static object? GetSaveControls(Activity activity)
        {
            try
            {
                Type? scType = Type.GetType("PgrRuntime.SaveControls, PgrRuntime");
                FieldInfo? controlsField = scType?.GetField("Controls", BindingFlags.Static | BindingFlags.NonPublic);
                object? table = controlsField?.GetValue(null);
                if (table == null) return null;
                MethodInfo? tryGet = table.GetType().GetMethod("TryGetValue", BindingFlags.Instance | BindingFlags.Public);
                if (tryGet == null) return null;
                object?[] args = new object?[2];
                args[0] = activity;
                args[1] = null;
                object? found = tryGet.Invoke(table, args);
                if (found is bool ok && ok)
                {
                    return args[1];
                }
            }
            catch
            {
            }
            return null;
        }

        private static bool IsSaveControlsBusy(object sc)
        {
            try
            {
                FieldInfo? busyField = sc.GetType().GetField("busy", BindingFlags.Instance | BindingFlags.NonPublic);
                object? val = busyField?.GetValue(sc);
                return val is bool b && b;
            }
            catch
            {
                return false;
            }
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        private static void OnSaveManagerClick(object? sender, EventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            object? sc = GetSaveControls(act);
            if (sc != null && IsSaveControlsBusy(sc))
            {
                return;
            }

            string prevPath = IoPath.Combine(act.FilesDir!.AbsolutePath, "存档", "before-import.db");
            bool hasPrev = File.Exists(prevPath);
            _saveMenuHasPrev = hasPrev;

            string[] items = new string[hasPrev ? 5 : 4];
            items[0] = Tr(K_SM_IMPORT);
            items[1] = Tr(K_SM_EXPORT);
            items[2] = Tr(K_SM_SELECT_CHAR);
            if (hasPrev)
            {
                items[3] = Tr(K_SM_EXPORT_BAK);
                items[4] = Tr(K_SM_RESET);
            }
            else
            {
                items[3] = Tr(K_SM_RESET);
            }

            new AlertDialog.Builder(act)
                .SetTitle(Tr(K_SM_TITLE))
                .SetItems(items, new EventHandler<DialogClickEventArgs>(OnSaveManagerItemClick))
                .Show();
        }

        private static void OnSaveManagerItemClick(object? sender, DialogClickEventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            int which = e.Which;
            int resetIndex = _saveMenuHasPrev ? 4 : 3;
#if !NO_CDN_CARD
            if (which != resetIndex)
            {
                InvokeSqlSugarFlush();
            }
#endif
            if (which == resetIndex)
            {
                LinearLayout container = new LinearLayout(act);
                container.Orientation = Orientation.Vertical;
                container.SetPadding(Dp(act, 22), Dp(act, 8), Dp(act, 22), 0);

                EditText input = new EditText(act);
                input.Hint = Tr(K_RESET_HINT);
                input.SetSingleLine(true);
                input.InputType = InputTypes.ClassText | InputTypes.TextFlagCapCharacters;
                input.SetTextColor(Color.ParseColor("#FFFFFF"));
                input.SetHintTextColor(Color.ParseColor("#8A8F9C"));
                input.TextSize = 14f;
                GradientDrawable inputBg = new GradientDrawable();
                inputBg.SetCornerRadius(Dp(act, 10));
                inputBg.SetColor(Color.ParseColor("#20242E"));
                inputBg.SetStroke(Dp(act, 1), Color.ParseColor("#3A4152"));
                input.Background = inputBg;
                input.SetPadding(Dp(act, 12), Dp(act, 10), Dp(act, 12), Dp(act, 10));
                container.AddView(input, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
                _resetInputRef = new WeakReference<EditText>(input);

                new AlertDialog.Builder(act)
                    .SetTitle(Tr(K_RESET_TITLE))
                    .SetMessage(Tr(K_RESET_MSG))
                    .SetView(container)
                    .SetPositiveButton(Tr(K_RESET_POS), new EventHandler<DialogClickEventArgs>(OnConfirmResetSave))
                    .SetNegativeButton(Tr(K_CANCEL), (EventHandler<DialogClickEventArgs>?)null)
                    .SetCancelable(true)
                    .Show();
                return;
            }

            object? sc = GetSaveControls(act);
            if (sc == null)
            {
                Toast.MakeText(act, Tr(K_TOAST_SM_UNAVAIL), ToastLength.Short)?.Show();
                return;
            }

            try
            {
                if (which == 0)
                {
                    object[] args = new object[1];
                    args[0] = 2401;
                    sc.GetType().GetMethod("Pick", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(sc, args);
                }
                else if (which == 1)
                {
                    object[] args = new object[1];
                    args[0] = 2402;
                    sc.GetType().GetMethod("Pick", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(sc, args);
                }
                else if (which == 2)
                {
                    sc.GetType().GetMethod("SelectCurrentPlayer", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(sc, null);
                }
                else if (_saveMenuHasPrev && which == 3)
                {
                    object[] args = new object[1];
                    args[0] = 2403;
                    sc.GetType().GetMethod("Pick", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(sc, args);
                }
            }
            catch (Exception ex)
            {
                Toast.MakeText(act, Tr(K_TOAST_SAVE_ERR) + ex.GetBaseException().Message, ToastLength.Long)?.Show();
            }
        }

        private static void OnConfirmResetSave(object? sender, DialogClickEventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            EditText? input = null;
            if (_resetInputRef != null) _resetInputRef.TryGetTarget(out input);
            string typed = (input?.Text ?? string.Empty).Trim();
            if (!string.Equals(typed, "CONFIRM", StringComparison.OrdinalIgnoreCase))
            {
                Toast.MakeText(act, Tr(K_TOAST_RESET_CANCEL), ToastLength.Short)?.Show();
                return;
            }
            _resetInputRef = null;

            try
            {
                string filesDir = act.FilesDir!.AbsolutePath;
                string saveDir = IoPath.Combine(filesDir, "存档");
                string dbPath = IoPath.Combine(saveDir, "asc_net.db");
                string prevPath = IoPath.Combine(saveDir, "before-import.db");
                string pendingPath = IoPath.Combine(filesDir, "asc_net.import.db");

                if (File.Exists(dbPath))
                {
                    string tmpBackup = IoPath.Combine(saveDir, "reset-backup-" + Guid.NewGuid().ToString("N") + ".db");
                    try
                    {
                        Type? stType = Type.GetType("Pc49Android.SaveTransfer, PgrRuntime");
                        MethodInfo? snapshot = stType?.GetMethod("Snapshot", BindingFlags.Static | BindingFlags.NonPublic);
                        if (snapshot != null)
                        {
                            object[] args = new object[2];
                            args[0] = dbPath;
                            args[1] = tmpBackup;
                            snapshot.Invoke(null, args);
                        }
                        if (File.Exists(tmpBackup))
                        {
                            File.Move(tmpBackup, prevPath, true);
                        }
                    }
                    catch
                    {
                        TryDeleteFile(tmpBackup);
                    }
                }

                _serviceStoppedByUser = true;
                _serviceStarting = false;
                _applied491ForCurrentRun = false;
                _orig491Entries = null;
#if !NO_CDN_CARD
                _bridgeStarted = false;
                InvokeP2PBridgeStop();
                StopP2PSidecar();
#endif
                HideAllOverlays();
                try
                {
                    Service? svc = GetServiceInstance();
                    if (svc != null)
                    {
                        try
                        {
                            if ((int)Build.VERSION.SdkInt >= 24)
                            {
                                svc.StopForeground(StopForegroundFlags.Remove);
                            }
                            else
                            {
#pragma warning disable CS0618
                                svc.StopForeground(true);
#pragma warning restore CS0618
                            }
                        }
                        catch
                        {
                        }
                        try { svc.StopSelf(); } catch { }
                    }
                }
                catch
                {
                }
                try
                {
                    Type? svcType = FindHostType("PgrPhoneHost.LocalServerService");
                    if (svcType != null)
                    {
                        act.StopService(new Intent(act, svcType));
                    }
                }
                catch
                {
                }

                try
                {
                    Type? sqliteConn = Type.GetType("Microsoft.Data.Sqlite.SqliteConnection, Microsoft.Data.Sqlite");
                    sqliteConn?.GetMethod("ClearAllPools", BindingFlags.Static | BindingFlags.Public)?.Invoke(null, null);
                }
                catch
                {
                }

                TryDeleteFile(dbPath);
                TryDeleteFile(dbPath + "-wal");
                TryDeleteFile(dbPath + "-shm");
                TryDeleteFile(dbPath + "-journal");
                TryDeleteFile(pendingPath);
                TryDeleteFile(pendingPath + "-wal");
                TryDeleteFile(pendingPath + "-shm");
                TryDeleteFile(pendingPath + "-journal");

                Toast.MakeText(act, Tr(K_TOAST_RESET_DONE), ToastLength.Long)?.Show();
                act.FinishAndRemoveTask();
                AndroidProcess.KillProcess(AndroidProcess.MyPid());
            }
            catch (Exception ex)
            {
                Toast.MakeText(act, Tr(K_TOAST_RESET_ERR) + ex.GetBaseException().Message, ToastLength.Long)?.Show();
            }
        }
    }
}
