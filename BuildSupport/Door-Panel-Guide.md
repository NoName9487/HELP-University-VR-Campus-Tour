# FLH 2.7 门口资料面板

主项目：`D:\FLH27\FLH27-Unity`。继续使用 Unity 6000.3.10f1，不需要创建新项目。

## 使用方式

1. Map → Block F → Floor 2 → Floor 2 Walkway。
2. Quest：左摇杆向上保持行走，松开停止。电脑：保持方向键 Up，松开停止。
3. 约第 37–40 秒，经过用户确认的右侧 FLH 2.7 门口，会自动显示资料面板。停止视频后，面板会保留供阅读；继续走过此时段后隐藏。
4. 面板使用真实教室预览，显示 FLH 2.7、Classroom、Block F / Floor 2 和 360° 视频说明。容量、设备、用途细节及开放时间尚未确认，没有照搬参考图的 A101、60 人或开放时间。
5. Quest：右手射线指向 Enter Classroom，按扳机。电脑：用鼠标点击。会载入已有 FLH 2.7 教室视频，先暂停，不会自动移动。
6. 教室内按 Return to Walkway，回到刚才进入时的走廊视频位置并暂停。再次推动左摇杆即可继续。
7. 面板右上角 X 可收起为小提示，再按 Room info 重新展开。B / M 打开菜单时，资料面板隐藏，门口按钮不能被误触。

## 现有控制与视频

保留右摇杆转动视角、左摇杆前进行走／左右跳转、A 播放／暂停、B 菜单、X 重置视角、4K 视频源与 Quest 渲染设置。资料面板没有降低视频分辨率。

这是沿录制路线的 360° 视频导航，门口接近判断使用视频时间，不是 3D 自由行走或实时房门识别。提示面板固定在全景右侧方向，不随头部转向拖动。当前只有 FLH 2.7 这一间已确认门口，其他教室未虚构视频或入口。

## 检查记录

已在现有 FLH27 场景中通过配置和 Play Mode 检查：门口前隐藏、38 秒显示、暂停保留、按钮碰撞位置、关闭／展开、菜单遮挡与防误触、进入真实教室、载入时摇杆保护、返回时间恢复、走过后隐藏和向后跳转重新显示。

也通过电脑操作，在 Unity 中实际用鼠标按了 Enter Classroom 和 Return to Walkway。两段原始视频都解码为 3840 × 1920。

Quest 头显实机控制器测试尚未进行。

已成功生成并验证 `D:\FLH27\FLH27-Quest3-Door.apk`：1,053,745,657 字节（约 1.05 GB）、包名 `com.flhproject.flh27tour`、ARM64、版本 1.0.4 / version code 5、APK v2 签名有效，签名与现有应用一致。当前未安装到头显。

在 SideQuest 中选择这个新的 Door APK 进行更新安装，不要选旧 Sharp APK，也不要先卸载应用；更新安装可保留原本放在应用目录的 HEVC 视频。安装后到 Unknown Sources 打开 FLH 2.7 Virtual Tour，并在 Walkway 的约 38 秒停下，测试右手射线／扳机的进入和返回。旧的 Install-FLH27-Sharp.ps1 仍指向旧 Sharp APK，不用于这次新版安装。

## 编辑资料与门口时段

`D:\FLH27\FLH27-Unity\Assets\Resources\Campus\CampusCatalog.json` 的 `doors` 条目保存门口时段（37 秒至 40 秒，不含 40）、对应视频和面板方向。`flh27` location 可添加已确认的 `purpose`、`capacity`、`facilities`、`openingHours`；空白资料不显示。

验证菜单：FLH 2.7 → Validate classroom door configuration，以及 Test classroom door in Play Mode。

新版本构建菜单：FLH 2.7 → Build classroom door Quest APK。目标文件为 `D:\FLH27\FLH27-Quest3-Door.apk`，版本 1.0.4 / version code 5。不要使用会重建场景的 Rebuild scene 菜单。

旧的 `D:\FLH27\FLH27-Quest3-Sharp.apk` 与独立备份 `D:\FLH27\C-Drive-Backup` 保留不变。要在头显体验新增功能，需安装新的 Door APK；旧版 APK 不包含门口面板。
