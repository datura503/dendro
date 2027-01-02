<p align="center">
  <a href="./OPTIMIZATIONS.md"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="./OPTIMIZATIONS.en.md"><kbd>English</kbd></a>
</p>

# Optimizations and upgrades

This branch contains 60 source-level improvements covering resource management, operations, output, scheduling, precision and build configuration.

## Memory management and data transfer

| No. | Improvement | Main code locations |
| --- | --- | --- |
| 1 | Added a matching native buffer release entry point to correct the mismatch between C++ allocation and C# deallocation. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroFreeBuffer()` |
| 2 | Transferred ownership of completed results to Goo wrappers, avoiding another deep volume copy during wrapping. | [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs): ownership constructor; [MaskGOO.cs](DendroGH/Goo/MaskGOO.cs): ownership constructor; [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): result handoff |
| 3 | Removed duplicate deep copies in the DuplicateGoo path. | [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs) and [MaskGOO.cs](DendroGH/Goo/MaskGOO.cs): `DuplicateGoo()` |
| 4 | Removed redundant retention of the old native display mesh and managed mesh extraction separately from the managed display cache. | [DendroGrid.h](DendroAPI/DendroGrid.h): grid mesh members; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): display and extraction caches |
| 5 | Adjusted C++ pass-by-value parameters and return paths to reduce unnecessary mesh and volume-container copies. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): copy constructor, `Boolean()` and mask-filter overloads |
| 6 | Removed empty volume objects created before reading Grasshopper inputs and subsequently overwritten. | [VolumeFromMesh.cs](DendroGH/Components/VolumeFromMesh.cs), [ReadFile.cs](DendroGH/Components/ReadFile.cs) and [VolumeToMesh.cs](DendroGH/Components/VolumeToMesh.cs): input acquisition |
| 7 | Reduced DendroMesh container copying and streamlined bulk data access. | [DendroMesh.cpp](DendroAPI/DendroMesh.cpp) and [DendroMesh.h](DendroAPI/DendroMesh.h) (legacy files; no longer in the native build) |
| 8 | Simplified intermediate conversions between input meshes and the OpenVDB adapter to reduce temporary data. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `fromMesh()` |
| 9 | Used three-index structures for input triangles instead of storing an unused fourth index. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `fromMesh()` face conversion |
| 10 | Used caller-provided arrays in the main mesh transfer path to reduce native allocations, managed copies and intermediate buffers. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroCopyMesh()`; [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `CopyMesh()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Extract()` |
| 11 | Used read-only input references for mask operations to reduce temporary copies of entire mask grids. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): mask filter entry points; [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): mask overloads |
| 12 | Simplified particle input to the positions and radii needed for volume construction. | [DendroParticle.h](DendroAPI/DendroParticle.h): particle input view |
| 13 | Passed a uniform radius as a single value instead of generating a repeated radius list for every point. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateFromPoints()` and `SampleCurves()` |
| 14 | Released old results, temporary objects and invalidated caches with exclusive ownership while preserving data shared by downstream components. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `Changed()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Dispose()`, `Boolean()` and `Filter()` |
| 15 | Simplified the transfer of points and sampled curves from managed arrays to native particle input, reducing intermediate conversions. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateFromPoints()`; [DendroParticle.h](DendroAPI/DendroParticle.h) |
| 16 | Unified native allocation and release for legacy buffer interfaces, including matching cleanup on exception paths. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): legacy vertex/face buffers, `DendroClosestPoint()` and `DendroFreeBuffer()` |
| 17 | Cleaned up failed, canceled and undelivered results with exclusive ownership; reported part of the native field memory usage as managed memory pressure. | [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): `VolumeJob`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Dispose()` and memory pressure |

## Boolean operations and queries

| No. | Improvement | Main code locations |
| --- | --- | --- |
| 18 | Used a direct Boolean path when transforms and background bandwidths match, skipping unnecessary resampling. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `SameTransform()` and `Boolean()` |
| 19 | Cached matching distance-field alignment results and invalidated them when the volume changes. | [DendroGrid.h](DendroAPI/DendroGrid.h) and [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `aligned`, `Changed()` and `Boolean()` |
| 20 | Used world-space bounding boxes with safety margins to handle clearly disjoint difference and intersection inputs early. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `ActiveBoundsDisjoint()` and `Boolean()` |
| 21 | Fixed redundant self-union of the first volume in list-based union operations. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): list-based `Boolean()` |
| 22 | Deferred sparse-tree pruning until the final operation in a Boolean list. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): last-operation prune flag; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroCsgStatus()` |
| 23 | Cached the closest-surface-point query object to reduce initialization for repeated queries on the same volume. | [DendroGrid.h](DendroAPI/DendroGrid.h) and [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): cached `ClosestPoint()` |
| 24 | Initialized OpenVDB once instead of repeating initialization for temporary volumes. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `EnsureOpenVdbInitialized()` |
| 25 | Rebuilt distance fields to align volumes with different transforms or bandwidths, including scaled inputs. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `rebuild()`, `Transform()` and `Boolean()` |
| 26 | Distinguished invalid Boolean input, valid empty results and computation failures; returned a remark for valid empty results. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroCsgStatus()`; [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): result status handling |
| 27 | Consolidated repeated Boolean and filter wrapper logic for validation, copying, execution and result handling. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Boolean()` and `Filter()` |
| 28 | Added basic post-Boolean validity checks, invalidated by subsequent changes; preserved residual regions without automatically identifying and deleting them. | [DendroGrid.h](DendroAPI/DendroGrid.h) and [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `Valid()` and `Changed()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `RefreshValidity()` |

