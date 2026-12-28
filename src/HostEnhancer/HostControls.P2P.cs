using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Threading;
using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Util;
using Android.Views;
using Android.Widget;
using IoPath = System.IO.Path;

namespace PgrPhoneHost
{
    public static partial class HostControls
    {
#if !NO_CDN_CARD
        private static readonly object _p2pLock = new object();
        private static Java.Lang.Process? _p2pProc;
        private static string _p2pLastError = string.Empty;
        private static string _p2pLastNodeId = string.Empty;

        private static WeakReference<TextView>? _p2pHeadingRef;
        private static WeakReference<TextView>? _p2pInfoRef;
        private static WeakReference<Button>? _p2pToggleBtnRef;
        private static WeakReference<TextView>? _p2pHintRef;

        private static string GetP2PFlagPath()
        {
            return IoPath.Combine(Application.Context.FilesDir!.AbsolutePath, "p2p_enabled.flag");
        }

        private static string GetP2PDataDir()
        {
            return IoPath.Combine(Application.Context.FilesDir!.AbsolutePath, "p2p");
        }

        public static bool IsP2PEnabled()
        {
            try
            {
                return File.Exists(GetP2PFlagPath());
            }
            catch
            {
                return false;
            }
        }

        private static void SetP2PEnabled(bool enabled)
        {
            try
            {
                string path = GetP2PFlagPath();
                if (enabled)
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

        public static void InitP2POnServiceCreate()
        {
            bool enabled = IsP2PEnabled();
            try
            {
                System.Environment.SetEnvironmentVariable("ASCNET_P2P_ENABLED", enabled ? "1" : "0");
            }
            catch
            {
            }
            if (enabled)
            {
                StartP2PSidecar();
            }
        }

        private static bool IsJavaProcessAlive(Java.Lang.Process? proc)
        {
            if (proc == null) return false;
            try
            {
                if ((int)Build.VERSION.SdkInt >= 26)
                {
                    return proc.IsAlive;
                }
                proc.ExitValue();
                return false;
            }
            catch (Java.Lang.IllegalThreadStateException)
            {
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void StartP2PSidecar()
        {
            lock (_p2pLock)
            {
                if (IsJavaProcessAlive(_p2pProc))
                {
                    return;
                }
                _p2pProc = null;
                _p2pLastError = string.Empty;

                try
                {
                    string? nativeDir = Application.Context.ApplicationInfo?.NativeLibraryDir;
                    if (string.IsNullOrEmpty(nativeDir))
                    {
                        _p2pLastError = "NativeLibraryDir unavailable";
                        Log.Error("PgrP2P", _p2pLastError);
                        return;
                    }
                    string binPath = IoPath.Combine(nativeDir, "libascnet_p2p.so");
                    if (!File.Exists(binPath))
                    {
                        _p2pLastError = "libascnet_p2p.so missing";
                        Log.Error("PgrP2P", _p2pLastError + ": " + binPath);
                        return;
                    }

                    string dataDir = GetP2PDataDir();
                    Directory.CreateDirectory(dataDir);

                    string[] cmd = new string[5];
                    cmd[0] = binPath;
                    cmd[1] = "--port";
                    cmd[2] = "2336";
                    cmd[3] = "--data-dir";
                    cmd[4] = dataDir;

                    Java.Lang.ProcessBuilder pb = new Java.Lang.ProcessBuilder(cmd);
                    pb.RedirectErrorStream(true);
                    pb.Directory(new Java.IO.File(dataDir));
                    Java.Lang.Process proc = pb.Start()!;
                    _p2pProc = proc;
                    Log.Info("PgrP2P", "Started libascnet_p2p.so (--port 2336 --data-dir " + dataDir + ")");

                    Thread logThread = new Thread(new ThreadStart(DrainP2POutputWorker));
                    logThread.IsBackground = true;
                    logThread.Start();
                }
                catch (Exception ex)
                {
                    _p2pLastError = ex.Message;
                    Log.Error("PgrP2P", "Failed to start P2P sidecar: " + ex.ToString());
                }
            }
        }

        private static void DrainP2POutputWorker()
        {
            Java.Lang.Process? proc;
            lock (_p2pLock)
            {
                proc = _p2pProc;
            }
            if (proc == null) return;

            try
            {
                using (Stream? stream = proc.InputStream)
                {
                    if (stream == null) return;
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        string? line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            Log.Info("PgrP2P", line);
                            int nidIdx = line.IndexOf("node_id=", StringComparison.Ordinal);
                            if (nidIdx >= 0)
                            {
                                string sub = line.Substring(nidIdx + 8);
                                int endIdx = -1;
                                for (int ci = 0; ci < sub.Length; ci++)
                                {
                                    char ch = sub[ci];
                                    if (ch == ')' || ch == ' ' || ch == '\t' || ch == ',')
                                    {
                                        endIdx = ci;
                                        break;
                                    }
                                }
                                if (endIdx > 0) sub = sub.Substring(0, endIdx);
                                if (sub.Length >= 8)
                                {
                                    _p2pLastNodeId = sub;
                                }
                            }
                            if (line.Contains("network ready", StringComparison.OrdinalIgnoreCase)
                                || line.Contains("bridge listening on", StringComparison.OrdinalIgnoreCase))
                            {
                                _p2pLastError = string.Empty;
                            }
                            else if ((line.Contains("ERROR", StringComparison.Ordinal) || line.Contains("panicked", StringComparison.OrdinalIgnoreCase))
                                && !line.Contains("ndk-context", StringComparison.OrdinalIgnoreCase)
                                && !line.Contains("android context was not initialized", StringComparison.OrdinalIgnoreCase))
                            {
                                _p2pLastError = line;
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                lock (_p2pLock)
                {
                    if (ReferenceEquals(_p2pProc, proc))
                    {
                        _p2pProc = null;
                    }
                }
                Log.Info("PgrP2P", "libascnet_p2p.so output stream closed.");
            }
        }

        public static void StopP2PSidecar()
        {
            Java.Lang.Process? proc;
            lock (_p2pLock)
            {
                proc = _p2pProc;
                _p2pProc = null;
            }
            if (proc == null) return;

            try
            {
                proc.Destroy();
                if ((int)Build.VERSION.SdkInt >= 26)
                {
                    if (IsJavaProcessAlive(proc))
                    {
                        Thread.Sleep(250);
                        if (IsJavaProcessAlive(proc))
                        {
                            proc.DestroyForcibly();
                        }
                    }
                }
                Log.Info("PgrP2P", "Stopped libascnet_p2p.so.");
            }
            catch (Exception ex)
            {
                Log.Warn("PgrP2P", "Error stopping P2P sidecar: " + ex.Message);
            }
        }

        private static Type? FindP2PBridgeType()
        {
            if (!_otaActive)
            {
                return null;
            }
            try
            {
                return Type.GetType("AscNet.GameServer.P2P.P2PBridge, AscNet.GameServer");
            }
            catch
            {
                return null;
            }
        }

        private static bool IsP2PBridgeConnected()
        {
            try
            {
                Type? t = FindP2PBridgeType();
                PropertyInfo? p = t?.GetProperty("IsConnected", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                object? val = p?.GetValue(null);
                return val is bool b && b;
            }
            catch
            {
                return false;
            }
        }

        private static string GetP2PNodeId()
        {
            try
            {
                Type? t = FindP2PBridgeType();
                PropertyInfo? p = t?.GetProperty("NodeId", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                string? val = p?.GetValue(null) as string;
                if (!string.IsNullOrEmpty(val)) return val;
            }
            catch
            {
            }
            return _p2pLastNodeId;
        }

        private static uint GetP2PSyntheticUid()
        {
            try
            {
                Type? t = FindP2PBridgeType();
                PropertyInfo? p = t?.GetProperty("SyntheticUid", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                object? val = p?.GetValue(null);
                if (val is uint u) return u;
            }
            catch
            {
            }
            return 0u;
        }

        private static int GetP2PPeerCount()
        {
            try
            {
                Type? t = FindP2PBridgeType();
                FieldInfo? f = t?.GetField("PeersByUid", BindingFlags.Static | BindingFlags.NonPublic);
                object? val = f?.GetValue(null);
                if (val is ICollection col)
                {
                    return col.Count;
                }
            }
            catch
            {
            }
            return 0;
        }

        private static void InvokeP2PBridgeStart()
        {
            try
            {
                Type? t = FindP2PBridgeType();
                MethodInfo? m = t?.GetMethod("StartIfEnabled", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                m?.Invoke(null, null);
            }
            catch (Exception ex)
            {
                Log.Warn("PgrP2P", "StartIfEnabled error: " + ex.Message);
            }
        }

        private static void InvokeP2PBridgeStop()
        {
            try
            {
                Type? t = FindP2PBridgeType();
                MethodInfo? m = t?.GetMethod("Stop", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                m?.Invoke(null, null);
            }
            catch (Exception ex)
            {
                Log.Warn("PgrP2P", "Stop error: " + ex.Message);
            }
        }

        private static string GetP2PShortStatus()
        {
            if (!IsP2PEnabled())
            {
                return Tr(K_P2P_SHORT_OFF);
            }
            if (IsP2PBridgeConnected())
            {
                return Tr(K_P2P_SHORT_CONN) + " (" + GetP2PPeerCount().ToString() + ")";
            }
            return Tr(K_P2P_SHORT_WAIT);
        }

        private static void OnToggleP2PClick(object? sender, EventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            bool next = !IsP2PEnabled();
            SetP2PEnabled(next);
            try
            {
                System.Environment.SetEnvironmentVariable("ASCNET_P2P_ENABLED", next ? "1" : "0");
            }
            catch
            {
            }

            if (next)
            {
                StartP2PSidecar();
                if (GetServiceInstance() != null && !_serviceStoppedByUser && IsServiceReady())
                {
                    InvokeP2PBridgeStart();
                }
                Toast.MakeText(act, Tr(K_P2P_TOAST_ON), ToastLength.Short)?.Show();
                ScheduleStatusBurst(true);
            }
            else
            {
                InvokeP2PBridgeStop();
                StopP2PSidecar();
                Toast.MakeText(act, Tr(K_P2P_TOAST_OFF), ToastLength.Short)?.Show();
            }
            RefreshAllControls();
        }

        private static LinearLayout AttachP2PCard(Activity activity, LinearLayout rootLayout, LinearLayout anchorCard)
        {
            LinearLayout card = new LinearLayout(activity);
            card.Orientation = Orientation.Vertical;
            card.SetPadding(Dp(activity, 16), Dp(activity, 14), Dp(activity, 16), Dp(activity, 16));
            GradientDrawable bg = new GradientDrawable();
            bg.SetColor(Color.ParseColor("#171A21"));
            bg.SetCornerRadius(Dp(activity, 14));
            bg.SetStroke(Dp(activity, 1), Color.ParseColor("#252A34"));
            card.Background = bg;

            TextView heading = new TextView(activity);
            heading.Text = Tr(K_P2P_HEADING);
            heading.TextSize = 12f;
            heading.SetTextColor(Color.ParseColor("#D83E3E"));
            heading.SetTypeface(null, TypefaceStyle.Bold);
            LinearLayout.LayoutParams hLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            hLp.BottomMargin = Dp(activity, 8);
            card.AddView(heading, hLp);
            _p2pHeadingRef = new WeakReference<TextView>(heading);

            TextView info = new TextView(activity);
            info.TextSize = 12f;
            info.SetLineSpacing(Dp(activity, 3), 1f);
            card.AddView(info);
            _p2pInfoRef = new WeakReference<TextView>(info);

            Button toggleBtn = MakeButton(activity, Tr(K_P2P_BTN_ON), "#20242E", "#252A34", "#ECECF0");
            toggleBtn.Click += new EventHandler(OnToggleP2PClick);
            LinearLayout.LayoutParams btnLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            btnLp.TopMargin = Dp(activity, 10);
            card.AddView(toggleBtn, btnLp);
            _p2pToggleBtnRef = new WeakReference<Button>(toggleBtn);

            TextView hint = new TextView(activity);
            hint.Text = Tr(K_P2P_HINT);
            hint.TextSize = 11f;
            hint.SetTextColor(Color.ParseColor("#8A8F9C"));
            LinearLayout.LayoutParams hintLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            hintLp.TopMargin = Dp(activity, 8);
            card.AddView(hint, hintLp);
            _p2pHintRef = new WeakReference<TextView>(hint);

            LinearLayout.LayoutParams cardLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            cardLp.TopMargin = Dp(activity, 14);
            int idx = rootLayout.IndexOfChild(anchorCard);
            if (idx >= 0)
            {
                rootLayout.AddView(card, idx + 1, cardLp);
            }
            else
            {
                rootLayout.AddView(card, cardLp);
            }
            return card;
        }

        private static void RefreshP2PUi(Activity act)
        {
            SetTvText(_p2pHeadingRef, Tr(K_P2P_HEADING));
            SetTvText(_p2pHintRef, Tr(K_P2P_HINT));

            bool enabled = IsP2PEnabled();
            bool connected = enabled && IsP2PBridgeConnected();
            TextView? info = null;
            if (_p2pInfoRef != null) _p2pInfoRef.TryGetTarget(out info);
            if (info != null)
            {
                if (!enabled)
                {
                    info.Text = Tr(K_P2P_INFO_OFF);
                    info.SetTextColor(Color.ParseColor("#ECECF0"));
                }
                else if (connected)
                {
                    string nid = GetP2PNodeId();
                    if (nid.Length > 12) nid = nid.Substring(0, 12);
                    uint uid = GetP2PSyntheticUid();
                    int peers = GetP2PPeerCount();
                    info.Text = Tr(K_P2P_INFO_CONN) + peers.ToString() +
                                "\nNode ID: " + (string.IsNullOrEmpty(nid) ? "----------" : nid) +
                                (uid > 0u ? ("  ·  UID: " + uid.ToString()) : string.Empty);
                    info.SetTextColor(Color.ParseColor("#4ED68C"));
                }
                else
                {
                    string text = Tr(K_P2P_INFO_WAIT);
                    if (!string.IsNullOrEmpty(_p2pLastError))
                    {
                        text += "\n" + _p2pLastError;
                    }
                    info.Text = text;
                    info.SetTextColor(Color.ParseColor("#E8B23A"));
                }
            }

            Button? btn = null;
            if (_p2pToggleBtnRef != null) _p2pToggleBtnRef.TryGetTarget(out btn);
            if (btn != null)
            {
                if (enabled)
                {
                    StyleButton(act, btn, Tr(K_P2P_BTN_OFF), "#20242E", "#4ED68C", "#4ED68C");
                }
                else
                {
                    StyleButton(act, btn, Tr(K_P2P_BTN_ON), "#20242E", "#252A34", "#ECECF0");
                }
            }
        }
#endif
    }
}
