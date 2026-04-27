using System;
using System.Numerics;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Constraints
{
    /// <summary>
    /// Base class for all constraints in the Pivot animation system.
    /// Provides common functionality and default implementations.
    /// </summary>
    public abstract class ConstraintBase : IConstraint
    {
        private PivotPointData? _target;

        /// <summary>
        /// Unique identifier for this constraint.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// The target point this constraint affects.
        /// </summary>
        public PivotPointData? Target
        {
            get => _target;
            set
            {
                if (_target != value)
                {
                    _target?.RemoveConstraint(this);
                    _target = value;
                    _target?.AddConstraint(this);
                }
            }
        }

        /// <summary>
        /// Whether this constraint is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The priority of this constraint (higher = applied first).
        /// </summary>
        public int Priority { get; set; } = 0;

        /// <summary>
        /// The strength of this constraint (0-1).
        /// </summary>
        public float Strength { get; set; } = 1f;

        /// <summary>
        /// Creates a new constraint with the specified ID.
        /// </summary>
        protected ConstraintBase(string id)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
        }

        /// <summary>
        /// Applies the constraint to the target point.
        /// Must be implemented by derived classes.
        /// </summary>
        public abstract void Apply(PivotPointData point, float deltaTime);

        /// <summary>
        /// Calculates the constraint error (how much the constraint is violated).
        /// Must be implemented by derived classes.
        /// </summary>
        public abstract Vector2 CalculateError(PivotPointData point);

        /// <summary>
        /// Applies the constraint with strength consideration.
        /// </summary>
        protected virtual void ApplyWithStrength(PivotPointData point, float deltaTime, Vector2 correction)
        {
            if (Strength < 1f)
            {
                correction *= Strength;
            }

            // Apply the correction to the point's position
            point.LocalTransform = new Data.Transform2D(
                point.LocalTransform.Position + correction,
                point.LocalTransform.Rotation,
                point.LocalTransform.Scale
            );
        }

        /// <summary>
        /// Clamps the rotation of a point within the specified range.
        /// </summary>
        protected float ClampRotation(float rotation, float minAngle, float maxAngle)
        {
            // Normalize to -PI to PI
            while (rotation > Math.PI) rotation -= 2 * (float)Math.PI;
            while (rotation < -Math.PI) rotation += 2 * (float)Math.PI;

            // Convert limits to radians if they're in degrees (check magnitude)
            float minRad = minAngle;
            float maxRad = maxAngle;
            if (Math.Abs(minAngle) > 360)
            {
                minRad = minAngle * (float)(Math.PI / 180.0);
                maxRad = maxAngle * (float)(Math.PI / 180.0);
            }

            return Data.MathHelper.Clamp(rotation, minRad, maxRad);
        }

        /// <summary>
        /// Returns a string representation of this constraint.
        /// </summary>
        public override string ToString()
        {
            return $"{GetType().Name} '{Id}' - Target: {Target?.ToString() ?? "null"}, Active: {IsActive}";
        }
    }
}