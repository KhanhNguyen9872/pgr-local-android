using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Provider;
using Android.Util;
using Android.Views;
using Android.Widget;
using IoPath = System.IO.Path;
using AndroidUri = Android.Net.Uri;
using AndroidProcess = Android.OS.Process;

namespace PgrPhoneHost
{
    public static partial class HostControls
    {
        private const string UpdateCallbackAction = "com.moan.moxiaohero.localhost.v49.SELF_UPDATE_STATUS";
#if NO_CDN_CARD
        private const string ApkShaUrl = "https://github.com/KhanhNguyen9872/pgr-local-android/releases/download/v4.9.1/PGR_Local_Server_4.9.1_Global.apk.sha256";
        private const string ApkDownloadUrl = "https://github.com/KhanhNguyen9872/pgr-local-android/releases/download/v4.9.1/PGR_Local_Server_4.9.1_Global.apk";
#else
        private const string ApkShaUrl = "https://github.com/KhanhNguyen9872/pgr-local-android/releases/download/v7.0.0/PGR_Local_Server_7.0.0_Global.apk.sha256";
        private const string ApkDownloadUrl = "https://github.com/KhanhNguyen9872/pgr-local-android/releases/download/v7.0.0/PGR_Local_Server_7.0.0_Global.apk";
        private const string ServerPackShaUrl = "https://github.com/KhanhNguyen9872/pgr-local-android/releases/download/v7.0.0/server-pack-7.0.0.zip.sha256";
        private const string ServerPackZipUrl = "https://github.com/KhanhNguyen9872/pgr-local-android/releases/download/v7.0.0/server-pack-7.0.0.zip";
#endif

        // Updater UI references
        private static WeakReference<TextView>? _updHeadingRef;
        private static WeakReference<TextView>? _updInfoRef;
        private static WeakReference<TextView>? _updStatusRef;
        private static WeakReference<Button>? _updCheckBtnRef;
        private static WeakReference<Button>? _updApkBtnRef;
        private static WeakReference<TextView>? _updHintRef;
#if !NO_CDN_CARD
        private static WeakReference<Button>? _updSrvBtnRef;
#endif

        // Updater state (no volatile keyword to avoid modreq(IsVolatile) in woven assembly)
        private static int _updBusy; // 0 = idle, 1 = checking/downloading
        private static int _updState; // 0=idle,1=checking,2=up2date,3=avail,4=downloading,5=verifying,6=extracting,7=installing,8=offline,9=shamismatch,10=err,11=rollback
        private static int _updProgress;
        private static string _updDetail = string.Empty;
        private static string _localApkSha = string.Empty;
        private static string _remoteApkSha = string.Empty;
        private static bool _apkUpdateAvailable;
        private static bool _autoCheckScheduled;
        private static Java.Lang.Runnable? _updUiRunnable;
        private static Java.Lang.Runnable? _updAutoCheckRunnable;

#if !NO_CDN_CARD
        private static bool _otaPreloaded;
        private static bool _otaActive;
        private static bool _otaBootMarked;
        private static bool _otaRolledBack;
        private static bool _bridgeStarted;
        private static WeakReference<Service>? _pendingBridgeServiceRef;
        private static string _localServerSha = string.Empty;
        private static string _remoteServerSha = string.Empty;
        private static bool _serverUpdateAvailable;
#endif

        private static string ShortHash(string? sha)
        {
            if (string.IsNullOrEmpty(sha) || sha.Length < 10) return "----------";
            return sha.Substring(0, 10);
        }

        private static string GetOtaDllsDir()
        {
            return IoPath.Combine(Application.Context.FilesDir!.AbsolutePath, "ota_dlls");
        }

        private static string GetOtaStagingDir()
        {
            return IoPath.Combine(Application.Context.FilesDir!.AbsolutePath, "ota_dlls_staging");
        }

        private static string GetOtaServerShaPath()
        {
            return IoPath.Combine(Application.Context.FilesDir!.AbsolutePath, "ota_server_sha256.txt");
        }

        private static string GetOtaApkStampPath()
        {
            return IoPath.Combine(Application.Context.FilesDir!.AbsolutePath, "ota_apk_stamp.txt");
        }

        private static string GetOtaBootPendingPath()
        {
            return IoPath.Combine(Application.Context.FilesDir!.AbsolutePath, "ota_boot_pending.flag");
        }

