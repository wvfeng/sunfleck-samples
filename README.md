# Sunfleck Samples

[计数器](counter)与[组件展厅](showcase)各有 C、C++、C# 的纯代码版和 Fleck 版。使用 1.3.1 桌面 SDK，C# 项目需要 .NET 10。带 Toolkit 的项目在首次构建时还原 CommunityToolkit.Mvvm 8.4.2。参见[强类型绑定入门](https://github.com/wvfeng/sunfleck-docs/blob/v1.3.1/guides/mvvm.md)。

| 想了解的用法 | 从这里开始 |
| --- | --- |
| 属性通知、异步命令与自动禁用 | [C++ 模型](counter/cpp/fleck/main_model.hpp) 用 `dependsOn(count)`，[C# 模型](counter/csharp/fleck/Program.cs) 用 `NotifyCanExecuteChangedFor`。计数达到 10 时按钮停用。 |
| 三态复选框、控件缩放和数值范围 | 打开[组件展厅](showcase/csharp/README.md)的 **Inputs** 页，对比默认、放大和禁用状态，试用步长为 2 的数值框。 |
| 行命令和多选写回 | [C# 库存](mvvm-csharp) 和 [C++ 库存](mvvm-cpp) |
| 嵌套编辑、单选参数、验证、视图与发布 | [服务编辑器](toolkit) |
| 用固定参数复用命令 | [C++ 展厅](showcase/cpp/fleck/showcase.fleck) 和 [C# 展厅](showcase/csharp/README.md) 用 `CommandParameter="dialog"` 指定要切换的对话框。 |

以下命令从 samples 目录运行。

```powershell
$sdk = (Resolve-Path ../sdk/local/windows-x64).Path
cmake -S . -B out/local -G Ninja -DCMAKE_BUILD_TYPE=Release "-DCMAKE_PREFIX_PATH=$sdk"
cmake --build out/local
ctest --test-dir out/local --output-on-failure
dotnet build counter/csharp/fleck/CounterFleck.csproj "-p:SunfleckSdkRoot=$sdk"
```

C/C++ 也可把 `-S` 指向具体项目目录。C# Fleck 项目构建时调用同一 SDK 的 `fleckc`，可用 `--test` 运行无窗口验证。

## CommunityToolkit.Mvvm 示例

[服务编辑器](toolkit)使用 .NET 10、CommunityToolkit.Mvvm 8.4.2 和包含标准命令、单选及集合视图支持的 SDK。以下命令从 samples 目录运行，SDK 路径可换成包含这些功能的本地安装。

```powershell
$env:SunfleckSdkRoot = (Resolve-Path ../sdk/local/windows-x64).Path
dotnet run --project toolkit -- --test
dotnet run --project toolkit
```

在上方表格选择一行后，单击 Edit selected，再修改文本框。预览和两个表格共享服务对象。Refresh 模拟一次可取消的异步加载，完成后刷新上方视图。下方表格独立支持多选。无窗口测试还覆盖嵌套验证、排序筛选、命令状态、并发、异常、取消和关闭。参见[绑定指南](https://github.com/wvfeng/sunfleck-docs/blob/v1.3.1/guides/bindings.md)。

项目通过 `SunfleckBindingPage` 启用构建期检查，启动时用 `RegisterFleckBindings()` 注册直接访问属性的委托。`--test` 还会断言页面没有使用反射适配，并输出绑定统计。Windows x64 上可以在具备 MSVC 工具链的终端验证两种发布方式。

```powershell
dotnet publish toolkit -c Release -r win-x64 --self-contained -p:PublishTrimmed=true -o out/toolkit-trimmed
./out/toolkit-trimmed/Services.exe --test
dotnet publish toolkit -c Release -r win-x64 --self-contained -p:PublishAot=true -o out/toolkit-aot
./out/toolkit-aot/Services.exe --test
```

示例关闭了绑定的反射回退。`Service` 构造器用 `DynamicDependency` 保留 `Name` 的验证元数据，`OnNameChanged` 调用 Toolkit 的 `ValidateProperty`。新增验证属性时需同时检查保留范围。常规动态模型应用可以保持 SDK 的默认反射设置。

## 多模型数据绑定

[C++](mvvm-cpp) 与 [C#](mvvm-csharp) 两个独立示例使用 1.3.1 SDK。修改上方文本框可以观察列标题变化。单击行内按钮可以切换服务状态。页面在加载后动态添加第二行并选中第一行。`--test` 在无界面模式验证选择回写和移动行。

```powershell
$sdk = (Resolve-Path ../sdk/local/windows-x64).Path
cmake -S mvvm-cpp -B out/inventory -G Ninja -DCMAKE_BUILD_TYPE=Release "-DCMAKE_PREFIX_PATH=$sdk"
cmake --build out/inventory
ctest --test-dir out/inventory --output-on-failure
dotnet build mvvm-csharp/Inventory.csproj -c Release "-p:SunfleckSdkRoot=$sdk"
dotnet mvvm-csharp/bin/Release/net10.0/Inventory.dll --test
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
