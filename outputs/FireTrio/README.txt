Break to Dawn | 美国消防站三案
打开 index.html 对照原画、实模、正侧背、去顶平面与拆件示意。Unity.png 来自 AS 副本的独立浏览视图。
Z  Engine17  43 件  6356 三角面　红砖街巷站、拱形门、消防栓、侧巷双跑梯
X  Volunteer 35 件  5330 三角面　双车库、值班翼、屋顶风向标、晾晒架
C  Rescue8   50 件  7700 三角面　曲面车库、训练塔、连桥和外梯
AS 场景按 0 返回街道。位置依次为 (48,0,26.6)、(69,0,26.6)、(101,0,26.6)，建筑朝向街道。
每个文件夹的 .blend、.fbx、.glb 均为拼装模型。Parts 内的 GLB 为单一零件，和 Assembly.json 按名称对应。米制，Blender 用 xyz_blender，原生 glTF 用 xyz_gltf，旋转已烘焙，缩放为 1。Pumper 为独立消防车。Unity/Assets 含带 meta 的预制体、FBX 和共用材质，原项目已导入。
建模按原画估算比例，侧后立面、车库内的柜体和通路有补设。车库和塔楼为简化内装，上层未装修。半开卷帘按可见部分建模。当前不含碰撞、可用车辆、开关门动画、破坏、寻路和跑酷测试。展示图中爆炸偏移按组示意，以完整模型及装配表为准。
建模脚本基于 Blender 4.3。使用新目录副本运行 blender -b --factory-startup -P build.py -- Engine17 或 Volunteer、Rescue8，会覆盖目标模型及预览。字体优先使用 Windows Arial Bold。
