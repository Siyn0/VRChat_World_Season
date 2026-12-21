# 青瓷风铃 · Arachne 试作

用 [Arachne 0.4.0](https://github.com/AvroraCL/arachne/releases/tag/v0.4.0) 打开 [Furin.arcd](Furin.arcd) 继续编辑。工程包含 125 个部件和 6 个可编辑材质填充层。重新打开后，[原生三视图](Arachne.png) 与保存前一致。

[部件源稿](Furin.json) 保存尺寸、变换和基础材质。命令行可用 `arachne part list --file Furin.json` 查看。以源稿重新生成的包不含工作台里添加的填充层。调整现有工程的铃口内半径并另存时，可在本目录运行以下命令。

```powershell
& 'E:\Code\Arachne\bin\arachne.exe' part resize --archive Furin.arcd --name Bell --radius 0.051 --output Furin-51mm.arcd
```

## Unity 导入验证

从工程包提取 `registration/model.glb`，在 Blender 5.2 合并部件、简化曲面并设置轴心后导出 [Furin.fbx](../../Assets/Season/Models/Furin.fbx)。[成品预览](Furin.png) 使用 Blender Cycles 渲染。主场景中的风铃悬在岁时仪左侧，交互后铃舌和纸签摆动，铃声响起并切换本地背景音乐。

- 原始网格 220,776 个三角面，Unity 导入后 13,168 个。整体高 33.94 cm，宽 11.45 cm，法线和 UV 已检查。
- 铃身 Bell、铃舌 Clapper 和纸签 Tanzaku 为三个独立网格。三个轴心相对根节点的 Y 坐标依次为 0、−0.117、−0.194 米。
- 6 种材质共占用 13 个材质槽。大批量摆放前建议将花纹烘焙到贴图，并合并材质槽。
