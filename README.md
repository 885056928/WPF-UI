# WPF 自定义控件库

用于个人 WPF 项目的可复用控件库，目标框架为 `net10.0-windows`。演示程序使用紧凑的左侧菜单选择控件，右侧显示对应的可交互示例。

## 构建与运行

在 Windows 上安装 .NET 10 SDK，或使用支持以 .NET 10 为目标的较新 SDK。运行演示需要 .NET 10 Desktop Runtime。

在解决方案目录执行以下命令。

```powershell
dotnet build .\WPF-UI.sln
dotnet run --project .\WPF-UI.Demo\WPF-UI.Demo.csproj
```

使用 Visual Studio 时，打开 `WPF-UI.sln`，将 `WPF-UI.Demo` 设为启动项目。

## 项目布局

| 目录或文件 | 用途 |
| --- | --- |
| `WPF-UI/Controls/` | 控件类与交互逻辑，也可存放固定布局的 `UserControl`。 |
| `WPF-UI/Themes/Generic.xaml` | 可换模板控件的默认样式入口。 |
| `WPF-UI/Themes/Controls/` | 按控件命名的默认样式字典，由 `Generic.xaml` 引入。 |
| `WPF-UI.Demo/Views/Samples/` | 控件演示页，由演示主窗口的左侧菜单提供入口。 |
| `WPF-UI.Demo/ViewModels/` | 演示需要的绑定数据、命令和交互状态。 |

演示程序通过项目引用使用控件库。其他目标框架兼容的 WPF 项目可同样添加对 `WPF-UI/WPF-UI.csproj` 的项目引用。

控件库生成 `WPF-UI.dll`。在 XAML 中使用 `assembly=WPF-UI` 引用该程序集。

## 新增控件

1. 确定控件用途、公开属性、默认值和边界行为，再选择样式、`UserControl` 或可换模板的控件。
2. 将控件实现放进 `Controls/`。可换模板的控件使用同名或与同类控件共用的样式字典，统一由 `Themes/Generic.xaml` 引入。原生控件的可选样式可按需放进独立的 `Styles/` 目录。
3. 添加演示页，并在 `WPF-UI.Demo/MainWindow.xaml` 的侧边菜单中注册对应演示页。根据控件用途展示默认用法、数据绑定和关键边界。
4. 构建解决方案并运行演示页，检查默认样式、相关交互和 WPF 绑定输出。
5. 更新 README 中的控件清单，记录用法、默认值和兼容性相关约定。

## 控件清单

### NumericUpDown

可直接输入的数值控件，支持按钮和方向键步进。在演示程序左侧选择 **数值输入框**，可用输入框和滑块验证双向绑定。

```xml
<controls:NumericUpDown xmlns:controls="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                        Minimum="-10"
                        Maximum="10"
                        SmallChange="0.25"
                        Value="{Binding Setpoint}" />
```

| 属性 | 默认值 | 行为 |
| --- | --- | --- |
| `Minimum` | `0` | 数值下限。 |
| `Maximum` | `100` | 数值上限。有效上限至少等于下限。 |
| `SmallChange` | `1` | 按钮或 ↑ / ↓ 每次调整的步长，可设为非负有限数，支持小数。 |
| `Value` | `0` | 当前 `double` 数值，受上下限约束。绑定默认双向。 |

- Enter 或移出焦点时提交输入。超出范围的数值取相应的边界值。
- 空白、无法解析或非有限的输入会恢复为当前值。编辑中可用 Esc 恢复；按钮和 ↑ / ↓ 会在输入的数值上步进。
- 自定义模板可提供 `PART_TextBox`（`TextBox`）、`PART_DecreaseButton` 和 `PART_IncreaseButton`（`ButtonBase`），以保留相应交互。将步进按钮设为 `Focusable="False"`，可保留输入焦点，并在一次步进中直接提交最终值。

### FloatingLabelTextBox

带圆角描边和浮动标签的文本输入框。设置 `Label` 指定字段名称，使用原生 `Text` 属性读写或绑定文本。

```xml
<controls:FloatingLabelTextBox xmlns:controls="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                               Label="姓名"
                               Text="{Binding Name, UpdateSourceTrigger=PropertyChanged}" />
```

- 文本为空且失焦时，显示浅色圆角描边，标签位于输入框内。
- 聚焦或文本非空时，描边变为青绿色，标签平滑缩小并移到上边框的缺口。清空后标签在聚焦期间保持浮起，移出焦点后再平滑放大并回到框内。
- `Label` 支持数据绑定。给 `Label` 留空时，控件会收起标签区域。

在演示程序左侧选择 **浮动标签输入框**，可以分别尝试空输入框和已有内容的输入框。

