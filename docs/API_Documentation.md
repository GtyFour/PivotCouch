# PivotCouch API Documentation

## Overview

PivotCouch is a cross-engine 2D animation system that works with both Unity and Godot 4.x. The system is built around a core library (`PivotCouch.Core`) that contains all engine-agnostic logic, with separate integration layers for each game engine.

## Core Library (PivotCouch.Core)

### Data Structures

#### `Transform2D`
A 2D transformation structure with position, rotation, and scale.

```csharp
public struct Transform2D
{
    public Vector2 Position;
    public float Rotation;      // In radians
    public Vector2 Scale;
    
    // Methods
    public Matrix3x2 ToMatrix();
    public static Transform2D FromMatrix(Matrix3x2 matrix);
    public Transform2D Inverse();
    public Vector2 TransformPoint(Vector2 point);
    public Vector2 TransformDirection(Vector2 direction);
}
```

#### `PivotPointData`
Represents a single point/node in the animation hierarchy.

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
    
    // Physics properties
    public float Mass { get; set; }
    public Vector2 Velocity { get; set; }
    public float AngularVelocity { get; set; }
    public bool IsDynamic { get; set; }
    public bool IsKinematic { get; set; }
    
    // Methods
    public Vector2 GetWorldPosition();
    public float GetWorldRotation();
    public Vector2 GetWorldScale();
    public void AddConstraint(IConstraint constraint);
    public void RemoveConstraint(IConstraint constraint);
}
```

#### `PivotCoreData`
The main data container for a Pivot animation system.

```csharp
public class PivotCoreData
{
    public string Name { get; set; }
    public IReadOnlyList<PivotPointData> RootPoints { get; }
    public int PointCount { get; }
    
    // Methods
    public void AddPoint(PivotPointData point);
    public void RemovePoint(PivotPointData point);
    public PivotPointData? GetPoint(string id);
    public bool ContainsPoint(string id);
    public IEnumerable<PivotPointData> GetAllPoints();
    public void UpdateAllWorldTransforms();
    public PivotCoreData Clone();
}
```

### Constraints

#### `IConstraint` Interface
Base interface for all constraints.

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
Limits the rotation of a point to a specified range.

```csharp
public class RotationLimitConstraint : ConstraintBase
{
    public float MinAngle { get; set; }      // In radians
    public float MaxAngle { get; set; }      // In radians
    public float Stiffness { get; set; }
    
    // Factory method for degrees
    public static RotationLimitConstraint FromDegrees(string id, float minDeg, float maxDeg);
    
    // Methods
    public bool IsWithinLimits(PivotPointData point);
    public float GetRotationPercentage(PivotPointData point);
}
```

#### `DistanceConstraint`
Maintains a fixed distance between two points.

```csharp
public class DistanceConstraint : ConstraintBase
{
    public PivotPointData? ReferencePoint { get; set; }
    public float TargetDistance { get; set; }
    public float Tolerance { get; set; }
    public float Stiffness { get; set; }
    
    // Methods
    public float GetCurrentDistance(PivotPointData point);
    public bool IsWithinTolerance(PivotPointData point);
    public void SetTargetDistanceFromCurrent(PivotPointData point);
}
```

#### `SlideConstraint`
Restricts a point to move along a specific direction.

```csharp
public class SlideConstraint : ConstraintBase
{
    public Vector2 SlideDirection { get; set; }
    public Vector2 SlideOrigin { get; set; }
    public float MinDistance { get; set; }
    public float MaxDistance { get; set; }
    public float Friction { get; set; }
    public float Stiffness { get; set; }
    
    // Methods
    public Vector2 ProjectToSlideLine(Vector2 position);
    public float GetDistanceAlongSlide(PivotPointData point);
    public bool IsWithinLimits(PivotPointData point);
    public float GetSlidePercentage(PivotPointData point);
}
```

#### `GravityPendulumConstraint`
Simulates a pendulum under gravity.

```csharp
public class GravityPendulumConstraint : ConstraintBase
{
    public Vector2 PivotPoint { get; set; }
    public float Length { get; set; }
    public Vector2 Gravity { get; set; }
    public float Damping { get; set; }
    public float MaxAngularVelocity { get; set; }
    
    // Methods
    public float GetCurrentAngle(PivotPointData point);
    public float GetAngularVelocity(PivotPointData point);
    public void ResetToRestPosition(PivotPointData point);
}
```

### Physics

#### `PhysicsSimulator`
Simulates physics for dynamic points using Euler integration.

```csharp
public class PhysicsSimulator
{
    public Vector2 Gravity { get; set; }
    public int Substeps { get; set; }
    public float GlobalDamping { get; set; }
    public bool ApplyGravity { get; set; }
    
