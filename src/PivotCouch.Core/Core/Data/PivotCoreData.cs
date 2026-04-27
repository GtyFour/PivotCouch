using System;
using System.Collections.Generic;
using System.Linq;

namespace PivotCouch.Core.Data
{
    /// <summary>
    /// The main data container for a Pivot animation system.
    /// Manages the hierarchy of pivot points and provides methods for manipulation.
    /// </summary>
    public class PivotCoreData
    {
        private readonly Dictionary<string, PivotPointData> _pointsById;
        private readonly List<PivotPointData> _rootPoints;

        /// <summary>
        /// The name of this PivotCoreData instance.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Read-only collection of root points (points without parents).
        /// </summary>
        public IReadOnlyList<PivotPointData> RootPoints => _rootPoints.AsReadOnly();

        /// <summary>
        /// The total number of points in the hierarchy.
        /// </summary>
        public int PointCount => _pointsById.Count;

        /// <summary>
        /// Creates a new PivotCoreData instance.
        /// </summary>
        public PivotCoreData()
        {
            _pointsById = new Dictionary<string, PivotPointData>();
            _rootPoints = new List<PivotPointData>();
        }

        /// <summary>
        /// Creates a new PivotCoreData instance with the specified name.
        /// </summary>
        public PivotCoreData(string name) : this()
        {
            Name = name;
        }

