# PivotCouch API 文档

## 概述

PivotCouch是一个跨引擎2D动画系统，可以同时用于**Unity**和**Godot 4.x**。系统围绕核心库（`PivotCouch.Core`）构建，包含所有与引擎无关的逻辑，并为每个游戏引擎提供独立的集成层。

## 核心库 (PivotCouch.Core)

### 数据结构

#### `Transform2D`
一个包含位置、旋转和缩放的2D变换结构。

```csharp
public struct Transform2D
{
    public Vector2 Position;    // 位置
    public float Rotation;      // 旋转角度（弧度）
    public Vector2 Scale;       // 缩放
    
    // 方法
    public Matrix3x2 ToMatrix();
    public static Transform2D FromMatrix(Matrix3x2 matrix);
    public Transform2D Inverse();
    public Vector2 TransformPoint(Vector2 point);
    public Vector2 TransformDirection(Vector2 direction);
}
```

#### `PivotPointData`
表示动画层级中的单个节点。

```csharp
public class PivotPointData
{
    public string Id { get; }
    public string Name { get; set; }
    public Transform2D LocalTransform { get; set; }
    public Transform2D WorldTransform { get; }
    public PivotPointData? Parent { get; set; }
    public IReadOnlyList<PivotPointData> Children { get; }
    public IReadOnlyList<IConstraint> Constraints { get; }
    
    // 物理属性
    public float Mass { get; set; }
    public Vector2 Velocity { get; set; }
    public float AngularVelocity { get; set; }
    public bool IsDynamic { get; set; }
    public bool IsKinematic { get; set; }
    
    // 方法
    public Vector2 GetWorldPosition();
    public float GetWorldRotation();
    public Vector2 GetWorldScale();
    public void AddConstraint(IConstraint constraint);
    public void RemoveConstraint(IConstraint constraint);
}
```

#### `PivotCoreData`
Pivot动画系统的主要数据容器。

```csharp
public class PivotCoreData
{
    public string Name { get; set; }
    public IReadOnlyList<PivotPointData> RootPoints { get; }
    public int PointCount { get; }
    
    // 方法
    public void AddPoint(PivotPointData point);
    public void RemovePoint(PivotPointData point);
    public PivotPointData? GetPoint(string id);
    public bool ContainsPoint(string id);
    public IEnumerable<PivotPointData> GetAllPoints();
    public void UpdateAllWorldTransforms();
    public PivotCoreData Clone();
}
```

### 约束系统

#### `IConstraint` 接口
所有约束的基础接口。

```csharp
public interface IConstraint
{
    string Id { get; }
    PivotPointData? Target { get; set; }
    bool IsActive { get; set; }
    int Priority { get; set; }
    
    void Apply(PivotPointData point, float deltaTime);
    Vector2 CalculateError(PivotPointData point);
}
```

#### `RotationLimitConstraint`
将节点的旋转限制在指定范围内。

```csharp
public class RotationLimitConstraint : ConstraintBase
{
    public float MinAngle { get; set; }      // 最小角度（弧度）
    public float MaxAngle { get; set; }      // 最大角度（弧度）
    public float Stiffness { get; set; }
    
    // 角度制工厂方法
    public static RotationLimitConstraint FromDegrees(string id, float minDeg, float maxDeg);
    
    // 方法
    public bool IsWithinLimits(PivotPointData point);
    public float GetRotationPercentage(PivotPointData point);
}
```

#### `DistanceConstraint`
保持两个节点之间的固定距离。

```csharp
public class DistanceConstraint : ConstraintBase
{
    public PivotPointData? ReferencePoint { get; set; }
    public float TargetDistance { get; set; }
    public float Tolerance { get; set; }
    public float Stiffness { get; set; }
    
    // 方法
    public float GetCurrentDistance(PivotPointData point);
    public bool IsWithinTolerance(PivotPointData point);
    public void SetTargetDistanceFromCurrent(PivotPointData point);
}
```

#### `SlideConstraint`
限制节点沿特定方向移动。

```csharp
public class SlideConstraint : ConstraintBase
{
    public Vector2 SlideDirection { get; set; }
    public Vector2 SlideOrigin { get; set; }
    public float MinDistance { get; set; }
    public float MaxDistance { get; set; }
    public float Friction { get; set; }
    public float Stiffness { get; set; }
    
    // 方法
    public Vector2 ProjectToSlideLine(Vector2 position);
    public float GetDistanceAlongSlide(PivotPointData point);
    public bool IsWithinLimits(PivotPointData point);
    public float GetSlidePercentage(PivotPointData point);
}
```

