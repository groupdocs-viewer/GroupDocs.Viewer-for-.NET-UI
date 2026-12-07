using System;
using System.IO;
using System.Threading;
using GroupDocs.Viewer.UI.Core;
using System.Text.Json;
using System.Threading.Tasks;

namespace GroupDocs.Viewer.UI.Api.Local.Cache
{
    public class LocalFileCache : IFileCache
    {
        // Windows paths are case-insensitive
        private static readonly StringComparison PathComparison =
            Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        /// <summary>
        /// The Relative or absolute path to the cache folder.
        /// </summary>
        private string CachePath { get; }

        private readonly TimeSpan _waitTimeout = TimeSpan.FromMilliseconds(100);

        /// <summary>
        /// Creates new instance of <see cref="LocalFileCache"/> class.
        /// </summary>
        /// <param name="cachePath">Relative or absolute path where document cache will be stored.</param>
        /// <exception cref="System.ArgumentNullException">Thrown when <paramref name="cachePath"/> is null.</exception>
        public LocalFileCache(string cachePath)
        {
            if (cachePath == null)
                throw new ArgumentNullException(nameof(cachePath));

            CachePath = cachePath;
        }

        /// <summary>
        /// Deserializes data associated with this key if present.
        /// </summary>
        /// <param name="cacheKey">A key identifying the requested entry.</param>
        /// <param name="filePath">The relative or absolute filepath.</param>
        /// <returns><code>True</code> if the key was found.</returns>
        public TEntry TryGetValue<TEntry>(string cacheKey, string filePath)
        {
            string cacheFilePath = GetCacheFilePath(cacheKey, filePath);

            if (File.Exists(cacheFilePath))
            {
                if (typeof(TEntry) == typeof(byte[]))
                    return (TEntry)ReadBytes(cacheFilePath);

                if (typeof(TEntry) == typeof(Stream))
                    return (TEntry)ReadStream(cacheFilePath);

                return Deserialize<TEntry>(cacheFilePath);
            }

            return default(TEntry);
        }

        /// <summary>
        /// Deserializes data associated with this key if present.
        /// </summary>
        /// <param name="cacheKey">A key identifying the requested entry.</param>
        /// <param name="filePath">The relative or absolute filepath.</param>
        /// <returns><code>True</code> if the key was found.</returns>
        public async Task<TEntry> TryGetValueAsync<TEntry>(string cacheKey, string filePath, CancellationToken cancellationToken = default)
        {
            string cacheFilePath = GetCacheFilePath(cacheKey, filePath);

            if (File.Exists(cacheFilePath))
            {
                if (typeof(TEntry) == typeof(byte[]))
                    return (TEntry)(object)await GetBytesAsync(cacheFilePath);

                if (typeof(TEntry) == typeof(Stream))
                    return (TEntry)(object)await GetStreamAsync(cacheFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);

                return await DeserializeAsync<TEntry>(cacheFilePath);
            }

            return default(TEntry);
        }