## Preview, mesh output and repair

| No. | Improvement | Main code locations |
| --- | --- | --- |
| 29 | Generated display meshes for intermediate volumes on demand rather than extracting a full surface after every operation. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `MarkDisplayDirty()` and `EnsureDisplay()` |
| 30 | Reused valid mesh caches when volume state, IsoValue and Adaptivity match. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Matches()`, `UpdateDisplay()` and `CreateMesh()` |
| 31 | Used a separate low-detail mesh path for previews of large volumes. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `UpdateDisplay()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroPreviewSize()` |
| 32 | Added Rhino Mesh vertices and faces in batches to reduce per-item calls. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Extract()` |
| 33 | Reduced repeated normal calculations and computed final normals after cleanup in repair mode. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Extract()` and `RepairMesh()` |
| 34 | Used a more conservative preview resolution and adaptivity strategy for large volumes, keeping final extraction separate from preview generation. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `UpdateDisplay()` |
| 35 | Made small connected-component filtering optional at mesh export while preserving the original volume. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateRepairedMesh()` and `RepairMesh()` |
| 36 | Used independent output and matching caches in Volume to Mesh to avoid overwriting the input volume's display settings. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateMesh()` export cache |
| 37 | Used the supplied object attributes for Bake, checked the add result and returned the actual Rhino object identifier. | [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs) and [MaskGOO.cs](DendroGH/Goo/MaskGOO.cs): `BakeGeometry()` |
| 38 | Consolidated normal, winding and degenerate-face handling for default display and settings-based mesh paths. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Extract()` and `Orient()` |
| 39 | Removed unconditional whole-mesh flipping and used the distance-field sign convention and mesh orientation to determine whether a flip is needed. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): field-sign winding votes; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Orient()` |
| 40 | Shared mesh extraction and orientation logic across preview, export and Bake, using the settings appropriate to each path. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Preview`, `CreateMesh()` and `Extract()`; [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs): preview |
| 41 | Conservatively screened small shells by area, size and face count; preserved tiny closed shells with reversed or uncertain orientation. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `RepairMesh()` |
| 42 | Added a Repair / Clean Boolean input to Volume to Mesh, disabled by default, to control normal and degenerate-face repair, vertex cleanup and conservative small-shell removal. | [VolumeToMesh.cs](DendroGH/Components/VolumeToMesh.cs): `SolveInstance()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateRepairedMesh()` |

## Points, curves and task scheduling

| No. | Improvement | Main code locations |
| --- | --- | --- |
| 43 | Adaptively sampled curves using radius, voxel size and chord deviation, subdividing curved sections as needed. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CurveToPoints()` and `AddSegment()` |
| 44 | Adjusted task granularity for point-cloud volume construction and filters according to data size, leaf count and available worker threads. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `AdaptiveGrainSize()`, point raster grain and filter grain sizes |
| 45 | Shared at most two task slots across eight component types, switched to exclusive execution under resource pressure, and retried identifiable allocation failures at most once with exclusive execution. | [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): `VolumeJob.Run()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): worker arenas |
| 46 | Added Grasshopper background tasks, solution-generation tracking and cancellation; safely discarded undelivered stale results and retained a synchronous fallback. | [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): `Retire()` and `SolveInstance()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): cancellation callback |

## Geometric precision, input validation and error handling

