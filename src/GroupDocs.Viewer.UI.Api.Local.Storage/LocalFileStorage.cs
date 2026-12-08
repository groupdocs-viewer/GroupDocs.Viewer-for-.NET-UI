using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GroupDocs.Viewer.UI.Core;
using GroupDocs.Viewer.UI.Core.Entities;

namespace GroupDocs.Viewer.UI.Api.Local.Storage
{
    public class LocalFileStorage : IFileStorage, IFileStorageSetupCheck
    {
        // Windows paths are case-insensitive
        private static readonly StringComparison PathComparison =
            Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        private readonly string _storagePath;
        private readonly TimeSpan _waitTimeout = TimeSpan.FromMilliseconds(100);

        public LocalFileStorage(string storagePath)
        {
            _storagePath = storagePath;
        }

        // NOTE: the storage doesn't create its folder: a folder it created would be empty and would hide a mistyped
        // path. The message may name the path: it goes to the app's developer, never to the client.
        string IFileStorageSetupCheck.FindProblem()
        {
            if (string.IsNullOrWhiteSpace(_storagePath))
                return "The local storage has no folder. Pass the path of the folder with the documents to AddLocalStorage.";

            string fullPath;
            try
            {
                // NOTE: as ResolvePath resolves it, a relative path against the current directory
                fullPath = Path.GetFullPath(_storagePath);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return $"The local storage folder '{_storagePath}' isn't a valid path: {ex.Message} " +
                       "Pass the path of the folder with the documents to AddLocalStorage.";
            }

            if (Directory.Exists(fullPath))
                return null;

            if (File.Exists(fullPath))
                return $"The local storage folder '{fullPath}' is a file. " +
                       "Pass the path of the folder with the documents to AddLocalStorage.";

            // NOTE: Directory.Exists is also false when the app's account can't read the folder
            return $"The local storage folder '{fullPath}' doesn't exist, or the app can't access it. " +
                   "Create the folder, or pass the path of an existing one to AddLocalStorage.";
        }

        private IEnumerable<FileSystemEntry> ListFiles(string folderPath)
        {
            var rootPath = Path.GetFullPath(_storagePath);
            var folderFullPath = ResolvePath(folderPath);

            var dirs = Directory.GetDirectories(folderFullPath)
                .Select(file => new FileInfo(file))
                .Where(fileInfo => !fileInfo.Attributes.HasFlag(FileAttributes.Hidden))
                .OrderBy(fileInfo => fileInfo.Name)
                .ThenByDescending(fileInfo => fileInfo.CreationTime)
                .Select(directory =>
                     FileSystemEntry.Directory(directory.Name, GetRelativePath(rootPath, directory.FullName), 0L));

            var files = Directory
                .GetFiles(folderFullPath)
                .Select(file => new FileInfo(file))
                .Where(fileInfo => !fileInfo.Attributes.HasFlag(FileAttributes.Hidden))
                .OrderBy(fileInfo => fileInfo.Name)
                .ThenByDescending(fileInfo => fileInfo.CreationTime)
                .Select(file =>
                    FileSystemEntry.File(file.Name, GetRelativePath(rootPath, file.FullName), file.Length));

            var dirsAndFiles = dirs.Concat(files);
            return dirsAndFiles;
        }

        public Task<IEnumerable<FileSystemEntry>> ListDirsAndFilesAsync(string dirPath, CancellationToken cancellationToken = default) => 
            Task.FromResult(ListFiles(dirPath));

        public async Task<byte[]> ReadFileAsync(string filePath, CancellationToken cancellationToken = default)
        {
            var fullPath = ResolvePath(filePath);
            using FileStream fs = await GetStreamAsync(fullPath, FileMode.Open, FileAccess.Read, FileShare.None);
            var memoryStream = new MemoryStream();
            await fs.CopyToAsync(memoryStream);

            return memoryStream.ToArray();
        }

