using System.Collections.Generic;
using System.Threading.Tasks;

namespace PCLink.Core.Storage
{
    /// <summary>
    /// WMI 操作を抽象化するインターフェース。テスト時にモック置換可能。
    /// </summary>
    public interface IWmiService
    {
        /// <summary>指定サービスが存在し実行中かどうかを確認する。</summary>
        Task<bool> CheckServiceExistsAsync(string serviceName);

        /// <summary>WQL クエリを実行し、各オブジェクトをプロパティ辞書として返す。</summary>
        Task<IEnumerable<IReadOnlyDictionary<string, object>>> QueryAsync(
            string wmiNamespace,
            string wqlQuery);

        /// <summary>WMI オブジェクトのメソッドを呼び出す。</summary>
        Task InvokeMethodAsync(
            string wmiNamespace,
            string objectPath,
            string methodName,
            Dictionary<string, object> inParams);
    }
}
