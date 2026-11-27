using Zidimi.Windows.Interop.Shell;

namespace Zidimi.Windows.Shell.RecycleBin;

public sealed class RecycleBinService : IRecycleBinService
{
    public RecycleBinResult MoveToRecycleBin(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(path));

        if (!File.Exists(path) && !Directory.Exists(path))
        {
            return new RecycleBinResult(
                Succeeded: false,
                ErrorMessage: "The source path does not exist.");
        }

        var operation = new NativeShellFileOperation
        {
            Operation = NativeShellFileOperationType.Delete,
            Source = path + '\0' + '\0',
            Flags =
                NativeShellFileOperationFlags.AllowUndo
                | NativeShellFileOperationFlags.NoConfirmation
                | NativeShellFileOperationFlags.Silent
                | NativeShellFileOperationFlags.NoErrorUi
        };

        var resultCode = ShellNative.SHFileOperation(ref operation);

        return new RecycleBinResult(
            Succeeded: resultCode == 0 && !operation.AnyOperationsAborted,
            NativeResultCode: resultCode,
            WasAborted: operation.AnyOperationsAborted,
            ErrorMessage: resultCode == 0
                ? null
                : $"SHFileOperation returned native result code {resultCode}.");
    }
}