        private static string GetApkStamp()
        {
            try
            {
                string? src = Application.Context.ApplicationInfo?.SourceDir;
                if (string.IsNullOrEmpty(src) || !File.Exists(src)) return string.Empty;
                FileInfo fi = new FileInfo(src);
                return fi.LastWriteTimeUtc.Ticks.ToString() + ":" + fi.Length.ToString();
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void TryDeleteDir(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch
            {
            }
        }

#if !NO_CDN_CARD
        private static string GetOtaDllName(int idx)
        {
            if (idx == 0) return "AscNet.Logging.dll";
            if (idx == 1) return "AscNet.Common.dll";
            if (idx == 2) return "AscNet.GameServer.dll";
            if (idx == 3) return "AscNet.SDKServer.dll";
            return "AscNet.dll";
        }

        private static void ClearOtaState()
        {
            TryDeleteDir(GetOtaDllsDir());
            TryDeleteDir(GetOtaStagingDir());
            TryDeleteFile(GetOtaServerShaPath());
            TryDeleteFile(GetOtaBootPendingPath());
            _otaActive = false;
        }

        public static bool IsServerCoreInstalled()
        {
            try
            {
                string dllsDir = GetOtaDllsDir();
                if (!Directory.Exists(dllsDir))
                {
                    return false;
                }
                for (int i = 0; i < 5; i++)
                {
                    if (!File.Exists(IoPath.Combine(dllsDir, GetOtaDllName(i))))
                    {
                        return false;
                    }
                }
                string vcPath = IoPath.Combine(Application.Context.FilesDir!.AbsolutePath, "server49", "Configs", "version_config.json");
                return File.Exists(vcPath);
            }
            catch
            {
                return false;
            }
        }

        private static void InvokeBridgeStart(object host)
        {
            try
            {
                Type? brType = Type.GetType("PgrRuntime.Bridge, PgrRuntime");
                MethodInfo? mStart = brType?.GetMethod("Start", BindingFlags.Static | BindingFlags.Public);
                if (mStart != null)
                {
                    object[] args = new object[1];
                    args[0] = host;
                    mStart.Invoke(null, args);
                    _bridgeStarted = true;
                }
            }
            catch (Exception ex)
            {
                Log.Error("PgrOta", "Bridge.Start invoke failed: " + ex.ToString());
            }
        }

        public static void StartBridgeOrFetchCore(object host)
        {
            if (host is Service svc)
            {
                _pendingBridgeServiceRef = new WeakReference<Service>(svc);
            }
            if (IsServerCoreInstalled())
            {
                PreloadOtaAssemblies();
                if (_otaActive)
                {
                    InitP2POnServiceCreate();
                    InvokeBridgeStart(host);
                    return;
                }
            }
            Log.Info("PgrOta", "Server Core not installed (thin host APK); starting automatic download.");
            _serverUpdateAvailable = true;
            _updState = 12;
            PostUpdaterUiRefresh();
            StartServerPackWorkerInternal();
        }

        public static void StopGameServerIfLoaded()
        {
            if (!_otaActive)
            {
                return;
            }
            try
            {
                Type? srvType = Type.GetType("AscNet.GameServer.Server, AscNet.GameServer");
                object? inst = srvType?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
                inst?.GetType().GetMethod("Stop", BindingFlags.Instance | BindingFlags.Public)?.Invoke(inst, null);
            }
            catch
            {
            }
        }

        public static void PreloadOtaAssemblies()
        {
            if (_otaPreloaded)
            {
                return;
            }
            try
            {
                string dllsDir = GetOtaDllsDir();
                if (!Directory.Exists(dllsDir))
                {
                    return;
                }

                for (int i = 0; i < 5; i++)
                {
                    string p = IoPath.Combine(dllsDir, GetOtaDllName(i));
                    if (!File.Exists(p))
                    {
                        Log.Warn("PgrOta", "Missing OTA DLL: " + p + "; clearing OTA for re-download.");
                        ClearOtaState();
                        return;
                    }
                }

                string pendingPath = GetOtaBootPendingPath();
                if (File.Exists(pendingPath))
                {
                    Log.Warn("PgrOta", "Previous Server Core boot did not finish cleanly; clearing OTA for clean re-download.");
                    ClearOtaState();
                    _otaRolledBack = true;
                    _updState = 11;
                    return;
                }

                File.WriteAllText(pendingPath, DateTime.UtcNow.Ticks.ToString());

                System.Runtime.Loader.AssemblyLoadContext alc = System.Runtime.Loader.AssemblyLoadContext.Default;
                for (int i = 0; i < 5; i++)
                {
                    string p = IoPath.Combine(dllsDir, GetOtaDllName(i));
                    Assembly asm = alc.LoadFromAssemblyPath(p);
                    Log.Info("PgrOta", "Preloaded " + GetOtaDllName(i) + " loc=" + asm.Location + " mvid=" + asm.ManifestModule.ModuleVersionId.ToString());
                }
                _otaActive = true;
                _otaPreloaded = true;
            }
            catch (Exception ex)
            {
                Log.Error("PgrOta", "OTA preload failed, clearing for re-download: " + ex.ToString());
                ClearOtaState();
                _otaRolledBack = true;
                _updState = 11;
            }
        }

        private static void MarkOtaBootSucceeded()
        {
            if (_otaBootMarked)
            {
                return;
            }
            _otaBootMarked = true;
            try
            {
                string pendingPath = GetOtaBootPendingPath();
                if (File.Exists(pendingPath))
                {
                    File.Delete(pendingPath);
                }
                Type? srvType = Type.GetType("AscNet.GameServer.Server, AscNet.GameServer");
                if (srvType != null)
                {
                    Assembly asm = srvType.Assembly;
                    Log.Info("PgrOta", "Active GameServer: loc=" + asm.Location + " mvid=" + asm.ManifestModule.ModuleVersionId.ToString() + " ota=" + (_otaActive ? "1" : "0"));
                }
                else
                {
                    Log.Warn("PgrOta", "Active GameServer type unresolved.");
                }
            }
            catch (Exception ex)
            {
                Log.Warn("PgrOta", "MarkOtaBootSucceeded error: " + ex.Message);
            }
        }

        private static string ReadLocalServerSha()
        {
            if (!IsServerCoreInstalled())
            {
                _localServerSha = string.Empty;
                return string.Empty;
            }
            if (!string.IsNullOrEmpty(_localServerSha))
            {
                return _localServerSha;
            }
            try
            {
                string otaShaPath = GetOtaServerShaPath();
                if (File.Exists(otaShaPath))
                {
                    string? parsed = ParseSha256Text(File.ReadAllText(otaShaPath));
                    if (!string.IsNullOrEmpty(parsed))
                    {
                        _localServerSha = parsed;
                        return parsed;
                    }
                }
            }
            catch
            {
            }
            return string.Empty;
        }
#endif

        private static string? ParseSha256Text(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim();
            int start = 0;
            while (start < s.Length)
            {
                char c = s[start];
                if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))
                {
                    int end = start;
                    while (end < s.Length)
                    {
                        char d = s[end];
                        if ((d >= '0' && d <= '9') || (d >= 'a' && d <= 'f') || (d >= 'A' && d <= 'F'))
                        {
                            end++;
                        }
                        else
                        {
                            break;
                        }
                    }
                    if (end - start == 64)
                    {
                        return s.Substring(start, 64).ToLowerInvariant();
                    }
                    start = end;
                }
                else
                {
                    start++;
                }
            }
            return null;
        }

