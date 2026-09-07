namespace Zidimi.Windows.Memory;

public interface IMemoryService
{
    MemoryStatus GetStatus();
    MemoryTrimResult TrimCurrentProcessWorkingSet();
    MemoryTrimResult TrimProcessWorkingSet(int processId);
}
