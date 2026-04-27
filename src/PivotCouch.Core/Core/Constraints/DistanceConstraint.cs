using System;
using System.Numerics;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Constraints
{
    /// <summary>
    /// A constraint that maintains a fixed distance between two pivot points.
    /// Useful for simulating rigid connections like bones or rods.
    /// </summary>
    public class DistanceConstraint : ConstraintBase
    {
        private PivotPointData? _referencePoint;

        /// <summary>
        /// The reference point to maintain distance from.
        /// </summary>
        public PivotPointData? ReferencePoint
        {
            get => _referencePoint;
            set
            {
                if (_referencePoint != value)
                {
                    _referencePoint = value;
                }
            }
        }

        /// <summary>
        /// The target distance between the target and reference points.
        /// If set to 0 or negative, the distance will be calculated from initial positions.
        /// </summary>
        public float TargetDistance { get; set; }

        /// <summary>
        /// The tolerance for distance violations (how much deviation is allowed).
        /// </summary>
        public float Tolerance { get; set; } = 0.01f;

        /// <summary>
        /// The stiffness of the constraint (0-1). Higher values are more rigid.
        /// </summary>
        public float Stiffness { get; set; } = 1f;

        /// <summary>
        /// Creates a new distance constraint.
        /// </summary>
        /// <param name="id">Unique identifier for this constraint.</param>
        /// <param name="targetDistance">The target distance between points.</param>
        public DistanceConstraint(string id, float targetDistance = 0f) : base(id)
        {
            TargetDistance = targetDistance;
        }

        /// <summary>
        /// Creates a new distance constraint with a reference point.
        /// </summary>
        /// <param name="id">Unique identifier for this constraint.</param>
        /// <param name="referencePoint">The reference point to maintain distance from.</param>
        /// <param name="targetDistance">The target distance between points.</param>
        public DistanceConstraint(string id, PivotPointData referencePoint, float targetDistance = 0f) : base(id)
        {
            ReferencePoint = referencePoint;
            TargetDistance = targetDistance;
        }

        /// <summary>
        /// Applies the distance constraint to the target point.
        /// </summary>
        public override void Apply(PivotPointData point, float deltaTime)
        {
            if (!IsActive || point == null || ReferencePoint == null) return;

            // Get world positions
            Vector2 targetPos = point.GetWorldPosition();
            Vector2 refPos = ReferencePoint.GetWorldPosition();

            // Calculate current distance
            Vector2 delta = targetPos - refPos;
            float currentDistance = delta.Length();

            // Skip if distance is zero (points are at same position)
            if (currentDistance < 0.0001f) return;

            // Calculate target distance if not set
            float targetDist = TargetDistance;
            if (targetDist <= 0f)
            {
                // Use initial distance as target
                targetDist = currentDistance;
            }

            // Check if within tolerance
            float distanceError = currentDistance - targetDist;
            if (Math.Abs(distanceError) < Tolerance) return;

            // Calculate correction
            Vector2 direction = delta / currentDistance; // Normalized direction
            Vector2 correction = -direction * distanceError * Stiffness;

            // Apply correction to position
            point.LocalTransform = new Transform2D(
                point.LocalTransform.Position + correction,
                point.LocalTransform.Rotation,
                point.LocalTransform.Scale
            );

            // Apply velocity correction if dynamic
            if (point.IsDynamic)
            {
                // Project velocity onto the constraint direction and dampen
                float velocityAlongConstraint = Vector2.Dot(point.Velocity, direction);
                point.Velocity -= direction * velocityAlongConstraint * Stiffness * 0.5f;
            }
        }

        /// <summary>
        /// Calculates the distance error (how much the constraint is violated).
        /// </summary>
        public override Vector2 CalculateError(PivotPointData point)
        {
            if (point == null || ReferencePoint == null) return Vector2.Zero;

            Vector2 targetPos = point.GetWorldPosition();
            Vector2 refPos = ReferencePoint.GetWorldPosition();

            Vector2 delta = targetPos - refPos;
            float currentDistance = delta.Length();

            if (currentDistance < 0.0001f) return Vector2.Zero;

            float targetDist = TargetDistance;
            if (targetDist <= 0f)
            {
                targetDist = currentDistance;
            }

            float error = currentDistance - targetDist;
            Vector2 direction = delta / currentDistance;

            return direction * error;
        }

        /// <summary>
        /// Gets the current distance between the target and reference points.
        /// </summary>
        public float GetCurrentDistance(PivotPointData point)
        {
            if (point == null || ReferencePoint == null) return 0f;

            Vector2 targetPos = point.GetWorldPosition();
            Vector2 refPos = ReferencePoint.GetWorldPosition();

            return Vector2.Distance(targetPos, refPos);
        }

        /// <summary>
        /// Checks if the distance is within the tolerance.
        /// </summary>
        public bool IsWithinTolerance(PivotPointData point)
        {
            if (point == null || ReferencePoint == null) return true;

            Vector2 targetPos = point.GetWorldPosition();
            Vector2 refPos = ReferencePoint.GetWorldPosition();

            Vector2 delta = targetPos - refPos;
            float currentDistance = delta.Length();

            float targetDist = TargetDistance;
            if (targetDist <= 0f)
            {
                targetDist = currentDistance;
            }

            return Math.Abs(currentDistance - targetDist) <= Tolerance;
        }

        /// <summary>
        /// Sets the target distance based on current positions.
        /// </summary>
        public void SetTargetDistanceFromCurrent(PivotPointData point)
        {
            TargetDistance = GetCurrentDistance(point);
        }
    }
}