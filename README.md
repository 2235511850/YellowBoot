# 小黄靴 V1.1

[文档中心](docs/README.md) · [开发计划](docs/ROADMAP.md) · [交接记录](docs/handoffs/)

项目根目录为 C:\project\YellowBoot。修改 src 下的源码和 assets 素材，保留 Pet.ico 和 Pet.csproj。dist 为发布产物，每次发布会更新对应文件。
双击 打包.bat 选择操作，需要 .NET 10 SDK。发布前请退出对应版本的桌宠。
1 普通版。运行 dist\app\Pet.exe，保留同目录文件。需要 .NET 10 桌面运行时。
2 自包含单文件版。只需复制 dist\single\Pet.exe，无需另装运行时。首次编译可能需要联网。
3 重新发布普通版并生成 dist\YellowBoot-win-x64.zip，接收方解压后运行。
4 从源码编译到独立测试目录并执行 --test。
0 退出菜单。
普通版和单文件版共用用户设置。如果已经启用登录自启动，切换版本前先用原版本取消并保存，再在新版本中启用。
