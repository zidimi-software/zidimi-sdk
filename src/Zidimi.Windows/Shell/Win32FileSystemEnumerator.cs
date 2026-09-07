using System.IO;
using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Shell;

namespace Zidimi.Windows.Shell;

public sealed record Win32FileSystemEntry(
    string Name,
    string FullPath,
    bool IsDirectory,
    bool IsHidden,
    bool IsSystem,
    bool IsReparsePoint,
    long FileSize);

public static class Win32FileSystemEnumerator
{
    public static IEnumerable<Win32FileSystemEntry> EnumerateEntries(string directoryPath, bool includeFiles = true)
    {
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
            yield break;

        var normalizedDir = directoryPath.TrimEnd('\\', '/');
        var searchPattern = normalizedDir + @"\*";

        // Prepend long path prefix if not already present
        var queryPath = searchPattern;
        if (!queryPath.StartsWith(@"\\?\"))
        {
            if (queryPath.StartsWith(@"\\"))
            {
                queryPath = @"\\?\UNC\" + queryPath.TrimStart('\\');
            }
            else
            {
                queryPath = @"\\?\" + queryPath;
            }
        }

        var hFind = Win32FileNative.FindFirstFileEx(
            queryPath,
            FINDEX_INFO_LEVELS.FindExInfoBasic,
            out var findData,
            FINDEX_SEARCH_OPS.FindExSearchNameMatch,
            IntPtr.Zero,
            Win32FileNative.FIND_FIRST_EX_LARGE_FETCH);

        if (hFind == Win32FileNative.INVALID_HANDLE_VALUE || hFind == IntPtr.Zero)
            yield break;

        try
        {
            do
            {
                var name = findData.cFileName;
                if (string.IsNullOrEmpty(name) || name == "." || name == "..")
                    continue;

                bool isDirectory = (findData.dwFileAttributes & Win32FileNative.FILE_ATTRIBUTE_DIRECTORY) != 0;
                if (!isDirectory && !includeFiles)
                    continue;

                bool isHidden = (findData.dwFileAttributes & Win32FileNative.FILE_ATTRIBUTE_HIDDEN) != 0;
                bool isSystem = (findData.dwFileAttributes & Win32FileNative.FILE_ATTRIBUTE_SYSTEM) != 0;
                bool isReparse = (findData.dwFileAttributes & Win32FileNative.FILE_ATTRIBUTE_REPARSE_POINT) != 0;
                long fileSize = ((long)findData.nFileSizeHigh << 32) | (findData.nFileSizeLow & 0xFFFFFFFFL);

                var fullPath = Path.Combine(normalizedDir, name);

                yield return new Win32FileSystemEntry(
                    name,
                    fullPath,
                    isDirectory,
                    isHidden,
                    isSystem,
                    isReparse,
                    fileSize);
            }
            while (Win32FileNative.FindNextFile(hFind, out findData));
        }
        finally
        {
            Win32FileNative.FindClose(hFind);
        }
    }
}
