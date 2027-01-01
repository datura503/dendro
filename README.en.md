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

## Known issue

The selected main shell increased from 17,044,868 to 21,491,108 faces (+26.09%). The earlier investigation identified these leading factors:

- **Wider curve sampling intervals:** the original spacing was radius × 0.25; the new base spacing is `min(radius × 0.5, √(radius × voxel size))`, with further subdivision in curved regions. Sparser sphere samples can introduce small surface undulations that require more adaptive mesh faces. Independent straight-rod tests showed approximately 4–5% more faces for some parameters.
- **Level-set rebuilding for mixed-resolution booleans:** the case combines 0.1 mm and 0.2 mm voxels. The new path uses `levelSetRebuild` instead of the original interpolation-based resampling, potentially changing strut connections, holes and local surfaces. Independent tests confirmed face-count changes in either direction, depending on the model.
- **Adaptive meshing can amplify surface differences:** the case uses Adaptivity = 0.1. Local undulations and connectivity changes can alter face merging even when this parameter remains unchanged.
- **Main-shell selection changed downstream:** MshReduce+ switched from area-based to volume-based selection. The 4.45-million-face difference therefore concerns the selected main shell, not Dendro's total raw mesh output. Previously separate structures may also have joined the main shell; this remains unconfirmed.

The increase is not established as an accuracy improvement. In 12 earlier baseline comparisons with identical point inputs and no mixed-resolution booleans, both versions produced identical face counts, so the OpenVDB upgrade itself is not the leading suspect. This case used IsoValue = 0 and did not enable Repair / Clean; neither is a leading explanation. The individual contributions to the full-case difference have not yet been isolated, and the performance figures include this output difference. Check local geometry in thin walls, slender members and holes.

## Usage and building

Original component names and existing ports are retained; the version number identifies this update. Back up and move the original version out of the loading path before installation to avoid duplicate component GUIDs.

- [Installation](INSTALL.en.md)
- [Building from source](BUILDING.en.md)
- [Changelog](CHANGELOG.en.md)

When reporting an issue, include the version, reproduction steps and a minimal GH file that you can share.

## Credits and license

The original project was developed by **ecr labs**. This is an independently maintained community optimization fork that retains the original attribution and [MPL-2.0 license](LICENSE). Thanks to the maintainers of Dendro, OpenVDB and its dependencies.
