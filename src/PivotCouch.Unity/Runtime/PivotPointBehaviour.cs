using UnityEngine;
using PivotCouch.Core.Data;

namespace PivotCouch.Unity.Runtime
{
    /// <summary>
    /// Unity MonoBehaviour that represents a single point in the Pivot animation hierarchy.
    /// This component should be placed on child GameObjects of a PivotCoreBehaviour.
    /// </summary>
    public class PivotPointBehaviour : MonoBehaviour
    {
        [Header("Point Settings")]
        [SerializeField] private string _pointId = "";
        [SerializeField] private string _pointName = "";
        [SerializeField] private Transform? _parentTransform;

        [Header("Physics")]
        [SerializeField] private bool _isDynamic = false;
        [SerializeField] private bool _isKinematic = true;
        [SerializeField] private float _mass = 1f;

        [Header("Reference")]
        [SerializeField] private PivotCoreBehaviour? _coreBehaviour;

        private PivotPointData? _data;
        private Transform2D _initialLocalTransform;
        private bool _dataInitialized;

        /// <summary>
        /// Unique identifier for this point.
        /// </summary>
        public string PointId
        {
            get
            {
                if (string.IsNullOrEmpty(_pointId))
                {
                    _pointId = GenerateId();
                }
                return _pointId;
            }
            set => _pointId = value;
        }

        /// <summary>
        /// Display name for this point.
        /// </summary>
        public string PointName
        {
            get => string.IsNullOrEmpty(_pointName) ? gameObject.name : _pointName;
            set => _pointName = value;
        }

        /// <summary>
        /// The parent transform in the hierarchy.
        /// </summary>
        public Transform? ParentTransform
        {
            get => _parentTransform;
            set => _parentTransform = value;
        }

        /// <summary>
        /// The underlying PivotPointData.
        /// </summary>
        public PivotPointData Data
        {
            get
            {
                if (_data == null)
                {
                    InitializeData();
                }
                return _data!;
            }
        }

        /// <summary>
        /// The core behaviour this point belongs to.
        /// </summary>
        public PivotCoreBehaviour? CoreBehaviour
        {
            get => _coreBehaviour;
            set => _coreBehaviour = value;
        }

        /// <summary>
        /// Whether this point is affected by physics.
        /// </summary>
        public bool IsDynamic
        {
            get => _isDynamic;
            set
            {
                _isDynamic = value;
                if (_data != null) _data.IsDynamic = value;
            }
        }

        /// <summary>
        /// Whether this point is kinematic.
        /// </summary>
        public bool IsKinematic
        {
            get => _isKinematic;
            set
            {
                _isKinematic = value;
                if (_data != null) _data.IsKinematic = value;
            }
        }

        /// <summary>
        /// The mass of this point.
        /// </summary>
        public float Mass
        {
            get => _mass;
            set
            {
                _mass = value;
                if (_data != null) _data.Mass = value;
            }
        }

        private void Reset()
        {
            // Auto-find parent transform
            if (_parentTransform == null)
            {
                _parentTransform = transform.parent;
            }

            // Auto-find core behaviour
            if (_coreBehaviour == null)
            {
                _coreBehaviour = GetComponentInParent<PivotCoreBehaviour>();
            }
        }

        /// <summary>
        /// Initializes the point data. Called automatically by the core behaviour.
        /// </summary>
        public void InitializeData()
        {
            if (_dataInitialized) return;

            // Store initial transform
            _initialLocalTransform = new Transform2D(
                transform.localPosition,
                transform.localEulerAngles.z * Mathf.Deg2Rad,
                transform.localScale
            );

            // Create the data
            _data = new PivotPointData(PointId, PointName)
            {
                LocalTransform = _initialLocalTransform,
                IsDynamic = _isDynamic,
                IsKinematic = _isKinematic,
                Mass = _mass
            };

            _dataInitialized = true;
        }

        /// <summary>
        /// Syncs the data from the Unity Transform.
        /// </summary>
        public void SyncFromTransform()
        {
            if (_data == null) return;

            _data.LocalTransform = new Transform2D(
                transform.localPosition,
                transform.localEulerAngles.z * Mathf.Deg2Rad,
                transform.localScale
            );
        }

        /// <summary>
        /// Syncs the Unity Transform from the data.
        /// </summary>
        public void SyncToWorldTransform()
        {
            if (_data == null) return;

            var worldTransform = _data.WorldTransform;

            // Convert world transform to local for Unity
            if (_data.Parent != null)
            {
                // If has parent, use local transform
                transform.localPosition = _data.LocalTransform.Position;
                transform.localEulerAngles = new Vector3(
                    0,
                    0,
                    _data.LocalTransform.Rotation * Mathf.Rad2Deg
                );
                transform.localScale = _data.LocalTransform.Scale;
            }
            else
            {
                // If root, use world transform directly
                transform.position = worldTransform.Position;
                transform.eulerAngles = new Vector3(
                    0,
                    0,
                    worldTransform.Rotation * Mathf.Rad2Deg
                );
                transform.localScale = worldTransform.Scale;
            }
        }

        /// <summary>
        /// Gets the world position of this point.
        /// </summary>
        public Vector2 GetWorldPosition()
        {
            return _data?.GetWorldPosition().ToUnityVector2() ?? (Vector2)transform.position;
        }

        /// <summary>
        /// Gets the world rotation of this point in degrees.
        /// </summary>
        public float GetWorldRotation()
        {
            return (_data?.GetWorldRotation() ?? transform.eulerAngles.z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Resets the point to its initial state.
        /// </summary>
        public void ResetToPoint()
        {
            if (_data != null)
            {
                _data.Reset();
                _data.LocalTransform = _initialLocalTransform;
            }

            transform.localPosition = _initialLocalTransform.Position;
            transform.localEulerAngles = new Vector3(0, 0, _initialLocalTransform.Rotation * Mathf.Rad2Deg);
            transform.localScale = _initialLocalTransform.Scale;
        }

        /// <summary>
        /// Applies an impulse to this point.
        /// </summary>
        public void ApplyImpulse(Vector2 impulse)
        {
            if (_data != null && _data.IsDynamic)
            {
                _data.Velocity += impulse.ToNumericsVector2() / _data.Mass;
            }
        }

        /// <summary>
        /// Sets this point's position directly.
        /// </summary>
        public void SetPosition(Vector2 position)
        {
            if (_data != null)
            {
                _data.LocalTransform = new Transform2D(
                    position.ToNumericsVector2(),
                    _data.LocalTransform.Rotation,
                    _data.LocalTransform.Scale
                );
            }
        }

        /// <summary>
        /// Sets this point's rotation directly.
        /// </summary>
        public void SetRotation(float degrees)
        {
            if (_data != null)
            {
                _data.LocalTransform = new Transform2D(
                    _data.LocalTransform.Position,
                    degrees * Mathf.Deg2Rad,
                    _data.LocalTransform.Scale
                );
            }
        }

        private string GenerateId()
        {
            return $"point_{gameObject.name}_{GetHashCode()}";
        }

        private void OnDrawGizmosSelected()
        {
            // Draw point indicator
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 0.1f);

            // Draw connection to parent
            if (_parentTransform != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position, _parentTransform.position);
            }
        }

        private void OnValidate()
        {
            if (_data != null)
            {
                _data.IsDynamic = _isDynamic;
                _data.IsKinematic = _isKinematic;
                _data.Mass = _mass;
            }
        }
    }
}