# ILMIProfileService + HelixToolkit 接入与迭代记录

本文档按时间顺序记录本次 `WPF.Experiment.net8Demo` 改造过程中每一步做了什么、关键代码在哪里、过程中遇到的问题或你提出的新需求、原因分析，以及最终的解决方式。

---

## 1. 初始目标

目标是分析 `WPF.Experiment.net8Demo` 项目，并完成以下工作：

1. 接入 `ILMIProfileService`
2. 使用 `HelixToolkit` 在主窗口实时显示 3D 点云
3. 使用 **MVVM** 模式组织代码

### 初始项目状态

- `WPF.Experiment.net8Demo\MainWindow.xaml`
  - 只有一个退出按钮，没有 3D 视口
- `WPF.Experiment.net8Demo\MainViewModel.cs`
  - 只有 `ExitCommand`
- `LMIProfileCloudMock\ILMIProfileService.cs`
  - 已提供 `OnProfileCloudDataReceived`
- `WPF.Experiment.net8Demo\WPF.Experiment.net8Demo.csproj`
  - 已包含 `HelixToolkit.Wpf.SharpDX`、`CommunityToolkit.Mvvm`

---

## 2. 第一步：把 ILMIProfileService 接进 MVVM，并在主窗口显示实时点云

### 我做了什么

1. 在 `MainViewModel` 中直接订阅 `ILMIProfileService.OnProfileCloudDataReceived`
2. 使用 `PointGeometry3D` 作为 ViewModel 层对 Helix 的点云数据承载
3. 在 `MainWindow.xaml` 中添加 `Viewport3DX` 和 `PointGeometryModel3D`
4. 在 `MainWindow.xaml.cs` 中只保留窗口生命周期逻辑，负责释放 ViewModel

### 关键代码

- `WPF.Experiment.net8Demo\MainViewModel.cs`
  - `OnProfileCloudDataReceived(...)`
  - `AppendSlice(...)`
  - `CreatePointGeometry(...)`
- `WPF.Experiment.net8Demo\MainWindow.xaml`
  - `hel:Viewport3DX`
  - `hel:PointGeometryModel3D`
- `WPF.Experiment.net8Demo\MainWindow.xaml.cs`
  - `OnClosed(...)`

### 当时的设计原因

- 你明确要求使用 MVVM，所以点云订阅、缓冲、相机状态、显示模式都放在 ViewModel。
- View 只负责绑定和展示，不承担业务逻辑。

### 遇到的问题

#### 问题 1：Helix 视口的部分属性写错

- 现象：编译时报错，`EnableCurrentPosition`、`IsHeadLightEnabled` 在当前 Helix 版本下不存在。
- 原因：初版按经验写入了不属于当前包版本的属性。
- 解决：
  - 删除不存在的属性
  - 保留当前版本实际可用的 `Camera`、`EffectsManager`、`ShowCoordinateSystem`、`ShowFrameRate`、`ShowViewCube`

---

## 3. 第二步：你反馈“未与平面相交，而且显示区没有看见任何图形”

### 当时的问题现象

- 状态栏提示“未与平面相交”
- 显示区域没有明显点云

### 原因分析

当时的 mock 逻辑仍然是“**一个立方体与固定扫描平面 Y=0 相交时才输出剖面**”：

- `LMIProfileCloudMock\Shapes\CubeShape.cs`
- `LMIProfileCloudMock\Services\LMIProfileServiceMock.cs`

这有两个问题：

1. 有效帧很容易被后续空帧覆盖  
   早期 ViewModel 是“只保留最新一帧待处理数据”，高频事件下容易丢掉真正有数据的帧。

2. 立方体尺寸小、移动快、相机距离不合适  
   就算有数据，也不容易看见。

### 我做了什么

1. 将待处理帧从“单帧覆盖”改为“队列消费”
2. 空帧不再把已有显示清空
3. 调大默认模拟尺寸
4. 调整相机位置与点大小

### 关键代码

