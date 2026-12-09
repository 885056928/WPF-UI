using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows.Media.Imaging;
using WpfControls.Localization;

namespace WpfControls.Controls;

public enum FileUploadState
{
    Pending,
    Uploading,
    Completed,
    Failed,
    Canceled
}

public sealed class FileUploadItem : INotifyPropertyChanged
{
    internal FileUploadItem(FileInfo file, CultureInfo culture)
    {
        Name = file.Name;
        FullPath = file.FullName;
        SizeBytes = file.Length;
        Culture = culture;
    }

    private const long BytesPerKilobyte = 1024;

    public string Name { get; }

    public string FullPath { get; }

    public long SizeBytes { get; }

    public string SizeText => FormatSize(SizeBytes, Culture);

    public BitmapSource? Thumbnail { get; private set; }

    public int Progress { get; private set; }

    public FileUploadState State { get; private set; }

    public Exception? Error { get; private set; }

    public string StatusText => WpfUiLanguageDictionary.GetText(State switch
    {
        FileUploadState.Uploading => "UploadUploading",
        FileUploadState.Completed => "UploadCompleted",
        FileUploadState.Failed => "UploadFailed",
        FileUploadState.Canceled => "UploadCanceled",
        _ => "UploadPending"
    }, Culture);

    internal CultureInfo Culture { get; private set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    internal void SetCulture(CultureInfo culture)
    {
        Culture = culture;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusText)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SizeText)));
    }

    internal void SetThumbnail(BitmapSource thumbnail)
    {
        Thumbnail = thumbnail;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Thumbnail)));
    }

    internal void ReportProgress(int value)
    {
        int updated = Math.Clamp(value, Progress, 100);
        if (updated != Progress)
        {
            Progress = updated;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Progress)));
        }
    }

    internal void SetState(FileUploadState state, Exception? error = null)
    {
        State = state;
        Error = error;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(State)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(StatusText)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Error)));
    }

    internal static string FormatSize(long bytes, CultureInfo culture)
    {
        const long bytesPerMegabyte = BytesPerKilobyte * BytesPerKilobyte;
        if (bytes >= bytesPerMegabyte)
        {
            return string.Create(culture, $"{(double)bytes / bytesPerMegabyte:0.##} MB");
        }

        if (bytes >= BytesPerKilobyte)
        {
            return string.Create(culture, $"{(double)bytes / BytesPerKilobyte:0.##} KB");
        }

        return string.Create(culture, $"{bytes} B");
    }
}
