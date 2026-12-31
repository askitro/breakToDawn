Break to Dawn | 三栋便利店
打开 index.html 对比原画、模型、Unity 实拍和各立面。Sheet.png 为各店的单张图板。主楼以米为单位，尺寸根据原画和人物比例估算。
AS 键位 7 SunDeli，8 DayMart24，9 TideMart，0 返回。旧 DayMart 保留在 6。
每栋的 blend、fbx、glb 都是完整拼装模型。Parts 内 GLB 采用局部原点，Assembly.json 记录拼装位置。Blender 使用 xyz_blender，原生 glTF 使用 xyz_gltf。旋转已烘焙，使用单位缩放。重建示例 blender -b --factory-startup -P build.py -- SunDeli。重建会覆盖同名模型与单件，请先复制到空目录。
三栋均为展示资产。橱窗用不透明色块，室内有简化货架与收银台。A 的楼上未装修，外梯为视觉构件。B 采用后门加卷帘的组合，C 侧仓与店内有高差。没有制作碰撞、破坏、导航、开门动画或可玩性测试。
Unity 文件夹为带 meta 的资源副本，安装到其他工程时保留相对路径。原项目中已存在，无需重复导入。
