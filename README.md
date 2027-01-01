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

复杂鞋底模型，减面前主壳体达到千万面级。2027 年 1 月 1 日在同一台电脑、相同 GH / 3DM 输入及参数下，各运行一次，由 AutoGH 记录。

| Dendro 组件 | 原版 | 1.1.0 | 耗时变化 |
| --- | ---: | ---: | ---: |
| 可识别组件累计 | 124.18 秒 | 64.07 秒 | −48.4% |
| Volume to Mesh | 53.23 秒 | 27.00 秒 | −49.3% |
| Volume Union | 51.75 秒 | 27.61 秒 | −46.6% |
| Volume Intersection | 8.40 秒 | 0.59 秒 | −93.0% |
| Curve To Volume | 6.01 秒 | 3.15 秒 | −47.6% |
| Offset Volume | 3.14 秒 | 3.61 秒 | +15.0% |
| Mesh to Volume | 1.36 秒 | 1.65 秒 | +21.3% |

| 运算阶段 | 原版进程内存峰值 | 1.1.0 进程内存峰值 | 变化 |
| --- | ---: | ---: | ---: |
| Volume Union | 24.06 GB | 7.46 GB | −69.0% |
| Volume to Mesh | 30.23 GB | 11.79 GB | −61.0% |

内存为对应阶段的 Rhino 进程私有内存；耗时按日志可识别组件统计，短时组件捕获存在差异。

### 已知问题

该案例筛选后的主壳体由 17,044,868 面增至 21,491,108 面（+26.09%）。此前调查定位了以下重点因素：

- **曲线采样间距增大**：原版间距为半径的 0.25 倍，新版基础间距为 `min(半径 × 0.5, √(半径 × 体素尺寸))`，弯曲处再细分。球体采样变疏可能增加管状表面的细微起伏，使自适应网格需要更多面；独立直杆实验已观察到部分参数下面数增加约 4%～5%。
- **跨精度布尔改用距离场重建**：案例混用了 0.1 mm 和 0.2 mm 体素。新版以 `levelSetRebuild` 替代原版的插值重采样，可能改变细杆连接、孔洞及局部表面。独立实验确认这一路径会改变面数，增减方向取决于模型。
- **网格自适应提取放大表面差异**：案例的 Adaptivity 为 0.1；前述局部起伏和连接变化可能改变面合并结果，即使参数不变，输出面数也会变化。
- **主壳体统计口径发生切换**：下游 MshReduce+ 从按表面积筛选切换为按体积筛选。因此，445 万面是筛选后的主壳体面数差，并非 Dendro 原始输出总面数差；部分分离结构也可能重新连接到主壳体，尚待确认。

这不是已确认的“精度提升”。此前 12 组相同点输入、无跨精度布尔的基础对照中，两版面数一致，OpenVDB 升级本身不是目前的首要怀疑因素；该案例 IsoValue 为 0，且未启用 Repair / Clean，二者不是当前调查的主要原因。上述因素对完整案例差异的各自贡献尚未分离，性能数据包含这一输出差异。使用薄壁、细杆和孔洞模型时，请检查局部几何。

### 使用与构建

保留原版组件名称和原有端口，版本通过 1.1.0 区分。安装前备份并移出旧版，避免相同组件 GUID 重复加载。

- [安装说明](INSTALL.md)
- [源码构建](BUILDING.md)
- [更新记录](CHANGELOG.md)

反馈问题时请提供版本、复现步骤和可分享的最小 GH 文件。

### 致谢与许可证

原项目由 **ecr labs** 开发。本项目为独立维护的社区优化版本，保留原作者署名和 [MPL-2.0 许可证](LICENSE)。感谢 Dendro、OpenVDB 及相关依赖的维护者。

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

A complex shoe-sole model with a main shell containing tens of millions of faces before mesh reduction. Each version was run once on January 1, 2027, on the same computer with identical GH / 3DM inputs and parameters, recorded by AutoGH.

| Dendro component | Original | 1.1.0 | Time change |
| --- | ---: | ---: | ---: |
| Identifiable components combined | 124.18 s | 64.07 s | −48.4% |
| Volume to Mesh | 53.23 s | 27.00 s | −49.3% |
| Volume Union | 51.75 s | 27.61 s | −46.6% |
| Volume Intersection | 8.40 s | 0.59 s | −93.0% |
| Curve To Volume | 6.01 s | 3.15 s | −47.6% |
| Offset Volume | 3.14 s | 3.61 s | +15.0% |
| Mesh to Volume | 1.36 s | 1.65 s | +21.3% |

| Operation stage | Original peak process memory | 1.1.0 peak process memory | Change |
| --- | ---: | ---: | ---: |
| Volume Union | 24.06 GB | 7.46 GB | −69.0% |
| Volume to Mesh | 30.23 GB | 11.79 GB | −61.0% |

Memory figures are Rhino process private memory during each stage. Timing covers components identifiable in the logs; capture of short-running components differed between runs.

### Known issue

The selected main shell increased from 17,044,868 to 21,491,108 faces (+26.09%). The earlier investigation identified these leading factors:

- **Wider curve sampling intervals:** the original spacing was radius × 0.25; the new base spacing is `min(radius × 0.5, √(radius × voxel size))`, with further subdivision in curved regions. Sparser sphere samples can introduce small surface undulations that require more adaptive mesh faces. Independent straight-rod tests showed approximately 4–5% more faces for some parameters.
- **Level-set rebuilding for mixed-resolution booleans:** the case combines 0.1 mm and 0.2 mm voxels. The new path uses `levelSetRebuild` instead of the original interpolation-based resampling, potentially changing strut connections, holes and local surfaces. Independent tests confirmed face-count changes in either direction, depending on the model.
- **Adaptive meshing can amplify surface differences:** the case uses Adaptivity = 0.1. Local undulations and connectivity changes can alter face merging even when this parameter remains unchanged.
- **Main-shell selection changed downstream:** MshReduce+ switched from area-based to volume-based selection. The 4.45-million-face difference therefore concerns the selected main shell, not Dendro's total raw mesh output. Previously separate structures may also have joined the main shell; this remains unconfirmed.

The increase is not established as an accuracy improvement. In 12 earlier baseline comparisons with identical point inputs and no mixed-resolution booleans, both versions produced identical face counts, so the OpenVDB upgrade itself is not the leading suspect. This case used IsoValue = 0 and did not enable Repair / Clean; neither is a leading explanation. The individual contributions to the full-case difference have not yet been isolated, and the performance figures include this output difference. Check local geometry in thin walls, slender members and holes.

### Usage and building

Original component names and existing ports are retained; the version number identifies this update. Back up and move the original version out of the loading path before installation to avoid duplicate component GUIDs.

- [Installation](INSTALL.en.md)
- [Building from source](BUILDING.en.md)
- [Changelog](CHANGELOG.en.md)

When reporting an issue, include the version, reproduction steps and a minimal GH file that you can share.

### Credits and license

The original project was developed by **ecr labs**. This is an independently maintained community optimization fork that retains the original attribution and [MPL-2.0 license](LICENSE). Thanks to the maintainers of Dendro, OpenVDB and its dependencies.

