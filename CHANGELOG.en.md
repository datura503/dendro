<p align="center">
  <a href="./CHANGELOG.md"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="./CHANGELOG.en.md"><kbd>English</kbd></a>
</p>

# Changelog

## 1.1.0

- Upgraded to OpenVDB 13.2.0 and updated native and managed build configuration.
- Improved native buffer release, object ownership and temporary resource lifetimes.
- Reduced intermediate copies of volumes, meshes and particle input.
- Added Boolean fast paths, alignment caching and closest-surface-point query caching.
- Extracted preview meshes on demand, reused output caches and built Rhino meshes in batches.
- Adjusted curve sampling and related task granularity.
- Added bounded background scheduling, cancellation and limited allocation-failure retries to selected components.
- Strengthened input validation, settings normalization, file-status reporting and error handling.
- Corrected orientation handling and added a Repair / Clean input, disabled by default.
- Restored original component names, existing ports, plugin and component GUIDs, and the DendroGH / DendroAPI file identities; retained assembly version 1.1.0.0.

See the [README](README.en.md) for the full improvement list, real-world performance and geometric differences. Plugins sharing the original GUIDs cannot be loaded at the same time.
