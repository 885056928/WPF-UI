using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Media.Imaging;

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
    internal FileUploadItem(FileInfo file)
    {
        Name = file.Name;
        FullPath = file.FullName;
        SizeBytes = file.Length;
    }

    private const long BytesPerKilobyte = 1024;

    public string Name { get; }

    public string FullPath { get; }

    public long SizeBytes { get; }

    public string SizeText => FormatSize(SizeBytes);

    public BitmapSource? Thumbnail { get; private set; }

    public int Progress { get; private set; }

    public FileUploadState State { get; private set; }

    public Exception? Error { get; private set; }

    public string StatusText => State switch
    {
        FileUploadState.Uploading => "上传中",
        FileUploadState.Completed => "已完成",
        FileUploadState.Failed => "上传失败",
        FileUploadState.Canceled => "已取消",
        _ => "待上传"
    };

    public event PropertyChangedEventHandler? PropertyChanged;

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

    internal static string FormatSize(long bytes)
    {
        const long bytesPerMegabyte = BytesPerKilobyte * BytesPerKilobyte;
        if (bytes >= bytesPerMegabyte)
        {
            return $"{(double)bytes / bytesPerMegabyte:0.##} MB";
        }

        if (bytes >= BytesPerKilobyte)
        {
            return $"{(double)bytes / BytesPerKilobyte:0.##} KB";
        }

        return $"{bytes} B";
    }
}
