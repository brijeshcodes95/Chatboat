using System.IO;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using BedrockMvcApp.Interface;

public class JsonFileDataProvider : IDataProvider
{
    public string FolderPath { get; }

    public JsonFileDataProvider(string folderPath)
    {
        FolderPath = folderPath;
    }

    public async Task<string> GetDataAsync(string key)
    {
        try
        {
            var filePath = Path.Combine(FolderPath, key + ".json");
            if (!File.Exists(filePath))
                return null;
            return await File.ReadAllTextAsync(filePath);
        }
        catch (Exception ex)
        {
            return $"Error reading file: {ex.Message}";
        }
    }

    public async Task<string> GetAllDataAsync()
    {
        try
        {
            if (!Directory.Exists(FolderPath))
                return null;

            var files = Directory.GetFiles(FolderPath, "*.json");
            var allContents = new List<string>();

            foreach (var file in files)
            {
                var content = await File.ReadAllTextAsync(file);
                allContents.Add(content);
            }

            return string.Join("\n\n", allContents);
        }
        catch (Exception ex)
        {
            return $"Error reading files: {ex.Message}";
        }
    }
}

public class XmlFileDataProvider : IDataProvider
{
    public string FolderPath { get; }

    public XmlFileDataProvider(string folderPath)
    {
        FolderPath = folderPath;
    }

    public async Task<string> GetDataAsync(string key)
    {
        try
        {
            var filePath = Path.Combine(FolderPath, key + ".xml");
            if (!File.Exists(filePath))
                return null;
            return await File.ReadAllTextAsync(filePath);
        }
        catch (Exception ex)
        {
            return $"Error reading file: {ex.Message}";
        }
    }

    public async Task<string> GetAllDataAsync()
    {
        try
        {
            if (!Directory.Exists(FolderPath))
                return null;

            var files = Directory.GetFiles(FolderPath, "*.xml");
            var allContents = new List<string>();

            foreach (var file in files)
            {
                var content = await File.ReadAllTextAsync(file);
                allContents.Add(content);
            }

            return string.Join("\n\n", allContents);
        }
        catch (Exception ex)
        {
            return $"Error reading files: {ex.Message}";
        }
    }
}
