using Godot;
using System;
using System.Collections.Generic;
using PivotCouch.Core.Data;
using PivotCouch.Core.Engine;
using PivotCouch.Core.Physics;

namespace PivotCouch.Godot
{
    /// <summary>
    /// Godot Node that manages a Pivot animation hierarchy.
    /// This node should be the parent of PivotPointNode instances.
    /// </summary>
    public partial class PivotCoreNode : Node
    {
        [Export] public bool PhysicsEnabled { get; set; } = true;
        [Export] public bool ConstraintsEnabled { get; set; } = true;
        [Export] public Vector2 Gravity { get; set; } = new Vector2(0, -9.81f);

        [ExportGroup("Debug")]
        [Export] public bool ShowDebugInfo { get; set; } = false;
        [Export] public bool DrawGizmos { get; set; } = true;

        private PivotEngine? _engine;
        private List<PivotPointNode> _points = new List<PivotPointNode>();
        private bool _isInitialized;

        /// <summary>
        /// The underlying PivotEngine.
        /// </summary>
        public PivotEngine Engine => _engine!;

        /// <summary>
        /// The core data managed by this node.
        /// </summary>
        public PivotCoreData Data => _engine!.Data;

        public override void _Ready()
        {
            Initialize();
        }

        public override void _Process(double delta)
        {
            if (_isInitialized && _engine != null)
            {
                SyncFromNodes();
                _engine.Tick((float)delta);
                SyncToNodes();
            }
        }

        /// <summary>
        /// Initializes the engine. Called automatically on _Ready.
        /// </summary>
        public void Initialize()
        {
            if (_isInitialized) return;

            // Create the engine
            var data = new PivotCoreData(Name);
            _engine = new PivotEngine(data)
            {
                PhysicsEnabled = PhysicsEnabled,
                ConstraintsEnabled = ConstraintsEnabled
            };
            _engine.Physics.Gravity = new System.Numerics.Vector2(Gravity.X, Gravity.Y);

            // Find all child PivotPointNodes
            _points.Clear();
            FindPointNodes(this);

            // Build the hierarchy
            BuildHierarchy();

            _engine.Initialize();
            _isInitialized = true;
        }

        private void FindPointNodes(Node node)
        {
            foreach (var child in node.GetChildren())
            {
                if (child is PivotPointNode pointNode)
                {
                    if (pointNode.CoreNode == this)
                    {
                        _points.Add(pointNode);
                    }
                }
                FindPointNodes(child);
            }
        }

        private void BuildHierarchy()
        {
            if (_engine == null) return;

            // First pass: create all points
            foreach (var pointNode in _points)
            {
                pointNode.InitializeData();
                _engine.AddPoint(pointNode.Data);
            }

            // Second pass: set up parent-child relationships
            foreach (var pointNode in _points)
            {
                if (pointNode.ParentPointNode != null)
                {
                    pointNode.Data.Parent = pointNode.ParentPointNode.Data;
                }
            }
        }

        /// <summary>
        /// Syncs the engine data from Godot Nodes.
        /// </summary>
        public void SyncFromNodes()
        {
            if (_engine == null) return;

            foreach (var pointNode in _points)
            {
                pointNode.SyncFromNode();
            }
        }

        /// <summary>
        /// Syncs Godot Nodes from the engine data.
        /// </summary>
        public void SyncToNodes()
        {
            if (_engine == null) return;

            foreach (var pointNode in _points)
            {
                pointNode.SyncToNode();
            }
        }

        /// <summary>
        /// Gets a point by its ID.
        /// </summary>
        public PivotPointData? GetPoint(string id)
        {
            return _engine?.Data.GetPoint(id);
        }

        /// <summary>
        /// Gets a point by its node.
        /// </summary>
        public PivotPointData? GetPoint(PivotPointNode node)
        {
            return node?.Data;
        }

        /// <summary>
        /// Resets the simulation.
        /// </summary>
        public void Reset()
        {
            _engine?.Reset();
            SyncToNodes();
        }

        /// <summary>
        /// Clears all data.
        /// </summary>
        public void Clear()
        {
            _engine?.Clear();
            _isInitialized = false;
        }

        /// <summary>
        /// Gets statistics about the current state.
        /// </summary>
        public PivotEngine.EngineStats GetStats()
        {
            return _engine?.GetStats() ?? default;
        }

        public override void _Draw()
        {
            if (!DrawGizmos || _engine == null) return;

            // Draw connections between parent and child points
            foreach (var pointNode in _points)
            {
                if (pointNode.Data != null && pointNode.Data.Parent != null)
                {
                    var parentPos = pointNode.Data.Parent.GetWorldPosition().ToGodotVector2();
                    var childPos = pointNode.Data.GetWorldPosition().ToGodotVector2();
                    DrawLine(parentPos, childPos, Colors.Blue, 2f);
                }
            }

            if (ShowDebugInfo)
            {
                // Draw point positions
                foreach (var pointNode in _points)
                {
                    if (pointNode.Data != null)
                    {
                        var pos = pointNode.Data.GetWorldPosition().ToGodotVector2();
                        DrawCircle(pos, 5f, Colors.Green);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Extension methods for converting between Vector2 types.
    /// </summary>
    public static class GodotVectorExtensions
    {
        public static Godot.Vector2 ToGodotVector2(this System.Numerics.Vector2 v)
        {
            return new Godot.Vector2(v.X, v.Y);
        }

        public static System.Numerics.Vector2 ToNumericsVector2(this Godot.Vector2 v)
        {
            return new System.Numerics.Vector2(v.X, v.Y);
        }

        public static Transform2D ToGodotTransform2D(this PivotCouch.Core.Data.Transform2D t)
        {
            return new Transform2D(
                new Godot.Vector2((float)Math.Cos(t.Rotation), (float)Math.Sin(t.Rotation)),
                new Godot.Vector2(-(float)Math.Sin(t.Rotation), (float)Math.Cos(t.Rotation)),
                t.Position.ToGodotVector2()
            );
        }
    }
}