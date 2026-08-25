using System.IO;

namespace DiskButler.Cleaner.Services;

internal static class SafeFileSystem
{
    private static readonly EnumerationOptions EnumerationOptions = new()
    {
        AttributesToSkip = 0,
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
        ReturnSpecialDirectories = false
    };

    public static long MeasureDirectory(string root, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(root) || IsReparsePoint(root))
        {
            return 0;
        }

        long total = 0;
        var pending = new Stack<string>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = pending.Pop();
            IEnumerable<FileSystemInfo> entries;
            try
            {
                entries = new DirectoryInfo(current).EnumerateFileSystemInfos("*", EnumerationOptions);
            }
            catch
            {
                continue;
            }

            try
            {
                foreach (var entry in entries)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    FileAttributes attributes;
                    try
                    {
                        attributes = entry.Attributes;
                    }
                    catch
                    {
                        continue;
                    }

                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                    {
                        continue;
                    }

                    if ((attributes & FileAttributes.Directory) != 0)
                    {
                        pending.Push(entry.FullName);
                    }
                    else if (entry is FileInfo file)
                    {
                        try
                        {
                            total = checked(total + file.Length);
                        }
                        catch (OverflowException)
                        {
                            return long.MaxValue;
                        }
                        catch
                        {
                            // 文件可能在扫描过程中消失。
                        }
                    }
                }
            }
            catch
            {
                // 延迟枚举时的访问异常按“不可读”处理。
            }
        }

        return total;
    }

    public static int DeleteDirectoryContents(string root, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(root) || IsReparsePoint(root))
        {
            return Directory.Exists(root) ? 1 : 0;
        }

        var skipped = 0;
        DeleteChildren(root, deleteSelf: false, ref skipped, cancellationToken);
        return skipped;
    }

    private static void DeleteChildren(string directory, bool deleteSelf, ref int skipped, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<FileSystemInfo> entries;
        try
        {
            entries = new DirectoryInfo(directory).EnumerateFileSystemInfos("*", EnumerationOptions).ToArray();
        }
        catch
        {
            skipped++;
            return;
        }

        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var attributes = entry.Attributes;
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    // 不跟随也不删除符号链接/目录联接本身，避免缓存目录中的链接越过白名单边界。
                    skipped++;
                }
                else if ((attributes & FileAttributes.Directory) != 0)
                {
                    DeleteChildren(entry.FullName, deleteSelf: true, ref skipped, cancellationToken);
                }
                else
                {
                    if ((attributes & FileAttributes.ReadOnly) != 0)
                    {
                        entry.Attributes = attributes & ~FileAttributes.ReadOnly;
                    }
                    File.Delete(entry.FullName);
                }
            }
            catch
            {
                skipped++;
            }
        }

        if (!deleteSelf)
        {
            return;
        }

        try
        {
            Directory.Delete(directory, recursive: false);
        }
        catch
        {
            skipped++;
        }
    }

    public static bool IsReparsePoint(string path)
    {
        try
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }
        catch
        {
            return false;
        }
    }
}
