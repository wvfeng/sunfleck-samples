# Sunfleck Samples

[计数器](counter)与[组件展厅](showcase)各有 C、C++、C# 的纯代码版和 Fleck 版。要复现本版示例的多行文本布局，请使用 [Core SDK 1.3.6](https://github.com/wvfeng/sunfleck-core/releases/tag/v1.3.6) 桌面版构建。C# 项目需要 .NET 10。带 Toolkit 的项目在首次构建时还原 CommunityToolkit.Mvvm 8.4.2。参见[强类型绑定入门](https://github.com/wvfeng/sunfleck-docs/blob/v1.3.6/guides/mvvm.md)。

## 运行 1.3.6 示例包

从 [GitHub Releases](https://github.com/wvfeng/sunfleck-samples/releases/tag/v1.3.6) 下载对应平台的压缩包并完整解压。Windows x64 使用 ZIP，Linux x64 和 macOS ARM64 使用 tar.gz。桌面程序已随包提供 Sunfleck 运行库。

- `native/` 包含 11 个 C/C++ 程序，可直接运行。Windows 需要 Microsoft Visual C++ x64 运行库。Linux 以 Ubuntu 24.04 为构建环境，需要 X11 和相应的字体、无障碍运行库。
- `csharp/` 下的 8 个程序各自保留资源和依赖。安装对应平台的 .NET 10 运行时后，可在解压目录运行 `dotnet csharp/ShowcaseFleck/ShowcaseFleck.dll`。追加 `--test` 可执行无窗口测试。

## 从源码构建

| 想了解的用法 | 从这里开始 |
| --- | --- |
| 属性通知、异步命令与自动禁用 | [C 模型](counter/c/fleck/main.c) 使用 `ui_command_set_started` 和 `ui_command_set_can_execute`，[C++ 模型](counter/cpp/fleck/main_model.hpp) 用 `dependsOn(count)`，[C# 模型](counter/csharp/fleck/Program.cs) 用 `NotifyCanExecuteChangedFor`。 |
| 三态复选框、控件缩放和数值范围 | 打开[组件展厅](showcase/csharp/README.md)的 **Inputs** 页，对比默认、放大和禁用状态，试用步长为 2 的数值框。 |
| 日期、服务筛选、十进制计费与跨字段校验 | [报价单 C++](form_editor/main.cpp) 和 [C#](form_editor/Program.cs) |
| 焦点、指针捕获、文件拖入、窗口状态与关闭确认 | [桌面交互 C++](desktop_interaction/main.cpp) 和 [C#](desktop_interaction/Program.cs) |
| 行命令、多选、价格排序与虚拟定位 | [C# 库存](mvvm-csharp) 和 [C++ 库存](mvvm-cpp) |
| 嵌套编辑、单选参数、验证、视图与发布 | [服务编辑器](toolkit) |
| 用固定参数复用命令 | [C++ 展厅](showcase/cpp/fleck/showcase.fleck) 和 [C# 展厅](showcase/csharp/README.md) 用 `CommandParameter="dialog"` 指定要切换的对话框。 |

以下命令从 `samples` 目录运行。Windows 上请在能调用 MSVC、CMake 和 Ninja 的开发者终端中执行。

```powershell
$sdk = (Resolve-Path ../sdk/local/windows-x64).Path
cmake -S . -B out/local -G Ninja -DCMAKE_BUILD_TYPE=Release "-DCMAKE_PREFIX_PATH=$sdk"
cmake --build out/local
ctest --test-dir out/local --output-on-failure
$env:SunfleckSdkRoot = $sdk
dotnet run --project counter/csharp/fleck -c Release -- --test
```

根目录的 CTest 覆盖 C/C++ 示例以及组件展厅的画面对比。也可把 `-S` 指向具体项目目录。C# 项目可用 `--test` 运行无窗口验证，去掉 `-- --test` 即可打开窗口。Fleck 版计数器和展厅在构建时调用同一 SDK 的 `fleckc`。

## 报价单与桌面交互

两组示例各自共用一份 MainWindow.fleck。CMake 将页面嵌入 C++ 程序，C# 在输出目录加载副本。完成上面的构建后，运行下面任意一个程序。去掉 `--test` 即可打开窗口，使用 dotnet run 时一并去掉分隔符 `--`。

```powershell
./out/local/form_editor --test
./out/local/desktop_interaction --test
dotnet run --project form_editor -c Release -- --test
dotnet run --project desktop_interaction -c Release -- --test
```

- [报价单](form_editor/MainWindow.fleck) 在 EditableChoice 输入 Compute 并按 Enter。在 DatePicker 和 Calendar 分别确认 2024-02-28 和 2024-02-29。将日价设为 0.10，数量设为 2，点击 Save quote 后显示 USD 0.40。按天计费包括首尾两天。结束日期早于开始日期或日价超过两位小数时，不能覆盖上次保存的报价。Revert 恢复会话中上次保存的值。
- [桌面交互](desktop_interaction/MainWindow.fleck) 按 F8 聚焦并全选草稿。按住拖动按钮移出边界，观察坐标，释放后捕获结束。把文本或文件拖到接收按钮，预览复制效果，放下后显示文本或首个路径。关闭时选择继续编辑或放弃草稿。Windows 实机还会显示窗口尺寸、状态和 DPI。无窗口测试不验证实际系统拖放和跨屏操作。

## 计数器与组件展厅

计数器的纯代码版演示连续递增。三种语言的 Fleck 版都演示异步命令，执行期间按钮暂时禁用，计数达到 10 后保持禁用。C# Fleck 版从重启状态文件恢复到 10 时，`--test` 会核对计数和禁用状态，并保留已保存的值。

展厅的六个版本都可以试用以下交互。参见 [C# 展厅的运行和画面对比方法](showcase/csharp/README.md)。

- **Inputs** 在工具栏下方输入文字并按 Enter，查看紧邻的 InfoBar。在独立滑块上用方向键按 0.125 步进。NumericBox 的 1.235 失焦后显示两位小数，再次聚焦可看完整值。点击编辑器标签后按 F8 全选。
- **Inputs** 滚动到 **TextBox (multiline)**，按 Enter 增加几行，再删除这些行。文本框会随内容增高和缩小，下方的 **Image / Icon** 区域也会跟着移动。滚动到底部，可对比 RGB 位图和内置的 `Settings` 图标。
- **Overlays** 打开弹出层，切换页面再返回，弹出层应保持关闭。
- **Dock** 选择 **Save layout** 后，**Restore layout** 才可用。保存的布局仅在本次运行中有效。**Show tools** 会显示并固定 Explorer 和 Output 两个窗格。

## CommunityToolkit.Mvvm 示例

[服务编辑器](toolkit)使用 .NET 10、CommunityToolkit.Mvvm 8.4.2 和包含标准命令、单选及集合视图支持的 SDK。以下命令从 samples 目录运行，SDK 路径可换成包含这些功能的本地安装。

```powershell
$env:SunfleckSdkRoot = (Resolve-Path ../sdk/local/windows-x64).Path
dotnet run --project toolkit -- --test
dotnet run --project toolkit
```

单击上方表格中的服务名，再单击 **Edit selected**，即可在顶部文本框修改名称。预览和两个表格同步更新。单击下方表格的行可独立切换多选状态。**Refresh** 模拟一次可取消的异步加载，完成后刷新上方视图。无窗口测试还覆盖嵌套验证、排序筛选、命令状态、并发、异常、取消和关闭。参见[绑定指南](https://github.com/wvfeng/sunfleck-docs/blob/v1.3.6/guides/bindings.md)。

底部的 PriorityBinding 优先显示选中服务的名称，清空选择后显示编辑对象名称。容量上下限使用独立的 BindingGroup。把最小值改为 20，最大值保留 10，按 Save 检查失败时的草稿。再把最大值改为 30 并保存，两个字段同时更新。Revert 丢弃待提交内容。窗口关闭时如果仍有草稿，会提示先保存或撤销。

项目通过 `SunfleckBindingPage` 启用构建期检查，启动时用 `RegisterFleckBindings()` 注册直接访问属性的委托。`--test` 还会断言页面没有使用反射适配，并输出绑定统计。Windows x64 上可以在具备 MSVC 工具链的终端验证两种发布方式。

```powershell
dotnet publish toolkit -c Release -r win-x64 --self-contained -p:PublishTrimmed=true -o out/toolkit-trimmed
./out/toolkit-trimmed/Services.exe --test
dotnet publish toolkit -c Release -r win-x64 --self-contained -p:PublishAot=true -o out/toolkit-aot
./out/toolkit-aot/Services.exe --test
```

示例关闭了绑定的反射回退。`Service` 构造器用 `DynamicDependency` 保留 `Name` 的验证元数据，`OnNameChanged` 调用 Toolkit 的 `ValidateProperty`。新增验证属性时需同时检查保留范围。常规动态模型应用可以保持 SDK 的默认反射设置。

## 多模型数据绑定

[C++](mvvm-cpp) 与 [C#](mvvm-csharp) 两个独立示例共显示 62 行，初始选中第一行。修改上方文本框可更新第一列标题。单击服务名可切换多选，单击行内按钮只切换该服务的运行状态。`--test` 会模拟点击并验证行移动后的选中项和状态。

单选下拉框通过 SelectedValuePath 保存服务名，并让当前项的状态跟随选择。表格多选与它相互独立。编辑 Unit price 后按 Enter 写回，点击 Sort by unit price 按数值排序。选中一条服务，滚动到其他位置，再点击 Find first selection 按行身份定位其价格列。

```powershell
$sdk = (Resolve-Path ../sdk/local/windows-x64).Path
cmake -S mvvm-cpp -B out/inventory -G Ninja -DCMAKE_BUILD_TYPE=Release "-DCMAKE_PREFIX_PATH=$sdk"
cmake --build out/inventory
ctest --test-dir out/inventory --output-on-failure
dotnet build mvvm-csharp/Inventory.csproj -c Release "-p:SunfleckSdkRoot=$sdk"
dotnet mvvm-csharp/bin/Release/net10.0/Inventory.dll --test
```

## 发布桌面示例

先发布同版本的 Core SDK，再推送 Samples 的 `v主版本.次版本.补丁版本` 标签。仅推送分支不会自动发布。**Publish desktop samples** 在三个平台分别编译、运行 CTest、解压并验证 19 个程序，全部通过后才将三个压缩包发布到同一 GitHub Release。需要补发时，可从 Actions 手动运行该工作流，在 `release_tag` 填入包含打包脚本的已有标签。

本地打包需要 Python 3.12、CMake、Ninja、C/C++ 编译器、.NET 10 SDK 和当前平台的 Core SDK。以下命令从源码仓库根目录运行，输出到 `out/release`。打包时开启 `SUNFLECK_SAMPLES_PORTABLE`，使原生 Fleck 计数器可以脱离开发机上的源映射文件运行。

```powershell
python tools/package-desktop.py --sdk ../sdk/local/windows-x64
```

## Windows 零配置调试

使用支持自动发现的 Core SDK 重新构建示例，并安装配套的 Sunfleck 扩展。计数器和组件展厅的纯代码版、Fleck 版均无需配置检查器管道或调试环境变量。

在 VS Code 中打开受信任的工作区，按示例语言启动调试。

- **C/C++** 在 CMake 视图中选中 `samples`，使用 `vs2026-debug` 预设构建，选择可执行目标（如 `showcase_cpp_fleck`），然后运行 CMake 的调试命令。
- **C#** 按上面的 `dotnet build` 示例指定 `SunfleckSdkRoot` 构建项目，再用 C# 调试器启动该项目。

启动后，展开资源管理器中的 **Sunfleck 对象树**，选择控件查看属性。多个目标同时运行时，可执行 **Sunfleck: 连接调试应用** 选择目标。

在 Visual Studio 中启动调试后，打开 Fleck 文档，在编辑器右侧的检查器中查看对象树。

普通运行和 `--test` 默认不开启检查器。若从旧版升级，可移除为这些示例设置的 `SUNFLECK_DEBUG_PIPE` 环境变量和 VS Code 的 `sunfleck.debugPipe` 设置。

C/C++ 的 `vs2026-debug` 预设从 `sdk/local/windows-x64-debug` 加载 Debug SDK。在工作区根目录执行以下命令即可构建并安装。

```powershell
cmake -S core -B sdk/local/build-windows-debug -G "Visual Studio 18 2026" -A x64 -DBUILD_TESTING=OFF
cmake --build sdk/local/build-windows-debug --config Debug --target sunfleck fleckc
cmake --install sdk/local/build-windows-debug --config Debug --prefix sdk/local/windows-x64-debug
```
