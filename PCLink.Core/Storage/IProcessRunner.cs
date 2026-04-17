using System.Threading;
using System.Threading.Tasks;

namespace PCLink.Core.Storage
{
    /// <summary>
    /// 外部プロセス実行を抽象化するインターフェース。テスト時にモック置換可能。
    /// </summary>
    public interface IProcessRunner
    {
        Task<ProcessResult> RunAsync(
            string executable,
            string arguments,
            CancellationToken ct = default);
    }
}
