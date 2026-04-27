# PivotCouch - 跨引擎2D动画系统

一个强大的、与引擎无关的2D动画系统，可以无缝地在 **Unity** 和 **Godot 4.x** 中使用，跨平台提供完全一致的视觉效果。

## 🎯 功能特性

### 核心动画系统
- **层级变换管理**：基于树形结构管理父子关系
- **多种约束类型**：
  - 🔗 **距离约束**：保持两点间固定距离
  - 🔄 **旋转限制**：限制旋转角度范围
  - 📏 **滑动约束**：沿指定方向约束移动
  - 🎢 **重力钟摆**：模拟钟摆物理效果
- **物理模拟**：使用半隐式欧拉积分确保稳定性
- **反向运动学**：CCD和FABRIK算法支持角色动画

### 引擎集成
- **Unity**：MonoBehaviour组件，完整的编辑器支持
- **Godot**：基于Node的系统，支持C#脚本
- **跨平台一致性**：完全相同的行为和视觉输出

## 📦 安装

### Unity
1. 将 `PivotCouch.Core` 和 `PivotCouch.Unity` 复制到 `Assets` 文件夹
2. 确保 `.asmdef` 文件配置正确
3. 在GameObject上添加 `PivotCoreBehaviour`
4. 在子GameObject上添加 `PivotPointBehaviour`

### Godot
1. 将 `PivotCouch.Core` 和 `PivotCouch.Godot` 复制到项目
2. 将C#项目添加到Godot项目
3. 创建 `PivotCoreNode` 作为父节点
4. 添加 `PivotPointNode` 子节点

## 🏗️ 架构

```
PivotCouch/
├── src/
│   ├── PivotCouch.Core/          # 引擎无关的核心库
│   │   ├── Core/
│   │   │   ├── Data/             # 数据结构
│   │   │   ├── Constraints/      # 约束实现
│   │   │   ├── Physics/          # 物理模拟
│   │   │   └── Engine/           # 主引擎类
│   │   └── PivotCouch.Core.csproj
│   │
│   ├── PivotCouch.Unity/         # Unity集成
│   │   ├── Runtime/
│   │   │   ├── PivotCoreBehaviour.cs
│   │   │   ├── PivotPointBehaviour.cs
│   │   │   └── PivotCouch.Unity.Runtime.asmdef
│   │   └── Editor/               # 编辑器脚本
│   │
│   └── PivotCouch.Godot/         # Godot集成
│       ├── PivotCoreNode.cs
│       ├── PivotPointNode.cs
│       └── PivotCouch.Godot.csproj
│
├── tests/
│   └── PivotCouch.Core.Tests/    # 单元测试
│
├── examples/
│   ├── Unity/                    # Unity示例场景
│   └── Godot/                    # Godot示例场景
│
└── docs/
    ├── API_Documentation.md      # API文档（英文）
    └── API_Documentation.zh-CN.md # API文档（中文）
```

## 🚀 快速开始

### 创建简单的层级

```csharp
// 核心库使用（在两个引擎中都适用）
var data = new PivotCoreData("MyAnimation");

// 创建节点
var root = new PivotPointData("root", "根节点");
var child = new PivotPointData("child", "子节点");

// 设置层级
child.Parent = root;

// 添加约束
var distanceConstraint = new DistanceConstraint("bone", root, 10f);
child.AddConstraint(distanceConstraint);

// 创建并初始化引擎
var engine = new PivotEngine(data);
engine.Initialize();

// 更新循环
engine.Tick(deltaTime);
```

### Unity示例

```csharp
// 添加到一个GameObject
var coreBehaviour = gameObject.AddComponent<PivotCoreBehaviour>();
coreBehaviour.PhysicsEnabled = true;
coreBehaviour.Gravity = new Vector2(0, -9.81f);

// 添加子节点
var child = new GameObject("Child");
child.transform.parent = gameObject.transform;
var pointBehaviour = child.AddComponent<PivotPointBehaviour>();
pointBehaviour.IsDynamic = true;
```

### Godot示例

```csharp
// 创建核心节点
var coreNode = new PivotCoreNode();
AddChild(coreNode);

// 创建节点
var pointNode = new PivotPointNode();
pointNode.IsDynamic = true;
coreNode.AddChild(pointNode);
```

## 🔧 约束系统

### 距离约束
保持两点间固定距离，适用于骨骼连接。

```csharp
var constraint = new DistanceConstraint("arm_length", shoulderPoint, 15f);
forearmPoint.AddConstraint(constraint);
```

### 旋转限制
限制旋转角度范围，非常适合关节。

```csharp
var constraint = RotationLimitConstraint.FromDegrees("elbow", -90, 0);
forearmPoint.AddConstraint(constraint);
```

### 滑动约束
将移动约束到一条线上，适用于滑块和轨道。

```csharp
var constraint = new SlideConstraint(
    "slider", 
    new Vector2(1, 0),  // 滑动方向（水平）
    new Vector2(0, 0),  // 原点
    -50f, 50f           // 最小/最大距离
);
point.AddConstraint(constraint);
```

### 重力钟摆
模拟重力作用下的钟摆摆动。

```csharp
var constraint = new GravityPendulumConstraint(
    "pendulum",
    new Vector2(100, 200),  // 悬挂点
    50f,                    // 长度
    new Vector2(0, -9.81f)  // 重力
);
point.AddConstraint(constraint);
```

## 🎮 物理系统

物理系统使用半隐式欧拉积分确保稳定性：

```csharp
// 启用物理
engine.PhysicsEnabled = true;
engine.Physics.Gravity = new Vector2(0, -9.81f);

// 设置节点为动态
point.IsDynamic = true;
point.IsKinematic = false;

// 施加力
engine.Physics.ApplyImpulse(point, new Vector2(10, 0));
engine.Physics.ApplyForce(point, new Vector2(0, -5), deltaTime);
```

## 🎯 反向运动学

提供两种IK算法：

### CCD（循环坐标下降）
```csharp
Vector2 target = new Vector2(100, 50);
bool reached = engine.IK.SolveCCD(endEffectorPoint, target, deltaTime);
```

### FABRIK（前向后向到达逆运动学）
```csharp
Vector2 target = new Vector2(100, 50);
bool reached = engine.IK.SolveFABRIK(endEffectorPoint, target, deltaTime);
```

## 📊 性能

- **目标**：60 FPS下支持50+动画节点
- **优化**：可配置迭代次数的迭代约束求解
- **子步**：多物理子步确保稳定性

## 🧪 测试

运行单元测试：
```bash
dotnet test tests/PivotCouch.Core.Tests
```

## 📄 API文档

完整的API参考请查看 [API_Documentation.zh-CN.md](docs/API_Documentation.zh-CN.md)。

## 🤝 贡献

1. Fork本仓库
2. 创建功能分支
3. 进行修改
4. 如适用，添加测试
5. 提交Pull Request

## 📝 许可证

MIT许可证 - 详见LICENSE文件。

## 🙏 致谢

- 基于 .NET Standard 2.0 构建，确保最大兼容性
- 物理模拟灵感来自Erin Catto的Box2D
- IK算法基于学术研究论文

## 🔗 链接

- [GitHub仓库](https://github.com/yourusername/pivotcouch)
- [问题跟踪](https://github.com/yourusername/pivotcouch/issues)
- [API文档（中文）](docs/API_Documentation.zh-CN.md)

---

**PivotCouch** - 一次动画，随处运行！🎬