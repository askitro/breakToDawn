# PB 城市建筑 · Unity 样板

## 打开预览

目标工程为 D:/breakToDawn/CityHordeQA，Unity 6000.3.15f1。打开 Assets/ArchitectureShowcase.unity，进入 Play，点击 Game 窗口。场景仅用于外观展示，不改启动场景和打包列表。

| 按键 | 操作 |
| --- | --- |
| 0 或 Esc | 街区全景 |
| 1 / 2 / 3 / 4 | 餐馆、写字楼、市政厅、帝国大厦单体 |
| 左键拖动、滚轮 | 单体旋转与缩放 |
| R | 复位当前视角 |
| L | 自动 → 近景 → 减面 → 自动 |

## 放进自己的关卡

在 Project 窗口进入 Assets/CityKit/Architecture，可把四个 prefab 直接拖入场景。根节点在模型包围盒底部的中心，正面朝本地 +Z。尺寸包含外挑檐口与台阶，按参考建筑概括。

| City Builder ID | 宽 × 高 × 深，Unity 单位 | 近景三角面 | 减面三角面 |
| --- | --- | ---: | ---: |
| ModernDiner | 16.96 × 4.95 × 9.98 | 2,476 | 718 |
| RelianceBuilding | 19.09 × 61 × 27.97 | 21,444 | 2,534 |
| CharlestonCityHall | 23.98 × 17.78 × 26.60 | 12,584 | 4,164 |
| EmpireStateBuilding | 69.70 × 381 × 133.98 | 31,524 | 3,384 |

也可以选中已有白模，在 Tools → Break To Dawn → City Builder 的模型列表末尾找到新建筑。应用后保持原碰撞，并按三轴拉伸建筑。建议先按上表的长宽比选择白模，避免把塔楼压成矮楼。可踩平台和可抓边需要单独配置碰撞。预制件本身不带碰撞、室内或可破坏部件。

## 再导入

模型已转换为 Unity 原生 Mesh、共用 Standard 材质与独立色板。每个 prefab 有两档 LODGroup。Unity 的质量设置会影响实际切换距离。

- 本文件夹 Sources 是这次导入使用的八个 GLB。市政厅扶手已改为连续斜杆，减面版保留了支撑。此前图册的 GLB 未改。
- 重新导入选 Tools → Break To Dawn → Architecture → Reimport PB Buildings，选择 Sources 文件夹。此工具只支持这批单图元、无索引、带浮点顶点色的源文件，会重建同名网格和预制件。手工调整建议放在预制件变体上。
- 原 CityKit 的 Import Blender CityKit JSON 会重建目录。如果用过该命令，再执行 Tools → Break To Dawn → Architecture → Register Buildings 即可恢复新增四项。
- 原图出处、推演范围见 ../PB-Architecture/README.md。Play- 开头的图片由 Unity Play 模式渲染。
