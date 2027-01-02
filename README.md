<p align="center">
  <a href="#简体中文"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="#english"><kbd>English</kbd></a>
</p>

# Dendro

## 简体中文

基于 OpenVDB 的 Rhino / Grasshopper 体积建模插件。本项目基于 [ryein/dendro](https://github.com/ryein/dendro) 优化，重点提升计算效率、内存管理和重复运算稳定性。

**版本：1.1.0 · 平台：Windows x64 / Rhino 8 / Grasshopper**

本优化版本目前不支持 macOS，也未提供 Mac 安装包。

### 主要升级

- **内存管理**：修正原生缓冲释放，减少体积、网格及粒子数据的重复复制，清理失败和取消任务的临时结果。
- **布尔运算**：跳过不必要的重采样，增加对齐缓存和空间范围快速判断，修复重复自并集，减少连续运算的重复整理。
- **网格输出**：按需生成预览，复用网格缓存，批量构造 Rhino Mesh，减少数据传输和重复法线计算。
- **建场与调度**：曲线自适应采样，点云和滤镜动态调整任务粒度，使用有界后台任务、取消和内存失败重试。
- **精度与稳定性**：改进大坐标处理，统一设置与等值面单位，加强输入检查及错误处理。
- **修复清理**：Volume to Mesh 新增默认关闭的 **Repair / Clean（R）** 开关，处理法线、退化面及符合条件的小壳体。
- **依赖升级**：使用 OpenVDB 13.2.0，更新 Windows 构建和依赖配置。

完整列表见 [60 项优化升级清单](OPTIMIZATIONS.md)。

### 真实案例性能

复杂鞋底模型，减面前主壳体达到千万面级。

| Dendro 组件 | 原版 | 优化版首次 | 优化版复测 |
| --- | ---: | ---: | ---: |
| 可识别组件累计 | 124.18 秒 | 64.07 秒 | 68.70 秒 |
| Volume to Mesh | 53.23 秒 | 27.00 秒 | 27.14 秒 |
| Volume Union | 51.75 秒 | 27.61 秒 | 32.25 秒 |
| Volume Intersection | 8.40 秒 | 0.59 秒 | 0.46 秒 |
| Curve To Volume | 6.01 秒 | 3.15 秒 | 3.00 秒 |
| Offset Volume | 3.14 秒 | 3.61 秒 | 3.75 秒 |
| Mesh to Volume | 1.36 秒 | 1.65 秒 | 1.51 秒 |

两次优化版实测中，Dendro 可识别组件累计耗时降低约 **44.7%～48.4%**，Volume to Mesh 耗时均约 **27 秒**。

| 运算阶段进程私有内存峰值 | 原版 | 优化版首次 | 优化版复测 |
| --- | ---: | ---: | ---: |
| Volume Union | 24.06 GB | 7.46 GB | 7.77 GB |
| Volume to Mesh | 30.23 GB | 11.79 GB | 11.41 GB |

相较原版，Union 阶段峰值降低约 **67.7%～69.0%**，Volume to Mesh 阶段降低约 **61.0%～62.3%**。

内存为对应阶段的 Rhino 进程私有内存；耗时按 AutoGH 日志可识别组件统计，短时组件捕获存在差异。

### 已知问题

部分模型的局部几何和输出面数可能与原版不同，主要可能涉及以下改动：

- **曲线采样**：基础间距由半径的 0.25 倍改为 `min(半径 × 0.5, √(半径 × 体素尺寸))`，并在弯曲处细分。较疏的球体采样可能增加管状表面的细微起伏，影响细杆外形及输出面数。
- **跨精度布尔运算**：不同体素尺寸或坐标变换的体积进行布尔运算时，新版使用 `levelSetRebuild` 重建距离场，可能改变薄壁、细杆连接、微小孔洞和局部表面。
- **自适应网格提取**：局部表面起伏和连接变化会影响面合并，因此即使 Adaptivity 参数相同，输出面数仍可能增加或减少。

### 使用与构建

保留原版组件名称和原有端口，版本通过 1.1.0 区分。安装前备份并移出旧版，避免相同组件 GUID 重复加载。

- [安装说明](INSTALL.md)
- [源码构建](BUILDING.md)
- [更新记录](CHANGELOG.md)

反馈问题时请提供版本、复现步骤和可分享的最小 GH 文件。

### 致谢与许可证

原项目由 **ecr labs** 开发。本项目基于原版 Dendro 进行优化，保留原作者署名和 [MPL-2.0 许可证](LICENSE)，并希望将这些改进贡献回上游项目。感谢 Dendro、OpenVDB 及相关依赖的维护者。

---

## English

An OpenVDB-based volumetric modeling plugin for Rhino / Grasshopper. This community fork builds on [ryein/dendro](https://github.com/ryein/dendro), focusing on performance, memory management and stability during repeated computation.

**Version: 1.1.0 · Platform: Windows x64 / Rhino 8 / Grasshopper**

This optimized version currently does not support macOS. No Mac installation package is available.

### Main improvements

- **Memory management:** corrected native buffer release, reduced duplicate volume, mesh and particle data copies, and cleaned up temporary results from failed or canceled tasks.
- **Boolean operations:** skipped unnecessary resampling, added alignment caching and spatial early exits, removed redundant self-union, and reduced repeated cleanup in operation chains.
- **Mesh output:** generated previews on demand, reused mesh caches, constructed Rhino meshes in batches, and reduced data transfers and repeated normal calculations.
- **Volume construction and scheduling:** introduced adaptive curve sampling, adjusted task granularity for point clouds and filters, and added bounded background tasks, cancellation and memory-allocation failure retries.
- **Precision and stability:** improved large-coordinate handling, unified settings and isovalue units, and strengthened input validation and error handling.
- **Repair and cleanup:** added an optional **Repair / Clean (R)** input to Volume to Mesh, disabled by default, for normals, degenerate faces and qualifying small shells.
- **Dependencies:** upgraded to OpenVDB 13.2.0 and updated Windows build and dependency configuration.

See the [full list of 60 improvements](OPTIMIZATIONS.en.md).

### Real-world performance

A complex shoe-sole model with a main shell containing tens of millions of faces before mesh reduction.

| Dendro component | Original | Optimized: first run | Optimized: repeat run |
| --- | ---: | ---: | ---: |
| Identifiable components combined | 124.18 s | 64.07 s | 68.70 s |
| Volume to Mesh | 53.23 s | 27.00 s | 27.14 s |
| Volume Union | 51.75 s | 27.61 s | 32.25 s |
| Volume Intersection | 8.40 s | 0.59 s | 0.46 s |
| Curve To Volume | 6.01 s | 3.15 s | 3.00 s |
| Offset Volume | 3.14 s | 3.61 s | 3.75 s |
| Mesh to Volume | 1.36 s | 1.65 s | 1.51 s |

Across the two optimized runs, combined identifiable Dendro component time decreased by approximately **44.7–48.4%**, while Volume to Mesh took approximately **27 seconds** in both runs.

| Peak process private memory by stage | Original | Optimized: first run | Optimized: repeat run |
| --- | ---: | ---: | ---: |
| Volume Union | 24.06 GB | 7.46 GB | 7.77 GB |
| Volume to Mesh | 30.23 GB | 11.79 GB | 11.41 GB |

Compared with the original, peak memory decreased by approximately **67.7–69.0%** during Union and **61.0–62.3%** during Volume to Mesh.

Memory figures are Rhino process private memory during each stage. Timing covers components identifiable in the AutoGH logs; capture of short-running components differed between runs.

### Known issue

Some models may differ from the original version in local geometry and output face count. The following changes are potential contributors:

- **Curve sampling:** base spacing changed from radius × 0.25 to `min(radius × 0.5, √(radius × voxel size))`, with further subdivision in curved regions. Sparser sphere samples can introduce small surface undulations, affecting strut shape and output face count.
- **Mixed-resolution booleans:** when volumes with different voxel sizes or coordinate transforms are combined, the new path rebuilds the level set using `levelSetRebuild`. This can alter thin walls, strut connections, small holes and local surfaces.
- **Adaptive meshing:** local surface undulations and connectivity changes affect face merging, so output face counts may increase or decrease even with the same Adaptivity setting.

### Usage and building

Original component names and existing ports are retained; the version number identifies this update. Back up and move the original version out of the loading path before installation to avoid duplicate component GUIDs.

- [Installation](INSTALL.en.md)
- [Building from source](BUILDING.en.md)
- [Changelog](CHANGELOG.en.md)

When reporting an issue, include the version, reproduction steps and a minimal GH file that you can share.

### Credits and license

The original project was developed by **ecr labs**. This project improves the original Dendro and retains its attribution and [MPL-2.0 license](LICENSE). These improvements are intended for contribution back to the upstream project. Thanks to the maintainers of Dendro, OpenVDB and its dependencies.

