# PivotCouch 发布说明

## v1.0.0 - 首次发布 (2026-04-27)

### 🎉 首次正式发布

我们很高兴地宣布 PivotCouch v1.0.0 正式发布！这是一个跨引擎2D动画系统，可以在 Unity 和 Godot 4.x 中使用相同的核心代码。

### ✨ 核心功能

#### 层级变换管理
- 基于树形结构的父子关系管理
- 支持任意深度的层级嵌套
- 自动世界变换计算

#### 约束系统
- **距离约束**：保持两点间固定距离
- **旋转限制**：限制旋转角度范围
- **滑动约束**：沿指定方向约束移动
- **重力钟摆**：模拟钟摆物理效果

#### 物理模拟
- 半隐式欧拉积分
- 支持重力和自定义力
- 可配置的子步数
- 全局阻尼控制

#### 反向运动学
- CCD（循环坐标下降）算法
- FABRIK（前向后向到达逆运动学）算法
- 可配置的迭代次数和容差

### 📦 包含内容

#### 核心库 (PivotCouch.Core)
- 引擎无关的核心逻辑
- .NET Standard 2.0 兼容性
- 完整的约束和物理系统

#### Unity集成 (PivotCouch.Unity)
- `PivotCoreBehaviour` 组件
- `PivotPointBehaviour` 组件
- Gizmos可视化支持
- 编辑器集成

#### Godot集成 (PivotCouch.Godot)
- `PivotCoreNode` 节点
- `PivotPointNode` 节点
- 2D绘制支持
- C#脚本集成

### 📝 安装说明

#### Unity
1. 将 `PivotCouch.Core` 和 `PivotCouch.Unity` 文件夹复制到项目的 `Assets` 目录
2. 确保 `.asmdef` 文件正确配置
3. 在场景中创建空GameObject，添加 `PivotCoreBehaviour` 组件
4. 创建子GameObject，添加 `PivotPointBehaviour` 组件

#### Godot
1. 将 `PivotCouch.Core` 和 `PivotCouch.Godot` 文件夹复制到项目
2. 在Godot中加载C#项目
3. 创建 `PivotCoreNode` 作为父节点
4. 添加 `PivotPointNode` 子节点

### 🚀 快速开始

```csharp
// 创建核心数据
var data = new PivotCoreData("MyAnimation");

// 创建节点
var root = new PivotPointData("root");
var child = new PivotPointData("child");
child.Parent = root;

// 添加约束
var constraint = new DistanceConstraint("bone", root, 10f);
child.AddConstraint(constraint);

// 创建引擎
var engine = new PivotEngine(data);
engine.Initialize();

// 更新循环
engine.Tick(deltaTime);
```

### 📚 文档

- [README](README.md) - 项目概述和快速开始
- [中文README](README.zh-CN.md) - 中文版本
- [API文档](docs/API_Documentation.md) - 完整API参考
- [中文API文档](docs/API_Documentation.zh-CN.md) - 中文API参考

### 🧪 测试

运行单元测试：
```bash
dotnet test tests/PivotCouch.Core.Tests
```

### 📋 系统要求

#### 核心库
- .NET Standard 2.0 或更高版本
- 支持 .NET 6+ 和 .NET Framework 4.6.1+

#### Unity
- Unity 2021.3 或更高版本
- 支持 C# 8.0 或更高版本

#### Godot
- Godot 4.0 或更高版本
- .NET 6.0 SDK

### 🐛 已知问题

- Unity编辑器脚本仍在开发中
- Godot编辑器插件仍在开发中
- 场景交互功能将在后续版本中添加

### 🔮 未来计划

- v1.1.0：Unity编辑器脚本和自定义Inspector
- v1.2.0：Godot编辑器插件
- v1.3.0：场景交互和鼠标拖拽功能
- v2.0.0：更多约束类型和高级IK功能

### 📄 许可证

MIT许可证 - 详见LICENSE文件。

### 🙏 致谢

感谢所有贡献者和测试者！

---

**PivotCouch** - 一次动画，随处运行！🎬