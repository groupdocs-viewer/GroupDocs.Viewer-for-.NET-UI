using System;
using System.IO;
using GroupDocs.Viewer.UI.Core;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GroupDocs.Viewer.UI.Api.Tests.Storage
{
    /// <summary>
    /// The setup check of the local storage, which the API runs when the app starts: the storage folder must exist.
    /// </summary>
    public class LocalFileStorageSetupCheckTests : IDisposable
    {
        private readonly string _basePath;

        public LocalFileStorageSetupCheckTests()
        {
            _basePath = Path.Combine(Path.GetTempPath(), $"viewer_storage_check_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_basePath);
        }

        public void Dispose() => Directory.Delete(_basePath, recursive: true);

        [Fact]
        public void FindProblem_WithExistingFolder_ShouldFindNone()
        {
            Assert.Null(CreateCheck(_basePath).FindProblem());
        }

        [Fact]
        public void FindProblem_WithMissingFolder_ShouldNameFolder()
        {
            var folder = Path.Combine(_basePath, "Files");

            var problem = CreateCheck(folder).FindProblem();

            Assert.Contains($"'{folder}'", problem);
            Assert.Contains("doesn't exist", problem);
        }

        [Fact]
        public void FindProblem_WithMissingRelativeFolder_ShouldNameFullPath()
        {
            var folder = $"viewer_storage_check_{Guid.NewGuid():N}";

            var problem = CreateCheck(folder).FindProblem();

            Assert.Contains($"'{Path.GetFullPath(folder)}'", problem);
        }

        [Fact]
        public void FindProblem_WithFile_ShouldSayItIsFile()
        {
            var file = Path.Combine(_basePath, "a.txt");
            File.WriteAllText(file, "a");

            Assert.Contains("is a file", CreateCheck(file).FindProblem());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void FindProblem_WithoutPath_ShouldAskForFolder(string? storagePath)
        {
            Assert.Contains("has no folder", CreateCheck(storagePath!).FindProblem());
        }

        [Fact]
        public void FindProblem_WithInvalidPath_ShouldSaySo()
        {
            Assert.Contains("isn't a valid path", CreateCheck("Files\0").FindProblem());
        }

        [Fact]
        public void FindProblem_ShouldNotCreateFolder()
        {
            var folder = Path.Combine(_basePath, "Files");

            CreateCheck(folder).FindProblem();

            Assert.False(Directory.Exists(folder));
        }

        // NOTE: the storage that AddLocalStorage registers, as the startup checks get it
        private static IFileStorageSetupCheck CreateCheck(string storagePath)
        {
            var services = new ServiceCollection();
            new GroupDocsViewerUIApiBuilder(services).AddLocalStorage(storagePath);

            var storage = services.BuildServiceProvider().GetRequiredService<IFileStorage>();

            return Assert.IsAssignableFrom<IFileStorageSetupCheck>(storage);
        }
    }
}
