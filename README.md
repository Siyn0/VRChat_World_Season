# VRChat_World_Season
四季庭院 · VRChat 世界

## P1 四季庭院

![从出生点看岁时仪和花树](ArtSource/Courtyard/Arrival.png)

[春分](ArtSource/Courtyard/Spring.png) · [夏至](ArtSource/Courtyard/Summer.png) · [秋分](ArtSource/Courtyard/Autumn.png) · [冬至](ArtSource/Courtyard/Winter.png) · [岁时仪与风铃](ArtSource/Courtyard/Dial.png)

沿石路走近桌子，瞄准岁时仪的樱花、绿叶、枫叶或雪花就能换季。庭院每 3 分钟自动换季，一轮 12 分钟。按右侧旋钮可暂停或继续循环。暂停时仍可选季节，选季或恢复循环会从该季重新计时。拨动左侧风铃可开关自己的音乐。

房间共享季节和暂停状态。[SeasonClock](Assets/Season/Udon/SeasonClock.cs) 通过 Udon 手动同步起始季节、暂停标记和服务器时间戳。指针、齿轮、换色、飘落和音效在本地表现。背景音乐和两段音效由[原创配乐脚本](ArtSource/Courtyard/score.py)生成。

## 本地开发

项目使用 Unity 2022.3.62f1c1（中国区）、VRChat SDK Base 和 Worlds 3.10.6、VPM Resolver 0.1.29。运行时交互使用 Worlds 自带的 Udon / UdonSharp。

1. 克隆后在 Creator Companion 中添加仓库根目录，按 `Packages/vpm-manifest.json` 恢复包。SDK 本体由 VPM 管理。
2. 用上述 Unity 版本打开项目，等待首次导入和脚本编译完成。打开 [Season 主场景](Assets/Season/Scenes/Season.unity)。
3. 在 Unity 中进入 Play 模式，用 ClientSim 测试。出生点在 20 × 20 米庭院内，面向 +Z 的岁时仪。跌到 Y = -5 米以下后应回到出生点。
4. 在 VRChat SDK → Show Control Panel → Builder 中使用 Build & Test 做客户端验证。首次启动测试客户端时勾选 Enable World Reload，之后可用 Build & Reload 复用该会话。手动启动客户端时可使用 `--watch-worlds`。此选项会让客户端自动进入新构建的本地世界。

## 美术和验证

场景网格由 [CourtyardMesh](Assets/Editor/CourtyardMesh.cs) 根据五个 `.grove` 文件的种子在编辑器导入时生成。修改生成规则后提高导入器版本或重新导入对应文件。碰撞体单独保存在场景中，调整布局时需一同更新。编辑器工具不会在 VRChat 内运行。

批处理使用 `-batchmode -projectPath <项目目录> -executeMethod <方法名>`。以下命令应在编辑器未打开该项目时运行。

| 方法名 | 用途 | 追加 -quit |
| --- | --- | --- |
| CourtyardLighting.Bake | 按当前布局重新烘焙太阳阴影并生成预览 | 是 |
| SeasonStage.Preview | 检查出生点、交互射线和资源引用，将六张预览输出到 Logs | 是 |
| SeasonPlayTest.Run | ClientSim 触发 Udon 交互，验证暂停、选季、指针、音乐、自动循环和重生。仅在测试中将每季缩短为 5 秒 | 否 |
| CourtyardLighting.Export | 生成预览并通过 SDK 导出本地 Windows 测试包，不上传世界 | 是 |

仍需使用两个 VRChat 客户端核对中途加入、交替操作及房主离开后的同步。

## 版本兼容

该编辑器与 [VRChat 官方指定版本](https://creators.vrchat.com/sdk/upgrade/current-unity-version/) 有差异，发布前需单独验证客户端兼容性。

Worlds 3.10.6 的 Easy Event Editor 会访问此编辑器已移除的内部字段。[编辑器兼容处理](Assets/Editor/SeasonEventDrawerCompatibility.cs) 只对上述版本组合保留 Unity 原生事件面板。升级后请重新检查。该文件不会进入世界运行时。
