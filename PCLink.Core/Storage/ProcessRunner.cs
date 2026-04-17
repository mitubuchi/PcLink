using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace PCLink.Core.Storage
{
    /// <summary>
    /// 実際の外部プロセスを実行する IProcessRunner 実装。
    /// </summary>
    public class ProcessRunner : IProcessRunner
    {
        public async Task<ProcessResult> RunAsync(
            string executable,
            string arguments,
            CancellationToken ct = default)
        {
            var psi = new ProcessStartInfo(executable, arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            };

            using (var process = new Process { StartInfo = psi, EnableRaisingEvents = true })
            {
                var tcs = new TaskCompletionSource<int>();
                process.Exited += (_, __) => tcs.TrySetResult(process.ExitCode);

                using (ct.Register(() => { try { process.Kill(); } catch { } tcs.TrySetCanceled(); }))
                {
                    process.Start();

                    var stdout = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
                    var stderr = await process.StandardError.ReadToEndAsync().ConfigureAwait(false);
                    var exitCode = await tcs.Task.ConfigureAwait(false);

                    return new ProcessResult
                    {
                        ExitCode       = exitCode,
                        StandardOutput = stdout,
                        StandardError  = stderr
                    };
                }
            }
        }
    }
}