- `MainViewModel.cs`
  - `_pendingSlices`
  - `DrainPendingSlice()`
  - `AppendSlice(...)`

### 结果

- 有效点云不再被空帧立刻冲掉
- 即使当前时刻没有交点，最近一次有效点云仍保留在屏幕上

---

## 4. 第三步：你提出“将点云变为只有轮廓，而不是完整平面”

### 当时的需求

你不希望剖面是一整块填充面，而是只显示边界轮廓。

### 我做了什么

修改 `LMIProfileCloudMock\Shapes\CubeShape.cs` 的采样策略：

- 原来：生成矩形内部的密集网格点
- 现在：只生成矩形四条边上的点

### 关键代码

- `CubeShape.cs`
  - `Sample(...)` 中只保留 `zMin/zMax` 两条边和 `xMin/xMax` 两条边的点

### 原因

- 你要的是轮廓效果，不是实体填充效果
- 轮廓点云也更接近“边界型传感器输出”

---

## 5. 第四步：你提出“去掉自带的旋转功能，添加左键自由旋转”

### 当时的需求

1. 去掉 Helix 自带的视图立方体旋转入口
2. 在显示区域中按住左键即可旋转

### 我做了什么

1. 在 `MainWindow.xaml` 中关闭 `ShowViewCube`
2. 给 `Viewport3DX` 添加鼠标事件：
   - `PreviewMouseLeftButtonDown`
   - `PreviewMouseMove`
   - `PreviewMouseLeftButtonUp`
   - `MouseLeave`
3. 在 `MainWindow.xaml.cs` 中手写相机旋转逻辑

### 关键代码

- `MainWindow.xaml`
  - `ShowViewCube="False"`
  - 鼠标事件绑定
- `MainWindow.xaml.cs`
  - `PointCloudViewport_OnPreviewMouseLeftButtonDown(...)`
  - `PointCloudViewport_OnPreviewMouseMove(...)`
  - `RotateCamera(...)`

### 原因

- 你的交互需求不是“点按钮切视角”，而是“像看 3D 模型一样直接拖动”

---

## 6. 第五步：你指出“图形仍然错误，希望模拟柱体在多个不同角度传感器拍摄下的合并点云图，每一帧都有柱体完整轮廓，并沿 Y 轴前进”

### 这是一次关键语义修正

此前系统仍按“**扫描平面和物体相交得到剖面**”理解问题。  
但你真正要的是：

- 每一帧不是一条切片线
- 而是“**多个角度传感器合并后的整圈轮廓**”
- 然后这些整圈轮廓沿 `Y` 轴推进

### 我做了什么

#### 1. 修改形状接口语义

- `LMIProfileCloudMock\Shapes\IProfileShape.cs`
  - 从“给定中心 Y，对扫描平面取样”
  - 改成“给定 `yPosition`，生成当前帧点云”

#### 2. 新增圆柱数据源

- `LMIProfileCloudMock\Shapes\CylinderShape.cs`
  - 每一帧生成完整圆周
  - 支持 `SensorCount`
  - 用角度分段模拟多角度传感器共同贡献

#### 3. 修改 mock 服务

- `LMIProfileCloudMock\Services\LMIProfileServiceMock.cs`
  - 默认 shape 改为 `CylinderShape`
  - 每次 `Tick` 直接输出当前 `yPosition` 的完整轮廓帧

#### 4. 调整 UI 端默认数据源

- `MainViewModel.cs`
  - 默认使用 `CylinderShape(radius: 0.06, sensorCount: 4)`

### 遇到的问题

这一步没有“报错类问题”，但有一个**需求语义纠偏问题**：

- 不是“剖面扫描”
- 而是“多传感器合并后的轮廓帧流”

### 解决结果

- 每一帧都能得到完整圆周
- 累积后形成柱体

---

## 7. 第六步：你提出“将点云合并为曲面，实现为空心圆柱，并提供按钮切换显示效果”

### 当时的需求

