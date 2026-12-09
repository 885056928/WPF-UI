using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace WpfControls.Controls;

/// <summary>
/// 将选中的文件和只读流交给调用方上传，流由控件负责释放。
/// </summary>
public delegate Task FileUploadHandler(
    FileUploadItem file,
    Stream content,
    IProgress<int> progress,
    CancellationToken cancellationToken);

/// <summary>
/// 支持拖拽、文件选择、逐项上传进度和取消的文件上传控件。
/// </summary>
[TemplatePart(Name = DropAreaPartName, Type = typeof(Button))]
public class FileUpload : Control
{
    static FileUpload()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(FileUpload), new FrameworkPropertyMetadata(typeof(FileUpload)));
        CommandManager.RegisterClassCommandBinding(
            typeof(FileUpload),
            new CommandBinding(RemoveFileCommand, OnRemoveFileExecuted));
    }

    public FileUpload()
    {
        Files = new ReadOnlyObservableCollection<FileUploadItem>(files);
        UpdateRulesText();
    }

    private const string DropAreaPartName = "PART_DropArea";
    private const string DefaultExtensions = ".jpg;.jpeg;.png";
    private const long DefaultMaxFileSize = 10L * 1024 * 1024;

    public static readonly DependencyProperty AllowedExtensionsProperty = DependencyProperty.Register(
        nameof(AllowedExtensions), typeof(string), typeof(FileUpload),
        new PropertyMetadata(DefaultExtensions, OnRulesChanged), IsValidExtensions);

    public static readonly DependencyProperty MaxFileSizeBytesProperty = DependencyProperty.Register(
        nameof(MaxFileSizeBytes), typeof(long), typeof(FileUpload),
        new PropertyMetadata(DefaultMaxFileSize, OnRulesChanged), static value => (long)value > 0);

    public static readonly DependencyProperty UploadFileAsyncProperty = DependencyProperty.Register(
        nameof(UploadFileAsync), typeof(FileUploadHandler), typeof(FileUpload), new PropertyMetadata(null));

    private static readonly DependencyPropertyKey RulesTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(RulesText), typeof(string), typeof(FileUpload), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty RulesTextProperty = RulesTextPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey ValidationMessagePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(ValidationMessage), typeof(string), typeof(FileUpload), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValidationMessageProperty = ValidationMessagePropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey IsFileDragOverPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsFileDragOver), typeof(bool), typeof(FileUpload), new PropertyMetadata(false));

    public static readonly DependencyProperty IsFileDragOverProperty = IsFileDragOverPropertyKey.DependencyProperty;

    public static RoutedUICommand RemoveFileCommand { get; } =
        new RoutedUICommand("删除文件", nameof(RemoveFileCommand), typeof(FileUpload));

    private readonly ObservableCollection<FileUploadItem> files = new();
    private readonly SemaphoreSlim uploadGate = new(1, 1);
    private readonly SemaphoreSlim thumbnailGate = new(1, 1);
    private readonly Dictionary<FileUploadItem, CancellationTokenSource> cancellations = new();
    private Button? dropArea;

    public string AllowedExtensions
    {
        get => (string)GetValue(AllowedExtensionsProperty);
        set => SetValue(AllowedExtensionsProperty, value);
    }

    public long MaxFileSizeBytes
    {
        get => (long)GetValue(MaxFileSizeBytesProperty);
        set => SetValue(MaxFileSizeBytesProperty, value);
    }

    public FileUploadHandler? UploadFileAsync
    {
        get => (FileUploadHandler?)GetValue(UploadFileAsyncProperty);
        set => SetValue(UploadFileAsyncProperty, value);
    }

    public string RulesText => (string)GetValue(RulesTextProperty);

    public string ValidationMessage => (string)GetValue(ValidationMessageProperty);

    public bool IsFileDragOver => (bool)GetValue(IsFileDragOverProperty);

    public ReadOnlyObservableCollection<FileUploadItem> Files { get; }

    public override void OnApplyTemplate()
    {
        if (dropArea is not null)
        {
            dropArea.Click -= OnChooseFiles;
            dropArea.PreviewDragEnter -= OnDragOverArea;
            dropArea.PreviewDragOver -= OnDragOverArea;
            dropArea.PreviewDragLeave -= OnDragLeaveArea;
            dropArea.PreviewDrop -= OnDropFiles;
        }

        SetValue(IsFileDragOverPropertyKey, false);
        base.OnApplyTemplate();
        dropArea = GetTemplateChild(DropAreaPartName) as Button;
        if (dropArea is not null)
        {
            dropArea.Click += OnChooseFiles;
            dropArea.PreviewDragEnter += OnDragOverArea;
            dropArea.PreviewDragOver += OnDragOverArea;
            dropArea.PreviewDragLeave += OnDragLeaveArea;
            dropArea.PreviewDrop += OnDropFiles;
        }
    }

    /// <summary>
    /// 在界面线程添加一批文件，等待本批有效文件完成上传、失败或取消。
    /// </summary>
    public Task AddFilesAsync(IEnumerable<string> filePaths)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(filePaths);
        FileUploadHandler? upload = UploadFileAsync;
        if (upload is null)
        {
            SetValue(ValidationMessagePropertyKey, "请先配置上传处理函数。");
            return Task.CompletedTask;
        }

        var extensions = new HashSet<string>(ParseExtensions(AllowedExtensions), StringComparer.OrdinalIgnoreCase);
        var paths = new HashSet<string>(files.Select(file => file.FullPath), StringComparer.OrdinalIgnoreCase);
        var added = new List<FileUploadItem>();
        var errors = new List<string>();

        foreach (string filePath in filePaths)
        {
            FileUploadItem? item = CreateFileItem(filePath, extensions, errors);
            if (item is null)
            {
                continue;
            }

            if (!paths.Add(item.FullPath))
            {
                errors.Add($"{item.Name}：已在上传列表中。");
                continue;
            }

            cancellations.Add(item, new CancellationTokenSource());
            files.Add(item);
            added.Add(item);
        }

        SetValue(ValidationMessagePropertyKey, string.Join(Environment.NewLine, errors));
        if (added.Count == 0)
        {
            return Task.CompletedTask;
        }

        // 即使外部在没有同步上下文的界面线程调用，也在 Dispatcher 上登记本批任务。
        return Dispatcher.InvokeAsync(() => Task.WhenAll(added.Select(file => ProcessQueuedFileAsync(file, upload)))).Task.Unwrap();
    }

    /// <summary>
    /// 从列表移除该文件。若正在上传，同时请求取消。
    /// </summary>
    public void RemoveFile(FileUploadItem file)
    {
        VerifyAccess();
        if (!files.Remove(file) || !cancellations.TryGetValue(file, out CancellationTokenSource? cancellation))
        {
            return;
        }

        bool wasPendingOrUploading = file.State is FileUploadState.Pending or FileUploadState.Uploading;
        if (wasPendingOrUploading)
        {
            file.SetState(FileUploadState.Canceled);
        }

        try
        {
            cancellation.Cancel();
        }
        catch (AggregateException exception)
        {
            if (wasPendingOrUploading)
            {
                file.SetState(FileUploadState.Canceled, exception);
            }

            SetValue(ValidationMessagePropertyKey, $"{file.Name}：通知上传函数取消时出错。");
        }
    }

    private async void OnChooseFiles(object sender, RoutedEventArgs e)
    {
        string filter = string.Join(";", ParseExtensions(AllowedExtensions).Select(extension => "*" + extension));
        var picker = new OpenFileDialog
        {
            Title = "选择要上传的文件",
            CheckFileExists = true,
            Multiselect = true,
            Filter = $"支持的文件|{filter}"
        };

        bool? confirmed;
        try
        {
            Window? owner = Window.GetWindow(this);
            confirmed = owner is null ? picker.ShowDialog() : picker.ShowDialog(owner);
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            SetValue(ValidationMessagePropertyKey, "无法打开文件选择窗口。");
            return;
        }

        if (confirmed == true)
        {
            await AddFilesAsync(picker.FileNames);
        }
    }

    private void OnDragOverArea(object sender, DragEventArgs e)
    {
        e.Handled = true;
        bool canDrop;
        try
        {
            canDrop = CanDropFiles(e);
        }
        catch (ExternalException)
        {
            canDrop = false;
        }

        SetValue(IsFileDragOverPropertyKey, canDrop);
        e.Effects = canDrop ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private void OnDragLeaveArea(object sender, DragEventArgs e)
    {
        SetValue(IsFileDragOverPropertyKey, false);
    }

    private async void OnDropFiles(object sender, DragEventArgs e)
    {
        SetValue(IsFileDragOverPropertyKey, false);
        e.Handled = true;
        e.Effects = DragDropEffects.None;

        string[]? paths;
        try
        {
            paths = CanDropFiles(e) ? e.Data.GetData(DataFormats.FileDrop) as string[] : null;
        }
        catch (ExternalException)
        {
            SetValue(ValidationMessagePropertyKey, "无法读取拖入的文件。");
            return;
        }

        if (paths is { Length: > 0 })
        {
            e.Effects = DragDropEffects.Copy;
            await AddFilesAsync(paths);
        }
    }

    private static bool CanDropFiles(DragEventArgs e)
    {
        return (e.AllowedEffects & DragDropEffects.Copy) != 0 && e.Data.GetDataPresent(DataFormats.FileDrop);
    }

    private FileUploadItem? CreateFileItem(string path, HashSet<string> extensions, List<string> errors)
    {
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists)
            {
                errors.Add($"{file.Name}：文件不存在或无法读取。");
            }
            else if (!extensions.Contains(file.Extension))
            {
                errors.Add($"{file.Name}：文件类型不受支持。");
            }
            else if (file.Length > MaxFileSizeBytes)
            {
                errors.Add($"{file.Name}：超过单文件大小限制。");
            }
            else
            {
                return new FileUploadItem(file);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            errors.Add("无法读取所选文件的信息。");
        }

        return null;
    }

    private async Task ProcessQueuedFileAsync(FileUploadItem file, FileUploadHandler upload)
    {
        using CancellationTokenSource cancellation = cancellations[file];
        CancellationToken token = cancellation.Token;
        try
        {
            await Task.WhenAll(LoadThumbnailAsync(file, token), UploadQueuedFileAsync(file, upload, token));
        }
        finally
        {
            cancellations.Remove(file);
        }
    }

    private async Task LoadThumbnailAsync(FileUploadItem file, CancellationToken token)
    {
        try
        {
            // 图片解码会同步读取文件，单独在后台逐张处理，避免阻塞界面或等待上传队列。
            await thumbnailGate.WaitAsync(token);
            try
            {
                BitmapSource? thumbnail = await Task.Run(() => FileUploadThumbnail.Load(file, token), token);
                if (thumbnail is not null && !token.IsCancellationRequested)
                {
                    file.SetThumbnail(thumbnail);
                }
            }
            finally
            {
                thumbnailGate.Release();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return;
        }
    }

    private async Task UploadQueuedFileAsync(FileUploadItem file, FileUploadHandler upload, CancellationToken token)
    {
        try
        {
            // 排队时也可取消，整批被删除后无需等其他批次上传结束。
            await uploadGate.WaitAsync(token);
            try
            {
                await UploadFileContentsAsync(file, upload, token);
            }
            finally
            {
                uploadGate.Release();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            if (file.State != FileUploadState.Canceled)
            {
                file.SetState(FileUploadState.Canceled);
            }
        }
        catch (Exception exception)
        {
            if (file.State != FileUploadState.Canceled)
            {
                file.SetState(FileUploadState.Failed, exception);
            }
        }
    }

    private static async Task UploadFileContentsAsync(FileUploadItem file, FileUploadHandler upload, CancellationToken token)
    {
        file.SetState(FileUploadState.Uploading);
        token.ThrowIfCancellationRequested();

        var progress = new Progress<int>(value =>
        {
            if (file.State == FileUploadState.Uploading && !token.IsCancellationRequested)
            {
                file.ReportProgress(value);
            }
        });
        await using (var content = new FileStream(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 65536, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            // 等待上传期间的文件大小可能变化，打开后的流必须仍符合入队时的检查。
            if (content.Length != file.SizeBytes)
            {
                throw new IOException("文件大小在等待期间已变化，请重新选择。");
            }

            await upload(file, content, progress, token);
        }

        token.ThrowIfCancellationRequested();
        file.ReportProgress(100);
        // 进度通知可能触发同步删除，通知返回后再确认最终状态。
        token.ThrowIfCancellationRequested();
        file.SetState(FileUploadState.Completed);
    }

    private static void OnRemoveFileExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (e.Parameter is FileUploadItem file)
        {
            ((FileUpload)sender).RemoveFile(file);
            e.Handled = true;
        }
    }

    private static bool IsValidExtensions(object value)
    {
        string[] extensions = value is string text ? ParseExtensions(text) : [];
        return extensions.Length > 0 && extensions.All(extension =>
            extension.Length > 1 && extension.Skip(1).All(char.IsLetterOrDigit));
    }

    private static string[] ParseExtensions(string text)
    {
        return text.Split([';', ','], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(extension => extension.StartsWith('.') ? extension : "." + extension)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static void OnRulesChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((FileUpload)sender).UpdateRulesText();
    }

    private void UpdateRulesText()
    {
        string extensions = string.Join("、", ParseExtensions(AllowedExtensions)
            .Select(extension => extension[1..].ToUpperInvariant()));
        SetValue(RulesTextPropertyKey, $"{extensions} · 单文件 ≤ {FileUploadItem.FormatSize(MaxFileSizeBytes)}");
    }
}