### FloatingLabelPasswordBox

带浮动标签的密码输入框，与 `FloatingLabelTextBox` 共用圆角描边和标签动画。输入时默认遮挡，点击右侧眼睛图标切换，切换后可继续编辑。闭眼表示密码已遮挡，睁眼表示密码可见。

```xml
<controls:FloatingLabelPasswordBox xmlns:controls="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                                   Label="密码" />
```

- `Password` 用于读取或设置密码，`PasswordChanged` 通知内容变化。
- `SecurePassword` 返回原生密码的副本，调用方负责释放。读取 `Password` 会创建明文字符串。
- 重新隐藏、控件从界面移除或更换模板时，明文编辑器会清空，密码值仍保留。

在演示程序左侧选择 **密码输入框**，可尝试遮挡输入、显示和重新隐藏。

### FileUpload

虚线区域支持拖拽和点击多选文件，并提前显示文件限制。默认接受 `.jpg`、`.jpeg`、`.png`，单文件最大 10 MB（10 × 1024 × 1024 字节）。两种入口共用扩展名、大小和重复文件校验。

```xml
<controls:FileUpload xmlns:controls="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                     AllowedExtensions=".jpg;.jpeg;.png"
                     MaxFileSizeBytes="10485760"
                     UploadFileAsync="{Binding UploadFileAsync}" />
```

- `AllowedExtensions` 用逗号或分号分隔扩展名，`MaxFileSizeBytes` 以字节为单位。修改限制会同步更新上传区提示。
- 将接入方的 `FileUploadHandler` 绑定到 `UploadFileAsync`。控件依次提供文件信息、只读文件流、进度回调（0–100）和取消令牌。请在回调完成前使用文件流，并把取消令牌传给传输操作。
- 可解码的图片会在文件名左侧显示缩略图，排队中的图片也可预览。无法预览的文件继续按原有上传流程处理。
- `Files` 提供每个文件的缩略图、进度、状态及失败信息。删除按钮移除列表中的记录，对正在上传的文件请求取消。

在演示程序左侧选择 **拖拽上传**。示例通过读取所选本地文件展示进度，实际服务端传输由接入方实现。

### 日期选择器

在演示程序左侧选择 **日期选择器**，可体验两种模式。

| 控件 | 选择方式 | 双向绑定属性 |
| --- | --- | --- |
| `DateRangePicker` | 并排查看连续两个月，可在任一侧点选起止日。日期自动排序并包含两个端点，两次选择同一天可得到单日范围。 | `SelectedRange`（`DateRange?`） |
| `DateTimePicker` | 选择日期和时、分、秒，按 **确定** 应用，按 **取消** 保留上次结果。 | `SelectedDateTime`（`DateTime?`） |

```xml
<StackPanel xmlns:controls="clr-namespace:WpfControls.Controls;assembly=WPF-UI">
    <controls:DateRangePicker SelectedRange="{Binding BookingRange}" />
    <controls:DateTimePicker SelectedDateTime="{Binding AppointmentTime}" />
</StackPanel>
```

双月视图的左上角保留上个月按钮，右上角保留下个月按钮。点击任一按钮，两侧同时翻月并保留已点选的起始日。

点选起始日后，将鼠标移到任一侧的另一日期即可用浅绿色预览两日之间的范围。鼠标离开日历后只标记起始日，点击第二个日期后确认并更新 `SelectedRange`。已确认范围的起止日用深绿色圆形和白字标记，中间日期用浅绿色连接。单日范围显示一个深绿色标记。关闭尚未选完的范围时，保留上次结果。

日期时间按输入的本地钟面值返回，`DateTime.Kind` 为 `Unspecified`。

### 搜索框（SearchBox）

`SearchBox` 在文字左侧显示放大镜，浮动标签与输入文字共用左侧起点。演示程序左侧的 **搜索框** 提供城市名称和英文拼写示例。

```xml
<controls:SearchBox Label="搜索城市"
                    SuggestionsSource="{Binding Cities}"
                    Text="{Binding Query, UpdateSourceTrigger=PropertyChanged}" />
```

- `SuggestionsSource` 接受 `IEnumerable<string>`，支持绑定 `ObservableCollection<string>`。输入时按包含关系匹配，英文忽略大小写。每个候选项中命中关键词的文字会用绿色粗体标出。
- 点击候选项或用方向键选中后按 Enter，即可补全 `Text`。按 Esc 收起列表并保留已输入的内容。无匹配时可继续输入任意文本。
- 输入有内容时，点击右侧的 **×** 可清空 `Text` 并收起候选列表，光标留在输入框内。空内容和只读状态会隐藏清空按钮。
