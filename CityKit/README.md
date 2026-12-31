# City Builder / City1 美术样板

打开 StrideLab 的 Assets/City1_Art.unity，进入 Play 后点击 Game 窗口。WASD 移动，Shift 疾跑，Space 跳跃，左键抓边，R 回到出生点，F2 查看街区全景，Esc 放开鼠标。此场景用于外观与角色试走。保留 Assets/CIty1.unity 作为原始白盒。

## 美术迭代

1. 在编辑模式打开 Tools > Break To Dawn > City Builder。选中场景内白盒，或者已替换的模型子节点。最好在 Hierarchy 中移动白盒父物体。选中多个白盒时“应用”会给它们设置同一款外观。
2. 选择模型和朝向。按原始网格的局部 XYZ 尺寸适配，模型底部对齐白盒底部。门和空调朝局部 +Z，车辆车头朝 +X。地面为世界 Y=0，部分车体白盒嵌入地面，因此使用“车辆贴地”。其它高度的道路请保持该项关闭。
3. 修改 Transform 后外观随父物体变化。修改 ProBuilder 顶点后点“按各自模型重新适配”。偏离原型比例很大的几何体会拉伸模型。重适配会重建 Visual 实例，需长期保留的独立物件请放到外观子节点之外。
4. 白盒/美术按钮影响整个活动场景，保存时会保留当前显示状态。勾选 Scene 视图边界检查原始网格包围盒。实际碰撞以 Collider 为准。恢复原始白盒会移除选中对象的 CitySkin 和外观，支持 Ctrl+Z。不要单独删除 CitySkin 或在 ProBuilder 中编辑美术子网格。
5. City1Road 专门按当前 Plane 设计。其下 Backdrop 只作远景，可在 Hierarchy 关闭。场景里的路灯、花箱、店招、栏杆、立面小空调、顶楼机电设备和水塔没有新增碰撞。实际支撑面、斜梯、车辆和门都沿用旧碰撞。车窗、车头等视觉轮廓可能与箱体不同。暂不含可进商铺、开门、破墙或尸潮玩法。
6. 场景是单独的快照，不会跟原始场景自动同步。已经换装的白盒可复制后移动。独立预制件位于 Assets/CityKit/Library，直接拖入仅有美术，没有白盒碰撞。

## 模型源和回导

Blender 4.3.2 在后台执行 build.py 后，脚本会在同目录写出 CityKit.blend 和 library.json。可复制文件夹后再执行，避免覆盖自己的改动。命令为 blender -b --factory-startup -P build.py 。脚本会重置当前 Blender 数据，请只在独立后台进程运行。

Unity 编辑器直接使用已导入资源，无须安装 Blender。修改 build.py 重新生成后，通过 Tools > Break To Dawn > Import Blender CityKit JSON 选择 library.json。此操作更新同名预制件、调色板和网格；请先备份自定义修改。手动编辑 .blend 不会自动写回 JSON。模型使用平面法线和共用调色板，面色由 UV 指向色板，不是常规可绘制的 UV 展开。

## 对照
Cube、Cube (1) 组成退台熟食店。Cube (2)、(4)、(8)、(9) 为维修铺、咖啡店、办公楼、公寓。Cube (3)、(17)、(18) 依次为救护车、皮卡、货车，SUV 可在工具中换用。Cube (5)、(6) 为空调。Cube (7)、(19) 为雨棚。Cube (10) 到 (16) 为消防梯平台和梯段。Block 为隔离墩，另外两块 Block 为红门。Cylinder 为立管。以上对应关系为本次样板的美术选择。
