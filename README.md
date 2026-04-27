# PivotCouch - Cross-Engine 2D Animation System

A powerful, engine-agnostic 2D animation system that works seamlessly with both **Unity** and **Godot 4.x**, delivering identical visual results across platforms.

## 🎯 Features

### Core Animation System
- **Hierarchical Transform Management**: Tree-based structure for managing parent-child relationships
- **Multiple Constraint Types**:
  - 🔗 **Distance Constraint**: Maintain fixed distances between points
  - 🔄 **Rotation Limit**: Restrict rotation to specific angle ranges
  - 📏 **Slide Constraint**: Constrain movement along an axis
  - 🎢 **Gravity Pendulum**: Simulate pendulum physics
- **Physics Simulation**: Semi-implicit Euler integration for stable physics
- **Inverse Kinematics**: CCD and FABRIK algorithms for character animation

### Engine Integration
- **Unity**: MonoBehaviour components with full editor support
- **Godot**: Node-based system with C# scripting
- **Cross-Platform Consistency**: Identical behavior and visual output

## 📦 Installation

### Unity
1. Copy `PivotCouch.Core` and `PivotCouch.Unity` to your `Assets` folder
2. Ensure the `.asmdef` files are properly configured
3. Add `PivotCoreBehaviour` to a GameObject
4. Add `PivotPointBehaviour` components to child GameObjects

### Godot
1. Copy `PivotCouch.Core` and `PivotCouch.Godot` to your project
2. Add the C# project to your Godot project
3. Create a `PivotCoreNode` as parent
4. Add `PivotPointNode` children

## 🏗️ Architecture

```
PivotCouch/
├── src/
│   ├── PivotCouch.Core/          # Engine-agnostic core library
│   │   ├── Core/
│   │   │   ├── Data/             # Data structures (Transform2D, PivotPointData, etc.)
│   │   │   ├── Constraints/      # Constraint implementations
│   │   │   ├── Physics/          # Physics simulation
│   │   │   └── Engine/           # Main engine classes
│   │   └── PivotCouch.Core.csproj
│   │
│   ├── PivotCouch.Unity/         # Unity integration
│   │   ├── Runtime/
│   │   │   ├── PivotCoreBehaviour.cs
│   │   │   ├── PivotPointBehaviour.cs
│   │   │   └── PivotCouch.Unity.Runtime.asmdef
│   │   └── Editor/               # Editor scripts (coming soon)
│   │
│   └── PivotCouch.Godot/         # Godot integration
│       ├── PivotCoreNode.cs
│       ├── PivotPointNode.cs
│       └── PivotCouch.Godot.csproj
│
├── tests/
│   └── PivotCouch.Core.Tests/    # Unit tests
│
├── examples/
│   ├── Unity/                    # Unity example scenes
│   └── Godot/                    # Godot example scenes
│
└── docs/
    └── API_Documentation.md      # Complete API reference
```

## 🚀 Quick Start

### Creating a Simple Hierarchy

```csharp
// Core library usage (works in both engines)
var data = new PivotCoreData("MyAnimation");

// Create points
var root = new PivotPointData("root", "Root");
var child = new PivotPointData("child", "Child");

// Set up hierarchy
child.Parent = root;

// Add constraints
var distanceConstraint = new DistanceConstraint("bone", root, 10f);
child.AddConstraint(distanceConstraint);

// Create and initialize engine
var engine = new PivotEngine(data);
engine.Initialize();

// Update loop
engine.Tick(deltaTime);
```

### Unity Example

```csharp
// Add to a GameObject
var coreBehaviour = gameObject.AddComponent<PivotCoreBehaviour>();
coreBehaviour.PhysicsEnabled = true;
coreBehaviour.Gravity = new Vector2(0, -9.81f);

// Add child points
var child = new GameObject("Child");
child.transform.parent = gameObject.transform;
var pointBehaviour = child.AddComponent<PivotPointBehaviour>();
pointBehaviour.IsDynamic = true;
```

### Godot Example

```csharp
// Create core node
var coreNode = new PivotCoreNode();
AddChild(coreNode);

// Create point node
var pointNode = new PivotPointNode();
pointNode.IsDynamic = true;
coreNode.AddChild(pointNode);
```

## 🔧 Constraints

### Distance Constraint
Maintains a fixed distance between two points, useful for bone connections.

```csharp
var constraint = new DistanceConstraint("arm_length", shoulderPoint, 15f);
forearmPoint.AddConstraint(constraint);
```

### Rotation Limit
Restricts rotation to a specific range, perfect for joints.

```csharp
var constraint = RotationLimitConstraint.FromDegrees("elbow", -90, 0);
forearmPoint.AddConstraint(constraint);
```

### Slide Constraint
Constrains movement to a line, great for sliders and tracks.

```csharp
var constraint = new SlideConstraint(
    "slider", 
    new Vector2(1, 0),  // Slide direction (horizontal)
    new Vector2(0, 0),  // Origin
    -50f, 50f           // Min/max distance
);
point.AddConstraint(constraint);
```

### Gravity Pendulum
Simulates a pendulum swinging under gravity.

```csharp
var constraint = new GravityPendulumConstraint(
    "pendulum",
    new Vector2(100, 200),  // Pivot point
    50f,                    // Length
    new Vector2(0, -9.81f)  // Gravity
);
point.AddConstraint(constraint);
```

## 🎮 Physics System

The physics system uses semi-implicit Euler integration for stability:

```csharp
// Enable physics
engine.PhysicsEnabled = true;
engine.Physics.Gravity = new Vector2(0, -9.81f);

// Make points dynamic
point.IsDynamic = true;
point.IsKinematic = false;

// Apply forces
engine.Physics.ApplyImpulse(point, new Vector2(10, 0));
engine.Physics.ApplyForce(point, new Vector2(0, -5), deltaTime);
```

## 🎯 Inverse Kinematics

Two IK algorithms are available:

### CCD (Cyclic Coordinate Descent)
```csharp
Vector2 target = new Vector2(100, 50);
bool reached = engine.IK.SolveCCD(endEffectorPoint, target, deltaTime);
```

### FABRIK (Forward And Backward Reaching Inverse Kinematics)
```csharp
Vector2 target = new Vector2(100, 50);
bool reached = engine.IK.SolveFABRIK(endEffectorPoint, target, deltaTime);
```

## 📊 Performance

- **Target**: 50+ animated points at 60 FPS
- **Optimization**: Iterative constraint solving with configurable iterations
- **Substepping**: Multiple physics substeps for stability

## 🧪 Testing

Run unit tests:
```bash
dotnet test tests/PivotCouch.Core.Tests
```

## 📄 API Documentation

See [API_Documentation.md](docs/API_Documentation.md) for complete API reference.

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests if applicable
5. Submit a pull request

## 📝 License

MIT License - see LICENSE file for details.

## 🙏 Acknowledgments

- Built with .NET Standard 2.0 for maximum compatibility
- Physics simulation inspired by Erin Catto's Box2D
- IK algorithms based on academic research papers

## 🔗 Links

- [GitHub Repository](https://github.com/yourusername/pivotcouch)
- [Issue Tracker](https://github.com/yourusername/pivotcouch/issues)
- [API Documentation](docs/API_Documentation.md)

---

**PivotCouch** - Animate once, run anywhere! 🎬