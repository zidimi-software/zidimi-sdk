using System.Windows.Input;
using Zidimi.Core.Commands;

namespace Zidimi.Core.Tests;

public sealed class AsyncRelayCommandTests
{
    [Fact]
    public async Task ExecuteAsync_PropagatesFailure_WhenNoHandlerIsConfigured()
    {
        var command = new AsyncRelayCommand(() => throw new InvalidOperationException("boom"));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => command.ExecuteAsync());

        Assert.Equal("boom", exception.Message);
        Assert.False(command.IsExecuting);
    }

    [Fact]
    public async Task ICommandExecute_SurfacesFailureWithoutThrowingFromAsyncVoid()
    {
        var completion = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var command = new AsyncRelayCommand(() => throw new InvalidOperationException("boom"));
        command.ExecutionFailed += (_, args) => completion.TrySetResult(args.Exception);

        ((ICommand)command).Execute(null);

        Exception exception = await completion.Task.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal("boom", exception.Message);
    }

    [Fact]
    public void GenericCommand_RejectsUnrelatedRuntimeParameter()
    {
        var command = new AsyncRelayCommand<int>(_ => Task.CompletedTask);

        Assert.False(command.CanExecute("not an integer"));
        ((ICommand)command).Execute("not an integer");
    }
}
