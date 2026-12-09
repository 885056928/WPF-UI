using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using WpfControls.Controls;

namespace WpfControls.Demo.ViewModels;

public class FileUploadSampleViewModel
{
    public FileUploadSampleViewModel()
    {
        UploadFileAsync = ReadLocalFileAsync;
    }

    #region 属性

    public FileUploadHandler UploadFileAsync { get; }

    #endregion

    #region 方法

    private static async Task ReadLocalFileAsync(FileUploadItem file, Stream content, IProgress<int> progress,
        CancellationToken cancellationToken)
    {
        // 用实际读到的字节数更新进度，演示文件传输时的行为。
        var buffer = new byte[64 * 1024];
        long totalRead = 0;
        int bytesRead;
        while ((bytesRead = await content.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
        {
            totalRead += bytesRead;
            progress.Report((int)(100d * totalRead / file.SizeBytes));
        }
    }

    #endregion
}
