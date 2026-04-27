using UnityEngine;
using System.Collections.Generic;
using PivotCouch.Core.Data;
using PivotCouch.Core.Engine;
using PivotCouch.Core.Physics;

namespace PivotCouch.Unity.Runtime
{
    /// <summary>
    /// Unity MonoBehaviour that manages a Pivot animation hierarchy.
    /// This component should be placed on a GameObject that represents the root of the hierarchy.
    /// </summary>
    public class PivotCoreBehaviour : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool _physicsEnabled = true;
        [SerializeField] private bool _constraintsEnabled = true;
        [SerializeField] private Vector2 _gravity = new Vector2(0, -9.81f);

        [Header("Debug")]
        [SerializeField] private bool _showDebugInfo = false;
        [SerializeField] private bool _drawGizmos = true;

        private PivotEngine? _engine;
        private List<PivotPointBehaviour> _points = new List<PivotPointBehaviour>();
        private bool _isInitialized;

        /// <summary>
        /// The underlying PivotEngine.
        /// </summary>
        public PivotEngine Engine => _engine!;

        /// <summary>
        /// The core data managed by this behaviour.
        /// </summary>
        public PivotCoreData Data => _engine!.Data;

        /// <summary>
        /// Whether physics simulation is enabled.
        /// </summary>
        public bool PhysicsEnabled
        {
            get => _physicsEnabled;
            set
            {
                _physicsEnabled = value;
                if (_engine != null) _engine.PhysicsEnabled = value;
            }
        }

        /// <summary>
        /// Whether constraint solving is enabled.
        /// </summary>
        public bool ConstraintsEnabled
        {
            get => _constraintsEnabled;
            set
            {
                _constraintsEnabled = value;
                if (_engine != null) _engine.ConstraintsEnabled = value;
            }
        }

        /// <summary>
        /// The gravity vector for physics simulation.
        /// </summary>
        public Vector2 Gravity
        {
            get => _gravity;
            set
            {
                _gravity = value;
                if (_engine != null) _engine.Physics.Gravity = value;
            }
        }

        private void Awake()
        {
            Initialize();
        }

        private void Update()
        {
            if (_isInitialized && _engine != null)
            {
                SyncFromTransforms();
                _engine.Tick(Time.deltaTime);
                SyncToWorldTransforms();
            }
        }

        /// <summary>
        /// Initializes the engine. Called automatically on Awake.
        /// </summary>
        public void Initialize()
        {
            if (_isInitialized) return;

            // Create the engine
            var data = new PivotCoreData(gameObject.name);
            _engine = new PivotEngine(data)
            {
                PhysicsEnabled = _physicsEnabled,
                ConstraintsEnabled = _constraintsEnabled
            };
            _engine.Physics.Gravity = _gravity;

            // Find all child PivotPointBehaviours
            _points.Clear();
            var pointBehaviours = GetComponentsInChildren<PivotPointBehaviour>(true);
            foreach (var pointBehaviour in pointBehaviours)
            {
                if (pointBehaviour.CoreBehaviour == this)
                {
                    _points.Add(pointBehaviour);
                }
            }

            // Build the hierarchy
            BuildHierarchy();

            _engine.Initialize();
            _isInitialized = true;
        }

        private void BuildHierarchy()
        {
            if (_engine == null) return;

            // First pass: create all points
            foreach (var pointBehaviour in _points)
            {
                pointBehaviour.InitializeData();
                _engine.AddPoint(pointBehaviour.Data);
            }

            // Second pass: set up parent-child relationships
            foreach (var pointBehaviour in _points)
            {
                if (pointBehaviour.ParentTransform != null)
                {
                    var parentBehaviour = pointBehaviour.ParentTransform.GetComponent<PivotPointBehaviour>();
                    if (parentBehaviour != null && parentBehaviour.CoreBehaviour == this)
                    {
                        pointBehaviour.Data.Parent = parentBehaviour.Data;
                    }
                }
            }
        }

        /// <summary>
        /// Syncs the engine data from Unity Transforms.
        /// </summary>
        public void SyncFromTransforms()
        {
            if (_engine == null) return;

            foreach (var pointBehaviour in _points)
            {
                pointBehaviour.SyncFromTransform();
            }
        }

        /// <summary>
        /// Syncs Unity Transforms from the engine data.
        /// </summary>
        public void SyncToWorldTransforms()
        {
            if (_engine == null) return;

            foreach (var pointBehaviour in _points)
            {
                pointBehaviour.SyncToWorldTransform();
            }
        }

        /// <summary>
        /// Gets a point by its ID.
        /// </summary>
        public PivotPointData? GetPoint(string id)
        {
            return _engine?.Data.GetPoint(id);
        }

        /// <summary>
        /// Gets a point by its behaviour.
        /// </summary>
        public PivotPointData? GetPoint(PivotPointBehaviour behaviour)
        {
            return behaviour?.Data;
        }

        /// <summary>
        /// Resets the simulation.
        /// </summary>
        public void Reset()
        {
            _engine?.Reset();
            SyncToWorldTransforms();
        }

        /// <summary>
        /// Clears all data.
        /// </summary>
        public void Clear()
        {
            _engine?.Clear();
            _isInitialized = false;
        }

        /// <summary>
        /// Gets statistics about the current state.
        /// </summary>
        public PivotEngine.EngineStats GetStats()
        {
            return _engine?.GetStats() ?? default;
        }

        private void OnDrawGizmos()
        {
            if (!_drawGizmos || _engine == null) return;

            // Draw connections between parent and child points
            foreach (var pointBehaviour in _points)
            {
                if (pointBehaviour.Data != null && pointBehaviour.Data.Parent != null)
                {
                    Gizmos.color = Color.blue;
                    Gizmos.DrawLine(
                        pointBehaviour.Data.Parent.GetWorldPosition().ToVector3(),
                        pointBehaviour.Data.GetWorldPosition().ToVector3()
                    );
                }
            }

            if (_showDebugInfo)
            {
                // Draw point positions
                foreach (var pointBehaviour in _points)
                {
                    if (pointBehaviour.Data != null)
                    {
                        Gizmos.color = Color.green;
                        Gizmos.DrawWireSphere(
                            pointBehaviour.Data.GetWorldPosition().ToVector3(),
                            0.1f
                        );
                    }
                }
            }
        }

        private void OnValidate()
        {
            if (_engine != null)
            {
                _engine.PhysicsEnabled = _physicsEnabled;
                _engine.ConstraintsEnabled = _constraintsEnabled;
                _engine.Physics.Gravity = _gravity;
            }
        }
    }

    /// <summary>
    /// Extension methods for converting between Vector2 types.
    /// </summary>
    public static class VectorExtensions
    {
        public static UnityEngine.Vector2 ToUnityVector2(this System.Numerics.Vector2 v)
        {
            return new UnityEngine.Vector2(v.X, v.Y);
        }

        public static System.Numerics.Vector2 ToNumericsVector2(this UnityEngine.Vector2 v)
        {
            return new System.Numerics.Vector2(v.x, v.y);
        }

        public static UnityEngine.Vector3 ToVector3(this System.Numerics.Vector2 v, float z = 0f)
        {
            return new UnityEngine.Vector3(v.X, v.Y, z);
        }
    }
}