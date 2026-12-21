# 岁时仪

将 [SeasonDial.prefab](../../Assets/Season/Models/SeasonDial/SeasonDial.prefab) 拖入 Unity 场景，根节点放在桌面上，玩家站在局部 −Z 一侧。模型宽 47.4 cm、高 24.7 cm、深 40.4 cm。表盘从水平面抬起 25°，最上方是春分。

[Unity 编辑器预览](Unity.png) · [Blender 斜视图](SeasonDial.png) · [正视图](Face.png)

## 模型交接

静态预制体偏重近景细节。18 个独立网格共 53,684 个三角面，使用一个不透明材质和一个透明球壳材质。主场景中的实例通过 [SeasonClock](../../Assets/Season/Udon/SeasonClock.cs) 接入交互、走时动画、音效和网络同步，并将球内花树换成与庭院共享四季配色的网格和材质。独立预制体保留春季造型。

直接操作预制体第一层的同名轴心节点，保留子节点 Geometry 的导入变换。角度以初始局部旋转为基准。

| 节点 | 轴向与用途 |
| --- | --- |
| Hand | 绕本地 Y 轴，正向每 15° 走一个节气 |
| Calendar | 独立的节气刻度环，正常走时保持静止 |
| Gear1_14 至 Gear7_14 | 从左至右交错排列 14 齿与 18 齿，绕各自的本地 Y 轴。相邻轮角速度比为负的主动齿数除以从动齿数 |
| Spring、Summer、Autumn、Winter | 樱花、绿叶、枫叶、雪花，沿本地 −Y 按下 |
| Crown | 右侧上弦旋钮，绕本地 X 轴 |
| Garden、Crystal | 球内微缩景与球壳共用中心，可单独切换 |

## 继续编辑

- [SeasonDial.blend](SeasonDial.blend) 包含完整几何、已打包的两张 2048 贴图、相机和棚拍灯光。用 Blender 5.2 打开。导出时只选模型网格，排除背景平面。Unity 的 Crystal.shader 单独实现球壳反光。
- [Chassis.arcd](Chassis.arcd) 是 Arachne 0.4.0 的 75 件基础装配，包含底座、壳体、圆环、按钮底托和旋钮。[Chassis.json](Chassis.json) 是对应的参数源稿。齿轮、树、浮雕和指针由 Blender 脚本补全。
- [dial.py](dial.py) 用 Python 3、NumPy、Pillow 和 Windows 自带的楷体生成表盘图集、金属度与光滑度贴图，并将初始部件清单写入 Logs/Dial。Finish.png 的 R 是金属度，A 是光滑度，Unity 按线性数据导入。
- [build.py](build.py) 在 Blender 中读取工程包的网格和 JSON 的部件参数。运行前保持两份机身源文件同步。它会重建 .blend、FBX 与预览图，手工修改过的 Blender 文件请先另存。
- [BuildSeasonDial.cs](BuildSeasonDial.cs) 是离线编辑器工具。若需要从新的 FBX 重建预制体，临时复制到 Assets/Editor，在 Unity 批处理模式调用 `-executeMethod BuildSeasonDial.Run`。仅验证现有预制体可调用 `BuildSeasonDial.Check`。两个入口都在临时场景中渲染到 Logs/Dial/Unity.png，运行前需有该输出目录。
