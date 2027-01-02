<p align="center">
  <a href="./OPTIMIZATIONS.md"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="./OPTIMIZATIONS.en.md"><kbd>English</kbd></a>
</p>

# 优化升级清单

本分支包含以下 60 项源码优化与升级，覆盖资源管理、运算、输出、调度、精度和构建。

## 内存管理与数据传递

| 编号 | 优化升级点 | 主要代码位置 |
| --- | --- | --- |
| 1 | 增加原生缓冲配套释放入口，修正 C++ 分配、C# 释放协议不匹配的问题。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroFreeBuffer()` |
| 2 | 支持将已完成结果的所有权交给 Goo，避免包装结果时再次深拷贝体积。 | [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs): 所有权构造函数; [MaskGOO.cs](DendroGH/Goo/MaskGOO.cs): 所有权构造函数; [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): 结果交接 |
| 3 | 消除 DuplicateGoo 路径中的双重体积复制。 | [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs)、[MaskGOO.cs](DendroGH/Goo/MaskGOO.cs): `DuplicateGoo()` |
| 4 | 移除旧原生显示网格的重复持有，网格提取和托管显示缓存分开管理。 | [DendroGrid.h](DendroAPI/DendroGrid.h): 网格成员; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): 显示与提取缓存 |
| 5 | 调整 C++ 按值参数和返回路径，减少无意义的网格及体积容器复制。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): 复制构造函数, `Boolean()` 与 蒙版滤镜重载 |
| 6 | 移除读取 Grasshopper 输入前创建、随后被覆盖的空体积对象。 | [VolumeFromMesh.cs](DendroGH/Components/VolumeFromMesh.cs), [ReadFile.cs](DendroGH/Components/ReadFile.cs)、[VolumeToMesh.cs](DendroGH/Components/VolumeToMesh.cs): 输入读取 |
| 7 | 精简 DendroMesh 容器复制及批量数据访问。 | [DendroMesh.cpp](DendroAPI/DendroMesh.cpp) 与 [DendroMesh.h](DendroAPI/DendroMesh.h) （遗留文件，已不参与原生工程编译） |
| 8 | 简化输入网格到 OpenVDB Adapter 的中间转换，减少临时数据。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `fromMesh()` |
| 9 | 输入三角面使用三索引结构，避免为每个三角面保存无用的第四个索引。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `fromMesh()` 三角面转换 |
| 10 | 网格主传输路径由调用方提供数组，减少原生分配、托管复制及中间缓冲。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroCopyMesh()`; [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `CopyMesh()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Extract()` |
| 11 | 蒙版操作使用只读输入引用，减少整份 Mask 网格的临时复制。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): 蒙版滤镜入口; [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): mask overloads |
| 12 | 精简粒子输入结构，使用建场所需的位置和半径数据。 | [DendroParticle.h](DendroAPI/DendroParticle.h): particle input view |
| 13 | 统一半径通过单一数值传递，不生成与点数等长的重复半径列表。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateFromPoints()` 与 `SampleCurves()` |
| 14 | 释放确认独占的旧结果、临时对象及失效缓存，保留仍被下游共享的数据。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `Changed()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Dispose()`, `Boolean()` 与 `Filter()` |
| 15 | 简化点和曲线从托管数组到原生粒子输入的传递路径，减少中间转换。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateFromPoints()`; [DendroParticle.h](DendroAPI/DendroParticle.h) |
| 16 | 统一旧缓冲兼容接口的原生分配和释放协议，异常路径使用配套释放机制。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): 旧版顶点/面缓冲接口, `DendroClosestPoint()` 与 `DendroFreeBuffer()` |
| 17 | 清理失败、取消及未交付的独占结果；将部分原生场占用计入托管内存压力提示。 | [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): `VolumeJob`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Dispose()` 与 内存压力 |

## 布尔运算与查询

| 编号 | 优化升级点 | 主要代码位置 |
| --- | --- | --- |
| 18 | 坐标变换和背景带宽一致时采用直接布尔路径，跳过不必要的重采样。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `SameTransform()` 与 `Boolean()` |
| 19 | 缓存条件匹配的距离场对齐结果，体积变更后失效。 | [DendroGrid.h](DendroAPI/DendroGrid.h)和 [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `aligned`, `Changed()` 与 `Boolean()` |
| 20 | 差集和交集使用世界坐标包围盒及安全扩边，明确分离时提前处理。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `ActiveBoundsDisjoint()` 与 `Boolean()` |
| 21 | 修复列表并集首个体积与自身重复计算的问题。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): list-based `Boolean()` |
| 22 | 列表布尔在最后一次操作整理稀疏树，减少逐次整理。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): 最后一次操作的 prune 标记; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroCsgStatus()` |
| 23 | 缓存最近表面点查询器，减少同一体积上重复查询的初始化工作。 | [DendroGrid.h](DendroAPI/DendroGrid.h)和 [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): cached `ClosestPoint()` |
| 24 | OpenVDB 改为一次性初始化，减少临时体积构造中的重复初始化。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `EnsureOpenVdbInitialized()` |
| 25 | 不同坐标变换或带宽的体积使用距离场重建完成对齐，处理缩放等变换。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `rebuild()`, `Transform()` 与 `Boolean()` |
| 26 | 区分无效布尔输入、正常空结果与计算故障；正常空结果返回提示。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroCsgStatus()`; [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): 结果状态处理 |
| 27 | 合并布尔和滤镜的重复包装逻辑，统一校验、复制、运算和结果处理。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Boolean()` 与 `Filter()` |
| 28 | 布尔后执行基础有效性检查，检查状态随变更失效；保留残留区域，不自动判断并删除。 | [DendroGrid.h](DendroAPI/DendroGrid.h)和 [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `Valid()` 与 `Changed()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `RefreshValidity()` |

