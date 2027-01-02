# C# 组件展厅

[纯代码版](code) 和 [Fleck 版](fleck) 共用 [ShowcaseController](ShowcaseController.cs)。Toolkit 生成 `Count`、`SharedText` 和命令。两个编辑框双向同步，快照使用 `OneTime` 保留初始值。

使用 Core 1.3.6 桌面 SDK 构建展厅后，打开 **Inputs** 页。三个高度为 72 的 `CheckBox` 都启用了 `IsThreeState`，初始值 `IsChecked` 分别为 `false`、`true`、`null`，对应未选、已选和半选。点击任意一个即可循环切换。独立 Slider 支持 -10 至 10，步长为 0.125。NumericBox 用十进制保存 1.235，失焦显示 1.24。点击编辑框上方的标签后按 F8 全选文本。原有的 `SpinBox` 从 12 开始，在 2 到 200 之间按步长 2 调整。

滚动到 **TextBox (multiline)**，输入多行文字，或缩窄窗口让长句折行。文本框会按全文调整高度。对照[纯代码布局](code/ShowcaseLayout.cs)中的 `AddMultilineEditor` 和 [Fleck 页面](fleck/showcase.fleck)中的 `AcceptsReturn="true"`，两种写法都省略了 `Height`。需要限制编辑区域时，可设置 `MaxHeight` 或指定固定的 `Height`。

[Fleck 页面](fleck/showcase.fleck) 用 `CommandParameter` 为同一命令传入不同操作。例如，打开和关闭对话框都调用 `ToggleCommand` 并传入 `dialog`。构建时生成强类型绑定和 `showcase.flkb`，运行时通过 `LoadFleckResource` 加载。使用包含字面量修复的 SDK，固定参数在 XML 和二进制页面中都按字符串传递。

从本目录运行下面的命令。去掉 `-- --test` 可打开窗口。无窗口测试会模拟按 Enter 提交搜索、切换页面关闭弹层，并检查 Dock 的保存和恢复。

```powershell
$env:SunfleckSdkRoot = (Resolve-Path ../../../sdk/local/windows-x64).Path
dotnet run --project fleck -c Release -- --test
dotnet run --project code -c Release -- --test
```

构建两个项目后，可用 CMake 逐像素比对六个页面的首屏，以及 **Layout**、**Inputs**、**Data** 滚动后的画面。默认的 `--snapshot <文件>` 仍只输出六个首屏，追加 `--include-scroll` 可在同一文件中保留另外三帧。每帧为 1000 × 760 的 RGBA 数据。

```powershell
cmake -Ddotnet=dotnet -Dcode=code/bin/Release/net10.0/ShowcaseCode.dll `
  -Dfleck=fleck/bin/Release/net10.0/ShowcaseFleck.dll -P ../../tests/showcase_parity.cmake
```

参见[示例索引](../../README.md)和 [C# 接入](https://github.com/wvfeng/sunfleck-docs/blob/v1.3.6/guides/csharp.md)。
