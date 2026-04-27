using Godot;
using System;
using PivotCouch.Core.Data;

namespace PivotCouch.Godot
{
    /// <summary>
    /// Godot Node2D that represents a single point in the Pivot animation hierarchy.
    /// This node should be a child of a PivotCoreNode.
    /// </summary>
    public partial class PivotPointNode : Node2D
    {
        [Export] public string PointId { get; set; } = "";
        [Export] public string PointName { get; set; } = "";
        [Export] public PivotPointNode? ParentPointNode { get; set; }
        [Export] public PivotCoreNode? CoreNode { get; set; }

        [ExportGroup("Physics")]
        [Export] public bool IsDynamic { get; set; } = false;
        [Export] public bool IsKinematic { get; set; } = true;
        [Export] public float Mass { get; set; } = 1f;

        private PivotPointData? _data;
        private Transform2D _initialLocalTransform;
        private bool _dataInitialized;

        /// <summary>
        /// The underlying PivotPointData.
        /// </summary>
        public PivotPointData Data
        {
            get
            {
                if (_data == null)
                {
                    InitializeData();
                }
                return _data!;
            }
        }

        public override void _Ready()
        {
            // Auto-find core node if not set
            if (CoreNode == null)
            {
                CoreNode = GetParent<PivotCoreNode>();
            }

            // Auto-find parent point node if not set
            if (ParentPointNode == null)
            {
                var parent = GetParent();
                if (parent is PivotPointNode parentNode)
                {
                    ParentPointNode = parentNode;
                }
            }
        }

        /// <summary>
        /// Initializes the point data. Called automatically by the core node.
        /// </summary>
        public void InitializeData()
        {
            if (_dataInitialized) return;

            // Store initial transform
            _initialLocalTransform = GlobalTransform;

            // Create the data
            var id = string.IsNullOrEmpty(PointId) ? GenerateId() : PointId;
            var name = string.IsNullOrEmpty(PointName) ? Name : PointName;

            _data = new PivotPointData(id, name)
            {
                LocalTransform = new Transform2D(
                    Position,
                    Rotation,
                    Scale
                ),
                IsDynamic = IsDynamic,
                IsKinematic = IsKinematic,
                Mass = Mass
            };

            _dataInitialized = true;
        }

        /// <summary>
        /// Syncs the data from the Godot Node.
        /// </summary>
        public void SyncFromNode()
        {
            if (_data == null) return;

            _data.LocalTransform = new Transform2D(
                Position,
                Rotation,
                Scale
            );
        }

        /// <summary>
        /// Syncs the Godot Node from the data.
        /// </summary>
        public void SyncToNode()
        {
            if (_data == null) return;

            // Update position and rotation from data
            Position = _data.LocalTransform.Position;
            Rotation = _data.LocalTransform.Rotation;
            Scale = _data.LocalTransform.Scale;
        }

        /// <summary>
        /// Gets the world position of this point.
        /// </summary>
        public Vector2 GetWorldPosition()
        {
            return _data?.GetWorldPosition().ToGodotVector2() ?? GlobalPosition;
        }

        /// <summary>
        /// Gets the world rotation of this point in radians.
        /// </summary>
        public float GetWorldRotation()
        {
            return _data?.GetWorldRotation() ?? GlobalRotation;
        }

        /// <summary>
        /// Resets the point to its initial state.
        /// </summary>
        public void ResetToPoint()
        {
            if (_data != null)
            {
                _data.Reset();
                _data.LocalTransform = _initialLocalTransform;
            }

            GlobalPosition = _initialLocalTransform.Origin;
            GlobalRotation = _initialLocalTransform.GetRotation();
            Scale = _initialLocalTransform.Scale;
        }

        /// <summary>
        /// Applies an impulse to this point.
        /// </summary>
        public void ApplyImpulse(Vector2 impulse)
        {
            if (_data != null && _data.IsDynamic)
            {
                _data.Velocity += impulse.ToNumericsVector2() / _data.Mass;
            }
        }

        /// <summary>
        /// Sets this point's position directly.
        /// </summary>
        public void SetPosition(Vector2 position)
        {
            if (_data != null)
            {
                _data.LocalTransform = new Transform2D(
                    position.ToNumericsVector2(),
                    _data.LocalTransform.Rotation,
                    _data.LocalTransform.Scale
                );
            }
        }

        /// <summary>
        /// Sets this point's rotation directly.
        /// </summary>
        public void SetRotation(float radians)
        {
            if (_data != null)
            {
                _data.LocalTransform = new Transform2D(
                    _data.LocalTransform.Position,
                    radians,
                    _data.LocalTransform.Scale
                );
            }
        }

        private string GenerateId()
        {
            return $"point_{Name}_{GetHashCode()}";
        }

        public override void _Draw()
        {
            // Draw point indicator
            DrawCircle(Vector2.Zero, 5f, Colors.Yellow);

            // Draw connection to parent
            if (ParentPointNode != null)
            {
                var parentPos = ParentPointNode.GlobalPosition - GlobalPosition;
                DrawLine(Vector2.Zero, parentPos, Colors.Cyan, 2f);
            }
        }
    }
}