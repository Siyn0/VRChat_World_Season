# VRChat_World_Season
四季庭院 · VRChat 世界

## P0 本地开发

项目使用 Unity 2022.3.62f1c1（中国区）、VRChat SDK Base 和 Worlds 3.10.6、VPM Resolver 0.1.29。运行时交互使用 Worlds 自带的 Udon / UdonSharp。

1. 克隆后在 Creator Companion 中添加仓库根目录，按 `Packages/vpm-manifest.json` 恢复包。SDK 本体由 VPM 管理。
2. 用上述 Unity 版本打开项目，等待首次导入和脚本编译完成。打开 [Season 主场景](Assets/Season/Scenes/Season.unity)。
3. 在 Unity 中进入 Play 模式，用 ClientSim 测试。出生点位于 20 × 20 米测试地面上，玩家朝向 +Z。走出边缘并跌到 Y = -5 米以下后，应回到出生点。
4. 在 VRChat SDK → Show Control Panel → Builder 中使用 Build & Test 做客户端验证。首次启动测试客户端时勾选 Enable World Reload，之后可用 Build & Reload 复用该会话。手动启动客户端时可使用 `--watch-worlds`。此选项会让客户端自动进入新构建的本地世界。

## 版本兼容

该编辑器与 [VRChat 官方指定版本](https://creators.vrchat.com/sdk/upgrade/current-unity-version/) 有差异，发布前需单独验证客户端兼容性。

Worlds 3.10.6 的 Easy Event Editor 会访问此编辑器已移除的内部字段。[编辑器兼容处理](Assets/Editor/SeasonEventDrawerCompatibility.cs) 只对上述版本组合保留 Unity 原生事件面板。升级后请重新检查。该文件不会进入世界运行时。
