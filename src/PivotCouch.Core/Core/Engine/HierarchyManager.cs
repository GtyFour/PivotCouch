using System;
using System.Collections.Generic;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Engine
{
    /// <summary>
    /// Manages the hierarchy of pivot points and provides utilities for hierarchy operations.
    /// </summary>
    public class HierarchyManager
    {
        private readonly PivotCoreData _data;

        /// <summary>
        /// The core data being managed.
        /// </summary>
        public PivotCoreData Data => _data;

        /// <summary>
        /// Creates a new hierarchy manager.
        /// </summary>
        public HierarchyManager(PivotCoreData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }

        /// <summary>
        /// Builds the hierarchy from a root point.
        /// </summary>
        public void BuildHierarchy(PivotPointData root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));

            // Add root if not already in data
            if (!_data.ContainsPoint(root.Id))
            {
                _data.AddPoint(root);
            }

            // Recursively add all children
            BuildHierarchyRecursive(root);
        }

        private void BuildHierarchyRecursive(PivotPointData point)
        {
            foreach (var child in point.Children)
            {
                if (!_data.ContainsPoint(child.Id))
                {
                    _data.AddPoint(child);
                }
                BuildHierarchyRecursive(child);
            }
        }

        /// <summary>
        /// Updates all transforms in the hierarchy.
        /// </summary>
        public void UpdateTransforms()
        {
            _data.UpdateAllWorldTransforms();
        }

        /// <summary>
        /// Finds a point by its ID.
        /// </summary>
        public PivotPointData? FindPoint(string id)
        {
            return _data.GetPoint(id);
        }

        /// <summary>
        /// Gets all children of a point.
        /// </summary>
        public IReadOnlyList<PivotPointData> GetChildren(PivotPointData parent)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            return parent.Children;
        }

        /// <summary>
        /// Gets all descendants of a point (children, grandchildren, etc.).
        /// </summary>
        public List<PivotPointData> GetDescendants(PivotPointData point)
        {
            var descendants = new List<PivotPointData>();
            if (point != null)
            {
                GetDescendantsRecursive(point, descendants);
            }
            return descendants;
        }

        private void GetDescendantsRecursive(PivotPointData point, List<PivotPointData> descendants)
        {
            foreach (var child in point.Children)
            {
                descendants.Add(child);
                GetDescendantsRecursive(child, descendants);
            }
        }

        /// <summary>
        /// Gets the depth of a point in the hierarchy.
        /// </summary>
        public int GetDepth(PivotPointData point)
        {
            return _data.GetPointDepth(point);
        }

        /// <summary>
        /// Gets the maximum depth of the hierarchy.
        /// </summary>
        public int GetMaxDepth()
        {
            int maxDepth = 0;
            foreach (var root in _data.RootPoints)
            {
                int depth = GetMaxDepthRecursive(root, 0);
                if (depth > maxDepth) maxDepth = depth;
            }
            return maxDepth;
        }

        private int GetMaxDepthRecursive(PivotPointData point, int currentDepth)
        {
            int maxChildDepth = currentDepth;
            foreach (var child in point.Children)
            {
                int childDepth = GetMaxDepthRecursive(child, currentDepth + 1);
                if (childDepth > maxChildDepth) maxChildDepth = childDepth;
            }
            return maxChildDepth;
        }

        /// <summary>
        /// Re parents a point to a new parent.
        /// </summary>
        public void Reparent(PivotPointData point, PivotPointData? newParent)
        {
            if (point == null) throw new ArgumentNullException(nameof(point));

            // Check for circular reference
            if (newParent != null)
            {
                var descendants = GetDescendants(point);
                if (descendants.Contains(newParent))
                {
                    throw new ArgumentException("Cannot reparent to a descendant.");
                }
            }

            point.Parent = newParent;
        }

        /// <summary>
        /// Gets the root of a point's hierarchy.
        /// </summary>
        public PivotPointData? GetRoot(PivotPointData point)
        {
            if (point == null) return null;

            var current = point;
            while (current.Parent != null)
            {
                current = current.Parent;
            }
            return current;
        }

        /// <summary>
        /// Checks if two points are in the same hierarchy.
        /// </summary>
        public bool AreInSameHierarchy(PivotPointData point1, PivotPointData point2)
        {
            if (point1 == null || point2 == null) return false;

            var root1 = GetRoot(point1);
            var root2 = GetRoot(point2);

            return root1 == root2;
        }

        /// <summary>
        /// Gets the common ancestor of two points.
        /// </summary>
        public PivotPointData? GetCommonAncestor(PivotPointData point1, PivotPointData point2)
        {
            if (point1 == null || point2 == null) return null;

            // Get all ancestors of point1
            var ancestors1 = new HashSet<PivotPointData>();
            var current = point1;
            while (current != null)
            {
                ancestors1.Add(current);
                current = current.Parent;
            }

            // Find first common ancestor
            current = point2;
            while (current != null)
            {
                if (ancestors1.Contains(current))
                {
                    return current;
                }
                current = current.Parent;
            }

            return null;
        }

        /// <summary>
        /// Gets the distance between two points in the hierarchy (number of edges).
        /// </summary>
        public int GetHierarchyDistance(PivotPointData point1, PivotPointData point2)
        {
            if (point1 == null || point2 == null) return -1;

            var commonAncestor = GetCommonAncestor(point1, point2);
            if (commonAncestor == null) return -1;

            int distance1 = GetDistanceToAncestor(point1, commonAncestor);
            int distance2 = GetDistanceToAncestor(point2, commonAncestor);

            return distance1 + distance2;
        }

        private int GetDistanceToAncestor(PivotPointData point, PivotPointData ancestor)
        {
            int distance = 0;
            var current = point;
            while (current != ancestor && current != null)
            {
                distance++;
                current = current.Parent;
            }
            return current == ancestor ? distance : -1;
        }

        /// <summary>
        /// Flattens the hierarchy and returns all points in a flat list.
        /// </summary>
        public List<PivotPointData> Flatten()
        {
            return new List<PivotPointData>(_data.GetAllPoints());
        }

        /// <summary>
        /// Gets all points at a specific depth.
        /// </summary>
        public List<PivotPointData> GetPointsAtDepth(int depth)
        {
            return new List<PivotPointData>(_data.GetPointsAtDepth(depth));
        }

        /// <summary>
        /// Creates a copy of the hierarchy structure (without physics state).
        /// </summary>
        public PivotCoreData CloneStructure()
        {
            return _data.Clone();
        }

        /// <summary>
        /// Prints the hierarchy structure as a string.
        /// </summary>
        public string PrintHierarchy()
        {
            return _data.PrintHierarchy();
        }
    }
}