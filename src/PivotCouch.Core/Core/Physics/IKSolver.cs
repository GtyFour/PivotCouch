using System;
using System.Collections.Generic;
using System.Numerics;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Physics
{
    /// <summary>
    /// Inverse Kinematics solver for the Pivot animation system.
    /// Implements CCD (Cyclic Coordinate Descent) and FABRIK algorithms.
    /// </summary>
    public class IKSolver
    {
        /// <summary>
        /// Maximum number of iterations for the IK solver.
        /// </summary>
        public int MaxIterations { get; set; } = 100;

        /// <summary>
        /// The tolerance for reaching the target (when to stop iterating).
        /// </summary>
        public float Tolerance { get; set; } = 0.01f;

        /// <summary>
        /// The damping factor for CCD (0-1). Lower values are more stable but slower.
        /// </summary>
        public float Damping { get; set; } = 0.5f;

        /// <summary>
        /// Creates a new IK solver.
        /// </summary>
        public IKSolver()
        {
        }

        /// <summary>
        /// Creates an IK solver with custom settings.
        /// </summary>
        public IKSolver(int maxIterations, float tolerance = 0.01f) : this()
        {
            MaxIterations = maxIterations;
            Tolerance = tolerance;
        }

        /// <summary>
        /// Solves IK using CCD (Cyclic Coordinate Descent) algorithm.
        /// </summary>
        /// <param name="endEffector">The end effector point.</param>
        /// <param name="target">The target position.</param>
        /// <param name="deltaTime">Delta time for the simulation.</param>
        /// <returns>True if the target was reached within tolerance.</returns>
        public bool SolveCCD(PivotPointData endEffector, Vector2 target, float deltaTime)
        {
            if (endEffector == null) return false;

            // Build the chain from end effector to root
            var chain = BuildChain(endEffector);
            if (chain.Count == 0) return false;

            bool reached = false;

            for (int iteration = 0; iteration < MaxIterations; iteration++)
            {
                // Process each joint from end to root
                for (int i = chain.Count - 1; i >= 0; i--)
                {
                    var joint = chain[i];

                    // Get current end effector position
                    Vector2 endPos = endEffector.GetWorldPosition();

                    // Get joint position
                    Vector2 jointPos = joint.GetWorldPosition();

                    // Vector from joint to end effector
                    Vector2 toEnd = endPos - jointPos;
                    if (toEnd.LengthSquared() < 0.0001f) continue;

                    // Vector from joint to target
                    Vector2 toTarget = target - jointPos;
                    if (toTarget.LengthSquared() < 0.0001f) continue;

                    // Calculate rotation needed
                    float currentAngle = (float)Math.Atan2(toEnd.Y, toEnd.X);
                    float targetAngle = (float)Math.Atan2(toTarget.Y, toTarget.X);
                    float angleDiff = MathHelper.DeltaAngle(currentAngle, targetAngle);

                    // Apply damping
                    angleDiff *= Damping;

                    // Apply rotation to joint
                    float newRotation = joint.LocalTransform.Rotation + angleDiff;
                    joint.LocalTransform = new Transform2D(
                        joint.LocalTransform.Position,
                        newRotation,
                        joint.LocalTransform.Scale
                    );
                }

                // Check if target is reached
                Vector2 currentEndPos = endEffector.GetWorldPosition();
                float distanceToTarget = Vector2.Distance(currentEndPos, target);

                if (distanceToTarget <= Tolerance)
                {
                    reached = true;
                    break;
                }
            }

            return reached;
        }

        /// <summary>
        /// Solves IK using FABRIK (Forward And Backward Reaching Inverse Kinematics) algorithm.
        /// </summary>
        /// <param name="endEffector">The end effector point.</param>
        /// <param name="target">The target position.</param>
        /// <param name="deltaTime">Delta time for the simulation.</param>
        /// <returns>True if the target was reached within tolerance.</returns>
        public bool SolveFABRIK(PivotPointData endEffector, Vector2 target, float deltaTime)
        {
            if (endEffector == null) return false;

            // Build the chain from end effector to root
            var chain = BuildChain(endEffector);
            if (chain.Count == 0) return false;

            // Store original positions
            var originalPositions = new List<Vector2>();
            var originalRotations = new List<float>();
            foreach (var joint in chain)
            {
                originalPositions.Add(joint.GetWorldPosition());
                originalRotations.Add(joint.LocalTransform.Rotation);
            }

            // Store initial bone lengths
            var boneLengths = new List<float>();
            for (int i = 0; i < chain.Count - 1; i++)
            {
                Vector2 pos1 = originalPositions[i];
                Vector2 pos2 = originalPositions[i + 1];
                boneLengths.Add(Vector2.Distance(pos1, pos2));
            }

            Vector2 rootPos = originalPositions[originalPositions.Count - 1];
            bool reached = false;

            for (int iteration = 0; iteration < MaxIterations; iteration++)
            {
                // Backward reaching: place end effector at target
                var positions = new List<Vector2>(originalPositions);
                positions[0] = target;

                // Reach backwards
                for (int i = 0; i < chain.Count - 1; i++)
                {
                    Vector2 direction = positions[i] - positions[i + 1];
                    float length = direction.Length();
                    if (length > 0)
                    {
                        direction /= length;
                        positions[i + 1] = positions[i] - direction * boneLengths[i];
                    }
                }

                // Forward reaching: place root at original position
                positions[positions.Count - 1] = rootPos;

                // Reach forwards
                for (int i = positions.Count - 2; i >= 0; i--)
                {
                    Vector2 direction = positions[i + 1] - positions[i];
                    float length = direction.Length();
                    if (length > 0)
                    {
                        direction /= length;
                        positions[i] = positions[i + 1] - direction * boneLengths[i];
                    }
                }

                // Check convergence
                float distanceToTarget = Vector2.Distance(positions[0], target);
                if (distanceToTarget <= Tolerance)
                {
                    reached = true;
                    originalPositions = positions;
                    break;
                }

                originalPositions = positions;
            }

            // Apply the calculated positions
            for (int i = 0; i < chain.Count; i++)
            {
                Vector2 correction = originalPositions[i] - chain[i].GetWorldPosition();
                chain[i].LocalTransform = new Transform2D(
                    chain[i].LocalTransform.Position + correction,
                    chain[i].LocalTransform.Rotation,
                    chain[i].LocalTransform.Scale
                );
            }

            return reached;
        }

        /// <summary>
        /// Solves IK for a chain of points to reach a target.
        /// </summary>
        /// <param name="chain">The chain of points from root to end effector.</param>
        /// <param name="target">The target position.</param>
        /// <param name="deltaTime">Delta time for the simulation.</param>
        /// <returns>True if the target was reached within tolerance.</returns>
        public bool SolveChain(List<PivotPointData> chain, Vector2 target, float deltaTime)
        {
            if (chain == null || chain.Count == 0) return false;

            var endEffector = chain[chain.Count - 1];
            return SolveCCD(endEffector, target, deltaTime);
        }

        /// <summary>
        /// Builds a chain of points from end effector to root.
        /// </summary>
        private List<PivotPointData> BuildChain(PivotPointData endEffector)
        {
            var chain = new List<PivotPointData>();
            var current = endEffector;

            while (current != null)
            {
                chain.Add(current);
                current = current.Parent;
            }

            // Reverse to get root-to-end order
            chain.Reverse();
            return chain;
        }

        /// <summary>
        /// Gets the reachable distance for a chain (sum of bone lengths).
        /// </summary>
        public float GetReachableDistance(PivotPointData endEffector)
        {
            if (endEffector == null) return 0f;

            var chain = BuildChain(endEffector);
            float totalLength = 0f;

            for (int i = 0; i < chain.Count - 1; i++)
            {
                Vector2 pos1 = chain[i].GetWorldPosition();
                Vector2 pos2 = chain[i + 1].GetWorldPosition();
                totalLength += Vector2.Distance(pos1, pos2);
            }

            return totalLength;
        }

        /// <summary>
        /// Checks if a target is reachable by the end effector.
        /// </summary>
        public bool IsTargetReachable(PivotPointData endEffector, Vector2 target)
        {
            if (endEffector == null) return false;

            float reachableDistance = GetReachableDistance(endEffector);
            Vector2 rootPos = GetRootPosition(endEffector);
            float distanceToTarget = Vector2.Distance(rootPos, target);

            return distanceToTarget <= reachableDistance;
        }

        /// <summary>
        /// Gets the root position of the chain.
        /// </summary>
        private Vector2 GetRootPosition(PivotPointData endEffector)
        {
            var chain = BuildChain(endEffector);
            return chain[0].GetWorldPosition();
        }

        /// <summary>
        /// Resets the chain to its original positions.
        /// </summary>
        public void ResetChain(List<PivotPointData> chain, List<Vector2> originalPositions, List<float> originalRotations)
        {
            if (chain == null || originalPositions == null) return;

            for (int i = 0; i < chain.Count && i < originalPositions.Count; i++)
            {
                float rotation = i < originalRotations.Count ? originalRotations[i] : 0f;
                chain[i].LocalTransform = new Transform2D(
                    chain[i].TransformPointToLocal(originalPositions[i]),
                    rotation,
                    chain[i].LocalTransform.Scale
                );
            }
        }
    }
}