        private static string BytesToHexLower(byte[] bytes)
        {
            char[] hex = new char[bytes.Length * 2];
            const string digits = "0123456789abcdef";
            for (int i = 0; i < bytes.Length; i++)
            {
                int v = bytes[i] & 0xFF;
                hex[i * 2] = digits[v >> 4];
                hex[i * 2 + 1] = digits[v & 0x0F];
            }
            return new string(hex);
        }

        private static string ComputeFileSha256(string path)
        {
            Java.Security.MessageDigest md = Java.Security.MessageDigest.GetInstance("SHA-256")!;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] buf = new byte[262144];
                int n;
                while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                {
                    md.Update(buf, 0, n);
                }
            }
            byte[] digest = md.Digest()!;
            return BytesToHexLower(digest);
        }

        private static string GetLocalApkSha()
        {
            if (!string.IsNullOrEmpty(_localApkSha))
            {
                return _localApkSha;
            }
            string? src = Application.Context.ApplicationInfo?.SourceDir;
            if (string.IsNullOrEmpty(src) || !File.Exists(src))
            {
                return string.Empty;
            }
            string sha = ComputeFileSha256(src);
            _localApkSha = sha;
            return sha;
        }

        private static Java.Net.HttpURLConnection OpenHttpWithRedirects(string url, int connectTimeoutMs, int readTimeoutMs)
        {
            string current = url;
            for (int hop = 0; hop < 6; hop++)
            {
                Java.Net.URL jurl = new Java.Net.URL(current);
                Java.Net.HttpURLConnection conn = (Java.Net.HttpURLConnection)jurl.OpenConnection()!;
                conn.InstanceFollowRedirects = false;
                conn.ConnectTimeout = connectTimeoutMs;
                conn.ReadTimeout = readTimeoutMs;
                conn.RequestMethod = "GET";
                conn.SetRequestProperty("User-Agent", "PgrLocalServer-Updater/1.0");
                conn.Connect();
                int code = (int)conn.ResponseCode;
                if (code == 301 || code == 302 || code == 303 || code == 307 || code == 308)
                {
                    string? loc = conn.GetHeaderField("Location");
                    conn.Disconnect();
                    if (string.IsNullOrEmpty(loc))
                    {
                        throw new IOException("Redirect without Location header");
                    }
                    if (!loc.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !loc.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        Java.Net.URL nextUrl = new Java.Net.URL(jurl, loc);
                        current = nextUrl.ToString()!;
                    }
                    else
                    {
                        current = loc;
                    }
                    continue;
                }
                if (code < 200 || code >= 300)
                {
                    conn.Disconnect();
                    throw new IOException("HTTP " + code.ToString());
                }
                return conn;
            }
            throw new IOException("Too many redirects");
        }

        private static string FetchUrlString(string url)
        {
            Java.Net.HttpURLConnection conn = OpenHttpWithRedirects(url, 8000, 12000);
            try
            {
                using (Stream? stream = conn.InputStream)
                {
                    if (stream == null) throw new IOException("Empty response stream");
                    using (MemoryStream ms = new MemoryStream())
                    {
                        byte[] buf = new byte[4096];
                        int n;
                        int total = 0;
                        while ((n = stream.Read(buf, 0, buf.Length)) > 0)
                        {
                            total += n;
                            if (total > 65536) throw new IOException("SHA file too large");
                            ms.Write(buf, 0, n);
                        }
                        return Encoding.UTF8.GetString(ms.ToArray());
                    }
                }
            }
            finally
            {
                conn.Disconnect();
            }
        }

        private static void DownloadUrlToFile(string url, string destPath)
        {
            string? dir = IoPath.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            Java.Net.HttpURLConnection conn = OpenHttpWithRedirects(url, 15000, 60000);
            try
            {
                long totalLen = conn.ContentLengthLong;
                long downloaded = 0;
                int lastPct = -1;
                using (Stream? input = conn.InputStream)
                {
                    if (input == null) throw new IOException("Empty download stream");
                    using (FileStream fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] buf = new byte[65536];
                        int n;
                        while ((n = input.Read(buf, 0, buf.Length)) > 0)
                        {
                            fs.Write(buf, 0, n);
                            downloaded += n;
                            if (totalLen > 0)
                            {
                                int pct = (int)((downloaded * 100L) / totalLen);
                                if (pct > 100) pct = 100;
                                if (pct != lastPct)
                                {
                                    lastPct = pct;
                                    _updProgress = pct;
                                    PostUpdaterUiRefresh();
                                }
                            }
                            else if (lastPct != 0)
                            {
                                lastPct = 0;
                                _updProgress = -1;
                                PostUpdaterUiRefresh();
                            }
                        }
                        fs.Flush();
                    }
                }
            }
            finally
            {
                conn.Disconnect();
            }
        }

        private static void EnsureUpdaterRunnables()
        {
            EnsureHandler();
            if (_updUiRunnable == null)
            {
                _updUiRunnable = new Java.Lang.Runnable(new Action(OnUpdaterUiRunnable));
            }
            if (_updAutoCheckRunnable == null)
            {
                _updAutoCheckRunnable = new Java.Lang.Runnable(new Action(OnAutoUpdateCheckTick));
            }
        }

        private static void PostUpdaterUiRefresh()
        {
            try
            {
                EnsureUpdaterRunnables();
                if (_uiHandler != null && _updUiRunnable != null)
                {
                    _uiHandler.Post(_updUiRunnable);
                }
            }
            catch
            {
            }
        }

        private static void OnUpdaterUiRunnable()
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act != null)
            {
                RefreshUpdaterUi(act);
            }
        }

        private static void OnAutoUpdateCheckTick()
        {
            StartUpdateCheck(true);
        }

        private static void ScheduleAutoUpdateCheck()
        {
            if (_autoCheckScheduled)
            {
                return;
            }
            _autoCheckScheduled = true;
            try
            {
                EnsureUpdaterRunnables();
                if (_uiHandler != null && _updAutoCheckRunnable != null)
                {
                    _uiHandler.PostDelayed(_updAutoCheckRunnable, 2500L);
                }
            }
            catch
            {
            }
        }

        private static void StartUpdateCheck(bool silent)
        {
            if (Interlocked.CompareExchange(ref _updBusy, 1, 0) != 0)
            {
                return;
            }
            if (!silent)
            {
                _updState = 1;
                _updDetail = string.Empty;
                PostUpdaterUiRefresh();
            }
            Thread t = new Thread(new ThreadStart(UpdateCheckWorker));
            t.IsBackground = true;
            t.Start();
        }

        private static void UpdateCheckWorker()
        {
            try
            {
                string localApk = GetLocalApkSha();
                string? remoteApk = ParseSha256Text(FetchUrlString(ApkShaUrl));
                if (string.IsNullOrEmpty(remoteApk))
                {
                    throw new IOException("Invalid APK SHA-256 response");
                }
                _remoteApkSha = remoteApk;
                _apkUpdateAvailable = !string.IsNullOrEmpty(localApk) && !string.Equals(localApk, remoteApk, StringComparison.OrdinalIgnoreCase);

#if !NO_CDN_CARD
                bool coreInstalled = IsServerCoreInstalled();
                string localSrv = ReadLocalServerSha();
                try
                {
                    string? remoteSrv = ParseSha256Text(FetchUrlString(ServerPackShaUrl));
                    if (!string.IsNullOrEmpty(remoteSrv))
                    {
                        _remoteServerSha = remoteSrv;
                        _serverUpdateAvailable = !coreInstalled || string.IsNullOrEmpty(localSrv) || !string.Equals(localSrv, remoteSrv, StringComparison.OrdinalIgnoreCase);
                    }
                    else
                    {
                        _serverUpdateAvailable = !coreInstalled;
                    }
                }
                catch
                {
                    _serverUpdateAvailable = !coreInstalled;
                }
                if (_apkUpdateAvailable || _serverUpdateAvailable)
                {
                    _updState = !coreInstalled ? 12 : 3;
                }
                else
                {
                    _updState = _otaRolledBack ? 11 : 2;
                }
#else
                _updState = _apkUpdateAvailable ? 3 : 2;
#endif
                _updDetail = string.Empty;
            }
            catch (Exception ex)
            {
                Log.Warn("PgrOta", "Update check failed: " + ex.Message);
                _updState = 8;
                _updDetail = string.Empty;
            }
            finally
            {
                Interlocked.Exchange(ref _updBusy, 0);
                PostUpdaterUiRefresh();
            }
        }

        private static void OnCheckUpdatesClick(object? sender, EventArgs e)
        {
            StartUpdateCheck(false);
        }

