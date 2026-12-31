# Break to Dawn ｜ 城市建筑形体研究

打开 Architecture.html，点击顶栏切换四个案例。照片、可旋转的建筑、三视图都可离线查看，外部档案链接需联网。PNG 适合直接做美术参考板。00 为总览，01 至 04 是单栋对照图。

## 读图范围

- 依据实景照片、公开档案和建筑说明提取轮廓与立面节奏，再由同一个简化模型投影出正、右、背面。可将第三视图切换到屋顶。每栋单独适配图幅，三立面同尺度，屋顶另行缩放。
- 形体研究只用于比对外观。没有逐点测量或做实景扫描。原照未覆盖的后窗、门、后厨进深与屋顶局部均属设计推演。部分史料来自不同年代，具体取舍见各页。
- 先隐藏细节看外轮廓，再放回门窗。若只保留门窗贴图仍能认出地点，就不必为每个小构件建实体。落脚边、抓边和可破坏部位要单独对齐白模。不要用这些模型直接决定角色跳距。

## 外观样件

每栋包含 GLB 外观研究版和文件名以 -Lite 结尾的减面试验版。前者用于看近景结构，后者把部分装饰排除或压成单层面片。导入 Blender 时可选择材质预览查看顶点色。+Y 向上，+Z 朝正面，底标高为 0。色彩由 COLOR_0 提供。图册另加了光影，外部查看器显示会有差异。

| 建筑 | 研究版三角面 | 减面版三角面 | 仍然保留 |
|---|---:|---:|---|
| Modern Diner | 2,476 | 718 | 圆顶、折面车头、门斗、窗带 |
| Reliance Building | 21,444 | 2,534 | 凸窗真实外挑、首层和采光井 |
| Charleston City Hall | 12,512 | 3,960 | 双梯、山花、七跨正面、背部半圆 |
| Empire State Building | 31,524 | 3,384 | 横向底座、退台、竖带和塔冠 |

面数为各文件实际三角面数。没有做引擎帧率测试。餐馆和市政厅采用估计尺度，写字楼和塔楼按资料概括。门窗为表面示意。样件只有外观，存在相交几何和内部面，无室内、可用碰撞、破坏逻辑、贴图 UV 或自动 LOD 切换。未导入或更改 Unity 工程。

## 原始资料与提炼

### 01 流线型餐馆 ｜ Modern Diner

波塔基特 · Dexter 街旧址。Pawtucket Planning Department · HABS RI-385，1984 / ArtInRuins

旧照拍摄时窗户已被封板。模型按营业状态补出玻璃，颜色参考档案说明。 砖砌后厨有记录。门窗与进深为推演。

桶拱顶和屋脊招牌分开做。车头用六个折面转向，窄窗跟着折，酒红带要连续。

保留一圈亮边和窗框横档。删掉铆钉、金属拉丝和密集玻璃砖缝。招牌文字也可换成一枚图标。

从人行道先看到整排窗，靠近才看到侧门。建议把一格封窗做成可破捷径，与侧门绕行形成选择。

[旧址照片集](https://artinruins.com/property/modern-diner/) · [HABS 照片档案](https://www.loc.gov/item/ri0371/) · [外观与材质](https://tile.loc.gov/storage-services/master/pnp/habshaer/ri/ri0300/ri0371/data/ri0371data.pdf#page=2) · [手绘平面](https://tile.loc.gov/storage-services/master/pnp/habshaer/ri/ri0300/ri0371/data/ri0371data.pdf#page=3)

### 02 街角写字楼 ｜ Reliance Building

芝加哥 · State 街与 Washington 街。James Peters / SAH Archipedia · Reliance Building

当前外观参考彩照。档案外廓约 17 × 26 × 61 米，图中按比例概括，层数与装饰有简化。 西南采光井有平面依据。背墙开窗为推演。

正面一组、侧面两组凸窗。整列向外挑约 0.9 米，正中宽玻璃接两片斜切窄窗。保留薄檐和深色底商。

标准层只做平窗和凸窗两类模块。浅色楼板带连续转角，陶饰浮雕缩到一条亮边。远处把整层玻璃合为一条。

凸窗能指路，却不等于能落脚。可攀位置另做带支撑的检修台，外挑深度跟角色落脚测试一起定。

[彩照与立面说明](https://sah-archipedia.org/buildings/IL-01-031-0076) · [东立面 04](https://www.loc.gov/resource/hhh.il0041.sheet/?sp=4) · [北立面 03](https://www.loc.gov/resource/hhh.il0041.sheet/?sp=3) · [标准层 02](https://www.loc.gov/resource/hhh.il0041.sheet/?sp=2) · [构造尺寸](https://tile.loc.gov/storage-services/master/pnp/habshaer/il/il0000/il0041/data/il0041data.pdf#page=9)

### 03 双梯市政厅 ｜ Charleston City Hall

查尔斯顿 · Broad 街 80 号。Library of Congress / National Park Service，约 1890–1901

实景可数出南面七跨、东侧六跨。北侧半圆有文字依据，后窗和弧梯的具体间距为概括。 保留半圆凸体。后门和窗位按概念简化。

基座、两层窗列和中央三角山花先定比例。双梯保留两条弧线。背部半圆切成七面，避免背面复制门楼。

拱窗顶用八条短边，统一窗洞宽度。柱头缩成两层几何块，徽章化为圆盘。栏杆只在近景保留竖杆。

正面双梯给两位玩家分头上楼的机会。让门前平台能看见广场，再用背侧高窗提示另一个方向。

[原照与建筑说明](https://www.nps.gov/places/charleston-city-hall.htm) · [南立面 06](https://www.loc.gov/resource/hhh.sc0143.sheet/?sp=6) · [东立面 08](https://www.loc.gov/resource/hhh.sc0143.sheet/?sp=8) · [北立面 07](https://www.loc.gov/resource/hhh.sc0143.sheet/?sp=7) · [底层平面 02](https://www.loc.gov/resource/hhh.sc0143.sheet/?sp=2)

### 04 退台式高楼 ｜ Empire State Building

纽约 · 第五大道。Library of Congress · 96508627，约 1931 年 / Wikimedia Commons

采用早期系泊桅杆轮廓，省略后加的电视天线。原照裁掉部分底座，入口按建筑登记资料补足。 按塔身体量推演。西侧底层不作实测依据。

先做宽底座、修长主塔、收肩、金属塔冠。保留低处和高处两段退台，塔冠由方形台阶过渡到多边形圆柱。

把数十层窗压成深浅竖带。窗带里的短横档只表达节奏，不对应真实层数。远景只留退台和塔冠。

把塔冠用作跨街区方位标。把玩法集中在基座和相邻屋顶，远端塔身只承担定位，避免处处暗示可爬。

[馆藏原照](https://www.loc.gov/pictures/item/96508627/) · [原图副本](https://commons.wikimedia.org/wiki/File:Empire_State_Building_exterior.jpg) · [第五大道街角照](https://www.loc.gov/item/2003668086/) · [北侧航拍](https://www.loc.gov/item/2020635807/) · [立面及退台说明](https://npgallery.nps.gov/GetAsset/2d35443d-3ac7-4039-b79e-85904ed5fa4c#page=4)
