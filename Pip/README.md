# Pip 角色模型

按 1 Unity 单位 = 1 米制作，T Pose 身高 1.80 米，脚底中心为原点。三指加拇指，每指一根骨骼。眼睛、瞳孔和眉毛各有左右独立骨骼。

## Unity
导入 PipCharacter.unitypackage 后，将 Assets/PipCharacter/PipCharacter.prefab 拖进场景。Animator 位于子对象 Pip，使用 Generic Avatar。动画控制器留空。建议把预制体作为现有角色的视觉子节点，移动由现有 3C 控制，关闭 Apply Root Motion。只导入 FBX 时，在 Rig 选 Generic 和 Create From This Model，保留骨骼层级。

## 制作动画
打开 Pip.blend，选 Armature，切到 Pose Mode。视口默认关闭了叠加显示，用 Shift+Alt+Z 或右上角 Overlays 开关显示骨架。Root 控制整体，Hips 控制重心，Spine / Chest 控制上身。UpperArm → Forearm → Hand、Thigh → Shin → Foot 用作两段 IK 链。左右后缀为 .L / .R。Pupil 和 Brow 建议只做小幅移动，幅度过大会离开球面。手指为单节，握拳需要手动摆姿。此版本为变形骨架，不含 IK 控制器、物理布娃娃或动作片段。

## 再生成
用 Blender 4.3.2 在独立进程中运行 blender.exe -b --factory-startup --python-exit-code 1 -P build.py。脚本会清空该进程场景，覆盖同目录的 Pip.blend、Pip.fbx、Turnaround.png、PoseTest.png。请先另存手工修改的版本。Unity 包需在 Unity 中另行更新。
