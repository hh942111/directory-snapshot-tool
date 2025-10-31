using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Infrastructure.Storage
{
    /// <summary>
    /// Simple test class to verify JsonStorageService compilation
    /// </summary>
    public class JsonStorageServiceTest
    {
        /// <summary>
        /// Test method to verify JsonStorageService can be instantiated
        /// </summary>
        /// <returns>Task representing the test operation</returns>
        public static async Task<bool> TestBasicFunctionality()
        {
            try
            {
                var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
                var logger = loggerFactory.CreateLogger<JsonStorageService>();

                var tempDir = Path.Combine(Path.GetTempPath(), "JsonStorageTest");

                using var service = new JsonStorageService(logger, tempDir);

                // Test basic operations
                var testData = new { Name = "Test", Value = 42 };

                var saveResult = await service.SaveAsync("test.json", testData);
                if (!saveResult) return false;

                var loadResult = await service.LoadAsync<dynamic>("test.json");
                if (loadResult == null) return false;

                var existsResult = await service.ExistsAsync("test.json");
                if (!existsResult) return false;

                var deleteResult = await service.DeleteAsync("test.json");
                if (!deleteResult) return false;

                // Cleanup
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}