        /// <summary>
        /// Adds a point to the hierarchy.
        /// </summary>
        public void AddPoint(PivotPointData point)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));
            if (_pointsById.ContainsKey(point.Id))
            {
                throw new ArgumentException($"A point with ID '{point.Id}' already exists.", nameof(point));
            }

            _pointsById[point.Id] = point;

            // If the point has no parent, it's a root point
            if (point.Parent == null)
            {
                _rootPoints.Add(point);
            }
        }

        /// <summary>
        /// Adds multiple points to the hierarchy.
        /// </summary>
        public void AddPoints(IEnumerable<PivotPointData> points)
        {
            if (points == null) throw new ArgumentNullException(nameof(points));
            foreach (var point in points)
            {
                AddPoint(point);
            }
        }

        /// <summary>
        /// Removes a point from the hierarchy.
        /// </summary>
        public void RemovePoint(PivotPointData point)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));
            if (!_pointsById.ContainsKey(point.Id))
            {
                return;
            }

            // Remove from parent's children
            point.Parent = null;

            // Remove all children first
            var children = point.Children.ToList();
            foreach (var child in children)
            {
                RemovePoint(child);
            }

            // Remove from root points if applicable
            _rootPoints.Remove(point);

            // Remove from dictionary
            _pointsById.Remove(point.Id);
        }

        /// <summary>
        /// Gets a point by its ID.
        /// </summary>
        public PivotPointData? GetPoint(string id)
        {
            return _pointsById.TryGetValue(id, out var point) ? point : null;
        }

        /// <summary>
        /// Tries to get a point by its ID.
        /// </summary>
        public bool TryGetPoint(string id, out PivotPointData? point)
        {
            return _pointsById.TryGetValue(id, out point);
        }

        /// <summary>
        /// Checks if a point with the specified ID exists.
        /// </summary>
        public bool ContainsPoint(string id)
        {
            return _pointsById.ContainsKey(id);
        }

        /// <summary>
        /// Gets a point by its name. Returns null if not found.
        /// </summary>
        public PivotPointData? GetPointByName(string name)
        {
            return _pointsById.Values.FirstOrDefault(p => p.Name == name);
        }

        /// <summary>
        /// Gets all points with the specified name.
        /// </summary>
        public IEnumerable<PivotPointData> GetPointsByName(string name)
        {
            return _pointsById.Values.Where(p => p.Name == name);
        }

        /// <summary>
        /// Updates the world transforms of all points in the hierarchy.
        /// </summary>
        public void UpdateAllWorldTransforms()
        {
            foreach (var root in _rootPoints)
            {
                UpdateWorldTransformRecursive(root);
            }
        }

        private void UpdateWorldTransformRecursive(PivotPointData point)
        {
            point.UpdateWorldTransform();
            foreach (var child in point.Children)
            {
                UpdateWorldTransformRecursive(child);
            }
        }

        /// <summary>
        /// Gets all points in depth-first order.
        /// </summary>
        public IEnumerable<PivotPointData> GetAllPoints()
        {
            foreach (var root in _rootPoints)
            {
                foreach (var point in GetPointsRecursive(root))
                {
                    yield return point;
                }
            }
        }

        private IEnumerable<PivotPointData> GetPointsRecursive(PivotPointData point)
        {
            yield return point;
            foreach (var child in point.Children)
            {
                foreach (var subPoint in GetPointsRecursive(child))
                {
                    yield return subPoint;
                }
            }
        }

        /// <summary>
        /// Gets all points at a specific depth in the hierarchy.
        /// </summary>
        public IEnumerable<PivotPointData> GetPointsAtDepth(int depth)
        {
            foreach (var root in _rootPoints)
            {
                foreach (var point in GetPointsAtDepthRecursive(root, 0, depth))
                {
                    yield return point;
                }
            }
        }

        private IEnumerable<PivotPointData> GetPointsAtDepthRecursive(PivotPointData point, int currentDepth, int targetDepth)
        {
            if (currentDepth == targetDepth)
            {
                yield return point;
                yield break;
            }

            if (currentDepth < targetDepth)
            {
                foreach (var child in point.Children)
                {
                    foreach (var subPoint in GetPointsAtDepthRecursive(child, currentDepth + 1, targetDepth))
                    {
                        yield return subPoint;
                    }
                }
            }
        }

        /// <summary>
        /// Gets the depth of a point in the hierarchy.
        /// </summary>
        public int GetPointDepth(PivotPointData point)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));

            int depth = 0;
            var current = point.Parent;
            while (current != null)
            {
                depth++;
                current = current.Parent;
            }
            return depth;
        }

        /// <summary>
        /// Clears all points from the hierarchy.
        /// </summary>
        public void Clear()
        {
            var points = _pointsById.Values.ToList();
            foreach (var point in points)
            {
                point.Reset();
            }
            _pointsById.Clear();
            _rootPoints.Clear();
        }

        /// <summary>
        /// Creates a deep copy of this PivotCoreData.
        /// </summary>
        public PivotCoreData Clone()
        {
            var clone = new PivotCoreData(Name);
            var pointMapping = new Dictionary<string, string>();

            // First pass: create all points
            foreach (var point in GetAllPoints())
            {
                var newPoint = new PivotPointData(point.Id, point.Name)
                {
                    LocalTransform = point.LocalTransform,
                    Mass = point.Mass,
                    IsDynamic = point.IsDynamic,
                    IsKinematic = point.IsKinematic
                };
                clone.AddPoint(newPoint);
                pointMapping[point.Id] = newPoint.Id;
            }

            // Second pass: set up parent-child relationships
            foreach (var point in GetAllPoints())
            {
                if (point.Parent != null && clone.TryGetPoint(point.Id, out var newPoint))
                {
                    if (clone.TryGetPoint(point.Parent.Id, out var newParent))
                    {
                        newPoint.Parent = newParent;
                    }
                }
            }

            return clone;
        }

        /// <summary>
        /// Returns a string representation of the hierarchy.
        /// </summary>
        public override string ToString()
        {
            return $"PivotCoreData '{Name}' - {PointCount} points, {_rootPoints.Count} roots";
        }

        /// <summary>
        /// Prints the hierarchy structure to a string.
        /// </summary>
        public string PrintHierarchy()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(ToString());

            foreach (var root in _rootPoints)
            {
                PrintHierarchyRecursive(sb, root, 0);
            }

            return sb.ToString();
        }

        private void PrintHierarchyRecursive(System.Text.StringBuilder sb, PivotPointData point, int depth)
        {
            string indent = new string(' ', depth * 2);
            sb.AppendLine($"{indent}├── {point} [Depth: {depth}]");

            foreach (var child in point.Children)
            {
                PrintHierarchyRecursive(sb, child, depth + 1);
            }
        }
    }
}