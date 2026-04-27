using System;
using System.Collections.Generic;
using System.Numerics;

namespace PivotCouch.Core.Data
{
    /// <summary>
    /// Represents a single point/node in the Pivot animation hierarchy.
    /// Each point has its own local transform and maintains references to parent and children.
    /// </summary>
    public class PivotPointData
    {
        private Transform2D _localTransform;
        private Transform2D _worldTransform;
        private PivotPointData? _parent;
        private readonly List<PivotPointData> _children;
        private readonly List<IConstraint> _constraints;
        private bool _worldTransformDirty;

        /// <summary>
        /// Unique identifier for this point.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// Optional name for easier debugging.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The local transform relative to the parent.
        /// </summary>
        public Transform2D LocalTransform
        {
            get => _localTransform;
            set
            {
                if (_localTransform != value)
                {
                    _localTransform = value;
                    MarkWorldTransformDirty();
                }
            }
        }

        /// <summary>
        /// The world/global transform.
        /// </summary>
        public Transform2D WorldTransform
        {
            get
            {
                if (_worldTransformDirty)
                {
                    UpdateWorldTransform();
                }
                return _worldTransform;
            }
        }

        /// <summary>
        /// The parent point in the hierarchy.
        /// </summary>
        public PivotPointData? Parent
        {
            get => _parent;
            set
            {
                if (_parent != value)
                {
                    _parent?.RemoveChild(this);
                    _parent = value;
                    _parent?.AddChild(this);
                    MarkWorldTransformDirty();
                }
            }
        }

        /// <summary>
        /// Read-only collection of child points.
        /// </summary>
        public IReadOnlyList<PivotPointData> Children => _children.AsReadOnly();

        /// <summary>
        /// The constraints applied to this point.
        /// </summary>
        public IReadOnlyList<IConstraint> Constraints => _constraints.AsReadOnly();

        /// <summary>
        /// Mass of this point for physics simulation.
        /// </summary>
        public float Mass { get; set; } = 1f;

        /// <summary>
        /// Linear velocity for physics simulation.
        /// </summary>
        public Vector2 Velocity { get; set; } = Vector2.Zero;

        /// <summary>
        /// Angular velocity for physics simulation.
        /// </summary>
        public float AngularVelocity { get; set; } = 0f;

        /// <summary>
        /// Whether this point is affected by physics.
        /// </summary>
        public bool IsDynamic { get; set; } = false;

        /// <summary>
        /// Whether this point is kinematic (moved by animation, not physics).
        /// </summary>
        public bool IsKinematic { get; set; } = true;

        /// <summary>
        /// Creates a new PivotPointData with the specified ID.
        /// </summary>
        public PivotPointData(string id)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            _children = new List<PivotPointData>();
            _constraints = new List<IConstraint>();
            _localTransform = Transform2D.Identity;
            _worldTransform = Transform2D.Identity;
            _worldTransformDirty = true;
        }

        /// <summary>
        /// Creates a new PivotPointData with the specified ID and name.
        /// </summary>
        public PivotPointData(string id, string name) : this(id)
        {
            Name = name;
        }

        /// <summary>
        /// Updates the world transform based on parent and local transform.
        /// </summary>
        public void UpdateWorldTransform()
        {
            if (Parent == null)
            {
                _worldTransform = _localTransform;
            }
            else
            {
                // Ensure parent's world transform is up to date
                if (Parent._worldTransformDirty)
                {
                    Parent.UpdateWorldTransform();
                }
                _worldTransform = Parent._worldTransform * _localTransform;
            }
            _worldTransformDirty = false;
        }

        /// <summary>
        /// Gets the world position of this point.
        /// </summary>
        public Vector2 GetWorldPosition()
        {
            return WorldTransform.Position;
        }

        /// <summary>
        /// Gets the world rotation of this point in radians.
        /// </summary>
        public float GetWorldRotation()
        {
            return WorldTransform.Rotation;
        }

        /// <summary>
        /// Gets the world scale of this point.
        /// </summary>
        public Vector2 GetWorldScale()
        {
            return WorldTransform.Scale;
        }

        /// <summary>
        /// Transforms a point from local space to world space.
        /// </summary>
        public Vector2 TransformPointToWorld(Vector2 localPoint)
        {
            return WorldTransform.TransformPoint(localPoint);
        }

        /// <summary>
        /// Transforms a point from world space to local space.
        /// </summary>
        public Vector2 TransformPointToLocal(Vector2 worldPoint)
        {
            var inverse = WorldTransform.Inverse();
            return inverse.TransformPoint(worldPoint);
        }

        /// <summary>
        /// Adds a constraint to this point.
        /// </summary>
        public void AddConstraint(IConstraint constraint)
        {
            if (constraint == null) throw new ArgumentNullException(nameof(constraint));
            if (!_constraints.Contains(constraint))
            {
                _constraints.Add(constraint);
            }
        }

        /// <summary>
        /// Removes a constraint from this point.
        /// </summary>
        public void RemoveConstraint(IConstraint constraint)
        {
            _constraints.Remove(constraint);
        }

        /// <summary>
        /// Removes all constraints from this point.
        /// </summary>
        public void ClearConstraints()
        {
            _constraints.Clear();
        }

        /// <summary>
        /// Resets the point to its default state.
        /// </summary>
        public void Reset()
        {
            _localTransform = Transform2D.Identity;
            _worldTransform = Transform2D.Identity;
            _worldTransformDirty = true;
            Velocity = Vector2.Zero;
            AngularVelocity = 0f;
            IsDynamic = false;
            IsKinematic = true;
            Mass = 1f;
            ClearConstraints();
        }

        private void AddChild(PivotPointData child)
        {
            if (!_children.Contains(child))
            {
                _children.Add(child);
                child.MarkWorldTransformDirty();
            }
        }

        private void RemoveChild(PivotPointData child)
        {
            _children.Remove(child);
        }

        private void MarkWorldTransformDirty()
        {
            _worldTransformDirty = true;
            foreach (var child in _children)
            {
                child.MarkWorldTransformDirty();
            }
        }

        /// <summary>
        /// Returns a string representation of this point.
        /// </summary>
        public override string ToString()
        {
            return string.IsNullOrEmpty(Name) ? Id : $"{Name} ({Id})";
        }
    }

    /// <summary>
    /// Interface for constraints that can be applied to pivot points.
    /// </summary>
    public interface IConstraint
    {
        /// <summary>
        /// Unique identifier for this constraint.
        /// </summary>
        string Id { get; }

        /// <summary>
        /// The target point this constraint affects.
        /// </summary>
        PivotPointData? Target { get; set; }

        /// <summary>
        /// Whether this constraint is currently active.
        /// </summary>
        bool IsActive { get; set; }

        /// <summary>
        /// The priority of this constraint (higher = applied first).
        /// </summary>
        int Priority { get; set; }

        /// <summary>
        /// Applies the constraint to the target point.
        /// </summary>
        void Apply(PivotPointData point, float deltaTime);

        /// <summary>
        /// Calculates the constraint error (how much the constraint is violated).
        /// </summary>
        Vector2 CalculateError(PivotPointData point);
    }
}