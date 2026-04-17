using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.Json;
using System.Threading.Tasks;

namespace PCLink.Core.Storage
{
    /// <summary>
    /// Windows iSCSI Target Server (WinTarget / MSiSCSITarget) を WMI で制御するクラス。
    /// WMI 操作は IWmiService を通じて行うため、テスト時はモックに差し替え可能。
    /// </summary>
    public class iScsiTargetManager
    {
        private const string WinTargetService  = "WinTarget";
        private const string MsTargetService   = "MSiSCSITarget";
        private const string WmiNamespace      = @"root\wmi";
        private const string IqnPrefix         = "iqn.2026-04.com.pclink:";

        private readonly IWmiService _wmi;
        private readonly string _registryPath;

        public iScsiTargetManager(IWmiService wmiService = null)
            : this(wmiService ?? new WmiService(),
                   Path.Combine(
                       Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                       "PCLink", "iscsi_targets.json"))
        { }

        public iScsiTargetManager(IWmiService wmiService, string registryPath)
        {
            _wmi          = wmiService ?? throw new ArgumentNullException(nameof(wmiService));
            _registryPath = registryPath;
        }

        // ─── Public API ──────────────────────────────────────────────────────────

        public async Task<bool> IsTargetServiceAvailableAsync()
        {
            return await _wmi.CheckServiceExistsAsync(WinTargetService).ConfigureAwait(false)
                || await _wmi.CheckServiceExistsAsync(MsTargetService).ConfigureAwait(false);
        }

        public async Task<string> CreateTargetAsync(string targetName, string drivePath)
        {
            if (string.IsNullOrWhiteSpace(targetName)) throw new ArgumentException("targetName is required.");
            if (string.IsNullOrWhiteSpace(drivePath))  throw new ArgumentException("drivePath is required.");

            var iqn = IqnPrefix + targetName.ToLowerInvariant();

            // WMI: create WT_iScsiTarget (Windows Server iSCSI Target Server)
            try
            {
                await _wmi.InvokeMethodAsync(
                    WmiNamespace,
                    "WT_iScsiTarget",
                    "NewInstance",
                    new Dictionary<string, object>
                    {
                        ["TargetName"] = iqn,
                        ["DiskPath"]   = drivePath
                    }).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsWmiNotAvailable(ex))
            {
                // WinTarget not installed — fall back to local registry only
            }

            var info = new iScsiTargetInfo
            {
                Iqn       = iqn,
                DrivePath = drivePath,
                IsActive  = true,
                InitiatorIqn = string.Empty
            };
            SaveTarget(info);
            return iqn;
        }

        public async Task RemoveTargetAsync(string iqn)
        {
            if (string.IsNullOrWhiteSpace(iqn)) throw new ArgumentException("iqn is required.");

            try
            {
                await _wmi.InvokeMethodAsync(
                    WmiNamespace,
                    $"WT_iScsiTarget.TargetName='{iqn}'",
                    "Delete",
                    null).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsWmiNotAvailable(ex)) { }

            DeleteTarget(iqn);
        }

        public async Task<IEnumerable<iScsiTargetInfo>> GetActiveTargetsAsync()
        {
            var local = LoadTargets();

            try
            {
                var rows = await _wmi.QueryAsync(
                    WmiNamespace,
                    "SELECT TargetName, DiskPath, Active FROM WT_iScsiTarget")
                    .ConfigureAwait(false);

                var wmiTargets = rows.Select(r => new iScsiTargetInfo
                {
                    Iqn       = r.TryGetValue("TargetName", out var n) ? n?.ToString() : string.Empty,
                    DrivePath = r.TryGetValue("DiskPath",   out var d) ? d?.ToString() : string.Empty,
                    IsActive  = r.TryGetValue("Active",     out var a) && a is bool b && b
                }).ToList();

                // Merge WMI results into local registry
                foreach (var t in wmiTargets)
                    if (!local.Any(x => x.Iqn == t.Iqn))
                        local.Add(t);
            }
            catch (Exception ex) when (IsWmiNotAvailable(ex)) { }

            return local.Where(t => t.IsActive);
        }

        public async Task SetAllowedInitiatorAsync(string iqn, string initiatorIqn)
        {
            if (string.IsNullOrWhiteSpace(iqn))          throw new ArgumentException("iqn is required.");
            if (string.IsNullOrWhiteSpace(initiatorIqn)) throw new ArgumentException("initiatorIqn is required.");

            try
            {
                await _wmi.InvokeMethodAsync(
                    WmiNamespace,
                    $"WT_iScsiTarget.TargetName='{iqn}'",
                    "SetInitiatorAccess",
                    new Dictionary<string, object>
                    {
                        ["InitiatorName"] = initiatorIqn,
                        ["Allowed"]       = true
                    }).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsWmiNotAvailable(ex)) { }

            // Update local registry
            var targets = LoadTargets();
            var target = targets.FirstOrDefault(t => t.Iqn == iqn);
            if (target != null)
            {
                target.InitiatorIqn = initiatorIqn;
                PersistTargets(targets);
            }
        }

        // ─── Registry helpers ────────────────────────────────────────────────────

        private List<iScsiTargetInfo> LoadTargets()
        {
            if (!File.Exists(_registryPath)) return new List<iScsiTargetInfo>();
            var json = File.ReadAllText(_registryPath);
            return JsonSerializer.Deserialize<List<iScsiTargetInfo>>(json)
                ?? new List<iScsiTargetInfo>();
        }

        private void SaveTarget(iScsiTargetInfo info)
        {
            var targets = LoadTargets();
            var existing = targets.FirstOrDefault(t => t.Iqn == info.Iqn);
            if (existing != null)
                targets.Remove(existing);
            targets.Add(info);
            PersistTargets(targets);
        }

        private void DeleteTarget(string iqn)
        {
            var targets = LoadTargets();
            targets.RemoveAll(t => t.Iqn == iqn);
            PersistTargets(targets);
        }

        private void PersistTargets(List<iScsiTargetInfo> targets)
        {
            var dir = Path.GetDirectoryName(_registryPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(_registryPath,
                JsonSerializer.Serialize(targets, new JsonSerializerOptions { WriteIndented = true }));
        }

        private static bool IsWmiNotAvailable(Exception ex)
        {
            return ex is System.Runtime.InteropServices.COMException
                || ex is ManagementException
                || ex is UnauthorizedAccessException
                || ex is InvalidOperationException;
        }
    }
}
