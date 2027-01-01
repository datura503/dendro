<p align="center">
  <a href="./BUILDING.md"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="./BUILDING.en.md"><kbd>English</kbd></a>
</p>

# Building for Windows x64

Build target: Rhino 8 / Grasshopper, .NET Framework 4.8, OpenVDB 13.2.0, Release x64. The Mac project is inherited from upstream and is outside this version's verified build path.

## Tools

Local builds used Visual Studio 2026 Build Tools (MSVC v145), the Windows SDK, CMake 3.24 or later, .NET SDK / MSBuild, and .NET Framework 4.8 reference assemblies. The native Visual Studio project uses v145; other toolsets require separate verification.

## Dependencies

The repository includes a vcpkg manifest, registry baseline and OpenVDB overlay. After installing and bootstrapping vcpkg, run the following from the repository root:

~~~powershell
./DendroAPI/install-native.ps1 -VcpkgRoot C:/tools/vcpkg
~~~

This step requires network access and time to compile. Dependencies are installed in vcpkg_installed/x64-windows inside the repository. The locally prepared dependency prefix has been verified; fresh online registry downloads, builds on other computers and Debug builds have not been verified.

## Native DLL

Run from the repository root:

~~~powershell
$prefix = (Resolve-Path ./vcpkg_installed/x64-windows).Path.Replace('\','/')
cmake -S DendroAPI -B build/native -G "Visual Studio 18 2026" -A x64 "-DCMAKE_PREFIX_PATH=$prefix;$prefix/share/imath" "-DCMAKE_MODULE_PATH=$prefix/share/openvdb" "-DTbb_tbb_LIBRARY=$prefix/lib/tbb12.lib"
cmake --build build/native --config Release
~~~

Output: build/native/Release/DendroAPI.dll. Alternatively, set DendroPrefix in the native Visual Studio project to the same dependency prefix.

## Grasshopper assembly

Use Visual Studio MSBuild with NuGet restore support:

~~~powershell
msbuild DendroGH/DendroGH.csproj /t:Restore /p:RestorePackagesConfig=true
msbuild DendroGH/DendroGH.csproj /t:Build /p:Configuration=Release
~~~

Take DendroGH.gha and System.Resources.Extensions.dll from DendroGH/x64/Release. Do not distribute the entire build directory; RhinoCommon, Grasshopper and Rhino UI assemblies are supplied by the host.

## Runtime dependencies

The local Release dependency list consists of DendroAPI.dll, openvdb.dll, Imath-3_2.dll, tbb12.dll, blosc.dll, z.dll, lz4.dll and zstd.dll, together with DendroGH.gha and System.Resources.Extensions.dll. The system also needs the corresponding x64 Visual C++ runtime.

After rebuilding dependencies, check their actual names and architectures again. Do not mix DLL versions.

## Verification scope

The published source does not include the local regression programs or test projects. Historical coverage and performance data are described in the README. The test programs are archived separately by the maintainer and are not a runnable test suite in this repository. A successful build does not establish complete Rhino host behavior.