#if !NO_CDN_CARD
        private static void StartServerPackWorkerInternal()
        {
            if (Interlocked.CompareExchange(ref _updBusy, 1, 0) != 0)
            {
                return;
            }
            _updState = 4;
            _updProgress = 0;
            _updDetail = string.Empty;
            PostUpdaterUiRefresh();

            Thread t = new Thread(new ThreadStart(ServerPackUpdateWorker));
            t.IsBackground = true;
            t.Start();
        }

        private static void OnUpdateServerCoreClick(object? sender, EventArgs e)
        {
            StartServerPackWorkerInternal();
        }

        private static string? SanitizeZipEntryPath(string rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return null;
            string s = rawName.Replace('\\', '/');
            if (s.StartsWith("/", StringComparison.Ordinal)) return null;
            string[] parts = s.Split('/');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == "..") return null;
            }
            return s;
        }

        private static void ExtractServerPackZip(string zipPath, string stagingDir, string serverDir)
        {
            TryDeleteDir(stagingDir);
            Directory.CreateDirectory(stagingDir);
            string stagingFull = IoPath.GetFullPath(stagingDir);
            string serverFull = IoPath.GetFullPath(serverDir);

            using (FileStream zinFs = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (Java.Util.Zip.ZipInputStream zis = new Java.Util.Zip.ZipInputStream(zinFs))
            {
                byte[] buf = new byte[65536];
                Java.Util.Zip.ZipEntry? entry;
                while ((entry = zis.NextEntry) != null)
                {
                    if (entry.IsDirectory)
                    {
                        zis.CloseEntry();
                        continue;
                    }
                    string? clean = SanitizeZipEntryPath(entry.Name ?? string.Empty);
                    if (clean == null)
                    {
                        zis.CloseEntry();
                        continue;
                    }
                    string? targetPath = null;
                    if (clean.StartsWith("dlls/", StringComparison.Ordinal))
                    {
                        string rel = clean.Substring(5);
                        if (!rel.Contains("/") && rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                        {
                            string candidate = IoPath.GetFullPath(IoPath.Combine(stagingDir, rel));
                            if (candidate.StartsWith(stagingFull + IoPath.DirectorySeparatorChar, StringComparison.Ordinal))
                            {
                                targetPath = candidate;
                            }
                        }
                    }
                    else if (clean.StartsWith("resources/", StringComparison.Ordinal))
                    {
                        string rel = clean.Substring(10);
                        if (string.Equals(rel, "Configs/config.json", StringComparison.OrdinalIgnoreCase)
                            || rel.StartsWith("Configs/Offline/", StringComparison.OrdinalIgnoreCase)
                            || rel.StartsWith("存档/", StringComparison.Ordinal))
                        {
                            zis.CloseEntry();
                            continue;
                        }
                        string candidate = IoPath.GetFullPath(IoPath.Combine(serverDir, rel.Replace('/', IoPath.DirectorySeparatorChar)));
                        if (candidate.StartsWith(serverFull + IoPath.DirectorySeparatorChar, StringComparison.Ordinal))
                        {
                            targetPath = candidate;
                        }
                    }

                    if (targetPath != null)
                    {
                        string? parent = IoPath.GetDirectoryName(targetPath);
                        if (!string.IsNullOrEmpty(parent))
                        {
                            Directory.CreateDirectory(parent);
                        }
                        using (FileStream fs = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            int n;
                            while ((n = zis.Read(buf, 0, buf.Length)) > 0)
                            {
                                fs.Write(buf, 0, n);
                            }
                            fs.Flush();
                        }
                    }
                    zis.CloseEntry();
                }
            }
        }

        private static void ServerPackUpdateWorker()
        {
            string tmpZip = IoPath.Combine(Application.Context.CacheDir!.AbsolutePath, "ota", "server-pack.tmp.zip");
            string stagingDir = GetOtaStagingDir();
            string finalDir = GetOtaDllsDir();
            string serverDir = IoPath.Combine(Application.Context.FilesDir!.AbsolutePath, "server49");
            try
            {
                if (string.IsNullOrEmpty(_remoteServerSha))
                {
                    string? fetchedSha = ParseSha256Text(FetchUrlString(ServerPackShaUrl));
                    if (string.IsNullOrEmpty(fetchedSha))
                    {
                        throw new IOException("Invalid server-pack SHA-256 response");
                    }
                    _remoteServerSha = fetchedSha;
                }

                DownloadUrlToFile(ServerPackZipUrl, tmpZip);
                _updState = 5;
                PostUpdaterUiRefresh();

                string actualSha = ComputeFileSha256(tmpZip);
                if (!string.Equals(actualSha, _remoteServerSha, StringComparison.OrdinalIgnoreCase))
                {
                    TryDeleteFile(tmpZip);
                    _updState = 9;
                    PostUpdaterUiRefresh();
                    return;
                }

                _updState = 6;
                PostUpdaterUiRefresh();

                ExtractServerPackZip(tmpZip, stagingDir, serverDir);
                for (int i = 0; i < 5; i++)
                {
                    string checkDll = IoPath.Combine(stagingDir, GetOtaDllName(i));
                    if (!File.Exists(checkDll))
                    {
                        throw new InvalidDataException("Missing DLL in server-pack: " + GetOtaDllName(i));
                    }
                }

                TryDeleteDir(finalDir);
                Directory.Move(stagingDir, finalDir);
                File.WriteAllText(GetOtaServerShaPath(), actualSha + "\n");
                TryDeleteFile(GetOtaBootPendingPath());
                TryDeleteFile(tmpZip);
                _localServerSha = actualSha;
                _serverUpdateAvailable = false;
                _otaRolledBack = false;

                if (!_otaActive && !_bridgeStarted)
                {
                    Log.Info("PgrOta", "Initial Server Core installed (" + ShortHash(actualSha) + "); hot-starting without restart.");
                    PreloadOtaAssemblies();
                    if (_otaActive)
                    {
                        InitP2POnServiceCreate();
                        Service? svc = null;
                        if (_pendingBridgeServiceRef != null) _pendingBridgeServiceRef.TryGetTarget(out svc);
                        if (svc == null) svc = GetServiceInstance();
                        if (svc != null)
                        {
                            InvokeBridgeStart(svc);
                        }
                        _updState = 2;
                        _updDetail = string.Empty;
                        PostUpdaterUiRefresh();
                        ScheduleStatusBurst(true);
                        return;
                    }
                }

                EnsureUpdaterRunnables();
                if (_uiHandler != null)
                {
                    _uiHandler.Post(new Java.Lang.Runnable(new Action(FinishOtaRestartOnUi)));
                }
            }
            catch (Exception ex)
            {
                Log.Error("PgrOta", "Server pack update failed: " + ex.ToString());
                TryDeleteFile(tmpZip);
                TryDeleteDir(stagingDir);
                if (!IsServerCoreInstalled())
                {
                    _serverUpdateAvailable = true;
                    _updState = 12;
                }
                else
                {
                    _updState = 10;
                }
                _updDetail = ex.Message;
                PostUpdaterUiRefresh();
            }
            finally
            {
                Interlocked.Exchange(ref _updBusy, 0);
            }
        }

        private static void FinishOtaRestartOnUi()
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);

            _serviceStoppedByUser = true;
            _serviceStarting = false;
            InvokeP2PBridgeStop();
            StopP2PSidecar();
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
            if (act != null)
            {
                try
                {
                    Type? svcType = FindHostType("PgrPhoneHost.LocalServerService");
                    if (svcType != null) act.StopService(new Intent(act, svcType));
                }
                catch
                {
                }
            }
            try
            {
                Type? sqliteConn = Type.GetType("Microsoft.Data.Sqlite.SqliteConnection, Microsoft.Data.Sqlite");
                sqliteConn?.GetMethod("ClearAllPools", BindingFlags.Static | BindingFlags.Public)?.Invoke(null, null);
            }
            catch
            {
            }
            Toast.MakeText(Application.Context, Tr(K_UPD_OTA_APPLIED), ToastLength.Long)?.Show();
            if (act != null)
            {
                act.FinishAndRemoveTask();
            }
            AndroidProcess.KillProcess(AndroidProcess.MyPid());
        }
