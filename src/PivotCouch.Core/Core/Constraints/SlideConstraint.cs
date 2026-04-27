using System;
using System.Numerics;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Constraints
{
    /// <summary>
    /// A constraint that restricts a pivot point to move along a specific direction (slide axis).
    /// Useful for simulating sliders, tracks, or constrained movement paths.
    /// </summary>
    public class SlideConstraint : ConstraintBase
    {
        private Vector2 _slideDirection;
        private Vector2 _slideOrigin;

        /// <summary>
        /// The direction of the slide axis (will be normalized).
        /// </summary>
        public Vector2 SlideDirection
        {
            get => _slideDirection;
            set
            {
                _slideDirection = value;
                if (_slideDirection.LengthSquared() > 0)
                {
                    _slideDirection = Vector2.Normalize(_slideDirection);
                }
            }
        }

        /// <summary>
        /// The origin point of the slide axis in world space.
        /// </summary>
        public Vector2 SlideOrigin
        {
            get => _slideOrigin;
            set => _slideOrigin = value;
        }

        /// <summary>
        /// The minimum distance along the slide axis (0 = at origin).
        /// </summary>
        public float MinDistance { get; set; } = float.NegativeInfinity;

        /// <summary>
        /// The maximum distance along the slide axis.
        /// </summary>
        public float MaxDistance { get; set; } = float.PositiveInfinity;

        /// <summary>
        /// Friction coefficient (0 = no friction, 1 = full friction).
        /// </summary>
        public float Friction { get; set; } = 0f;

        /// <summary>
        /// The stiffness of the constraint (0-1). Higher values are more rigid.
        /// </summary>
        public float Stiffness { get; set; } = 1f;

        /// <summary>
        /// Creates a new slide constraint.
        /// </summary>
        /// <param name="id">Unique identifier for this constraint.</param>
        /// <param name="slideDirection">The direction of the slide axis.</param>
        /// <param name="slideOrigin">The origin point of the slide axis.</param>
        public SlideConstraint(string id, Vector2 slideDirection, Vector2 slideOrigin) : base(id)
        {
            SlideDirection = slideDirection;
            SlideOrigin = slideOrigin;
        }

        /// <summary>
        /// Creates a new slide constraint with limits.
        /// </summary>
        /// <param name="id">Unique identifier for this constraint.</param>
        /// <param name="slideDirection">The direction of the slide axis.</param>
        /// <param name="slideOrigin">The origin point of the slide axis.</param>
        /// <param name="minDistance">Minimum distance along the slide axis.</param>
        /// <param name="maxDistance">Maximum distance along the slide axis.</param>
        public SlideConstraint(string id, Vector2 slideDirection, Vector2 slideOrigin, float minDistance, float maxDistance)
            : base(id)
        {
            SlideDirection = slideDirection;
            SlideOrigin = slideOrigin;
            MinDistance = minDistance;
            MaxDistance = maxDistance;
        }

        /// <summary>
        /// Applies the slide constraint to the target point.
        /// </summary>
        public override void Apply(PivotPointData point, float deltaTime)
        {
            if (!IsActive || point == null) return;

            // Get world position
            Vector2 worldPos = point.GetWorldPosition();

            // Project position onto slide axis
            Vector2 offsetFromOrigin = worldPos - SlideOrigin;
            float distanceAlongSlide = Vector2.Dot(offsetFromOrigin, SlideDirection);

            // Clamp distance to limits
            distanceAlongSlide = MathHelper.Clamp(distanceAlongSlide, MinDistance, MaxDistance);

            // Calculate the projected position on the slide axis
            Vector2 projectedPos = SlideOrigin + SlideDirection * distanceAlongSlide;

            // Calculate error (perpendicular distance from slide axis)
            Vector2 slideError = worldPos - projectedPos;

            // Apply friction to velocity if dynamic
            if (point.IsDynamic && Friction > 0)
            {
                // Remove velocity component perpendicular to slide
                Vector2 perpDirection = new Vector2(-SlideDirection.Y, SlideDirection.X);
                float perpVelocity = Vector2.Dot(point.Velocity, perpDirection);
                point.Velocity -= perpDirection * perpVelocity * Friction;

                // Also dampen velocity along slide based on friction
                float slideVelocity = Vector2.Dot(point.Velocity, SlideDirection);
                point.Velocity -= SlideDirection * slideVelocity * Friction * 0.1f;
            }

            // Apply position correction
            Vector2 correction = -slideError * Stiffness;
            point.LocalTransform = new Transform2D(
                point.LocalTransform.Position + correction,
                point.LocalTransform.Rotation,
                point.LocalTransform.Scale
            );
        }

        /// <summary>
        /// Calculates the slide constraint error (perpendicular distance from slide axis).
        /// </summary>
        public override Vector2 CalculateError(PivotPointData point)
        {
            if (point == null) return Vector2.Zero;

            Vector2 worldPos = point.GetWorldPosition();

            // Project position onto slide axis
            Vector2 offsetFromOrigin = worldPos - SlideOrigin;
            float distanceAlongSlide = Vector2.Dot(offsetFromOrigin, SlideDirection);

            // Calculate the projected position on the slide axis
            Vector2 projectedPos = SlideOrigin + SlideDirection * distanceAlongSlide;

            // Return error (perpendicular distance from slide axis)
            return worldPos - projectedPos;
        }

        /// <summary>
        /// Projects a world position onto the slide axis.
        /// </summary>
        public Vector2 ProjectToSlideLine(Vector2 worldPosition)
        {
            Vector2 offsetFromOrigin = worldPosition - SlideOrigin;
            float distanceAlongSlide = Vector2.Dot(offsetFromOrigin, SlideDirection);

            // Clamp to limits
            distanceAlongSlide = MathHelper.Clamp(distanceAlongSlide, MinDistance, MaxDistance);

            return SlideOrigin + SlideDirection * distanceAlongSlide;
        }

        /// <summary>
        /// Gets the current distance along the slide axis.
        /// </summary>
        public float GetDistanceAlongSlide(PivotPointData point)
        {
            if (point == null) return 0f;

            Vector2 worldPos = point.GetWorldPosition();
            Vector2 offsetFromOrigin = worldPos - SlideOrigin;
            return Vector2.Dot(offsetFromOrigin, SlideDirection);
        }

        /// <summary>
        /// Checks if the point is within the slide limits.
        /// </summary>
        public bool IsWithinLimits(PivotPointData point)
        {
            if (point == null) return true;

            float distance = GetDistanceAlongSlide(point);
            return distance >= MinDistance && distance <= MaxDistance;
        }

        /// <summary>
        /// Gets the distance as a percentage between min and max (0-1).
        /// Returns 0.5f if no limits are set.
        /// </summary>
        public float GetSlidePercentage(PivotPointData point)
        {
            if (point == null) return 0.5f;

            float distance = GetDistanceAlongSlide(point);

            if (float.IsInfinity(MinDistance) || float.IsInfinity(MaxDistance))
            {
                return 0.5f; // No limits defined
            }

            float range = MaxDistance - MinDistance;
            if (range == 0) return 0.5f;

            return (distance - MinDistance) / range;
        }

        /// <summary>
        /// Sets the slide origin to the current position of the target point.
        /// </summary>
        public void SetOriginFromPoint(PivotPointData point)
        {
            if (point != null)
            {
                SlideOrigin = point.GetWorldPosition();
            }
        }

        /// <summary>
        /// Updates the slide origin to follow another point.
        /// </summary>
        public void UpdateOriginFromPoint(PivotPointData point)
        {
            if (point != null)
            {
                _slideOrigin = point.GetWorldPosition();
            }
        }
    }
}