# C# 组件展厅

[纯代码版](code) 和 [Fleck 版](fleck) 共用 [ShowcaseController](ShowcaseController.cs)。Toolkit 生成 `Count`、`SharedText` 和命令。两个编辑框双向同步，快照使用 `OneTime` 保留初始值。

[Fleck 页面](fleck/showcase.fleck) 用 `CommandParameter` 为同一命令传入不同操作。例如，打开和关闭对话框都调用 `ToggleCommand` 并传入 `dialog`。构建时生成强类型绑定和 `showcase.flkb`，运行时通过 `LoadFleckResource` 加载。使用包含字面量修复的 SDK，固定参数在 XML 和二进制页面中都按字符串传递。

从本目录运行下面的命令。去掉 `-- --test` 可打开窗口。

```powershell
$env:SunfleckSdkRoot = (Resolve-Path ../../../sdk/local/windows-x64).Path
dotnet run --project fleck -- --test
dotnet run --project code -- --test
```

参见[示例索引](../../README.md)和 [C# 接入](https://github.com/wvfeng/sunfleck-docs/blob/v1.2.0/guides/csharp.md)。