## 预览、网格输出与修复

| 编号 | 优化升级点 | 主要代码位置 |
| --- | --- | --- |
| 29 | 中间体积按需生成显示网格，避免每次运算后立即提取完整表面。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `MarkDisplayDirty()` 与 `EnsureDisplay()` |
| 30 | 相同体积状态、IsoValue 和 Adaptivity 下复用有效网格缓存。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Matches()`, `UpdateDisplay()` 与 `CreateMesh()` |
| 31 | 大型体积预览使用独立的低细节网格路径。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `UpdateDisplay()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroPreviewSize()` |
| 32 | Rhino Mesh 批量加入顶点和面，减少逐项调用。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Extract()` |
| 33 | 精简重复法线计算，修复模式完成清理后再计算最终法线。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Extract()` 与 `RepairMesh()` |
| 34 | 大型预览使用更保守的分辨率和自适应策略，最终提取与预览路径分开处理。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `UpdateDisplay()` |
| 35 | 将小连通体过滤作为导出网格时的可选处理，保留原始体积。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateRepairedMesh()` 与 `RepairMesh()` |
| 36 | Volume to Mesh 使用独立输出及匹配缓存，避免覆盖输入体积的显示设置。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateMesh()` export cache |
| 37 | Bake 使用传入的对象属性，检查添加结果并返回实际 Rhino 对象标识。 | [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs)、[MaskGOO.cs](DendroGH/Goo/MaskGOO.cs): `BakeGeometry()` |
| 38 | 整理默认显示与带设置网格路径的法线、绕序及退化面处理。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Extract()` 与 `Orient()` |
| 39 | 移除无条件整体翻面，依据距离场内外方向和网格朝向决定是否翻转。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): field-sign winding votes; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Orient()` |
| 40 | 预览、导出和 Bake 复用公共网格提取与方向处理逻辑，各自使用对应设置。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Preview`, `CreateMesh()` 与 `Extract()`; [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs): preview |
| 41 | 小壳体清理结合面积、尺寸及面数保守筛选，保留方向反向或不明的微小闭壳。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `RepairMesh()` |
| 42 | Volume to Mesh 新增默认关闭的 Repair / Clean 布尔开关，集中控制法线和退化面修复、顶点整理及保守小壳体清理。 | [VolumeToMesh.cs](DendroGH/Components/VolumeToMesh.cs): `SolveInstance()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateRepairedMesh()` |

## 点、曲线与任务调度

