# WPF 自定义控件库

用于个人 WPF 项目的可复用控件库，目标框架为 `net10.0-windows`。Demo 提供按用途分组的控件目录、搜索和可交互示例。

各控件的 XAML 用法、属性说明和演示截图见 [Wiki 使用指南](https://github.com/885056928/WPF-UI/wiki)。

## 构建与运行

在 Windows 上安装 .NET 10 SDK，或使用支持以 .NET 10 为目标的较新 SDK。运行演示需要 .NET 10 Desktop Runtime。

在解决方案目录执行以下命令。

```powershell
dotnet build .\WPF-UI.sln
dotnet run --project .\WPF-UI.Demo\WPF-UI.Demo.csproj
```

使用 Visual Studio 时，打开 `WPF-UI.sln`，将 `WPF-UI.Demo` 设为启动项目。

Demo 默认窗口尺寸为 1040 × 720（WPF 设备无关单位）。左侧目录分为输入控件、按钮控件、日期选择器、文件上传和数据显示，目录可独立滚动。搜索支持中英文名称、分类名称和控件类型名。点击结果可定位到该控件，按 Enter 打开第一条结果。主题和语言在顶栏切换。

每个控件都有 **实时预览**、**复制 XAML** 和 **打开 Wiki**。输入控件、按钮控件和日期选择器各自共用一个分组页，点击左侧控件名可跳到对应示例。复制的代码包含 `UI` 命名空间和示例初始值，预览中输入的密码、文件路径等内容不会写入代码。搜索框示例自带候选项，上传示例需要在 ViewModel 中提供 `UploadFileAsync` 回调。

## 多语言

首次启动 Demo 时使用**简体中文**，可在顶栏的**语言**下拉框切换为 **English**。菜单、控件提示、日历月份及星期、已有上传状态和校验信息会即时更新，当前输入、选中值和主题保持不变。

自己的 WPF 项目可在窗口或应用资源中合并 `WpfUiLanguageDictionary`。控件使用当前语言的内置文案，窗口也可绑定字典的语言资源，以便原生元素使用对应的文化设置。

```csharp
using WpfControls.Localization;

var languageResources = new WpfUiLanguageDictionary();
Resources.MergedDictionaries.Add(languageResources);
SetResourceReference(LanguageProperty, WpfUiLanguageDictionary.LanguageKey);
languageResources.Language = WpfUiLanguage.English;
```

业务提供的 `Label`、`Content` 等可用 `{localization:LocalizedText MyLabel}` 绑定自己的资源键，其中 `localization` 指向 `clr-namespace:WpfControls.Localization;assembly=WPF-UI`。构造 `WpfUiLanguageDictionary` 时可传入业务 `.resx` 的 `ResourceManager`，Demo 使用同样的方式加载演示文案。

## 主题

首次启动 Demo 时使用 **明亮**。在顶栏的 **主题** 下拉框，可切换到深灰色的 **工业灰** 或接近黑色的 **暗夜**。切换时保留当前页面的输入和选中值。

切换主题或语言后，Demo 会将两项设置保存到当前 Windows 用户的 `%LOCALAPPDATA%\WPF-UI.Demo\settings.json`，下次启动自动恢复。设置缺失或无效时，对应项使用默认值。

在自己的 WPF 项目里，可以将 `WpfControls.Theming.WpfUiThemeDictionary` 加到窗口或应用的资源中。保留该实例，修改 `Theme` 即可切换配色。

```csharp
using WpfControls.Theming;

var themeResources = new WpfUiThemeDictionary { Theme = WpfUiTheme.Night };
Resources.MergedDictionaries.Add(themeResources);

// 切回明亮主题。
themeResources.Theme = WpfUiTheme.Light;
```

将字典加入窗口的 `Resources` 时只会影响该窗口。要让所有窗口共用主题，将字典加入 `Application.Current.Resources`。

代码中使用 `WpfUiTheme.Light`、`WpfUiTheme.IndustrialDark` 和 `WpfUiTheme.Night` 分别选择明亮、工业灰和暗夜。

## 项目布局

| 目录或文件 | 用途 |
| --- | --- |
| `WPF-UI/Controls/` | 控件类与交互逻辑，也可存放固定布局的 `UserControl`。 |
| `WPF-UI/Themes/Generic.xaml` | 可换模板控件的默认样式入口。 |
| `WPF-UI/Themes/Controls/` | 按控件命名的默认样式字典，由 `Generic.xaml` 引入。 |
| `WPF-UI.Demo/Views/Samples/` | 控件演示页。`SampleSection` 统一预览和操作区，`SampleXaml.cs` 提供可复制的示例。 |
| `WPF-UI.Demo/DemoCatalog.cs` | 演示目录项及其分类、名称、控件类型和示例位置，供导航与搜索共用。 |
| `WPF-UI.Demo/ViewModels/` | 演示需要的绑定数据、命令和交互状态。 |
| `WPF-UI.Demo/Assets/DemoIcon.ico` | Demo 主窗口与 Windows 可执行文件共用的多尺寸图标，采用青绿色圆角底和白色 `UI` 字标。 |

演示程序通过项目引用使用控件库。其他目标框架兼容的 WPF 项目可同样添加对 `WPF-UI/WPF-UI.csproj` 的项目引用。

控件库生成 `WPF-UI.dll`。控件库样式、Demo 和 Wiki 的 XAML 统一使用 `UI` 前缀。应用项目引用控件库后，声明为 `xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"`。

## 新增控件

1. 确定控件用途、公开属性、默认值和边界行为，再选择样式、`UserControl` 或可换模板的控件。
2. 将控件实现放进 `Controls/`。可换模板的控件使用同名或与同类控件共用的样式字典，统一由 `Themes/Generic.xaml` 引入。原生控件的可选样式可按需放进独立的 `Styles/` 目录。
3. 在 `WPF-UI.Demo/DemoCatalog.cs` 注册控件目录项，用 `SampleSection` 承载交互预览，在 `SampleXaml.cs` 添加对应片段。分组页的示例名称应与目录中的 `SectionName` 一致。新增页面时，将其加入 `MainWindow.xaml` 的内容资源。
4. 构建解决方案并运行演示页，检查导航定位、交互、绑定、复制的 XAML 和以控件类型名命名的 Wiki 页面。
5. 更新 README 中的控件清单，记录用法、默认值和兼容性相关约定。

## 控件清单

在演示程序左侧的 **输入控件** 分类中选择示例，可直接定位到同页的对应分组。分组以浅灰细线分隔。手机号和验证码并排放在浮动标签输入框组。

### [FloatingLabelTextBox](https://github.com/885056928/WPF-UI/wiki/FloatingLabelTextBox)

带圆角描边和浮动标签的文本输入框。设置 `Label` 指定字段名称，使用原生 `Text` 属性读写或绑定文本。

```xml
<UI:FloatingLabelTextBox xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                               Label="姓名"
                               Text="{Binding Name, UpdateSourceTrigger=PropertyChanged}" />
```

- 文本为空且失焦时，显示浅色圆角描边，标签位于输入框内。
- 聚焦或文本非空时，描边变为青绿色，标签平滑缩小并移到上边框的缺口。清空后标签在聚焦期间保持浮起，移出焦点后再平滑放大并回到框内。
- `Label` 支持数据绑定。给 `Label` 留空时，控件会收起标签区域。

**输入控件** 页包含空白的验证码输入框和预填的手机号输入框。

### [FloatingLabelPasswordBox](https://github.com/885056928/WPF-UI/wiki/FloatingLabelPasswordBox)

带浮动标签的密码输入框，与 `FloatingLabelTextBox` 共用圆角描边和标签动画。输入时默认遮挡，点击右侧眼睛图标切换，切换后可继续编辑。闭眼表示密码已遮挡，睁眼表示密码可见。

```xml
<UI:FloatingLabelPasswordBox xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                                   Label="密码" />
```

- `Password` 用于读取或设置密码，`PasswordChanged` 通知内容变化。
- `SecurePassword` 返回原生密码的副本，调用方负责释放。读取 `Password` 会创建明文字符串。
- 重新隐藏、控件从界面移除或更换模板时，明文编辑器会清空，密码值仍保留。

在 **输入控件** 页可尝试遮挡输入、显示和重新隐藏密码。

### [FileUpload](https://github.com/885056928/WPF-UI/wiki/FileUpload)

虚线区域支持拖拽和点击多选文件，并提前显示文件限制。默认接受 `.jpg`、`.jpeg`、`.png`，单文件最大 10 MB（10 × 1024 × 1024 字节）。两种入口共用扩展名、大小和重复文件校验。

```xml
<UI:FileUpload xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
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

在演示程序左侧的 **日期选择器** 分类中，可选择日期范围或日期和时间示例。

| 控件 | 选择方式 | 双向绑定属性 |
| --- | --- | --- |
| [`DateRangePicker`](https://github.com/885056928/WPF-UI/wiki/DateRangePicker) | 并排查看连续两个月，可在任一侧点选起止日。日期自动排序并包含两个端点，两次选择同一天可得到单日范围。 | `SelectedRange`（`DateRange?`） |
| [`DateTimePicker`](https://github.com/885056928/WPF-UI/wiki/DateTimePicker) | 选择日期和时、分、秒，按 **确定** 应用，按 **取消** 保留上次结果。 | `SelectedDateTime`（`DateTime?`） |

```xml
<StackPanel xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI">
    <UI:DateRangePicker SelectedRange="{Binding BookingRange}" />
    <UI:DateTimePicker SelectedDateTime="{Binding AppointmentTime}" />
</StackPanel>
```

双月视图的左上角保留上个月按钮，右上角保留下个月按钮。点击任一按钮，两侧同时翻月并保留已点选的起始日。

点选起始日后，将鼠标移到任一侧的另一日期即可用浅绿色预览两日之间的范围。鼠标离开日历后只标记起始日，点击第二个日期后确认并更新 `SelectedRange`。已确认范围的起止日用深绿色圆形和白字标记，中间日期用浅绿色连接。单日范围显示一个深绿色标记。关闭尚未选完的范围时，保留上次结果。

日期时间按输入的本地钟面值返回，`DateTime.Kind` 为 `Unspecified`。

### [搜索框（SearchBox）](https://github.com/885056928/WPF-UI/wiki/SearchBox)

`SearchBox` 在文字左侧显示放大镜，浮动标签与输入文字共用左侧起点。**输入控件** 页提供城市名称和英文拼写示例。

```xml
<UI:SearchBox Label="搜索城市"
                    SuggestionsSource="{Binding Cities}"
                    Text="{Binding Query, UpdateSourceTrigger=PropertyChanged}" />
```

- `SuggestionsSource` 接受 `IEnumerable<string>`，支持绑定 `ObservableCollection<string>`。输入时按包含关系匹配，英文忽略大小写。每个候选项中命中关键词的文字会用绿色粗体标出。
- 点击候选项或用方向键选中后按 Enter，即可补全 `Text`。按 Esc 收起列表并保留已输入的内容。无匹配时可继续输入任意文本。
- 输入有内容时，点击右侧的 **×** 可清空 `Text` 并收起候选列表，光标留在输入框内。空内容和只读状态会隐藏清空按钮。

### [滑块（AnimatedSlider）](https://github.com/885056928/WPF-UI/wiki/AnimatedSlider)

在 Demo 左侧选择 **输入控件 → 滑块**。拖动时，轨道填充、滑钮和数值气泡共用一个显示值，每次更新都从当前帧开始，使用 120 毫秒的二次缓出动画。

```xml
<UI:AnimatedSlider xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                         Minimum="0" Maximum="100" TickFrequency="10"
                         SmallChange="10" LargeChange="10"
                         Value="{Binding Volume}" />
```

横向轨道下方显示刻度和最小值、最大值，竖直布局时显示在轨道左侧。Demo 的范围为 0 到 100，间隔为 10。用 `TickFrequency` 设置等间隔刻度，或用 `Ticks` 指定刻度值。

按住滑钮拖动时，滑钮可停在任意两个刻度之间。松手后默认平滑吸附到最近刻度，点击轨道时直接以最近刻度为目标。设置 `IsSnapToTickEnabled="False"` 后，松手时保留连续值。

离滑钮当前显示位置最近的刻度用绿色高亮，其余刻度保持灰色。高亮随滑钮的过渡动画切换。

`Value` 支持双向绑定，并在操作时立即更新。气泡显示动画中的数值，最多保留两位小数。方向键可调整滑块数值。

### [数字滚动标签（RollingNumberLabel）](https://github.com/885056928/WPF-UI/wiki/RollingNumberLabel)

`RollingNumberLabel` 可绑定整数 `Value` 或小数 `DecimalValue`。设置 `DecimalPlaces` 可保留 0 至 28 位小数，默认 0 位。显示值按位数舍入并补齐末尾的零，`DecimalValue` 为空时使用 `Value`。

```xml
<UI:RollingNumberLabel xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                             DecimalValue="{Binding Amount}" DecimalPlaces="2" Width="160" />
```

数值改变时，数字沿纵向滚动，以 500 毫秒的三次缓出曲线减速到目标值。小数点独立显示，连续更新从当前滚动位置继续。小数显示默认右对齐，指定控件宽度可在整数位进位或缩减时固定小数点的水平位置。

在 Demo 左侧选择 **数据显示 → 数字滚动标签**，点击 **增加** 或 **减少** 可试用两位小数滚动。

### [仪表盘（Gauge）](https://github.com/885056928/WPF-UI/wiki/Gauge)

`Gauge` 用弧形刻度和指针显示区间内的数值，默认范围为 0 到 100。可绑定 `Minimum`、`Maximum`、`Value`，并用 `Unit` 显示单位。超出范围的值会限制在最近的端点。

```xml
<UI:Gauge xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
          Minimum="0" Maximum="100" Value="{Binding DeviceLoad}" Unit="%" />
```

在 Demo 左侧选择 **数据显示 → 仪表盘**，或搜索 `Gauge`。拖动预览区的滑块，可查看读数更新和指针的 240 毫秒缓出动画。连续修改数值时，指针从当前角度继续。点击 **复制 XAML** 可复制带命名空间声明的示例，点击 **打开 Wiki** 可在默认浏览器查看用法和截图。

## 按钮控件演示

在 Demo 左侧的 **按钮控件** 分类中，可直接定位到同页的 **弹性开关**、**弹簧按钮**、**波纹按钮** 或 **勾选框**。窗口较矮时可在页面内滚动。

### [弹簧按钮（SpringButton）](https://github.com/885056928/WPF-UI/wiki/SpringButton)

`SpringButton` 继承 WPF `Button`，可使用 `Content`、`Click`、`Command` 和 `CommandParameter`，支持鼠标或空格键操作。

```xml
<UI:SpringButton xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                       Content="保存"
                       Command="{Binding SaveCommand}" />
```

鼠标悬停在可用按钮上时，按钮底色提亮，指针切换为手形。按钮以中心为基准，按下缩到原尺寸的 96%。松手时回弹到 103.5%，再平滑恢复至 100%。缩放只影响按钮外观，布局尺寸保持稳定。

### [弹性开关（ElasticSwitch）](https://github.com/885056928/WPF-UI/wiki/ElasticSwitch)

`ElasticSwitch` 继承 WPF `ToggleButton`，默认关闭。`IsChecked` 支持双向绑定，可用鼠标或聚焦后按空格键切换。

```xml
<UI:ElasticSwitch xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                        IsChecked="{Binding NotificationsEnabled}"
                        AutomationProperties.Name="通知" />
```

切换时，圆点随移动横向拉长成胶囊形，到达滑轨另一端时恢复为圆形，轻微越过终点再回稳。连续切换时，动画从当前的位置和形状继续。滑轨及圆点配色随主题切换。

### [波纹按钮（RippleButton）](https://github.com/885056928/WPF-UI/wiki/RippleButton)

鼠标左键按下时，圆形波纹以实际落点为圆心向外扩散，沿按钮圆角裁剪并逐渐淡出。连续点击时，每个波纹从各自的落点播放。可点击按钮两端观察效果。

```xml
<UI:RippleButton xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                       Content="保存"
                       Command="{Binding SaveCommand}" />
```

`RippleButton` 继承 WPF `Button`，沿用 `Click`、`Command`、`CommandParameter` 和原生键盘操作，配色随主题切换。

### [勾选框（AnimatedCheckBox）](https://github.com/885056928/WPF-UI/wiki/AnimatedCheckBox)

选中时，对勾从左下侧沿折点画向右上方。取消选中时，对勾沿原路径从右上擦回左下，擦完后恢复空框样式。完整绘制和擦除各约 200 毫秒，动画途中切换会从当前笔画反向继续。勾选框配色随主题切换。

```xml
<UI:AnimatedCheckBox xmlns:UI="clr-namespace:WpfControls.Controls;assembly=WPF-UI"
                           Content="启用通知"
                           IsChecked="{Binding NotificationsEnabled}" />
```

`AnimatedCheckBox` 继承 WPF `CheckBox`，支持 `IsChecked` 双向绑定、空格键操作和 `IsThreeState` 三态模式。