    // Methods
    public void Simulate(PivotCoreData data, float deltaTime);
    public void ApplyImpulse(PivotPointData point, Vector2 impulse);
    public void ApplyForce(PivotPointData point, Vector2 force, float deltaTime);
    public void ResetVelocities(PivotCoreData data);
    public float GetTotalKineticEnergy(PivotCoreData data);
}
```

#### `ConstraintSolver`
Solves constraints iteratively.

```csharp
public class ConstraintSolver
{
    public int Iterations { get; set; }
    public float Tolerance { get; set; }
    public bool SortByPriority { get; set; }
    
    // Methods
    public void Solve(PivotCoreData data, float deltaTime);
    public void SolveForPoint(PivotPointData point, float deltaTime);
    public float GetTotalConstraintError(PivotCoreData data);
    public List<string> ValidateConstraints(PivotCoreData data);
}
```

#### `IKSolver`
Inverse kinematics solver using CCD and FABRIK algorithms.

```csharp
public class IKSolver
{
    public int MaxIterations { get; set; }
    public float Tolerance { get; set; }
    public float Damping { get; set; }
    
    // Methods
    public bool SolveCCD(PivotPointData endEffector, Vector2 target, float deltaTime);
    public bool SolveFABRIK(PivotPointData endEffector, Vector2 target, float deltaTime);
    public float GetReachableDistance(PivotPointData endEffector);
    public bool IsTargetReachable(PivotPointData endEffector, Vector2 target);
}
```

### Engine

#### `PivotEngine`
The main engine class that coordinates all systems.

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
    
    // Methods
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
Manages hierarchy operations.

```csharp
public class HierarchyManager
{
    public PivotCoreData Data { get; }
    
    // Methods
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

## Unity Integration (PivotCouch.Unity)

### `PivotCoreBehaviour`
MonoBehaviour that manages a Pivot animation hierarchy in Unity.

```csharp
public class PivotCoreBehaviour : MonoBehaviour
{
    // Settings
    public bool PhysicsEnabled;
    public bool ConstraintsEnabled;
    public Vector2 Gravity;
    
    // Debug
    public bool ShowDebugInfo;
    public bool DrawGizmos;
    
    // Properties
    public PivotEngine Engine { get; }
    public PivotCoreData Data { get; }
    
    // Methods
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
MonoBehaviour that represents a single point in Unity.

```csharp
public class PivotPointBehaviour : MonoBehaviour
{
    // Settings
    public string PointId;
    public string PointName;
    public Transform? ParentTransform;
    public bool IsDynamic;
    public bool IsKinematic;
    public float Mass;
    public PivotCoreBehaviour? CoreBehaviour;
    
    // Properties
    public PivotPointData Data { get; }
    
    // Methods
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

## Godot Integration (PivotCouch.Godot)

### `PivotCoreNode`
Node that manages a Pivot animation hierarchy in Godot.

```csharp
public partial class PivotCoreNode : Node
{
    [Export] public bool PhysicsEnabled { get; set; }
    [Export] public bool ConstraintsEnabled { get; set; }
    [Export] public Vector2 Gravity { get; set; }
    
    // Properties
    public PivotEngine Engine { get; }
    public PivotCoreData Data { get; }
    
    // Methods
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
Node2D that represents a single point in Godot.

```csharp
public partial class PivotPointNode : Node2D
{
    [Export] public string PointId { get; set; }
    [Export] public string PointName { get; set; }
    [Export] public PivotPointNode? ParentPointNode { get; set; }
    [Export] public PivotCoreNode? CoreNode { get; set; }
    
    // Properties
    public PivotPointData Data { get; }
    
    // Methods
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

## Usage Examples

### Creating a Simple Hierarchy

```csharp
// Create core data
var data = new PivotCoreData("MyAnimation");

// Create points
var root = new PivotPointData("root", "Root");
var child = new PivotPointData("child", "Child");

// Set up hierarchy
child.Parent = root;

// Add to data
data.AddPoint(root);
data.AddPoint(child);

// Create and initialize engine
var engine = new PivotEngine(data);
engine.Initialize();

// Update loop
engine.Tick(deltaTime);
```

### Adding Constraints

```csharp
// Add rotation limit
var rotationLimit = new RotationLimitConstraint("elbow_limit", -Math.PI / 4, Math.PI / 4);
child.AddConstraint(rotationLimit);

// Add distance constraint
var distanceConstraint = new DistanceConstraint("bone_length", root, 10f);
child.AddConstraint(distanceConstraint);
```

### Using Physics

```csharp
// Make point dynamic
child.IsDynamic = true;
child.IsKinematic = false;

// Apply gravity
engine.Physics.ApplyGravity = true;
engine.Physics.Gravity = new Vector2(0, -9.81f);

// Apply impulse
engine.Physics.ApplyImpulse(child, new Vector2(5, 0));
```

### Using IK

```csharp
// Solve IK to reach target
Vector2 target = new Vector2(100, 50);
bool reached = engine.IK.SolveCCD(child, target, deltaTime);