1. 保留点云模式
2. 增加曲面模式
3. 曲面不是实心，而是只要侧壁，也就是**空心圆柱**
4. 提供按钮在两种模式之间切换

### 我做了什么

#### 1. 在 ViewModel 中增加第二套几何数据

- `PointCloudGeometry`：点云
- `CylinderSurfaceGeometry`：曲面

#### 2. 通过相邻帧拼接三角形侧壁

在 `MainViewModel.cs` 的 `CreateSurfaceGeometry(...)` 中：

1. 每一帧是一个“环”
2. 当前环与下一环的相邻点两两连线
3. 每个四边形拆成 2 个三角形
4. 因此形成连续的空心侧壁

#### 3. 增加显示模式切换

- `IsSurfaceMode`
- `ToggleDisplayModeCommand`
- `PointCloudVisibility`
- `SurfaceVisibility`

#### 4. 在 XAML 中加入切换按钮和曲面模型

- `MeshGeometryModel3D`
- `PhongMaterial`

### 关键代码

- `MainViewModel.cs`
  - `CreateSurfaceGeometry(...)`
  - `CreateSurfaceMaterial()`
  - `ToggleDisplayMode()`
- `MainWindow.xaml`
  - `ToggleDisplayModeCommand`
  - `hel:MeshGeometryModel3D`

### 遇到的问题

#### 问题 2：Helix 命名空间类型冲突

- 现象：
  - `MeshGeometry3D` 与 WPF 自带 `System.Windows.Media.Media3D.MeshGeometry3D` 冲突
  - `PerspectiveCamera`、`PhongMaterial` 也有命名空间重叠
- 原因：
  - WPF 和 Helix 都提供了相近名称的类型
- 解决：
  - 显式使用 `HelixToolkit.SharpDX.MeshGeometry3D`
  - 对 `PhongMaterial` 使用别名  
    `using WpfPhongMaterial = HelixToolkit.Wpf.SharpDX.PhongMaterial;`

#### 问题 3：材质颜色类型不匹配

- 现象：`System.Windows.Media.Color` 不能直接赋给 Helix 材质颜色
- 原因：Helix 使用的是 `HelixToolkit.Maths.Color4`
- 解决：
  - 在 `CreateSurfaceMaterial()` 中改用 `Color4`

### 结果

- 按钮可以切换：
  - 点云模式
  - 空心圆柱曲面模式

---

## 8. 第七步：你提出“图形始终处于视场中心，而不是随着采集不断向上移动”

### 当时的问题

真实采集帧在 `Y` 上持续增大，因此模型会不断向屏幕上方漂移。

### 原因

之前的渲染直接使用原始 `Y` 坐标：

- 点云模式直接用 `point.Y`
- 曲面模式也直接用 `point.Y`

所以采集推进 = 显示整体平移。

### 我做了什么

在每次重建几何时：

1. 先扫描当前可见窗口中的所有点
2. 计算 `minY` 和 `maxY`
3. 取中点 `displayCenterY`
4. 渲染时统一做 `point.Y - displayCenterY`

### 关键代码

- `MainViewModel.cs`
  - `GetDisplayCenterY(...)`
  - `CreatePointGeometry(..., displayCenterY)`
  - `CreateSurfaceGeometry(..., displayCenterY)`

### 结果

- 状态栏仍显示真实 `CurrentProfileY`
- 但屏幕上的模型始终保持在视场中心附近

---

## 9. 第八步：你反馈“向上旋转后无法左右旋转，希望能转到开口朝左右”

### 当时的问题

把圆柱端面转到朝向前后之后，再左右拖动时，旋转几乎失效。

### 原因分析

最早的相机旋转实现是：

1. 把相机位置转成 **方位角 + 俯仰角**
2. 每次旋转都把 `UpDirection` 强制设回 `(0,0,1)`

这种做法本质上是围绕**固定世界坐标系**旋转，接近俯视/仰视时会遇到典型的：

- 极点锁死
- 万向节锁

所以你感觉“左右转不了了”。

### 我做了什么