| 编号 | 优化升级点 | 主要代码位置 |
| --- | --- | --- |
| 43 | 曲线按半径、体素尺寸及弦偏差自适应采样，弯曲部分按需细分。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CurveToPoints()` 与 `AddSegment()` |
| 44 | 点云建场与滤镜根据数据规模、叶节点数量及可用工作线程调整计算粒度。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `AdaptiveGrainSize()`, 点云栅格及滤镜任务粒度 |
| 45 | 八类组件共享最多两个任务名额，资源紧张时独占执行；可识别内存申请失败最多独占重试一次。 | [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): `VolumeJob.Run()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): 工作线程 arena |
| 46 | 引入 Grasshopper 后台任务、求解代次和取消处理；未交付的过期结果安全丢弃，保留同步回退。 | [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): `Retire()` 与 `SolveInstance()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): 取消回调 |

## 几何精度、输入检查与异常处理

| 编号 | 优化升级点 | 主要代码位置 |
| --- | --- | --- |
| 47 | 变换矩阵直接以 double 传递，减少精度转换。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Transform()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroTransform()` |
| 48 | 网格输入使用 double 与局部原点处理，改善大坐标、细体素下的精度。 | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateFromMesh()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `fromMesh()` |
| 49 | 统一 IsoValue 为模型单位，移除原先按体素尺寸再次换算的路径。 | [DendroSettings.cs](DendroGH/Classes/DendroSettings.cs): `Normalized()`; [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `UpdateDisplay()` |
| 50 | 增强网格质量检查与相关提示，处理开放、自交、退化及非有限输入。 | [VolumeFromMesh.cs](DendroGH/Components/VolumeFromMesh.cs): 网格警告与自交检查; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): 有限数值与退化输入检查 |
| 51 | 新建设置采用更充足的默认窄带，统一参数范围处理；已有文件的显式参数仍按其输入处理。 | [DendroSettings.cs](DendroGH/Classes/DendroSettings.cs): defaults 与 `Normalized()`; [VolumeSettings.cs](DendroGH/Components/VolumeSettings.cs): `SolveInstance()` |
| 52 | 原生入口检查空指针、数组长度、索引及元素对齐、有限数值和有效体积。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): points, mesh, transform, CSG 与 filter接口 |
| 53 | VDB 读写检查文件及网格状态，捕获失败并返回真实结果。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `Read()` 与 `Write()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Read()` 与 `Write()` |
| 54 | Smooth、Offset、Blend 及 Mask 操作增加有效性保护，减少空网格进入底层。 | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `maskOK()` 与 `applyFilter()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): filter cores |
| 55 | 未支持的空间 Morph 返回明确状态，避免直接抛出未实现异常打断求解。 | [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs)、[MaskGOO.cs](DendroGH/Goo/MaskGOO.cs): `Morph()` |
| 56 | 统一 Voxel Size、Bandwidth、IsoValue 和 Adaptivity 的默认值、范围及非法值处理。 | [DendroSettings.cs](DendroGH/Classes/DendroSettings.cs): `Normalized()`; [DendroMask.cs](DendroGH/Classes/DendroMask.cs): Min/Max |
| 57 | 内部使用规范化 Settings 副本，避免修改多个组件共享的输入设置。 | [DendroSettings.cs](DendroGH/Classes/DendroSettings.cs): `Normalized()`; [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): 设置快照 |
| 58 | 统一距离场内负外正约定，读取负背景场时整体反号并保持激活状态。 | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `Read()` 场符号规范化 |

## 依赖升级与回归验证

| 编号 | 优化升级点 | 主要代码位置 |
| --- | --- | --- |
| 59 | 升级 OpenVDB 13.2.0，适配 vcpkg overlay、CMake、Visual Studio 与 DLL 依赖配置。 | [CMakeLists.txt](DendroAPI/CMakeLists.txt), [vcpkg.json](vcpkg.json), [vcpkg overlay](vcpkg-overlays/openvdb/portfile.cmake), [DendroAPI.vcxproj](DendroAPI/DendroAPI.vcxproj), [install-native.ps1](DendroAPI/install-native.ps1) |
| 60 | 增加绕序/空腔、接触与分离布尔、小孤岛等回归样例，并检查几何偏差与资源处理。 | 未包含在公开源码中；测试代码已按发布要求从仓库移除。 |

## 清单外的配套改动（不计入 60 项）

- `DendroMask(DendroVolume)` 的默认 Mask 范围从 `0–0` 改为 `0–1`，并对 Min / Max 增加有限值与范围校验：[`DendroMask.cs`](DendroGH/Classes/DendroMask.cs)。这是会影响 Mask 默认行为的修正，不只是性能优化。
- 插件程序集标题、产品名和版本更新为 Dendro 1.1.0；Grasshopper 显示名称及联系地址也调整为当前仓库信息：[`AssemblyInfo.cs`](DendroGH/Properties/AssemblyInfo.cs)、[`DendroGHInfo.cs`](DendroGH/DendroGHInfo.cs)。
- C# 构建改为生成 `.gha` 输出并启用预序列化资源支持；同时移除旧 Rhino 6 调试启动路径和过时的 RhinoCommon 绑定重定向：[`DendroGH.csproj`](DendroGH/DendroGH.csproj)、[`app.config`](DendroGH/app.config)。
- `.gitignore` 增加本地依赖、构建产物和发布文件的忽略规则；这只影响仓库管理，不改变插件运行行为： [`.gitignore`](.gitignore)。
- `VolumeGOO.CastTo()` 现在返回显示网格的副本，避免调用方改写 Dendro 自己缓存的网格：[`VolumeGOO.cs`](DendroGH/Goo/VolumeGOO.cs)。这是数据隔离行为，清单目前没有单独列出。
- 回归程序按发布要求没有放入公开源码，因此第 60 项的测试位置无法从 GitHub 仓库直接打开或复跑；相关测试仅在维护者本地归档。核对本地测试后，未找到明确的薄壁专项样例，故没有把薄壁列为已覆盖内容。

**审查备注：**第 7 项提到的 `DendroMesh.cpp/.h` 仍留在源码树中，但已从原生 CMake / Visual Studio 编译目标移除，当前没有被其他源码引用。因此它不是当前插件运行路径上的性能优化；这两份遗留文件是否删除，可另行决定。

**待验证的兼容风险：**第 42 项新增了 `Repair / Clean` 输入，但代码中没有看到针对旧 GH 存档（只有两个旧输入）的显式升级迁移处理。最近的“Input parameter chunk is missing”弹窗与此情况吻合，但还没有在原始 GH 文件上复现确认。清单应补上“旧 GH 文件参数迁移/读取兼容”及其回归验证；在验证前，不应把旧文件兼容当成已确认。
