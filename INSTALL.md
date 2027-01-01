<p align="center">
  <a href="./INSTALL.md"><kbd>简体中文</kbd></a>
  &nbsp;|&nbsp;
  <a href="./INSTALL.en.md"><kbd>English</kbd></a>
</p>

# 安装说明

适用环境：Windows x64、Rhino 8 / Grasshopper。

1. 保存工作并关闭 Rhino。
2. 备份原版 Dendro 整个安装目录，将旧版移出 Grasshopper 加载路径。
3. 将完整发布包解压到 Grasshopper 的 Libraries 目录内，例如 dendro 文件夹。
4. 确认全部依赖 DLL 保持在包内位置，并安装与编译工具集对应的 x64 VC 运行库。
5. 若 Windows 阻止从网络下载的文件，在解压前按系统提示解除 ZIP 的阻止状态。
6. 启动 Rhino / Grasshopper，确认加载的 Dendro 版本为 1.1.0.0，用 GH 副本验证现有文件。

本版本沿用原版插件及组件 GUID，不与原版或此前并装版混用。原有输入输出端口名称保留；Volume to Mesh 额外提供默认关闭的 Repair / Clean 开关。

如需回退，关闭 Rhino，移出新版，恢复完整旧版备份。不要仅替换单个 DLL。

复杂模型输出与原版存在已知差异，详见 README。正式使用前检查细杆、薄壁、孔洞和内部结构。