把旋转方式改成 **trackball / arcball 风格相机旋转**：

1. 使用相机当前的 `up`
2. 使用当前 `viewDirection`
3. 通过叉积求出当前 `right`
4. 使用四元数围绕局部 `up/right` 旋转
5. `UpDirection` 随旋转一起更新

### 关键代码

- `MainWindow.xaml.cs`
  - `RotateCamera(PerspectiveCamera camera, Vector delta)`

### 结果

- 即使把模型转到端面朝前/朝后
- 依然可以继续左右旋转到“开口朝左 / 开口朝右”

---

## 10. 第九步：你提出“现在将模拟的圆柱改为锥形”

### 当时的需求

把之前的圆柱模型切换成锥体模型，并保持：

- 点云模式可用
- 曲面模式可用
- 仍然沿 `Y` 轴推进

### 我做了什么

#### 1. 新增锥形 shape

- `LMIProfileCloudMock\Shapes\ConeShape.cs`

核心逻辑：

1. `phase = yPosition % Height`
2. 将 `phase` 映射到 `[0,1]`
3. 用线性插值在 `BaseRadius` 与 `TipRadius` 之间计算当前帧半径
4. 每一帧输出该半径下的完整圆周点

#### 2. 修改 mock 默认 shape

- `LMIProfileServiceMock.cs`
  - 默认从 `CylinderShape` 切到 `ConeShape`

#### 3. 修改 net8Demo 默认注入

- `MainViewModel.cs`
  - 默认改为  
    `new ConeShape(baseRadius: 0.07, tipRadius: 0.012, height: 0.1, sensorCount: 4)`

#### 4. 同步界面文案

- “柱体合并点云” → “锥体合并点云”
- “空心圆柱曲面” → “空心锥体曲面”

### 结果

- 点云模式：锥体
- 曲面模式：空心锥体侧壁

---

## 11. 当前关键代码总览

### 11.1 业务入口与 MVVM

#### `WPF.Experiment.net8Demo\MainViewModel.cs`

主要职责：

- 接入 `ILMIProfileService`
- 处理实时帧队列
- 构建点云几何
- 构建曲面几何
- 控制显示模式切换
- 保证模型居中显示

最关键的方法：

- `OnProfileCloudDataReceived(...)`
- `DrainPendingSlice()`
- `AppendSlice(...)`
- `CreatePointGeometry(...)`
- `CreateSurfaceGeometry(...)`
- `GetDisplayCenterY(...)`
- `ToggleDisplayMode()`

### 11.2 主窗口视图

#### `WPF.Experiment.net8Demo\MainWindow.xaml`

主要职责：

- 绑定 `Viewport3DX`
- 绑定点云与曲面两种模型
- 提供显示模式切换按钮
- 提供退出按钮

关键元素：

- `hel:Viewport3DX`
- `hel:PointGeometryModel3D`
- `hel:MeshGeometryModel3D`
- `ToggleDisplayModeCommand`

### 11.3 鼠标交互与旋转

#### `WPF.Experiment.net8Demo\MainWindow.xaml.cs`

主要职责：

- 处理左键拖拽旋转
- 释放鼠标捕获
- 使用 trackball 风格旋转相机

关键方法：

- `PointCloudViewport_OnPreviewMouseLeftButtonDown(...)`
- `PointCloudViewport_OnPreviewMouseMove(...)`
- `PointCloudViewport_OnPreviewMouseLeftButtonUp(...)`
- `RotateCamera(...)`

### 11.4 实时点云服务

#### `LMIProfileCloudMock\Services\LMIProfileServiceMock.cs`

主要职责：

- 通过 `Timer` 周期性输出当前 `Y` 位置的点云帧
- 默认使用 `ConeShape`

### 11.5 形状模型

#### `LMIProfileCloudMock\Shapes\ConeShape.cs`

当前默认形状，实现：

- 锥体轮廓帧
- 多角度传感器合并效果
- 半径随 `Y` 线性变化

#### `LMIProfileCloudMock\Shapes\CylinderShape.cs`