        /// <summary>
        /// Serializes data to the local disk.
        /// </summary>
        /// <param name="cacheKey">An unique identifier for the cache entry.</param>
        /// <param name="filePath">The relative or absolute filepath.</param>
        /// <param name="value">The object to serialize.</param>
        public void Set<TEntry>(string cacheKey, string filePath, TEntry value)
        {
            if (value == null)
                return;

            string cacheFilePath = GetCacheFilePath(cacheKey, filePath);

            if (value is byte[] data)
            {
                using FileStream dst = GetStream(cacheFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
                dst.Write(data, 0, data.Length);
            }
            else if (value is Stream src)
            {
                using FileStream dst = GetStream(cacheFilePath, FileMode.Create, FileAccess.Write, FileShare.None);

                if (src.CanSeek)
                    src.Position = 0;

                src.CopyTo(dst);
            }
            else
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var bytes = JsonSerializer.SerializeToUtf8Bytes(value, options);

                using FileStream stream = GetStream(cacheFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
                stream.Write(bytes, 0, bytes.Length);
            }
        }

        /// <summary>
        /// Serializes data to the local disk.
        /// </summary>
        /// <param name="cacheKey">An unique identifier for the cache entry.</param>
        /// <param name="filePath">The relative or absolute filepath.</param>
        /// <param name="value">The object to serialize.</param>
        public async Task SetAsync<TEntry>(string cacheKey, string filePath, TEntry value, CancellationToken cancellationToken = default)
        {
            if (value == null)
                return;

            string cacheFilePath = GetCacheFilePath(cacheKey, filePath);

            // FileStream has no DisposeAsync on .NET Framework: each branch flushes so Dispose doesn't write synchronously
            if (value is byte[] data)
            {
                using FileStream dst = await GetStreamAsync(cacheFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
                await dst.WriteAsync(data, 0, data.Length);
                await dst.FlushAsync();
            }
            else if (value is Stream src)
            {
                using FileStream dst = await GetStreamAsync(cacheFilePath, FileMode.Create, FileAccess.Write, FileShare.None);

                if (src.CanSeek)
                    src.Position = 0;

                await src.CopyToAsync(dst);
                await dst.FlushAsync();
            }
            else
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var bytes = JsonSerializer.SerializeToUtf8Bytes(value, options);

                using FileStream stream = await GetStreamAsync(cacheFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
                await stream.WriteAsync(bytes, 0, bytes.Length);
                await stream.FlushAsync();
            }
        }

        private object ReadStream(string cacheFilePath)
            => GetStream(cacheFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        private object ReadBytes(string cacheFilePath)
            => GetBytes(cacheFilePath);

        private TEntry Deserialize<TEntry>(string cachePath)
        {
            object data;
            try
            {
                var bytes = GetBytes(cachePath);
                data = JsonSerializer.Deserialize<TEntry>(bytes);
            }
            catch (JsonException)
            {
                data = default(TEntry);
            }

            return (TEntry)data;
        }

        private async Task<TEntry> DeserializeAsync<TEntry>(string cachePath)
        {
            object data;
            try
            {
                using var stream = await GetStreamAsync(cachePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                data = await JsonSerializer.DeserializeAsync<TEntry>(stream);
            }
            catch (JsonException)
            {
                data = default(TEntry);
            }

            return (TEntry)data;
        }

        public Task RemoveAsync(string filePath, CancellationToken cancellationToken = default)
        {
            string cacheDirPath = GetCacheDirPath(filePath);

            if (Directory.Exists(cacheDirPath))
                Directory.Delete(cacheDirPath, recursive: true);

            return Task.CompletedTask;
        }

        private string GetCacheDirPath(string filePath)
        {
            // Leading separators are dropped and ':' is replaced, so rooted paths such as
            // "/file.docx" or "C:\file.docx" map to a sub-folder of the cache folder
            string cacheSubFolder = string.Join("_", filePath.Split(Path.GetInvalidPathChars()))
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Replace(".", "_")
                .Replace(":", "_");

            string cacheRootPath = Path.GetFullPath(CachePath);
            string cacheDirPath = Path.GetFullPath(Path.Combine(cacheRootPath, cacheSubFolder));

            if (!IsPathInside(cacheDirPath, cacheRootPath))
                throw CreateAccessDeniedException();

            return cacheDirPath;
        }

        private string GetCacheFilePath(string cacheKey, string filePath)
        {
            // Cache keys are file names, e.g. "p1.html", or "p1_styles.css" for a page resource
            if (string.IsNullOrEmpty(cacheKey) || cacheKey == "." || cacheKey == ".." || !IsFileName(cacheKey))
                throw CreateAccessDeniedException();

            string cacheDirPath = GetCacheDirPath(filePath);
            string cacheFilePath = Path.GetFullPath(Path.Combine(cacheDirPath, cacheKey));

            if (!IsPathInside(cacheFilePath, cacheDirPath))
                throw CreateAccessDeniedException();

            if (!Directory.Exists(cacheDirPath))
                Directory.CreateDirectory(cacheDirPath);

            return cacheFilePath;
        }

        private static bool IsFileName(string cacheKey)
        {
            try
            {
                return Path.GetFileName(cacheKey) == cacheKey;
            }
            catch (ArgumentException)
            {
                // .NET Framework throws on characters that can't appear in a path, such as '<' or '|'
                return false;
            }
        }

        private static bool IsPathInside(string fullPath, string rootPath)
        {
            string rootPathWithSeparator = WithTrailingSeparator(rootPath);

            return fullPath.StartsWith(rootPathWithSeparator, PathComparison)
                || string.Equals(fullPath + Path.DirectorySeparatorChar, rootPathWithSeparator, PathComparison);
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
                "Access to the path is denied. The cache entry must be inside the cache folder.");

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

        private async Task<byte[]> GetBytesAsync(string path)
        {
            byte[] bytes = null;
            TimeSpan interval = new TimeSpan(0, 0, 0, 0, 50);
            TimeSpan totalTime = new TimeSpan();

            while (bytes == null)
            {
                try
                {
                    bytes = await ReadAllBytesAsync(path);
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

            return bytes;
        }

#if NETFRAMEWORK
        private static async Task<byte[]> ReadAllBytesAsync(string path)
        {
            // Same sharing as File.ReadAllBytesAsync, which .NET Framework doesn't have
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 4096, useAsync: true);
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream);

            return memoryStream.ToArray();
        }
#else
        private static Task<byte[]> ReadAllBytesAsync(string path) => File.ReadAllBytesAsync(path);
#endif

        private byte[] GetBytes(string path)
        {
            byte[] bytes = null;
            TimeSpan interval = new TimeSpan(0, 0, 0, 0, 50);
            TimeSpan totalTime = new TimeSpan();

            while (bytes == null)
            {
                try
                {
                    bytes = File.ReadAllBytes(path);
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

            return bytes;
        }
    }
}