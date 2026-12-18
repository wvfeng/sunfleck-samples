# Sunfleck Samples

[计数器](counter)与[组件展厅](showcase)各有 C、C++、C# 的纯代码版和 Fleck 版。需要已安装的桌面 SDK。

```powershell
$sdk = (Resolve-Path ../sdk/local/windows-x64).Path
cmake -S . -B out/local -G Ninja -DCMAKE_BUILD_TYPE=Release "-DCMAKE_PREFIX_PATH=$sdk"
cmake --build out/local
ctest --test-dir out/local --output-on-failure
dotnet build counter/csharp/fleck/CounterFleck.csproj "-p:SunfleckSdkRoot=$sdk"
```

C/C++ 也可把 `-S` 指向具体项目目录。C# Fleck 项目构建时调用同一 SDK 的 `fleckc`，可用 `--test` 运行无窗口验证。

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
