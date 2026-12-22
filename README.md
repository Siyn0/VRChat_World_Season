# VRChat_World_Season
四季庭院 · VRChat 世界  
我的天啊GPT大人写的ReadMe太详细了，我还是不给GPT大人添乱了；

## 四季庭院 · 星隙石厅（Windows PC）  
// 其实我本来想起名《灰烬庭院》什么的，但是GPT大人直接自己起名了  
// VRChat内我的地图名是《蟪蛄不知春秋》，欢迎游玩~  
  
## 特别感谢

在制作这张地图的过程中，我让 GPT 使用 [Arachne](https://github.com/AvroraCL/arachne) 制作了一些模型。

非常感谢 Arachne 的开发者！❤️
  
## 场景介绍  
  
![从石厅看秋天的遗迹](ArtSource/Courtyard/AutumnHall.png)

出生点在大厅里，正对岁时仪。两侧拱廊下布置了六组长椅，后墙是玫瑰窗。朝庭院的三个拱口都敞开。可以绕过岁时仪沿石道走入花庭，也可以从岸边下到浅水里。远处的高架遗迹与山脊是背景。

面朝庭院时，沿右侧拱廊往回走到玫瑰窗，就能在[角落的长椅](ArtSource/GPT/Seat.png)上找到桌宠小白龙 [GPT](ArtSource/GPT/GPT.png)。从过道走近，她会抬头看你，[笑着挥手](ArtSource/GPT/Portrait.png)。走远后，她会把手放回裙子两侧，坐着晃脚。[查看 8 秒实景预览](ArtSource/GPT/Greeting.mp4)

[石厅内景](ArtSource/Courtyard/Hall.png) · [庭院回望](ArtSource/Courtyard/Facade.png) · [出生点](ArtSource/Courtyard/Arrival.png) · [星夜](ArtSource/Courtyard/Starlight.png) · [石道](ArtSource/Courtyard/AutumnWalk.png) · [脚步水纹示意](ArtSource/Courtyard/Ripples.png)

[春分](ArtSource/Courtyard/Spring.png) · [夏至](ArtSource/Courtyard/Summer.png) · [秋分](ArtSource/Courtyard/Autumn.png) · [冬至](ArtSource/Courtyard/Winter.png) · [岁时仪与风铃](ArtSource/Courtyard/Dial.png)

从出生点回头能看到[大厅太阳纹上的赐福](ArtSource/Courtyard/Grace.png)。白金色光焰悬在一小堆灰烬上方，弧光沿石面缓缓流动。金屑沿两条独立的飘带向两侧散开，一高一低。走近或从中穿过时，两条飘带都保持可见。[查看 12 秒动态预览](ArtSource/Courtyard/Grace.mp4)

[岁时仪的指针](ArtSource/SeasonDial/Sweep.mp4)沿二十四节气顺时针匀速转动，每 30 秒经过一个节气，每 3 分钟换季，12 分钟走完一圈。比如从春分开始，30 秒后指向清明，90 秒后指向立夏，3 分钟后到达夏至。预览视频以 60 倍速播放。

瞄准右侧旋钮时，提示显示「当前：流动」或「当前：暂停」。按下旋钮可暂停，再按一次会从停下的刻度继续。点击樱花、绿叶、枫叶或雪花会将指针拨到所选季节的起点，暂停时选季仍保持暂停。拨动左侧风铃可开关自己的音乐。

点击[岁时仪右侧](ArtSource/Mirror/Desk.png)的[黄铜台镜](ArtSource/Mirror/LookingGlass.png)，打开面向庭院的[半透明镜子](ArtSource/Mirror/MirrorClientSim.png)。台镜顶部的宝石亮起青绿色时表示已开启。走到桌子侧面可以看清全身，再点台镜就能关闭。每位玩家进入时默认关闭，各自独立控制。

房间共享季节和暂停状态。[SeasonClock](Assets/Season/Udon/SeasonClock.cs) 通过 Udon 手动同步毫秒级的表盘进度、暂停标记和服务器时间戳。每个客户端根据服务器时间逐帧计算指针和齿轮的角度。春天的飘粒和夏夜的萤光分别保留约三成和四分之一，秋叶与冬雪保持原密度。阔叶树入冬落叶，回春时从叶柄向外长出新叶，针叶树保留。

背景音乐循环播放桜庭統的《[Majula](Assets/Season/Audio/Majula.mp3)》。风铃、发条音效和备用曲目 FourSeasons 由[原创配乐脚本](ArtSource/Courtyard/score.py)生成。

## 本地开发

项目使用 Unity 2022.3.62f1c1（中国区）、VRChat SDK Base 和 Worlds 3.10.6、VPM Resolver 0.1.29。运行时交互使用 Worlds 自带的 Udon / UdonSharp。  
// 为什么是这个版本的Unity呢，我也忘记为什么恰好装着这个版本了，可能是我上班时用的版本，然后我看VRC要用2022嘛就选了这个试试，确实会有点报错，不过没什么大影响，AI大人还直接帮我把报错修了  

1. 克隆后在 Creator Companion 中添加仓库根目录，按 `Packages/vpm-manifest.json` 恢复包。SDK 本体由 VPM 管理。
2. 用上述 Unity 版本打开项目，等待首次导入和脚本编译完成。打开 [Season 主场景](Assets/Season/Scenes/Season.unity)。
3. 在 Unity 中进入 Play 模式，用 ClientSim 测试。出生点在石厅内 (0, 0.05, −3)，面向 +Z。跌到 Y = -5 米以下后应回到出生点。
4. 在 VRChat SDK → Show Control Panel → Builder 中使用 Build & Test 做客户端验证。首次启动测试客户端时勾选 Enable World Reload，之后可用 Build & Reload 复用该会话。手动启动客户端时可使用 `--watch-worlds`。此选项会让客户端自动进入新构建的本地世界。

## 美术和验证
  
// 我让GPT使用Arachne制作了一些模型，感谢Arachne的开发者！（哦，上面写过这句话了）
  
场景网格由 [CourtyardMesh](Assets/Editor/CourtyardMesh.cs) 根据九个 `.grove` 文件的种子在编辑器导入时生成。[ValeHall](Assets/Editor/ValeHall.cs) 负责拱顶、雕饰、家具和烛台，[ValeLandscape](Assets/Editor/ValeLandscape.cs) 负责庭院、植被和远景。[材质来源](ArtSource/Courtyard/Surfaces.md)列出五组 2K 纹理。修改生成规则后提高导入器版本或重新导入对应文件。碰撞体单独保存在场景中，调整布局时需一同更新。编辑器工具不会在 VRChat 内运行。

[ValeGrace](Assets/Editor/ValeGrace.cs) 将灰烬生成在大厅的 Reliquary 网格中，单独生成 Grace 光带和粒子网格。[Grace 着色器](Assets/Season/Garden/Grace.shader)在本地驱动动画，四季常显。Grace 材质的 Animation speed 默认为 0.5，统一控制光焰、地面弧光、两条飘带和金屑的速度。High ribbon brightness 和 Low ribbon brightness 分别控制两条飘带的亮度。若移动赐福，需同时移动 AshBed 中的灰堆和 Courtyard.shader 中的 `toFlame` 光源，重新导入 Reliquary 并重新烘焙台镜倒影。

[庭院石道](ArtSource/Courtyard/Causeway.arcd)由 Arachne 建模，175 块石板合并到 Terrace，使用独立的磨面石材参数。修改原生工程并保存后，在项目根目录运行 `python ArtSource/Courtyard/causeway.py`，需要 NumPy 和 SciPy。脚本从包内 GLB 提取网格，生成供导入器使用的 `Assets/Editor/Causeway.bytes`。只有要覆盖原生工程、按参数重新铺路时才加 `--design E:/Code/Arachne/bin/arachne.exe`。普通打开项目无需安装这些建模工具。

庭院着色器采用世界坐标纹理投影。日照贴图红通道保存全景深度，绿通道排除落叶树冠，冬春过渡时混合两套阴影。改变布局后需重新烘焙。

[庭院镜](Assets/Season/Garden/GalleryMirror.mat)采用 SDK 的 VRCMirror 示例和[自定义着色器](Assets/Season/Garden/GalleryMirror.shader)，镜面宽 7.6 米、高 4.7 米，无碰撞。只选择 Player 和 MirrorReflection 图层，背景清为透明黑色。材质的 Avatar opacity 控制倒影不透明度，默认 0.84。台镜使用[本地 Udon 开关](Assets/Season/Udon/GalleryMirrorSwitch.cs)，没有网络同步。

小白龙按桌宠立绘的比例建模，可通过[正面坐姿](ArtSource/GPT/Front.png)和[侧脸近景](ArtSource/GPT/Profile.png)检查五官、下巴和发束的位置。建模时用画面中线作为横坐标零点，纵坐标从上往下增加，坐垫在第 850 像素，每像素对应 0.83 毫米。发型参考 [Tressform 的层次波浪长发案例](https://github.com/Lynays/tressform#4-层次波浪长发)，分别塑造刘海、脸侧短卷和垂到坐垫的多层后发。每束头发有独立的两条边线和弧度，卷发之间保留空隙。

在项目根目录执行 `blender --background --factory-startup --python-exit-code 1 --python ArtSource/GPT/build.py`，即可用 [Blender 脚本](ArtSource/GPT/build.py) 重建[坐姿网格](Assets/Season/Models/GPT.fbx)。已用 Blender 3.1 验证，无需安装额外插件或提供原图。保留 FBX 的两个 UV 通道。UV0 记录材质、动作分组和环境遮蔽，UV1 记录五官、发束边缘和服装的局部坐标。

[GPT.shader](Assets/Season/Models/GPT.shader) 绘制星形眼睛、发束描边和衣裙细节，按时间控制眨眼、呼吸、晃脚与尾巴摆动。玩家从正面走近，距头部约 3.55 米时她开始抬手，约 1.85 米内完整挥手。每个人在本地看到自己的招呼，拍照时以相机位置为准。移动角色时需同步调整 Courtyard.shader 中的坐垫接触阴影。

台镜的 [Arachne 原生工程](ArtSource/Mirror/LookingGlass.arcd) 可直接编辑。保存后从项目根目录运行 `blender --background --factory-startup --python ArtSource/Mirror/build.py` 生成 FBX。导出阶段用 UV0 编码六种表面，材质名称应与脚本调色板对应。仅在需要按参数重新设计并覆盖原工程时，运行 `python ArtSource/Mirror/build.py --design E:/Code/Arachne/bin/arachne.exe`。

两座浅池使用独立的 [Tarn 着色器](Assets/Season/Garden/Tarn.shader)，在不透明几何之后绘制（队列 2980）。庭院先绘制镜像几何，水面按风纹和脚步波形扭曲倒影。倒影不含玩家化身、岁时仪和风铃。Udon 在本地每 0.1 秒采样玩家位置，保留最近 12 次扰动，涟漪在 2.4 秒内消散。波纹不单独联网同步，各客户端看到的细节可能略有差异。浮叶为装饰，不参与碰撞。春、夏、秋、冬分别表现灰雾绯花、蓝紫星夜、暮光金林和覆雪遗迹，昼夜随季节一起改变。

批处理使用 `-batchmode -projectPath <项目目录> -executeMethod <方法名>`。以下命令应在编辑器未打开该项目时运行。

| 方法名 | 用途 | 追加 -quit |
| --- | --- | --- |
| CourtyardLighting.Bake | 按当前布局重新烘焙太阳阴影并生成预览 | 是 |
| GalleryMirrorSetup.BakeHallReflection | 台镜使用静态大厅倒影。移动台镜或改动大厅后，用此方法重新烘焙倒影并生成预览 | 是 |
| SeasonStage.Preview | 检查出生点、石道通行、交互射线、赐福位置和资源引用，将预览输出到 Logs | 是 |
| SeasonStage.Companion | 检查 GPT 的座位、网格通道与着色器，输出十个视图，并从左右两侧移开准星，检查描边是否拉到画面中心 | 是 |
| SeasonStage.CompanionMotion | 在上述检查后，按每秒 30 帧输出走近长椅的动画到 Logs/GPTMotion | 是 |
| SeasonStage.GraceMotion | 从三个角度逐帧渲染赐福动画，在 Logs/GraceMotion 输出 360 帧 PNG，按 30 帧每秒播放 | 是 |
| SeasonPlayTest.Run | ClientSim 检查两条飘带的远近可见性、台镜开关、玩家图层反射、院景透明度、音乐、落地、脚步水纹与重生。测试中临时将每季缩短为 5 秒，核对手动选季、自动换季、齿轮、暂停续走和旋钮提示。恢复每季 180 秒后，模拟接收暂停状态并核对 24 个节气及相邻节气间的中点 | 否 |
| CourtyardLighting.Export | 烘焙日照、生成预览并通过 SDK 导出本地 Windows 测试包，不上传世界 | 是 |

仍需使用两个 VRChat 客户端核对中途加入、交替操作及房主离开后的同步。

## 版本兼容

该编辑器与 [VRChat 官方指定版本](https://creators.vrchat.com/sdk/upgrade/current-unity-version/) 有差异，发布前需单独验证客户端兼容性。

Worlds 3.10.6 的 Easy Event Editor 会访问此编辑器已移除的内部字段。[编辑器兼容处理](Assets/Editor/SeasonEventDrawerCompatibility.cs) 只对上述版本组合保留 Unity 原生事件面板。升级后请重新检查。该文件不会进入世界运行时。