保留的圆柱实现，用于：

- 回退测试
- 对比锥体与圆柱效果

#### `LMIProfileCloudMock\Shapes\CubeShape.cs`

保留的矩形轮廓实现，用于：

- 早期剖面/边界测试

---

## 12. 本次过程中出现过的主要问题汇总

| 阶段 | 问题 / 新需求 | 原因 | 解决方式 |
| --- | --- | --- | --- |
| 初始接入 | Helix 属性编译错误 | 使用了当前版本不存在的属性 | 删除无效属性，保留有效属性 |
| 初始显示 | 看不到图形、提示未相交 | 旧 mock 是“平面相交剖面”，有效帧会被空帧覆盖 | 改为队列消费、保留最近有效帧、调相机 |
| 轮廓显示 | 你要求不要完整平面 | 原始采样是填充网格 | 改成只输出轮廓边界 |
| 语义纠偏 | 你要求多传感器合并柱体 | 原设计仍是“平面剖面”思路 | 新增 `CylinderShape`，每帧输出完整圆周 |
| 曲面模式 | 你要求空心圆柱 + 切换按钮 | 只有点云没有曲面 | 用相邻帧拼三角面，增加模式切换 |
| 曲面编译 | 类型名冲突 | WPF 与 Helix 拥有同名类型 | 使用全限定名与别名 |
| 曲面材质 | 颜色类型不匹配 | Helix 材质使用 `Color4` | 改用 `HelixToolkit.Maths.Color4` |
| 居中显示 | 图形不断向上跑 | 原始 Y 值直接参与渲染 | 对当前可见窗口做中心化偏移 |
| 鼠标旋转 | 端面朝前后时无法左右转 | 固定世界轴旋转导致极点锁死 | 改成 trackball / arcball 相机旋转 |
| 最终模型 | 你要求由圆柱改为锥形 | 当前默认形状仍是圆柱 | 新增 `ConeShape` 并切换默认形状 |

---

## 13. 当前最终效果

截至当前版本，`WPF.Experiment.net8Demo` 具备以下能力：

1. 通过 `ILMIProfileService` 持续接收实时点云帧
2. 默认模拟形状为 **锥形**
3. 支持两种显示模式：
   - **点云模式**
   - **空心曲面模式**
4. 显示内容始终保持在视场中心附近
5. 可使用鼠标左键拖拽自由旋转
6. 仍保持 MVVM 组织方式

---

## 14. 如果后续还要继续扩展，下一步最值得做的事

如果后续要继续完善，最有价值的方向通常有这几个：

1. 将 `CylinderSurfaceGeometry` 重命名为更中性的 `SurfaceGeometry`
   - 现在它实际已经可用于锥体，不再只对应圆柱

2. 将旋转交互进一步抽到行为或自定义控件
   - 现在逻辑在 `MainWindow.xaml.cs`
   - 已经没有业务逻辑，但交互仍是 code-behind

3. 为不同 shape 引入统一参数面板
   - 例如：圆柱 / 锥体 / 立方体切换
   - 半径、高度、传感器数量、推进速度可配置

4. 对曲面法线做更精确处理
   - 当前法线按圆心径向估算，已足够满足展示
   - 如果以后需要更真实光照，可按锥面真实法线再细化

---

## 15. 本次改动涉及的主要文件

- `WPF.Experiment.net8Demo\MainViewModel.cs`
- `WPF.Experiment.net8Demo\MainWindow.xaml`
- `WPF.Experiment.net8Demo\MainWindow.xaml.cs`
- `LMIProfileCloudMock\ILMIProfileService.cs`
- `LMIProfileCloudMock\Services\LMIProfileServiceMock.cs`
- `LMIProfileCloudMock\Shapes\IProfileShape.cs`
- `LMIProfileCloudMock\Shapes\CubeShape.cs`
- `LMIProfileCloudMock\Shapes\CylinderShape.cs`
- `LMIProfileCloudMock\Shapes\ConeShape.cs`