        public async Task<Stream> ReadFileStreamAsync(string filePath, CancellationToken cancellationToken = default)
        {
            var fullPath = ResolvePath(filePath);
            FileStream fs = await GetStreamAsync(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return fs;
        }

        public async Task<string> WriteFileAsync(string fileName, byte[] bytes, bool rewrite, CancellationToken cancellationToken = default)
        {
            var newFileName = rewrite ? fileName : GetFreeFileName(fileName);
            var fullPath = ResolvePath(newFileName);
            var fileMode = rewrite ? FileMode.Create : FileMode.CreateNew;

            // FileStream has no DisposeAsync on .NET Framework: flush here so Dispose doesn't write synchronously
            using FileStream fs = await GetStreamAsync(fullPath, fileMode, FileAccess.Write, FileShare.None);
            await fs.WriteAsync(bytes, 0, bytes.Length);
            await fs.FlushAsync();

            return newFileName;
        }

        private FileStream GetStream(string path, FileMode mode, FileAccess access, FileShare share)
        {
            FileStream stream = null;
            TimeSpan interval = new TimeSpan(0, 0, 0, 0, 50);
            TimeSpan totalTime = new TimeSpan();

            while (stream == null)
            {
                try
                {
                    stream = File.Open(path, mode, access, share);
                }
                catch (IOException)
                {
                    Thread.Sleep(interval);
                    totalTime += interval;

                    if (_waitTimeout.Ticks != 0 && totalTime > _waitTimeout)
                    {
                        throw;
                    }
                }
            }

            return stream;
        }

        private async Task<FileStream> GetStreamAsync(string path, FileMode mode, FileAccess access, FileShare share)
        {
            FileStream stream = null;
            TimeSpan interval = new TimeSpan(0, 0, 0, 0, 50);
            TimeSpan totalTime = new TimeSpan();

            while (stream == null)
            {
                try
                {
                    stream = File.Open(path, mode, access, share);
                }
                catch (IOException)
                {
                    await Task.Delay(interval);
                    totalTime += interval;

                    if (_waitTimeout.Ticks != 0 && totalTime > _waitTimeout)
                    {
                        throw;
                    }
                }
            }

            return stream;
        }

        private string GetFreeFileName(string fileName)
        {
            var fullPath = ResolvePath(fileName);

            if (!File.Exists(fullPath))
                return fileName;

            List<string> dirFiles = Directory.GetFiles(_storagePath)
                .Select(filePath => Path.GetFileName(filePath))
                .ToList();

            var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
            var number = 1;
            string fileNameCandidate;
            do
            {
                string newFileName = $"{fileNameWithoutExtension} ({number})";
                fileNameCandidate = fileName.Replace(fileNameWithoutExtension, newFileName);
                number++;
            } while (dirFiles.Contains(fileNameCandidate));

            return fileNameCandidate;
        }

        // Resolves a path received from the client inside the storage folder and throws if it points outside.
        // Leading separators are ignored, so "" and "/" both refer to the storage folder.
        private string ResolvePath(string path)
        {
            var rootPath = Path.GetFullPath(_storagePath);
            var relativePath = (path ?? string.Empty)
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            if (relativePath.Length == 0)
                return rootPath;

            string fullPath;
            try
            {
                // Drive-qualified paths on Windows, e.g. "C:\file.docx" or "C:file.docx".
                // Inside the try: on .NET Framework IsPathRooted throws on characters such as '<' or '|'.
                if (Path.IsPathRooted(relativePath))
                    throw CreateAccessDeniedException();

                fullPath = Path.GetFullPath(Path.Combine(rootPath, relativePath));
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                // The original message may contain the path
                throw CreateAccessDeniedException();
            }

            if (!IsPathInside(fullPath, rootPath))
                throw CreateAccessDeniedException();

            return fullPath;
        }

        private static bool IsPathInside(string fullPath, string rootPath)
        {
            var rootPathWithSeparator = WithTrailingSeparator(rootPath);

            return fullPath.StartsWith(rootPathWithSeparator, PathComparison)
                || string.Equals(fullPath + Path.DirectorySeparatorChar, rootPathWithSeparator, PathComparison);
        }

        // The path of an entry listed in a folder inside the storage folder, relative to the storage folder
        private static string GetRelativePath(string rootPath, string entryFullPath)
        {
            var rootPathWithSeparator = WithTrailingSeparator(rootPath);

            if (!entryFullPath.StartsWith(rootPathWithSeparator, PathComparison))
                throw CreateAccessDeniedException();

            return entryFullPath.Substring(rootPathWithSeparator.Length);
        }

        private static string WithTrailingSeparator(string path)
        {
            var lastChar = path.Length > 0 ? path[path.Length - 1] : '\0';

            return lastChar == Path.DirectorySeparatorChar || lastChar == Path.AltDirectorySeparatorChar
                ? path
                : path + Path.DirectorySeparatorChar;
        }

        // NOTE: the message must not include the path, it is returned to the client
        private static UnauthorizedAccessException CreateAccessDeniedException() =>
            new UnauthorizedAccessException(
                "Access to the path is denied. The path must point to a file or folder inside the storage folder.");
    }
}