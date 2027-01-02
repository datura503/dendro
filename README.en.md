<p align="center">
  <a href="https://github.com/datura503/dendro#简体中文"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="https://github.com/datura503/dendro#english"><kbd>English</kbd></a>
</p>

# Dendro

An OpenVDB-based volumetric modeling plugin for Rhino / Grasshopper. This community fork builds on [ryein/dendro](https://github.com/ryein/dendro), focusing on performance, memory management and stability during repeated computation.

**Version: 1.1.0 · Platform: Windows x64 / Rhino 8 / Grasshopper**

This optimized version currently does not support macOS. No Mac installation package is available.

## Main improvements

- **Memory management:** corrected native buffer release, reduced duplicate volume, mesh and particle data copies, and cleaned up temporary results from failed or canceled tasks.
- **Boolean operations:** skipped unnecessary resampling, added alignment caching and spatial early exits, removed redundant self-union, and reduced repeated cleanup in operation chains.
- **Mesh output:** generated previews on demand, reused mesh caches, constructed Rhino meshes in batches, and reduced data transfers and repeated normal calculations.
- **Volume construction and scheduling:** introduced adaptive curve sampling, adjusted task granularity for point clouds and filters, and added bounded background tasks, cancellation and memory-allocation failure retries.
- **Precision and stability:** improved large-coordinate handling, unified settings and isovalue units, and strengthened input validation and error handling.
- **Repair and cleanup:** added an optional **Repair / Clean (R)** input to Volume to Mesh, disabled by default, for normals, degenerate faces and qualifying small shells.
- **Dependencies:** upgraded to OpenVDB 13.2.0 and updated Windows build and dependency configuration.

See the [full list of 60 improvements](OPTIMIZATIONS.en.md).

## Real-world performance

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

## Known issue

Some models may differ from the original version in local geometry and output face count. The following changes are potential contributors:

- **Curve sampling:** base spacing changed from radius × 0.25 to `min(radius × 0.5, √(radius × voxel size))`, with further subdivision in curved regions. Sparser sphere samples can introduce small surface undulations, affecting strut shape and output face count.
- **Mixed-resolution booleans:** when volumes with different voxel sizes or coordinate transforms are combined, the new path rebuilds the level set using `levelSetRebuild`. This can alter thin walls, strut connections, small holes and local surfaces.
- **Adaptive meshing:** local surface undulations and connectivity changes affect face merging, so output face counts may increase or decrease even with the same Adaptivity setting.

## Usage and building

Original component names and existing ports are retained; the version number identifies this update. Back up and move the original version out of the loading path before installation to avoid duplicate component GUIDs.

- [Installation](INSTALL.en.md)
- [Building from source](BUILDING.en.md)
- [Changelog](CHANGELOG.en.md)

When reporting an issue, include the version, reproduction steps and a minimal GH file that you can share.

## Credits and license

The original project was developed by **ecr labs**. This project improves the original Dendro and retains its attribution and [MPL-2.0 license](LICENSE). These improvements are intended for contribution back to the upstream project. Thanks to the maintainers of Dendro, OpenVDB and its dependencies.
