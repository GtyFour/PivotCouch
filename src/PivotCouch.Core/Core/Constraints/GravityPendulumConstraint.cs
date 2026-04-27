using System;
using System.Numerics;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Constraints
{
    /// <summary>
    /// A constraint that simulates a pendulum under gravity.
    /// The target point will swing like a pendulum hanging from the pivot point.
    /// </summary>
    public class GravityPendulumConstraint : ConstraintBase
    {
        private Vector2 _pivotPoint;

        /// <summary>
        /// The pivot point (hanging point) of the pendulum in world space.
        /// </summary>
        public Vector2 PivotPoint
        {
            get => _pivotPoint;
            set => _pivotPoint = value;
        }

        /// <summary>
        /// The length of the pendulum (distance from pivot to target).
        /// If set to 0 or negative, it will be calculated from initial positions.
        /// </summary>
        public float Length { get; set; }

        /// <summary>
        /// The gravity vector (default is downward gravity).
        /// </summary>
        public Vector2 Gravity { get; set; } = new Vector2(0, -9.81f);

        /// <summary>
        /// Damping coefficient (0 = no damping, 1 = critical damping).
        /// </summary>
        public float Damping { get; set; } = 0.1f;

        /// <summary>
        /// Maximum angular velocity (radians per second).
        /// </summary>
        public float MaxAngularVelocity { get; set; } = 10f;

        /// <summary>
        /// Creates a new gravity pendulum constraint.
        /// </summary>
        /// <param name="id">Unique identifier for this constraint.</param>
        /// <param name="pivotPoint">The pivot point in world space.</param>
        /// <param name="length">The length of the pendulum.</param>
        public GravityPendulumConstraint(string id, Vector2 pivotPoint, float length = 0f) : base(id)
        {
            PivotPoint = pivotPoint;
            Length = length;
        }

        /// <summary>
        /// Creates a new gravity pendulum constraint with gravity.
        /// </summary>
        /// <param name="id">Unique identifier for this constraint.</param>
        /// <param name="pivotPoint">The pivot point in world space.</param>
        /// <param name="length">The length of the pendulum.</param>
        /// <param name="gravity">The gravity vector.</param>
        public GravityPendulumConstraint(string id, Vector2 pivotPoint, float length, Vector2 gravity) : base(id)
        {
            PivotPoint = pivotPoint;
            Length = length;
            Gravity = gravity;
        }

        /// <summary>
        /// Applies the pendulum constraint to the target point.
        /// Uses Euler integration for the physics simulation.
        /// </summary>
        public override void Apply(PivotPointData point, float deltaTime)
        {
            if (!IsActive || point == null) return;

            // Get current position
            Vector2 currentPos = point.GetWorldPosition();

            // Calculate pendulum length if not set
            float pendulumLength = Length;
            if (pendulumLength <= 0f)
            {
                pendulumLength = Vector2.Distance(currentPos, PivotPoint);
            }

            // Calculate vector from pivot to current position
            Vector2 pendulumVector = currentPos - PivotPoint;
            float currentLength = pendulumVector.Length();

            // Skip if at pivot point
            if (currentLength < 0.0001f) return;

            // Normalize to get direction
            Vector2 pendulumDirection = pendulumVector / currentLength;

            // Calculate angle from vertical (direction opposite to gravity)
            Vector2 gravityDirection = Vector2.Normalize(Gravity);
            float cosAngle = Vector2.Dot(pendulumDirection, -gravityDirection);
            cosAngle = MathHelper.Clamp(cosAngle, -1f, 1f);
            float angle = (float)Math.Acos(cosAngle);

            // Determine sign of angle based on cross product
            float cross = pendulumDirection.X * (-gravityDirection.Y) - pendulumDirection.Y * (-gravityDirection.X);
            if (cross < 0) angle = -angle;

            // Calculate angular acceleration: alpha = -(g/L) * sin(angle) - damping * angularVelocity
            float angularAcceleration = -(Gravity.Length() / pendulumLength) * (float)Math.Sin(angle);

            // Apply damping
            float angularVelocity = point.AngularVelocity;
            angularAcceleration -= Damping * angularVelocity;

            // Euler integration
            angularVelocity += angularAcceleration * deltaTime;

            // Clamp angular velocity
            angularVelocity = MathHelper.Clamp(angularVelocity, -MaxAngularVelocity, MaxAngularVelocity);

            angle += angularVelocity * deltaTime;

            // Store angular velocity
            point.AngularVelocity = angularVelocity;

            // Calculate new position
            // The pendulum swings in the plane defined by the gravity direction and current position
            Vector2 swingAxis = Vector2.Normalize(new Vector2(-gravityDirection.Y, gravityDirection.X));

            // Calculate new position using angle
            float sinAngle = (float)Math.Sin(angle);
            float cosAngleNew = (float)Math.Cos(angle);

            // Position relative to pivot
            Vector2 newPos = PivotPoint + (-gravityDirection * cosAngleNew + swingAxis * sinAngle) * pendulumLength;

            // Apply position correction
            Vector2 correction = newPos - currentPos;
            point.LocalTransform = new Transform2D(
                point.LocalTransform.Position + correction,
                point.LocalTransform.Rotation,
                point.LocalTransform.Scale
            );
        }

        /// <summary>
        /// Calculates the pendulum constraint error.
        /// </summary>
        public override Vector2 CalculateError(PivotPointData point)
        {
            if (point == null) return Vector2.Zero;

            Vector2 currentPos = point.GetWorldPosition();

            // Calculate pendulum length if not set
            float pendulumLength = Length;
            if (pendulumLength <= 0f)
            {
                pendulumLength = Vector2.Distance(currentPos, PivotPoint);
            }

            // Calculate vector from pivot to current position
            Vector2 pendulumVector = currentPos - PivotPoint;
            float currentLength = pendulumVector.Length();

            if (currentLength < 0.0001f) return Vector2.Zero;

            // The error is the deviation from the ideal pendulum length
            float lengthError = currentLength - pendulumLength;
            Vector2 direction = pendulumVector / currentLength;

            return direction * lengthError;
        }

        /// <summary>
        /// Gets the current angle of the pendulum from vertical.
        /// </summary>
        public float GetCurrentAngle(PivotPointData point)
        {
            if (point == null) return 0f;

            Vector2 currentPos = point.GetWorldPosition();
            Vector2 pendulumVector = currentPos - PivotPoint;
            float currentLength = pendulumVector.Length();

            if (currentLength < 0.0001f) return 0f;

            Vector2 pendulumDirection = pendulumVector / currentLength;
            Vector2 gravityDirection = Vector2.Normalize(Gravity);

            float cosAngle = Vector2.Dot(pendulumDirection, -gravityDirection);
            cosAngle = MathHelper.Clamp(cosAngle, -1f, 1f);
            float angle = (float)Math.Acos(cosAngle);

            // Determine sign
            float cross = pendulumDirection.X * (-gravityDirection.Y) - pendulumDirection.Y * (-gravityDirection.X);
            if (cross < 0) angle = -angle;

            return angle;
        }

        /// <summary>
        /// Gets the current angular velocity.
        /// </summary>
        public float GetAngularVelocity(PivotPointData point)
        {
            return point?.AngularVelocity ?? 0f;
        }

        /// <summary>
        /// Sets the pivot point to the current position of another point.
        /// </summary>
        public void SetPivotFromPoint(PivotPointData point)
        {
            if (point != null)
            {
                PivotPoint = point.GetWorldPosition();
            }
        }

        /// <summary>
        /// Updates the pivot point to follow another point.
        /// </summary>
        public void UpdatePivotFromPoint(PivotPointData point)
        {
            if (point != null)
            {
                _pivotPoint = point.GetWorldPosition();
            }
        }

        /// <summary>
        /// Resets the pendulum to its resting position (hanging straight down).
        /// </summary>
        public void ResetToRestPosition(PivotPointData point)
        {
            if (point == null) return;

            // Calculate pendulum length if not set
            float pendulumLength = Length;
            if (pendulumLength <= 0f)
            {
                Vector2 currentPos = point.GetWorldPosition();
                pendulumLength = Vector2.Distance(currentPos, PivotPoint);
            }

            // Calculate resting position (straight down from pivot)
            Vector2 gravityDirection = Vector2.Normalize(Gravity);
            Vector2 restPos = PivotPoint - gravityDirection * pendulumLength;

            // Apply position
            Vector2 correction = restPos - point.GetWorldPosition();
            point.LocalTransform = new Transform2D(
                point.LocalTransform.Position + correction,
                point.LocalTransform.Rotation,
                point.LocalTransform.Scale
            );

            // Reset angular velocity
            point.AngularVelocity = 0f;
        }
    }
}