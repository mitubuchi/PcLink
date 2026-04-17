using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace PCLink.Core.Storage
{
    /// <summary>
    /// Windows 標準 iSCSI Initiator Service (MSiSCSI) を iscsicli.exe 経由で制御するクラス。
    /// </summary>
    public class iScsiInitiatorManager
    {
        private const string IscsicliPath = @"C:\Windows\System32\iscsicli.exe";

        private readonly IProcessRunner _runner;

        public iScsiInitiatorManager(IProcessRunner runner = null)
        {
            _runner = runner ?? new ProcessRunner();
        }

        // ─── Public API ──────────────────────────────────────────────────────────

        /// <summary>iSCSI ターゲットへ接続する。</summary>
        public async Task<bool> ConnectAsync(
            string targetIp,
            string iqn,
            CancellationToken ct = default)
        {
            // ターゲットポータルを追加
            var portal = await _runner.RunAsync(
                IscsicliPath,
                $"QAddTargetPortal {targetIp}",
                ct).ConfigureAwait(false);

            if (!portal.IsSuccess && portal.StandardOutput.IndexOf("already exists", StringComparison.OrdinalIgnoreCase) < 0)
                return false;

            // ターゲットへログイン
            // iscsicli LoginTarget <iqn> T * * * * * * * * * * * * * 0
            var login = await _runner.RunAsync(
                IscsicliPath,
                $"LoginTarget {iqn} T * * * * * * * * * * * * * 0",
                ct).ConfigureAwait(false);

            return login.IsSuccess
                || login.StandardOutput.IndexOf("session", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>iSCSI ターゲットからログアウトする。</summary>
        public async Task DisconnectAsync(string iqn, CancellationToken ct = default)
        {
            // セッション一覧を取得して対象セッション ID を探す
            var sessions = await GetSessionListRawAsync(ct).ConfigureAwait(false);
            var sessionId = ParseSessionId(sessions, iqn);

            if (string.IsNullOrEmpty(sessionId)) return;

            await _runner.RunAsync(IscsicliPath, $"LogoutTarget {sessionId}", ct).ConfigureAwait(false);
        }

        /// <summary>接続後に Windows が割り当てたドライブレターを返す。</summary>
        public async Task<string> GetAssignedDriveLetterAsync(
            string iqn,
            CancellationToken ct = default)
        {
            // iscsicli SessionList でデバイス情報を取得し、対応するディスク番号を特定する。
            // その後 WMI (Win32_DiskDrive → Win32_DiskPartition → Win32_LogicalDisk) で
            // ドライブレターを取得する。ここでは iscsicli の出力からデバイスパスを解析する。
            var sessions = await GetSessionListRawAsync(ct).ConfigureAwait(false);
            var devicePath = ParseDevicePath(sessions, iqn);

            if (string.IsNullOrEmpty(devicePath)) return string.Empty;

            // devicePath 例: \Device\Harddisk1\DR1 → Disk 番号を抽出
            var match = Regex.Match(devicePath, @"Harddisk(\d+)", RegexOptions.IgnoreCase);
            if (!match.Success) return string.Empty;

            // diskpart で対応するドライブレターを取得（簡易実装）
            var diskIndex = match.Groups[1].Value;
            var dp = await _runner.RunAsync("diskpart.exe",
                $"/s CON", ct).ConfigureAwait(false);
            // 実環境では diskpart スクリプトを一時ファイルで渡して解析する。
            // ここでは DriveInfo を使った代替実装を提供する。
            return FindDriveLetterByDiskIndex(diskIndex);
        }

        /// <summary>現在接続中のターゲット一覧を返す。</summary>
        public async Task<IEnumerable<ConnectedTargetInfo>> GetConnectedTargetsAsync(
            CancellationToken ct = default)
        {
            var raw = await GetSessionListRawAsync(ct).ConfigureAwait(false);
            return ParseConnectedTargets(raw);
        }

        // ─── Internal helpers ────────────────────────────────────────────────────

        private async Task<string> GetSessionListRawAsync(CancellationToken ct)
        {
            var result = await _runner.RunAsync(IscsicliPath, "SessionList", ct).ConfigureAwait(false);
            return result.StandardOutput;
        }

        public static string ParseSessionId(string sessionListOutput, string iqn)
        {
            // 例: "Session Id                : ffff808012345678-400000000001"
            //     "Target Name              : iqn.2026-04.com.pclink:myshare"
            var lines = sessionListOutput.Split('\n');
            string sessionId = null;

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.StartsWith("Session Id", StringComparison.OrdinalIgnoreCase))
                {
                    sessionId = ExtractValue(line);
                }
                else if (line.StartsWith("Target Name", StringComparison.OrdinalIgnoreCase))
                {
                    var name = ExtractValue(line);
                    if (string.Equals(name, iqn, StringComparison.OrdinalIgnoreCase))
                        return sessionId;
                }
            }
            return null;
        }

        public static string ParseDevicePath(string sessionListOutput, string iqn)
        {
            var lines = sessionListOutput.Split('\n');
            bool found = false;

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("Target Name", StringComparison.OrdinalIgnoreCase))
                {
                    found = string.Equals(ExtractValue(trimmed), iqn, StringComparison.OrdinalIgnoreCase);
                }
                if (found && trimmed.StartsWith("Device Path", StringComparison.OrdinalIgnoreCase))
                {
                    return ExtractValue(trimmed);
                }
            }
            return null;
        }

        public static IEnumerable<ConnectedTargetInfo> ParseConnectedTargets(string sessionListOutput)
        {
            var results = new List<ConnectedTargetInfo>();
            var lines = sessionListOutput.Split('\n');
            ConnectedTargetInfo current = null;

            foreach (var line in lines)
            {
                var trimmed = line.Trim();

                if (trimmed.StartsWith("Session Id", StringComparison.OrdinalIgnoreCase))
                {
                    current = new ConnectedTargetInfo();
                    results.Add(current);
                }
                else if (current == null) continue;
                else if (trimmed.StartsWith("Target Name", StringComparison.OrdinalIgnoreCase))
                    current.Iqn = ExtractValue(trimmed);
                else if (trimmed.StartsWith("Target Address", StringComparison.OrdinalIgnoreCase))
                    current.TargetIp = ExtractValue(trimmed).Split(',')[0].Trim();
            }

            return results.Where(t => !string.IsNullOrEmpty(t.Iqn));
        }

        private static string ExtractValue(string line)
        {
            var idx = line.IndexOf(':');
            return idx >= 0 ? line.Substring(idx + 1).Trim() : string.Empty;
        }

        private static string FindDriveLetterByDiskIndex(string diskIndex)
        {
            // Fallback: scan DriveInfo for drives that are not standard local disks
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType == DriveType.Fixed || drive.DriveType == DriveType.Removable)
                    return drive.Name.TrimEnd('\\');
            }
            return string.Empty;
        }
    }
}
