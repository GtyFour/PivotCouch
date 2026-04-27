using System;
using System.Numerics;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Constraints
{
    /// <summary>
    /// A constraint that limits the rotation of a pivot point to a specified range.
    /// Useful for simulating joints like elbows or knees that have limited rotation.
    /// </summary>
    public class RotationLimitConstraint : ConstraintBase
    {
        /// <summary>
        /// The minimum rotation angle in radians.
        /// </summary>
        public float MinAngle { get; set; }

        /// <summary>
        /// The maximum rotation angle in radians.
        /// </summary>
        public float MaxAngle { get; set; }

        /// <summary>
        /// The stiffness of the constraint (0-1). Higher values are more rigid.
        /// </summary>
        public float Stiffness { get; set; } = 1f;

        /// <summary>
        /// Creates a new rotation limit constraint.
        /// </summary>
        /// <param name="id">Unique identifier for this constraint.</param>
        /// <param name="minAngle">Minimum rotation angle in radians.</param>
        /// <param name="maxAngle">Maximum rotation angle in radians.</param>
        public RotationLimitConstraint(string id, float minAngle, float maxAngle) : base(id)
        {
            MinAngle = minAngle;
            MaxAngle = maxAngle;
        }

        /// <summary>
        /// Creates a new rotation limit constraint with angles in degrees.
        /// </summary>
        /// <param name="id">Unique identifier for this constraint.</param>
        /// <param name="minAngleDegrees">Minimum rotation angle in degrees.</param>
        /// <param name="maxAngleDegrees">Maximum rotation angle in degrees.</param>
        public static RotationLimitConstraint FromDegrees(string id, float minAngleDegrees, float maxAngleDegrees)
        {
            return new RotationLimitConstraint(
                id,
                minAngleDegrees * (float)(Math.PI / 180.0),
                maxAngleDegrees * (float)(Math.PI / 180.0)
            );
        }

        /// <summary>
        /// Applies the rotation limit constraint to the target point.
        /// </summary>
        public override void Apply(PivotPointData point, float deltaTime)
        {
            if (!IsActive || point == null) return;

            // Get the current world rotation
            float currentRotation = point.GetWorldRotation();

            // Normalize to -PI to PI
            while (currentRotation > Math.PI) currentRotation -= 2 * (float)Math.PI;
            while (currentRotation < -Math.PI) currentRotation += 2 * (float)Math.PI;

            // Check if rotation is outside limits
            bool exceededMin = currentRotation < MinAngle;
            bool exceededMax = currentRotation > MaxAngle;

            if (exceededMin || exceededMax)
            {
                // Calculate the correction
                float targetRotation = exceededMin ? MinAngle : MaxAngle;
                float correction = targetRotation - currentRotation;

                // Apply stiffness
                correction *= Stiffness;

                // Apply the correction to the local rotation
                float newLocalRotation = point.LocalTransform.Rotation + correction;
                point.LocalTransform = new Transform2D(
                    point.LocalTransform.Position,
                    newLocalRotation,
                    point.LocalTransform.Scale
                );

                // Dampen angular velocity if dynamic
                if (point.IsDynamic)
                {
                    point.AngularVelocity *= (1f - Stiffness * 0.5f);
                }
            }
        }

        /// <summary>
        /// Calculates the rotation error (how much the constraint is violated).
        /// </summary>
        public override Vector2 CalculateError(PivotPointData point)
        {
            if (point == null) return Vector2.Zero;

            float currentRotation = point.GetWorldRotation();

            // Normalize to -PI to PI
            while (currentRotation > Math.PI) currentRotation -= 2 * (float)Math.PI;
            while (currentRotation < -Math.PI) currentRotation += 2 * (float)Math.PI;

            float error = 0f;
            if (currentRotation < MinAngle)
            {
                error = MinAngle - currentRotation;
            }
            else if (currentRotation > MaxAngle)
            {
                error = MaxAngle - currentRotation;
            }

            // Return as a 2D vector for consistency (rotation error in X component)
            return new Vector2(error, 0f);
        }

        /// <summary>
        /// Checks if the point is currently within the rotation limits.
        /// </summary>
        public bool IsWithinLimits(PivotPointData point)
        {
            if (point == null) return true;

            float currentRotation = point.GetWorldRotation();

            // Normalize to -PI to PI
            while (currentRotation > Math.PI) currentRotation -= 2 * (float)Math.PI;
            while (currentRotation < -Math.PI) currentRotation += 2 * (float)Math.PI;

            return currentRotation >= MinAngle && currentRotation <= MaxAngle;
        }

        /// <summary>
        /// Gets the current rotation as a percentage between min and max (0-1).
        /// </summary>
        public float GetRotationPercentage(PivotPointData point)
        {
            if (point == null) return 0.5f;

            float currentRotation = point.GetWorldRotation();

            // Normalize to -PI to PI
            while (currentRotation > Math.PI) currentRotation -= 2 * (float)Math.PI;
            while (currentRotation < -Math.PI) currentRotation += 2 * (float)Math.PI;

            float range = MaxAngle - MinAngle;
            if (range == 0) return 0.5f;

            return (currentRotation - MinAngle) / range;
        }
    }
}