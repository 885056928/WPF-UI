using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using WpfControls.Localization;
using WpfControls.Theming;

namespace WpfControls.Demo;

internal sealed record DemoSettings(WpfUiTheme Theme, WpfUiLanguage Language)
{
    private static readonly DemoSettings Default = new(WpfUiTheme.Light, WpfUiLanguage.SimplifiedChinese);

    public static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WPF-UI.Demo", "settings.json");

    public static DemoSettings Load(string path)
    {
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var document = JsonDocument.Parse(stream);
            JsonElement settings = document.RootElement;
            return new DemoSettings(
                ReadEnum(settings, "theme", Default.Theme),
                ReadEnum(settings, "language", Default.Language));
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return Default;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            Trace.TraceWarning("无法读取 Demo 设置，将使用默认值。{0}", exception.Message);
            return Default;
        }
    }

    public void Save(string path)
    {
        string? temporaryPath = null;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string stagingPath = $"{path}.{Guid.NewGuid():N}.tmp";
            using (var stream = File.Open(stagingPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                temporaryPath = stagingPath;
                JsonSerializer.Serialize(stream, new { theme = Theme.ToString(), language = Language.ToString() });
            }

            // 两项设置一起写完再替换，避免读到只写入一半的文件。
            File.Move(stagingPath, path, overwrite: true);
            temporaryPath = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("无法保存 Demo 设置。{0}", exception.Message);
        }
        finally
        {
            if (temporaryPath is not null)
            {
                DeleteTemporaryFile(temporaryPath);
            }
        }
    }

    private static T ReadEnum<T>(JsonElement settings, string name, T defaultValue) where T : struct, Enum
    {
        return settings.ValueKind == JsonValueKind.Object &&
            settings.TryGetProperty(name, out JsonElement property) && property.ValueKind == JsonValueKind.String &&
            Enum.TryParse(property.GetString(), ignoreCase: true, out T value) && Enum.IsDefined(value)
                ? value
                : defaultValue;
    }

    private static void DeleteTemporaryFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("无法清理 Demo 设置临时文件。{0}", exception.Message);
        }
    }
}