#### `GravityPendulumConstraint`
模拟重力作用下的钟摆。

```csharp
public class GravityPendulumConstraint : ConstraintBase
{
    public Vector2 PivotPoint { get; set; }
    public float Length { get; set; }
    public Vector2 Gravity { get; set; }
    public float Damping { get; set; }
    public float MaxAngularVelocity { get; set; }
    
    // 方法
    public float GetCurrentAngle(PivotPointData point);
    public float GetAngularVelocity(PivotPointData point);
    public void ResetToRestPosition(PivotPointData point);
}
```

### 物理系统

#### `PhysicsSimulator`
使用欧拉积分为动态节点模拟物理。

```csharp
public class PhysicsSimulator
{
    public Vector2 Gravity { get; set; }
    public int Substeps { get; set; }
    public float GlobalDamping { get; set; }
    public bool ApplyGravity { get; set; }
    
    // 方法
    public void Simulate(PivotCoreData data, float deltaTime);
    public void ApplyImpulse(PivotPointData point, Vector2 impulse);
    public void ApplyForce(PivotPointData point, Vector2 force, float deltaTime);
    public void ResetVelocities(PivotCoreData data);
    public float GetTotalKineticEnergy(PivotCoreData data);
}
```

#### `ConstraintSolver`
迭代求解约束。

```csharp
public class ConstraintSolver
{
    public int Iterations { get; set; }
    public float Tolerance { get; set; }
    public bool SortByPriority { get; set; }
    
    // 方法
    public void Solve(PivotCoreData data, float deltaTime);
    public void SolveForPoint(PivotPointData point, float deltaTime);
    public float GetTotalConstraintError(PivotCoreData data);
    public List<string> ValidateConstraints(PivotCoreData data);
}
```

#### `IKSolver`
使用CCD和FABRIK算法的逆运动学求解器。

```csharp
public class IKSolver
{
    public int MaxIterations { get; set; }
    public float Tolerance { get; set; }
    public float Damping { get; set; }
    
    // 方法
    public bool SolveCCD(PivotPointData endEffector, Vector2 target, float deltaTime);
    public bool SolveFABRIK(PivotPointData endEffector, Vector2 target, float deltaTime);
    public float GetReachableDistance(PivotPointData endEffector);
    public bool IsTargetReachable(PivotPointData endEffector, Vector2 target);
}
```

### 引擎

#### `PivotEngine`
协调所有系统的主引擎类。

```csharp
public class PivotEngine
{
    public PivotCoreData Data { get; }
    public PhysicsSimulator Physics { get; }
    public ConstraintSolver Solver { get; }
    public IKSolver IK { get; }
    
    public bool IsInitialized { get; }
    public bool PhysicsEnabled { get; set; }
    public bool ConstraintsEnabled { get; set; }
    
    // 方法
    public void Initialize();
    public void Tick(float deltaTime);
    public void Reset();
    public void Clear();
    public void AddPoint(PivotPointData point);
    public void RemovePoint(PivotPointData point);
    public PivotPointData? GetPoint(string id);
    public int GetPointCount();
    public EngineStats GetStats();
}
```

#### `HierarchyManager`
管理层级操作。

```csharp
public class HierarchyManager
{
    public PivotCoreData Data { get; }
    
    // 方法
    public void BuildHierarchy(PivotPointData root);
    public void UpdateTransforms();
    public PivotPointData? FindPoint(string id);
    public IReadOnlyList<PivotPointData> GetChildren(PivotPointData parent);
    public List<PivotPointData> GetDescendants(PivotPointData point);
    public int GetDepth(PivotPointData point);
    public int GetMaxDepth();
    public void Reparent(PivotPointData point, PivotPointData? newParent);
    public PivotPointData? GetRoot(PivotPointData point);
    public PivotPointData? GetCommonAncestor(PivotPointData point1, PivotPointData point2);
    public int GetHierarchyDistance(PivotPointData point1, PivotPointData point2);
    public List<PivotPointData> Flatten();
    public List<PivotPointData> GetPointsAtDepth(int depth);
    public PivotCoreData CloneStructure();
    public string PrintHierarchy();
}
```

## Unity集成 (PivotCouch.Unity)

### `PivotCoreBehaviour`
在Unity中管理Pivot动画层级的MonoBehaviour。