#endif

        private static void OnUpdateApkClick(object? sender, EventArgs e)
        {
            Activity? act = null;
            if (_activityRef != null) _activityRef.TryGetTarget(out act);
            if (act == null) return;

            if (string.IsNullOrEmpty(_remoteApkSha))
            {
                StartUpdateCheck(false);
                return;
            }

            if ((int)Build.VERSION.SdkInt >= 26)
            {
                bool allowed = false;
                try
                {
                    allowed = act.PackageManager!.CanRequestPackageInstalls();
                }
                catch
                {
                    allowed = true;
                }
                if (!allowed)
                {
                    Toast.MakeText(act, Tr(K_UPD_ALLOW_INSTALL), ToastLength.Long)?.Show();
                    try
                    {
                        Intent permIntent = new Intent(Settings.ActionManageUnknownAppSources, AndroidUri.Parse("package:" + act.PackageName));
                        permIntent.AddFlags(ActivityFlags.NewTask);
                        act.StartActivity(permIntent);
                    }
                    catch
                    {
                    }
                    return;
                }
            }

            if (Interlocked.CompareExchange(ref _updBusy, 1, 0) != 0)
            {
                return;
            }
            _updState = 4;
            _updProgress = 0;
            _updDetail = string.Empty;
            PostUpdaterUiRefresh();

            Thread t = new Thread(new ThreadStart(ApkDownloadWorker));
            t.IsBackground = true;
            t.Start();
        }

        private static void ApkDownloadWorker()
        {
            string updateDir = IoPath.Combine(Application.Context.CacheDir!.AbsolutePath, "update");
            string tmpApk = IoPath.Combine(updateDir, "update.apk");
            try
            {
                DownloadUrlToFile(ApkDownloadUrl, tmpApk);
                _updState = 5;
                PostUpdaterUiRefresh();

                string actualSha = ComputeFileSha256(tmpApk);
                if (!string.Equals(actualSha, _remoteApkSha, StringComparison.OrdinalIgnoreCase))
                {
                    TryDeleteFile(tmpApk);
                    _updState = 9;
                    PostUpdaterUiRefresh();
                    return;
                }

                _updState = 7;
                PostUpdaterUiRefresh();

                Context ctx = Application.Context;
                PackageInstaller pi = ctx.PackageManager!.PackageInstaller!;
                FileInfo fi = new FileInfo(tmpApk);
                PackageInstaller.SessionParams sp = new PackageInstaller.SessionParams(PackageInstallMode.FullInstall);
                sp.SetSize(fi.Length);
                int sessionId = pi.CreateSession(sp);
                PackageInstaller.Session session = pi.OpenSession(sessionId);
                try
                {
                    using (Stream outStream = session.OpenWrite("base.apk", 0, fi.Length))
                    {
                        using (FileStream fs = new FileStream(tmpApk, FileMode.Open, FileAccess.Read, FileShare.Read))
                        {
                            byte[] buf = new byte[262144];
                            int n;
                            while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                            {
                                outStream.Write(buf, 0, n);
                            }
                        }
                        session.Fsync(outStream);
                    }
                    Type? svcType = FindHostType("PgrPhoneHost.LocalServerService");
                    if (svcType == null)
                    {
                        throw new InvalidOperationException("LocalServerService type not found");
                    }
                    Intent cbIntent = new Intent(ctx, svcType);
                    cbIntent.SetAction(UpdateCallbackAction);
                    PendingIntentFlags piFlags = PendingIntentFlags.UpdateCurrent;
                    if ((int)Build.VERSION.SdkInt >= 31)
                    {
                        piFlags |= PendingIntentFlags.Mutable;
                    }
                    PendingIntent pending = PendingIntent.GetService(ctx, 2421, cbIntent, piFlags)!;
                    session.Commit(pending.IntentSender);
                }
                finally
                {
                    try { session.Dispose(); } catch { }
                }
            }
            catch (Exception ex)
            {
                Log.Error("PgrOta", "APK self-update failed: " + ex.ToString());
                TryDeleteDir(updateDir);
                _updState = 10;
                _updDetail = ex.Message;
                PostUpdaterUiRefresh();
            }
            finally
            {
                Interlocked.Exchange(ref _updBusy, 0);
            }
        }

        public static void HandleUpdateInstallCallback(Service svc, Intent? intent)
        {
            if (intent == null || intent.Action != UpdateCallbackAction)
            {
                return;
            }
            string updateDir = IoPath.Combine(Application.Context.CacheDir!.AbsolutePath, "update");
            int status = intent.GetIntExtra(PackageInstaller.ExtraStatus, -999);
            if (status == (int)PackageInstallStatus.PendingUserAction)
            {
                try
                {
#pragma warning disable CS0618
                    Intent? confirm = intent.GetParcelableExtra(Intent.ExtraIntent) as Intent;
#pragma warning restore CS0618
                    if (confirm != null)
                    {
                        confirm.AddFlags(ActivityFlags.NewTask);
                        svc.StartActivity(confirm);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("PgrOta", "Failed to launch installer confirm intent: " + ex.Message);
                    TryDeleteDir(updateDir);
                    _updState = 10;
                    _updDetail = ex.Message;
                    PostUpdaterUiRefresh();
                }
                return;
            }
            TryDeleteDir(updateDir);
            if (status == (int)PackageInstallStatus.Success)
            {
                _apkUpdateAvailable = false;
                _updState = 2;
                _updDetail = string.Empty;
            }
            else
            {
                string? msg = intent.GetStringExtra(PackageInstaller.ExtraStatusMessage);
                _updState = 10;
                _updDetail = string.IsNullOrEmpty(msg) ? ("status " + status.ToString()) : msg;
            }
            PostUpdaterUiRefresh();
        }

        private static void AttachUpdaterCard(Activity activity, LinearLayout rootLayout, LinearLayout eventsCard)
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
            heading.Text = Tr(K_UPD_HEADING);
            heading.TextSize = 12f;
            heading.SetTextColor(Color.ParseColor("#D83E3E"));
            heading.SetTypeface(null, TypefaceStyle.Bold);
            LinearLayout.LayoutParams hLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            hLp.BottomMargin = Dp(activity, 8);
            card.AddView(heading, hLp);
            _updHeadingRef = new WeakReference<TextView>(heading);

            TextView info = new TextView(activity);
            info.TextSize = 12f;
            info.SetTextColor(Color.ParseColor("#ECECF0"));
            info.SetLineSpacing(Dp(activity, 3), 1f);
            card.AddView(info);
            _updInfoRef = new WeakReference<TextView>(info);

            TextView st = new TextView(activity);
            st.TextSize = 12f;
            st.SetTextColor(Color.ParseColor("#8A8F9C"));
            LinearLayout.LayoutParams stLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            stLp.TopMargin = Dp(activity, 6);
            card.AddView(st, stLp);
            _updStatusRef = new WeakReference<TextView>(st);

            Button checkBtn = MakeButton(activity, Tr(K_UPD_BTN_CHECK), "#20242E", "#252A34", "#ECECF0");
            checkBtn.Click += new EventHandler(OnCheckUpdatesClick);
            LinearLayout.LayoutParams checkLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            checkLp.TopMargin = Dp(activity, 10);
            card.AddView(checkBtn, checkLp);
            _updCheckBtnRef = new WeakReference<Button>(checkBtn);

#if !NO_CDN_CARD
            Button srvBtn = MakeButton(activity, Tr(K_UPD_BTN_SRV), "#2D7A53", null, "#FFFFFF");
            srvBtn.Click += new EventHandler(OnUpdateServerCoreClick);
            srvBtn.Visibility = ViewStates.Gone;
            LinearLayout.LayoutParams srvLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            srvLp.TopMargin = Dp(activity, 8);
            card.AddView(srvBtn, srvLp);
            _updSrvBtnRef = new WeakReference<Button>(srvBtn);
#endif

            Button apkBtn = MakeButton(activity, Tr(K_UPD_BTN_APK), "#D83E3E", null, "#FFFFFF");
            apkBtn.Click += new EventHandler(OnUpdateApkClick);
            apkBtn.Visibility = ViewStates.Gone;
            LinearLayout.LayoutParams apkLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            apkLp.TopMargin = Dp(activity, 8);
            card.AddView(apkBtn, apkLp);
            _updApkBtnRef = new WeakReference<Button>(apkBtn);

            TextView hint = new TextView(activity);
#if NO_CDN_CARD
            hint.Text = Tr(K_UPD_HINT_49);
#else
            hint.Text = Tr(K_UPD_HINT_70);
#endif
            hint.TextSize = 11f;
            hint.SetTextColor(Color.ParseColor("#8A8F9C"));
            LinearLayout.LayoutParams hintLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            hintLp.TopMargin = Dp(activity, 8);
            card.AddView(hint, hintLp);
            _updHintRef = new WeakReference<TextView>(hint);

            LinearLayout.LayoutParams cardLp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            cardLp.TopMargin = Dp(activity, 14);
            int evIdx = rootLayout.IndexOfChild(eventsCard);
            if (evIdx >= 0)
            {
                rootLayout.AddView(card, evIdx + 1, cardLp);
            }
            else
            {
                rootLayout.AddView(card, cardLp);
            }

            // Pre-compute local APK hash asynchronously so first render stays instant
            if (string.IsNullOrEmpty(_localApkSha))
            {
                Thread ht = new Thread(new ThreadStart(WarmLocalHashesWorker));
                ht.IsBackground = true;
                ht.Start();
            }
        }

        private static void WarmLocalHashesWorker()
        {
            try
            {
                GetLocalApkSha();
#if !NO_CDN_CARD
                ReadLocalServerSha();
#endif
                PostUpdaterUiRefresh();
            }
            catch
            {
            }
        }

        private static void RefreshUpdaterUi(Activity act)
        {
            SetTvText(_updHeadingRef, Tr(K_UPD_HEADING));
            SetBtnText(_updCheckBtnRef, Tr(K_UPD_BTN_CHECK));
            SetBtnText(_updApkBtnRef, Tr(K_UPD_BTN_APK));
#if NO_CDN_CARD
            SetTvText(_updHintRef, Tr(K_UPD_HINT_49));
            string infoText = Tr(K_UPD_LBL_APK) + ": " + ShortHash(_localApkSha);
#else
            bool coreInstalled = IsServerCoreInstalled();
            SetBtnText(_updSrvBtnRef, coreInstalled ? Tr(K_UPD_BTN_SRV) : Tr(K_UPD_BTN_DL_SRV));
            SetTvText(_updHintRef, Tr(K_UPD_HINT_70));
            string srvInfo = coreInstalled
                ? (ShortHash(ReadLocalServerSha()) + " (" + Tr(K_UPD_SRC_INSTALLED) + ")")
                : Tr(K_PROC_NEED_CORE);
            string infoText = Tr(K_UPD_LBL_APK) + ": " + ShortHash(_localApkSha) + "\n" +
                              Tr(K_UPD_LBL_SRV) + ": " + srvInfo;
#endif
            SetTvText(_updInfoRef, infoText);

            TextView? st = null;
            if (_updStatusRef != null) _updStatusRef.TryGetTarget(out st);
            if (st != null)
            {
                string stText;
                string colorHex = "#8A8F9C";
                if (_updState == 1)
                {
                    stText = Tr(K_UPD_CHECKING);
                }
                else if (_updState == 2)
                {
                    stText = Tr(K_UPD_UP_TO_DATE);
                    colorHex = "#4ED68C";
                }
                else if (_updState == 3)
                {
#if !NO_CDN_CARD
                    if (_apkUpdateAvailable && _serverUpdateAvailable) stText = Tr(K_UPD_BOTH_AVAIL);
                    else if (_serverUpdateAvailable) stText = Tr(K_UPD_SRV_AVAIL);
                    else stText = Tr(K_UPD_APK_AVAIL);
#else
                    stText = Tr(K_UPD_APK_AVAIL);
#endif
                    colorHex = "#E8B23A";
                }
                else if (_updState == 4)
                {
                    stText = _updProgress >= 0 ? (Tr(K_UPD_DOWNLOADING) + _updProgress.ToString() + "%") : Tr(K_UPD_DOWNLOADING);
                    colorHex = "#E8B23A";
                }
                else if (_updState == 5)
                {
                    stText = Tr(K_UPD_VERIFYING);
                    colorHex = "#E8B23A";
                }
                else if (_updState == 6)
                {
                    stText = Tr(K_UPD_EXTRACTING);
                    colorHex = "#E8B23A";
                }
                else if (_updState == 7)
                {
                    stText = Tr(K_UPD_INSTALLING);
                    colorHex = "#4ED68C";
                }
                else if (_updState == 8)
                {
                    stText = Tr(K_UPD_OFFLINE);
                    colorHex = "#8A8F9C";
                }
                else if (_updState == 9)
                {
                    stText = Tr(K_UPD_SHA_MISMATCH);
                    colorHex = "#D83E3E";
                }
                else if (_updState == 10)
                {
                    stText = Tr(K_UPD_INSTALL_ERR) + _updDetail;
                    colorHex = "#D83E3E";
                }
                else if (_updState == 11)
                {
                    stText = Tr(K_UPD_OTA_ROLLBACK);
                    colorHex = "#E8B23A";
                }
                else if (_updState == 12)
                {
                    stText = Tr(K_UPD_SRV_MISSING);
                    colorHex = "#E8B23A";
                }
                else
                {
                    stText = Tr(K_RESULT_READY);
                }
                st.Text = stText;
                st.SetTextColor(Color.ParseColor(colorHex));
            }

            bool busy = _updBusy != 0;
            Button? checkBtn = null;
            if (_updCheckBtnRef != null) _updCheckBtnRef.TryGetTarget(out checkBtn);
            if (checkBtn != null) checkBtn.Enabled = !busy;

#if !NO_CDN_CARD
            Button? srvBtn = null;
            if (_updSrvBtnRef != null) _updSrvBtnRef.TryGetTarget(out srvBtn);
            if (srvBtn != null)
            {
                srvBtn.Visibility = _serverUpdateAvailable ? ViewStates.Visible : ViewStates.Gone;
                srvBtn.Enabled = !busy;
            }
#endif

            Button? apkBtn = null;
            if (_updApkBtnRef != null) _updApkBtnRef.TryGetTarget(out apkBtn);
            if (apkBtn != null)
            {
                apkBtn.Visibility = _apkUpdateAvailable ? ViewStates.Visible : ViewStates.Gone;
                apkBtn.Enabled = !busy;
            }
        }
    }
}
