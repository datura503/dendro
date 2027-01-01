<p align="center">
  <a href="./INSTALL.md"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="./INSTALL.en.md"><kbd>English</kbd></a>
</p>

# Installation

Supported environment: Windows x64, Rhino 8 / Grasshopper.

1. Save your work and close Rhino.
2. Back up the entire original Dendro installation directory and move the old version out of the Grasshopper loading path.
3. Extract the complete release package into a folder inside Grasshopper Libraries, such as dendro.
4. Keep all dependency DLLs in their package locations and install the x64 Visual C++ runtime matching the build toolset.
5. If Windows blocks downloaded files, unblock the ZIP in its properties before extracting it.
6. Start Rhino / Grasshopper, confirm that Dendro version 1.1.0.0 is loaded, and check existing definitions using a copy of your GH file.

This version retains the original plugin and component GUIDs. Do not mix it with the original version or the earlier side-by-side build. Existing input and output port names are preserved; Volume to Mesh also provides a Repair / Clean input, disabled by default.

To roll back, close Rhino, move the new version out of the loading path and restore the complete original backup. Do not replace only an individual DLL.

Complex models have known output differences from the original version; see the [README](README.en.md). Check slender members, thin walls, holes and internal structures before production use.