```csharp
public class PivotCoreBehaviour : MonoBehaviour
{
    // 设置
    public bool PhysicsEnabled;
    public bool ConstraintsEnabled;
    public Vector2 Gravity;
    
    // 调试
    public bool ShowDebugInfo;
    public bool DrawGizmos;
    
    // 属性
    public PivotEngine Engine { get; }
    public PivotCoreData Data { get; }
    
    // 方法
    public void Initialize();
    public void SyncFromTransforms();
    public void SyncToWorldTransforms();
    public PivotPointData? GetPoint(string id);
    public void Reset();
    public void Clear();
    public PivotEngine.EngineStats GetStats();
}
```

### `PivotPointBehaviour`
在Unity中表示单个节点的MonoBehaviour。

```csharp
public class PivotPointBehaviour : MonoBehaviour
{
    // 设置
    public string PointId;
    public string PointName;
    public Transform? ParentTransform;
    public bool IsDynamic;
    public bool IsKinematic;
    public float Mass;
    public PivotCoreBehaviour? CoreBehaviour;
    
    // 属性
    public PivotPointData Data { get; }
    
    // 方法
    public void InitializeData();
    public void SyncFromTransform();
    public void SyncToWorldTransform();
    public Vector2 GetWorldPosition();
    public float GetWorldRotation();
    public void ResetToPoint();
    public void ApplyImpulse(Vector2 impulse);
    public void SetPosition(Vector2 position);
    public void SetRotation(float degrees);
}
```

## Godot集成 (PivotCouch.Godot)

### `PivotCoreNode`
在Godot中管理Pivot动画层级的Node。

```csharp
public partial class PivotCoreNode : Node
{
    [Export] public bool PhysicsEnabled { get; set; }
    [Export] public bool ConstraintsEnabled { get; set; }
    [Export] public Vector2 Gravity { get; set; }
    
    // 属性
    public PivotEngine Engine { get; }
    public PivotCoreData Data { get; }
    
    // 方法
    public void Initialize();
    public void SyncFromNodes();
    public void SyncToNodes();
    public PivotPointData? GetPoint(string id);
    public void Reset();
    public void Clear();
    public PivotEngine.EngineStats GetStats();
}
```

### `PivotPointNode`
在Godot中表示单个节点的Node2D。

```csharp
public partial class PivotPointNode : Node2D
{
    [Export] public string PointId { get; set; }
    [Export] public string PointName { get; set; }
    [Export] public PivotPointNode? ParentPointNode { get; set; }
    [Export] public PivotCoreNode? CoreNode { get; set; }
    
    // 属性
    public PivotPointData Data { get; }
    
    // 方法
    public void InitializeData();
    public void SyncFromNode();
    public void SyncToNode();
    public Vector2 GetWorldPosition();
    public float GetWorldRotation();
    public void ResetToPoint();
    public void ApplyImpulse(Vector2 impulse);
    public void SetPosition(Vector2 position);
    public void SetRotation(float radians);
}
```

## 使用示例

### 创建简单层级

```csharp
// 创建核心数据
var data = new PivotCoreData("MyAnimation");

// 创建节点
var root = new PivotPointData("root", "根节点");
var child = new PivotPointData("child", "子节点");

// 设置层级
child.Parent = root;

// 添加到数据
data.AddPoint(root);
data.AddPoint(child);

// 创建并初始化引擎
var engine = new PivotEngine(data);
engine.Initialize();

// 更新循环
engine.Tick(deltaTime);
```

### 添加约束

```csharp
// 添加旋转限制
var rotationLimit = new RotationLimitConstraint("elbow_limit", -Math.PI / 4, Math.PI / 4);
child.AddConstraint(rotationLimit);

// 添加距离约束
var distanceConstraint = new DistanceConstraint("bone_length", root, 10f);
child.AddConstraint(distanceConstraint);
```

### 使用物理

```csharp
// 设置节点为动态
child.IsDynamic = true;
child.IsKinematic = false;

// 应用重力
engine.Physics.ApplyGravity = true;
engine.Physics.Gravity = new Vector2(0, -9.81f);

// 应用冲量
engine.Physics.ApplyImpulse(child, new Vector2(5, 0));
```

### 使用IK

```csharp
// 求解IK以到达目标
Vector2 target = new Vector2(100, 50);
bool reached = engine.IK.SolveCCD(child, target, deltaTime);