using System;
using PivotCouch.Core.Data;
using PivotCouch.Core.Physics;

namespace PivotCouch.Core.Engine
{
    /// <summary>
    /// The main engine class for the Pivot animation system.
    /// Coordinates physics simulation, constraint solving, and hierarchy management.
    /// </summary>
    public class PivotEngine
    {
        private readonly PivotCoreData _data;
        private readonly PhysicsSimulator _physics;
        private readonly ConstraintSolver _solver;
        private readonly IKSolver _ikSolver;
        private bool _isInitialized;

        /// <summary>
        /// The core data managed by this engine.
        /// </summary>
        public PivotCoreData Data => _data;

        /// <summary>
        /// The physics simulator used by this engine.
        /// </summary>
        public PhysicsSimulator Physics => _physics;

        /// <summary>
        /// The constraint solver used by this engine.
        /// </summary>
        public ConstraintSolver Solver => _solver;

        /// <summary>
        /// The IK solver used by this engine.
        /// </summary>
        public IKSolver IK => _ikSolver;

        /// <summary>
        /// Whether the engine is initialized.
        /// </summary>
        public bool IsInitialized => _isInitialized;

        /// <summary>
        /// Whether physics simulation is enabled.
        /// </summary>
        public bool PhysicsEnabled { get; set; } = true;

        /// <summary>
        /// Whether constraint solving is enabled.
        /// </summary>
        public bool ConstraintsEnabled { get; set; } = true;

        /// <summary>
        /// Creates a new PivotEngine with default settings.
        /// </summary>
        public PivotEngine()
        {
            _data = new PivotCoreData();
            _physics = new PhysicsSimulator();
            _solver = new ConstraintSolver();
            _ikSolver = new IKSolver();
            _isInitialized = false;
        }

        /// <summary>
        /// Creates a new PivotEngine with custom data.
        /// </summary>
        public PivotEngine(PivotCoreData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _physics = new PhysicsSimulator();
            _solver = new ConstraintSolver();
            _ikSolver = new IKSolver();
            _isInitialized = false;
        }

        /// <summary>
        /// Creates a new PivotEngine with all custom components.
        /// </summary>
        public PivotEngine(PivotCoreData data, PhysicsSimulator physics, ConstraintSolver solver, IKSolver ikSolver)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _physics = physics ?? throw new ArgumentNullException(nameof(physics));
            _solver = solver ?? throw new ArgumentNullException(nameof(solver));
            _ikSolver = ikSolver ?? throw new ArgumentNullException(nameof(ikSolver));
            _isInitialized = false;
        }

        /// <summary>
        /// Initializes the engine. Must be called before using Tick().
        /// </summary>
        public void Initialize()
        {
            if (_isInitialized) return;

            // Update all world transforms
            _data.UpdateAllWorldTransforms();

            _isInitialized = true;
        }

        /// <summary>
        /// Updates the engine by one frame.
        /// </summary>
        /// <param name="deltaTime">Time elapsed since last update.</param>
        public void Tick(float deltaTime)
        {
            if (!_isInitialized)
            {
                Initialize();
            }

            if (deltaTime <= 0) return;

            // Step 1: Physics simulation
            if (PhysicsEnabled)
            {
                _physics.Simulate(_data, deltaTime);
            }

            // Step 2: Constraint solving
            if (ConstraintsEnabled)
            {
                _solver.Solve(_data, deltaTime);
            }

            // Step 3: Update world transforms
            _data.UpdateAllWorldTransforms();
        }

        /// <summary>
        /// Resets the engine to its initial state.
        /// </summary>
        public void Reset()
        {
            _physics.ResetVelocities(_data);
            _data.UpdateAllWorldTransforms();
        }

        /// <summary>
        /// Clears all data and resets the engine.
        /// </summary>
        public void Clear()
        {
            _data.Clear();
            _physics.ResetVelocities(_data);
            _isInitialized = false;
        }

        /// <summary>
        /// Adds a point to the engine's data.
        /// </summary>
        public void AddPoint(PivotPointData point)
        {
            _data.AddPoint(point);
            if (_isInitialized)
            {
                _data.UpdateAllWorldTransforms();
            }
        }

        /// <summary>
        /// Removes a point from the engine's data.
        /// </summary>
        public void RemovePoint(PivotPointData point)
        {
            _data.RemovePoint(point);
        }

        /// <summary>
        /// Gets a point by its ID.
        /// </summary>
        public PivotPointData? GetPoint(string id)
        {
            return _data.GetPoint(id);
        }

        /// <summary>
        /// Gets the total number of points.
        /// </summary>
        public int GetPointCount()
        {
            return _data.PointCount;
        }

        /// <summary>
        /// Gets statistics about the current state.
        /// </summary>
        public EngineStats GetStats()
        {
            return new EngineStats
            {
                PointCount = _data.PointCount,
                RootCount = _data.RootPoints.Count,
                TotalConstraints = CountConstraints(),
                DynamicPoints = CountDynamicPoints(),
                TotalKineticEnergy = _physics.GetTotalKineticEnergy(_data),
                ConstraintError = _solver.GetTotalConstraintError(_data)
            };
        }

        private int CountConstraints()
        {
            int count = 0;
            foreach (var point in _data.GetAllPoints())
            {
                count += point.Constraints.Count;
            }
            return count;
        }

        private int CountDynamicPoints()
        {
            int count = 0;
            foreach (var point in _data.GetAllPoints())
            {
                if (point.IsDynamic) count++;
            }
            return count;
        }

        /// <summary>
        /// Statistics about the engine state.
        /// </summary>
        public struct EngineStats
        {
            public int PointCount;
            public int RootCount;
            public int TotalConstraints;
            public int DynamicPoints;
            public float TotalKineticEnergy;
            public float ConstraintError;
        }
    }
}