using System;
using System.Collections.Generic;
using System.Numerics;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Physics
{
    /// <summary>
    /// Physics simulator for the Pivot animation system.
    /// Uses semi-implicit Euler integration for stability.
    /// </summary>
    public class PhysicsSimulator
    {
        /// <summary>
        /// The gravity vector applied to all dynamic points.
        /// </summary>
        public Vector2 Gravity { get; set; } = new Vector2(0, -9.81f);

        /// <summary>
        /// The number of physics substeps per frame (for stability).
        /// </summary>
        public int Substeps { get; set; } = 1;

        /// <summary>
        /// Global damping applied to all velocities.
        /// </summary>
        public float GlobalDamping { get; set; } = 0.99f;

        /// <summary>
        /// Whether to apply gravity to dynamic points.
        /// </summary>
        public bool ApplyGravity { get; set; } = true;

        /// <summary>
        /// Creates a new physics simulator.
        /// </summary>
        public PhysicsSimulator()
        {
        }

        /// <summary>
        /// Creates a physics simulator with custom gravity.
        /// </summary>
        public PhysicsSimulator(Vector2 gravity) : this()
        {
            Gravity = gravity;
        }

        /// <summary>
        /// Simulates physics for all dynamic points in the hierarchy.
        /// </summary>
        public void Simulate(PivotCoreData data, float deltaTime)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            if (deltaTime <= 0) return;

            // Calculate substep size
            float substepDelta = deltaTime / Substeps;

            // Perform substeps for stability
            for (int step = 0; step < Substeps; step++)
            {
                SimulateStep(data, substepDelta);
            }
        }

        private void SimulateStep(PivotCoreData data, float deltaTime)
        {
            // Get all points
            var points = new List<PivotPointData>(data.GetAllPoints());

            // Apply physics to each dynamic point
            foreach (var point in points)
            {
                if (point.IsDynamic && !point.IsKinematic)
                {
                    ApplyForces(point, deltaTime);
                    IntegrateVelocity(point, deltaTime);
                    ApplyDamping(point);
                }
            }
        }

        /// <summary>
        /// Applies forces to a point (gravity, etc.).
        /// </summary>
        private void ApplyForces(PivotPointData point, float deltaTime)
        {
            // Apply gravity
            if (ApplyGravity)
            {
                point.Velocity += Gravity * deltaTime;
            }
        }

        /// <summary>
        /// Integrates velocity to update position using semi-implicit Euler.
        /// </summary>
        private void IntegrateVelocity(PivotPointData point, float deltaTime)
        {
            // Update position based on velocity
            Vector2 positionDelta = point.Velocity * deltaTime;
            point.LocalTransform = new Transform2D(
                point.LocalTransform.Position + positionDelta,
                point.LocalTransform.Rotation,
                point.LocalTransform.Scale
            );

            // Update rotation based on angular velocity
            float rotationDelta = point.AngularVelocity * deltaTime;
            point.LocalTransform = new Transform2D(
                point.LocalTransform.Position,
                point.LocalTransform.Rotation + rotationDelta,
                point.LocalTransform.Scale
            );
        }

        /// <summary>
        /// Applies damping to reduce velocities over time.
        /// </summary>
        private void ApplyDamping(PivotPointData point)
        {
            point.Velocity *= GlobalDamping;
            point.AngularVelocity *= GlobalDamping;
        }

        /// <summary>
        /// Applies an impulse to a specific point.
        /// </summary>
        public void ApplyImpulse(PivotPointData point, Vector2 impulse)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));

            // Impulse = change in momentum, so velocity change = impulse / mass
            point.Velocity += impulse / point.Mass;
        }

        /// <summary>
        /// Applies an angular impulse to a specific point.
        /// </summary>
        public void ApplyAngularImpulse(PivotPointData point, float impulse)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));

            point.AngularVelocity += impulse / point.Mass;
        }

        /// <summary>
        /// Applies a force to a specific point (accumulated over time).
        /// </summary>
        public void ApplyForce(PivotPointData point, Vector2 force, float deltaTime)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));

            // F = ma, so a = F/m, and v += a * dt
            point.Velocity += (force / point.Mass) * deltaTime;
        }

        /// <summary>
        /// Resets all velocities in the hierarchy.
        /// </summary>
        public void ResetVelocities(PivotCoreData data)
        {
            if (data == null) return;

            foreach (var point in data.GetAllPoints())
            {
                point.Velocity = Vector2.Zero;
                point.AngularVelocity = 0f;
            }
        }

        /// <summary>
        /// Gets the kinetic energy of a specific point.
        /// </summary>
        public float GetKineticEnergy(PivotPointData point)
        {
            if (point == null) return 0f;

            float linearKE = 0.5f * point.Mass * point.Velocity.LengthSquared();
            // Assuming moment of inertia is proportional to mass for simplicity
            float angularKE = 0.5f * point.Mass * point.AngularVelocity * point.AngularVelocity;

            return linearKE + angularKE;
        }

        /// <summary>
        /// Gets the total kinetic energy of all points in the hierarchy.
        /// </summary>
        public float GetTotalKineticEnergy(PivotCoreData data)
        {
            if (data == null) return 0f;

            float totalEnergy = 0f;
            foreach (var point in data.GetAllPoints())
            {
                totalEnergy += GetKineticEnergy(point);
            }
            return totalEnergy;
        }

        /// <summary>
        /// Sets all points in the hierarchy to dynamic.
        /// </summary>
        public void SetAllDynamic(PivotCoreData data, bool dynamic = true)
        {
            if (data == null) return;

            foreach (var point in data.GetAllPoints())
            {
                point.IsDynamic = dynamic;
            }
        }

        /// <summary>
        /// Sets points at a specific depth to dynamic.
        /// </summary>
        public void SetDepthDynamic(PivotCoreData data, int depth, bool dynamic = true)
        {
            if (data == null) return;

            foreach (var point in data.GetPointsAtDepth(depth))
            {
                point.IsDynamic = dynamic;
            }
        }
    }
}