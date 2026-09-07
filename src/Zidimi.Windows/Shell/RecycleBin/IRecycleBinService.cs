namespace Zidimi.Windows.Shell.RecycleBin;

public interface IRecycleBinService
{
    RecycleBinResult MoveToRecycleBin(string path);
}
