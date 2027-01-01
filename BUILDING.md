<p align="center">
  <a href="./BUILDING.md"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="./BUILDING.en.md"><kbd>English</kbd></a>
</p>

# Windows x64 构建

当前构建目标：Rhino 8 / Grasshopper，.NET Framework 4.8，OpenVDB 13.2.0，Release x64。Mac 工程为上游遗留文件，不属于本版本已验证的构建路径。

## 工具

本地验证使用 Visual Studio 2026 Build Tools（MSVC v145）、Windows SDK、CMake 3.24 或更高版本、.NET SDK / MSBuild 及 .NET Framework 4.8 引用程序集。Visual Studio 原生工程使用 v145；使用其他工具集需自行验证。

## 依赖

本仓库包含 vcpkg manifest、registry baseline 及 OpenVDB overlay。自行安装并 bootstrap vcpkg 后，在仓库根目录执行：

~~~powershell
./DendroAPI/install-native.ps1 -VcpkgRoot C:/tools/vcpkg
~~~

该步骤需要网络及编译时间。依赖安装在仓库 vcpkg_installed/x64-windows 中。已验证本机准备好的依赖前缀；新的在线 registry 下载、其他机器和 Debug 构建未完成验证。

## 原生 DLL

在仓库根目录执行：

~~~powershell
$prefix = (Resolve-Path ./vcpkg_installed/x64-windows).Path.Replace('\','/')
cmake -S DendroAPI -B build/native -G "Visual Studio 18 2026" -A x64 "-DCMAKE_PREFIX_PATH=$prefix;$prefix/share/imath" "-DCMAKE_MODULE_PATH=$prefix/share/openvdb" "-DTbb_tbb_LIBRARY=$prefix/lib/tbb12.lib"
cmake --build build/native --config Release
~~~

输出：build/native/Release/DendroAPI.dll。也可在 Visual Studio 原生工程中通过 DendroPrefix 指定相同依赖前缀。

## Grasshopper 程序集

使用带 NuGet 恢复支持的 Visual Studio MSBuild：

~~~powershell
msbuild DendroGH/DendroGH.csproj /t:Restore /p:RestorePackagesConfig=true
msbuild DendroGH/DendroGH.csproj /t:Build /p:Configuration=Release
~~~

从 DendroGH/x64/Release 取 DendroGH.gha 和 System.Resources.Extensions.dll。不要将整个编译目录作为安装包；RhinoCommon、Grasshopper 和 Rhino UI 等由宿主提供。

## 运行依赖

本机 Release 依赖清单为 DendroAPI.dll、openvdb.dll、Imath-3_2.dll、tbb12.dll、blosc.dll、z.dll、lz4.dll、zstd.dll，以及托管程序集 DendroGH.gha、System.Resources.Extensions.dll。系统还需对应 x64 VC 运行库。

重新构建依赖后应再次检查实际依赖名称和架构，不混用不同版本 DLL。

## 验证范围

发布源码不包含本地回归程序和测试工程。历史回归覆盖范围与性能数据见 README，相关测试程序在维护者本地单独归档；它们不属于本仓库可直接运行的测试套件。构建通过不代表完整 Rhino 宿主验证。
