using System;
using System.Threading;

namespace AppUI.Classes
{
    internal sealed class IroOperationControl : IDisposable
    {
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();
        private readonly ManualResetEventSlim _resume = new ManualResetEventSlim(true);

        public CancellationToken Token => _cancellation.Token;
        public bool IsCancellationRequested => _cancellation.IsCancellationRequested;

        public void Pause() => _resume.Reset();

        public void Resume() => _resume.Set();

        public void Cancel() => _cancellation.Cancel();

        public void Checkpoint(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            _resume.Wait(token);
            token.ThrowIfCancellationRequested();
        }

        public void Checkpoint() => Checkpoint(Token);

        public void Dispose()
        {
            _resume.Dispose();
            _cancellation.Dispose();
        }
    }
}
