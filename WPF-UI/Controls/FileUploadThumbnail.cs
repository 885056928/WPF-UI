using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media.Imaging;

namespace WpfControls.Controls;

internal static class FileUploadThumbnail
{
    private const int MaxPixelSize = 96;

    public static BitmapSource? Load(FileUploadItem file, CancellationToken token)
    {
        try
        {
            token.ThrowIfCancellationRequested();
            using var content = File.OpenRead(file.FullPath);
            if (content.Length != file.SizeBytes)
            {
                return null;
            }

            var decoder = BitmapDecoder.Create(content, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            BitmapFrame frame = decoder.Frames[0];
            bool isLandscape = frame.PixelWidth >= frame.PixelHeight;
            int longestSide = Math.Max(frame.PixelWidth, frame.PixelHeight);
            token.ThrowIfCancellationRequested();
            content.Position = 0;

            var thumbnail = new BitmapImage();
            thumbnail.BeginInit();
            thumbnail.CacheOption = BitmapCacheOption.OnLoad;
            thumbnail.StreamSource = content;

            // 只限制长边，缩小解码结果的同时保留原图宽高比。
            if (longestSide > MaxPixelSize)
            {
                if (isLandscape)
                {
                    thumbnail.DecodePixelWidth = MaxPixelSize;
                }
                else
                {
                    thumbnail.DecodePixelHeight = MaxPixelSize;
                }
            }

            thumbnail.EndInit();
            thumbnail.Freeze();
            return thumbnail;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or FormatException or NotSupportedException or ExternalException or ArgumentException or InvalidOperationException)
        {
            // 预览属于可选信息，无法解码的文件仍走原来的上传校验和流程。
            return null;
        }
    }
}