| No. | Improvement | Main code locations |
| --- | --- | --- |
| 47 | Passed transform matrices directly as doubles to reduce precision conversions. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Transform()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `DendroTransform()` |
| 48 | Used double-precision mesh input and local origins to improve precision with large coordinates and small voxels. | [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `CreateFromMesh()`; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `fromMesh()` |
| 49 | Standardized IsoValue in model units and removed the previous extra conversion by voxel size. | [DendroSettings.cs](DendroGH/Classes/DendroSettings.cs): `Normalized()`; [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `UpdateDisplay()` |
| 50 | Strengthened mesh-quality checks and messages for open, self-intersecting, degenerate and non-finite inputs. | [VolumeFromMesh.cs](DendroGH/Components/VolumeFromMesh.cs): mesh warnings/intersection check; [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): finite and degenerate input checks |
| 51 | Used a wider default narrow band for new settings and consistent parameter-range handling; retained explicitly supplied parameters in existing files. | [DendroSettings.cs](DendroGH/Classes/DendroSettings.cs): defaults and `Normalized()`; [VolumeSettings.cs](DendroGH/Components/VolumeSettings.cs): `SolveInstance()` |
| 52 | Checked null pointers, array lengths, indices, element alignment, finite values and valid volumes at native entry points. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): points, mesh, transform, CSG and filter entry points |
| 53 | Checked file and grid state during VDB reads and writes, caught failures and returned the actual result. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `Read()` and `Write()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): `Read()` and `Write()` |
| 54 | Added validity guards to Smooth, Offset, Blend and mask operations to reduce invalid grids reaching native code. | [DendroAPI.cpp](DendroAPI/DendroAPI.cpp): `maskOK()` and `applyFilter()`; [DendroVolume.cs](DendroGH/Classes/DendroVolume.cs): filter cores |
| 55 | Returned an explicit unsupported status for unsupported spatial Morph operations instead of interrupting the solution with a not-implemented exception. | [VolumeGOO.cs](DendroGH/Goo/VolumeGOO.cs) and [MaskGOO.cs](DendroGH/Goo/MaskGOO.cs): `Morph()` |
| 56 | Unified defaults, ranges and invalid-value handling for Voxel Size, Bandwidth, IsoValue and Adaptivity. | [DendroSettings.cs](DendroGH/Classes/DendroSettings.cs): `Normalized()`; [DendroMask.cs](DendroGH/Classes/DendroMask.cs): Min/Max |
| 57 | Used normalized internal Settings copies to avoid modifying input settings shared by multiple components. | [DendroSettings.cs](DendroGH/Classes/DendroSettings.cs): `Normalized()`; [VolumeTaskComponent.cs](DendroGH/Components/VolumeTaskComponent.cs): settings snapshot |
| 58 | Standardized distance fields as negative inside and positive outside; inverted negative-background fields on read while preserving active states. | [DendroGrid.cpp](DendroAPI/DendroGrid.cpp): `Read()` field-sign normalization |

## Dependencies and regression checks

| No. | Improvement | Main code locations |
| --- | --- | --- |
| 59 | Upgraded to OpenVDB 13.2.0 and adapted the vcpkg overlay, CMake, Visual Studio and DLL dependency configuration. | [CMakeLists.txt](DendroAPI/CMakeLists.txt), [vcpkg.json](vcpkg.json), [vcpkg overlay](vcpkg-overlays/openvdb/portfile.cmake), [DendroAPI.vcxproj](DendroAPI/DendroAPI.vcxproj), [install-native.ps1](DendroAPI/install-native.ps1) |
| 60 | Added regression cases for winding and cavities, touching and disjoint Boolean inputs, and small islands, checking geometric deviations and resource handling. | Not included in the published source; tests were removed from the repository for release. |

## Companion changes outside the 60-item list

- The default Mask range for `DendroMask(DendroVolume)` changed from `0–0` to `0–1`, and Min / Max now validate finite values and range: [`DendroMask.cs`](DendroGH/Classes/DendroMask.cs). This changes default Mask behavior; it is not only a performance optimization.
- Assembly title, product name and version were updated to Dendro 1.1.0; the Grasshopper display name and contact address were also changed to the current repository details: [`AssemblyInfo.cs`](DendroGH/Properties/AssemblyInfo.cs), [`DendroGHInfo.cs`](DendroGH/DendroGHInfo.cs).
- The C# build now emits a `.gha` file and enables preserialized resource support; the old Rhino 6 debug launch setting and obsolete RhinoCommon binding redirect were removed: [`DendroGH.csproj`](DendroGH/DendroGH.csproj), [`app.config`](DendroGH/app.config).
- `.gitignore` now excludes local dependencies, build output and release files. This is repository housekeeping and does not change plugin behavior: [`.gitignore`](.gitignore).
- `VolumeGOO.CastTo()` now returns a copy of the display mesh so callers cannot mutate Dendro's cached mesh: [`VolumeGOO.cs`](DendroGH/Goo/VolumeGOO.cs). This data-isolation behavior is not listed separately today.
- Regression programs were excluded from the published source as requested. Therefore item 60's tests cannot be opened or rerun directly from the GitHub repository; the test files are archived locally by the maintainer. The local regression sources do not contain an identifiable thin-wall-specific fixture, so thin walls are not listed as covered.

**Review note:** The `DendroMesh.cpp/.h` files referenced by item 7 remain in the source tree, but were removed from both native CMake and Visual Studio build targets and have no remaining source callers. They are not part of the current plugin runtime path, so they do not provide a runtime performance gain. Deleting these legacy files can be considered separately.

**Compatibility risk to verify:** Item 42 adds the `Repair / Clean` input, but the code has no explicit migration for old GH archives that contain only the two original inputs. The recent “Input parameter chunk is missing” dialog is consistent with this case, but it has not yet been reproduced with the original GH file. Add old-document parameter migration/loading compatibility and a regression check to the list; do not call old-file compatibility confirmed until that check passes.
