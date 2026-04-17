using System;
using System.Collections.Generic;
using System.Management;
using System.Threading.Tasks;

namespace PCLink.Core.Storage
{
    /// <summary>
    /// System.Management を使った WMI 操作の実装。
    /// </summary>
    public class WmiService : IWmiService
    {
        public Task<bool> CheckServiceExistsAsync(string serviceName)
        {
            return Task.Run(() =>
            {
                var query = $"SELECT * FROM Win32_Service WHERE Name = '{serviceName}'";
                using (var searcher = new ManagementObjectSearcher(@"root\cimv2", query))
                using (var results = searcher.Get())
                {
                    foreach (var obj in results)
                    {
                        using (obj)
                        {
                            var state = obj["State"]?.ToString();
                            return string.Equals(state, "Running", StringComparison.OrdinalIgnoreCase);
                        }
                    }
                }
                return false;
            });
        }

        public Task<IEnumerable<IReadOnlyDictionary<string, object>>> QueryAsync(
            string wmiNamespace,
            string wqlQuery)
        {
            return Task.Run<IEnumerable<IReadOnlyDictionary<string, object>>>(() =>
            {
                var results = new List<IReadOnlyDictionary<string, object>>();
                using (var searcher = new ManagementObjectSearcher(wmiNamespace, wqlQuery))
                using (var collection = searcher.Get())
                {
                    foreach (ManagementObject obj in collection)
                    {
                        using (obj)
                        {
                            var dict = new Dictionary<string, object>();
                            foreach (var prop in obj.Properties)
                                dict[prop.Name] = prop.Value;
                            results.Add(dict);
                        }
                    }
                }
                return results;
            });
        }

        public Task InvokeMethodAsync(
            string wmiNamespace,
            string objectPath,
            string methodName,
            Dictionary<string, object> inParams)
        {
            return Task.Run(() =>
            {
                using (var obj = new ManagementObject(new ManagementScope(wmiNamespace), new ManagementPath(objectPath), null))
                {
                    obj.Get();
                    var parameters = obj.GetMethodParameters(methodName);
                    if (inParams != null)
                        foreach (var kv in inParams)
                            parameters[kv.Key] = kv.Value;

                    obj.InvokeMethod(methodName, parameters, null);
                }
            });
        }
    }
}
