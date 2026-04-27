using System;
using System.Collections.Generic;
using System.Linq;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Physics
{
    /// <summary>
    /// Solves constraints for the Pivot animation system.
    /// Uses iterative constraint solving for stability with multiple constraints.
    /// </summary>
    public class ConstraintSolver
    {
        /// <summary>
        /// The number of solver iterations (higher = more accurate but slower).
        /// </summary>
        public int Iterations { get; set; } = 10;

        /// <summary>
        /// The tolerance for constraint satisfaction (when to stop iterating).
        /// </summary>
        public float Tolerance { get; set; } = 0.01f;

        /// <summary>
        /// Whether to sort constraints by priority.
        /// </summary>
        public bool SortByPriority { get; set; } = true;

        /// <summary>
        /// Creates a new constraint solver.
        /// </summary>
        public ConstraintSolver()
        {
        }

        /// <summary>
        /// Creates a constraint solver with custom settings.
        /// </summary>
        public ConstraintSolver(int iterations, float tolerance = 0.01f) : this()
        {
            Iterations = iterations;
            Tolerance = tolerance;
        }

        /// <summary>
        /// Solves all constraints in the hierarchy.
        /// </summary>
        public void Solve(PivotCoreData data, float deltaTime)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            if (deltaTime <= 0) return;

            // Collect all constraints from all points
            var allConstraints = new List<IConstraint>();
            foreach (var point in data.GetAllPoints())
            {
                foreach (var constraint in point.Constraints)
                {
                    if (constraint.IsActive && constraint.Target != null)
                    {
                        allConstraints.Add(constraint);
                    }
                }
            }

            // Sort by priority if enabled
            if (SortByPriority)
            {
                allConstraints = allConstraints.OrderByDescending(c => c.Priority).ToList();
            }

            // Iteratively solve constraints
            for (int iteration = 0; iteration < Iterations; iteration++)
            {
                bool allSatisfied = true;

                foreach (var constraint in allConstraints)
                {
                    if (constraint.Target == null) continue;

                    // Apply the constraint
                    constraint.Apply(constraint.Target, deltaTime);

                    // Check if constraint is satisfied
                    var error = constraint.CalculateError(constraint.Target);
                    if (error.LengthSquared() > Tolerance * Tolerance)
                    {
                        allSatisfied = false;
                    }
                }

                // Early exit if all constraints are satisfied
                if (allSatisfied)
                {
                    break;
                }
            }
        }

        /// <summary>
        /// Solves constraints for a specific point only.
        /// </summary>
        public void SolveForPoint(PivotPointData point, float deltaTime)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));

            foreach (var constraint in point.Constraints)
            {
                if (constraint.IsActive && constraint.Target != null)
                {
                    for (int iteration = 0; iteration < Iterations; iteration++)
                    {
                        constraint.Apply(constraint.Target, deltaTime);

                        var error = constraint.CalculateError(constraint.Target);
                        if (error.LengthSquared() <= Tolerance * Tolerance)
                        {
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Gets the total constraint error for all points.
        /// </summary>
        public float GetTotalConstraintError(PivotCoreData data)
        {
            if (data == null) return 0f;

            float totalError = 0f;
            foreach (var point in data.GetAllPoints())
            {
                foreach (var constraint in point.Constraints)
                {
                    if (constraint.IsActive && constraint.Target != null)
                    {
                        var error = constraint.CalculateError(constraint.Target);
                        totalError += error.Length();
                    }
                }
            }
            return totalError;
        }

        /// <summary>
        /// Gets constraint errors for a specific point.
        /// </summary>
        public Dictionary<string, float> GetConstraintErrors(PivotPointData point)
        {
            var errors = new Dictionary<string, float>();

            if (point == null) return errors;

            foreach (var constraint in point.Constraints)
            {
                if (constraint.IsActive && constraint.Target != null)
                {
                    var error = constraint.CalculateError(constraint.Target);
                    errors[constraint.Id] = error.Length();
                }
            }

            return errors;
        }

        /// <summary>
        /// Validates all constraints in the hierarchy.
        /// Returns a list of constraint IDs that are not satisfied.
        /// </summary>
        public List<string> ValidateConstraints(PivotCoreData data)
        {
            var unsatisfied = new List<string>();

            if (data == null) return unsatisfied;

            foreach (var point in data.GetAllPoints())
            {
                foreach (var constraint in point.Constraints)
                {
                    if (constraint.IsActive && constraint.Target != null)
                    {
                        var error = constraint.CalculateError(constraint.Target);
                        if (error.LengthSquared() > Tolerance * Tolerance)
                        {
                            unsatisfied.Add(constraint.Id);
                        }
                    }
                }
            }

            return unsatisfied;
        }

        /// <summary>
        /// Pre-solves constraints (called before physics simulation).
        /// Can be used for warm starting or initialization.
        /// </summary>
        public void PreSolve(PivotCoreData data, float deltaTime)
        {
            // Currently a placeholder for future optimization
            // Could be used for warm starting velocities or positions
        }

        /// <summary>
        /// Post-solves constraints (called after physics simulation).
        /// Can be used for cleanup or final adjustments.
        /// </summary>
        public void PostSolve(PivotCoreData data, float deltaTime)
        {
            // Ensure all world transforms are up to date
            data.UpdateAllWorldTransforms();
        }
    }
}