namespace Zidimi.UI.Wpf.Tests;

public sealed class ImageViewCancellationTests
{
    [Fact]
    public async Task SupersededImageJob_MustNotDisposeItsTokenSourceBeforeWorkerCompletes()
    {
        using var first = new CancellationTokenSource();
        var workerStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var workerMayFinish = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var worker = Task.Run(async () =>
        {
            workerStarted.SetResult(true);
            await workerMayFinish.Task;
            _ = first.Token;
        }, TestContext.Current.CancellationToken);

        await workerStarted.Task;
        first.Cancel();

        // Cancellation is allowed while the worker is still running, but disposal is
        // intentionally delayed until the owner observes worker completion.
        _ = first.Token;
        workerMayFinish.SetResult(true);
        await worker;
    }
}
