<p align="center">
  <a href="./OPTIMIZATIONS.md"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="./OPTIMIZATIONS.en.md"><kbd>English</kbd></a>
</p>

# Optimizations and upgrades

This branch contains 60 source-level improvements covering resource management, operations, output, scheduling, precision and build configuration.

## Memory management and data transfer

| No. | Improvement |
| --- | --- |
| 1 | Added a matching native buffer release entry point to correct the mismatch between C++ allocation and C# deallocation. |
| 2 | Transferred ownership of completed results to Goo wrappers, avoiding another deep volume copy during wrapping. |
| 3 | Removed duplicate deep copies in the DuplicateGoo path. |
| 4 | Removed redundant retention of the old native display mesh and managed mesh extraction separately from the managed display cache. |
| 5 | Adjusted C++ pass-by-value parameters and return paths to reduce unnecessary mesh and volume-container copies. |
| 6 | Removed empty volume objects created before reading Grasshopper inputs and subsequently overwritten. |
| 7 | Reduced DendroMesh container copying and streamlined bulk data access. |
| 8 | Simplified intermediate conversions between input meshes and the OpenVDB adapter to reduce temporary data. |
| 9 | Used three-index structures for input triangles instead of storing an unused fourth index. |
| 10 | Used caller-provided arrays in the main mesh transfer path to reduce native allocations, managed copies and intermediate buffers. |
| 11 | Used read-only input references for mask operations to reduce temporary copies of entire mask grids. |
| 12 | Simplified particle input to the positions and radii needed for volume construction. |
| 13 | Passed a uniform radius as a single value instead of generating a repeated radius list for every point. |
| 14 | Released old results, temporary objects and invalidated caches with exclusive ownership while preserving data shared by downstream components. |
| 15 | Simplified the transfer of points and sampled curves from managed arrays to native particle input, reducing intermediate conversions. |
| 16 | Unified native allocation and release for legacy buffer interfaces, including matching cleanup on exception paths. |
| 17 | Cleaned up failed, canceled and undelivered results with exclusive ownership; reported part of the native field memory usage as managed memory pressure. |

## Boolean operations and queries

| No. | Improvement |
| --- | --- |
| 18 | Used a direct Boolean path when transforms and background bandwidths match, skipping unnecessary resampling. |
| 19 | Cached matching distance-field alignment results and invalidated them when the volume changes. |
| 20 | Used world-space bounding boxes with safety margins to handle clearly disjoint difference and intersection inputs early. |
| 21 | Fixed redundant self-union of the first volume in list-based union operations. |
| 22 | Deferred sparse-tree pruning until the final operation in a Boolean list. |
| 23 | Cached the closest-surface-point query object to reduce initialization for repeated queries on the same volume. |
| 24 | Initialized OpenVDB once instead of repeating initialization for temporary volumes. |
| 25 | Rebuilt distance fields to align volumes with different transforms or bandwidths, including scaled inputs. |
| 26 | Distinguished invalid Boolean input, valid empty results and computation failures; returned a remark for valid empty results. |
| 27 | Consolidated repeated Boolean and filter wrapper logic for validation, copying, execution and result handling. |
| 28 | Added basic post-Boolean validity checks, invalidated by subsequent changes; preserved residual regions without automatically identifying and deleting them. |

## Preview, mesh output and repair

| No. | Improvement |
| --- | --- |
| 29 | Generated display meshes for intermediate volumes on demand rather than extracting a full surface after every operation. |
| 30 | Reused valid mesh caches when volume state, IsoValue and Adaptivity match. |
| 31 | Used a separate low-detail mesh path for previews of large volumes. |
| 32 | Added Rhino Mesh vertices and faces in batches to reduce per-item calls. |
| 33 | Reduced repeated normal calculations and computed final normals after cleanup in repair mode. |
| 34 | Used a more conservative preview resolution and adaptivity strategy for large volumes, keeping final extraction separate from preview generation. |
| 35 | Made small connected-component filtering optional at mesh export while preserving the original volume. |
| 36 | Used independent output and matching caches in Volume to Mesh to avoid overwriting the input volume's display settings. |
| 37 | Used the supplied object attributes for Bake, checked the add result and returned the actual Rhino object identifier. |
| 38 | Consolidated normal, winding and degenerate-face handling for default display and settings-based mesh paths. |
| 39 | Removed unconditional whole-mesh flipping and used the distance-field sign convention and mesh orientation to determine whether a flip is needed. |
| 40 | Shared mesh extraction and orientation logic across preview, export and Bake, using the settings appropriate to each path. |
| 41 | Conservatively screened small shells by area, size and face count; preserved tiny closed shells with reversed or uncertain orientation. |
| 42 | Added a Repair / Clean Boolean input to Volume to Mesh, disabled by default, to control normal and degenerate-face repair, vertex cleanup and conservative small-shell removal. |

## Points, curves and task scheduling

| No. | Improvement |
| --- | --- |
| 43 | Adaptively sampled curves using radius, voxel size and chord deviation, subdividing curved sections as needed. |
| 44 | Adjusted task granularity for point-cloud volume construction and filters according to data size, leaf count and available worker threads. |
| 45 | Shared at most two task slots across eight component types, switched to exclusive execution under resource pressure, and retried identifiable allocation failures at most once with exclusive execution. |
| 46 | Added Grasshopper background tasks, solution-generation tracking and cancellation; safely discarded undelivered stale results and retained a synchronous fallback. |

## Geometric precision, input validation and error handling

| No. | Improvement |
| --- | --- |
| 47 | Passed transform matrices directly as doubles to reduce precision conversions. |
| 48 | Used double-precision mesh input and local origins to improve precision with large coordinates and small voxels. |
| 49 | Standardized IsoValue in model units and removed the previous extra conversion by voxel size. |
| 50 | Strengthened mesh-quality checks and messages for open, self-intersecting, degenerate and non-finite inputs. |
| 51 | Used a wider default narrow band for new settings and consistent parameter-range handling; retained explicitly supplied parameters in existing files. |
| 52 | Checked null pointers, array lengths, indices, element alignment, finite values and valid volumes at native entry points. |
| 53 | Checked file and grid state during VDB reads and writes, caught failures and returned the actual result. |
| 54 | Added validity guards to Smooth, Offset, Blend and mask operations to reduce invalid grids reaching native code. |
| 55 | Returned an explicit unsupported status for unsupported spatial Morph operations instead of interrupting the solution with a not-implemented exception. |
| 56 | Unified defaults, ranges and invalid-value handling for Voxel Size, Bandwidth, IsoValue and Adaptivity. |
| 57 | Used normalized internal Settings copies to avoid modifying input settings shared by multiple components. |
| 58 | Standardized distance fields as negative inside and positive outside; inverted negative-background fields on read while preserving active states. |

## Dependencies and regression checks

| No. | Improvement |
| --- | --- |
| 59 | Upgraded to OpenVDB 13.2.0 and adapted the vcpkg overlay, CMake, Visual Studio and DLL dependency configuration. |
| 60 | Added regression cases for normals, thin walls, touching and disjoint Boolean inputs, and small islands, checking geometric deviations and resource handling. |
