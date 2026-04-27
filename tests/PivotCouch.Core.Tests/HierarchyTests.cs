using System;
using System.Linq;
using System.Numerics;
using Xunit;
using PivotCouch.Core.Data;
using PivotCouch.Core.Engine;

namespace PivotCouch.Core.Tests
{
    public class PivotPointDataTests
    {
        [Fact]
        public void CreatePoint_HasCorrectId()
        {
            var point = new PivotPointData("test_id");
            Assert.Equal("test_id", point.Id);
        }

        [Fact]
        public void CreatePoint_WithDefaultTransform_IsIdentity()
        {
            var point = new PivotPointData("test_id");
            Assert.Equal(Transform2D.Identity, point.LocalTransform);
        }

        [Fact]
        public void SetParent_UpdatesChildList()
        {
            var parent = new PivotPointData("parent");
            var child = new PivotPointData("child");

            child.Parent = parent;

            Assert.Contains(child, parent.Children);
            Assert.Equal(parent, child.Parent);
        }

        [Fact]
        public void RemoveParent_UpdatesChildList()
        {
            var parent = new PivotPointData("parent");
            var child = new PivotPointData("child");
            child.Parent = parent;

            child.Parent = null;

            Assert.DoesNotContain(child, parent.Children);
            Assert.Null(child.Parent);
        }

        [Fact]
        public void WorldTransform_UpdatesFromParent()
        {
            var parent = new PivotPointData("parent");
            parent.LocalTransform = new Transform2D(new Vector2(10, 0), 0f, Vector2.One);

            var child = new PivotPointData("child");
            child.LocalTransform = new Transform2D(new Vector2(5, 0), 0f, Vector2.One);
            child.Parent = parent;

            var worldPos = child.GetWorldPosition();

            Assert.Equal(15f, worldPos.X, 0.001f);
            Assert.Equal(0f, worldPos.Y, 0.001f);
        }

        [Fact]
        public void AddConstraint_AddsToConstraintList()
        {
            var point = new PivotPointData("test");
            var constraint = new Constraints.DistanceConstraint("dist1");

            point.AddConstraint(constraint);

            Assert.Contains(constraint, point.Constraints);
            Assert.Equal(point, constraint.Target);
        }

        [Fact]
        public void RemoveConstraint_RemovesFromConstraintList()
        {
            var point = new PivotPointData("test");
            var constraint = new Constraints.DistanceConstraint("dist1");
            point.AddConstraint(constraint);

            point.RemoveConstraint(constraint);

            Assert.DoesNotContain(constraint, point.Constraints);
        }
    }

    public class PivotCoreDataTests
    {
        [Fact]
        public void AddPoint_AddsToCollection()
        {
            var data = new PivotCoreData();
            var point = new PivotPointData("point1");

            data.AddPoint(point);

            Assert.True(data.ContainsPoint("point1"));
            Assert.Equal(1, data.PointCount);
        }

        [Fact]
        public void AddPoint_WithParent_AddsAsChild()
        {
            var data = new PivotCoreData();
            var parent = new PivotPointData("parent");
            var child = new PivotPointData("child");
            child.Parent = parent;

            data.AddPoint(parent);
            data.AddPoint(child);

            Assert.True(data.ContainsPoint("parent"));
            Assert.True(data.ContainsPoint("child"));
            Assert.Equal(2, data.PointCount);
        }

        [Fact]
        public void AddPoint_WithoutParent_IsRoot()
        {
            var data = new PivotCoreData();
            var point = new PivotPointData("point1");

            data.AddPoint(point);

            Assert.Contains(point, data.RootPoints);
        }

        [Fact]
        public void RemovePoint_RemovesFromCollection()
        {
            var data = new PivotCoreData();
            var point = new PivotPointData("point1");
            data.AddPoint(point);

            data.RemovePoint(point);

            Assert.False(data.ContainsPoint("point1"));
            Assert.Equal(0, data.PointCount);
        }

        [Fact]
        public void RemovePoint_RemovesChildren()
        {
            var data = new PivotCoreData();
            var parent = new PivotPointData("parent");
            var child = new PivotPointData("child");
            child.Parent = parent;

            data.AddPoint(parent);
            data.AddPoint(child);

            data.RemovePoint(parent);

            Assert.False(data.ContainsPoint("parent"));
            Assert.False(data.ContainsPoint("child"));
        }

        [Fact]
        public void GetPoint_ReturnsCorrectPoint()
        {
            var data = new PivotCoreData();
            var point = new PivotPointData("point1", "MyPoint");
            data.AddPoint(point);

            var retrieved = data.GetPoint("point1");

            Assert.NotNull(retrieved);
            Assert.Equal(point, retrieved);
        }

        [Fact]
        public void GetAllPoints_ReturnsAllPoints()
        {
            var data = new PivotCoreData();
            var root = new PivotPointData("root");
            var child1 = new PivotPointData("child1");
            var child2 = new PivotPointData("child2");

            child1.Parent = root;
            child2.Parent = root;

            data.AddPoint(root);
            data.AddPoint(child1);
            data.AddPoint(child2);

            var allPoints = data.GetAllPoints().ToList();

            Assert.Equal(3, allPoints.Count);
            Assert.Contains(allPoints, p => p.Id == "root");
            Assert.Contains(allPoints, p => p.Id == "child1");
            Assert.Contains(allPoints, p => p.Id == "child2");
        }

        [Fact]
        public void UpdateAllWorldTransforms_UpdatesAllPoints()
        {
            var data = new PivotCoreData();
            var root = new PivotPointData("root");
            root.LocalTransform = new Transform2D(new Vector2(10, 0), 0f, Vector2.One);

            var child = new PivotPointData("child");
            child.LocalTransform = new Transform2D(new Vector2(5, 0), 0f, Vector2.One);
            child.Parent = root;

            data.AddPoint(root);
            data.AddPoint(child);

            data.UpdateAllWorldTransforms();

            Assert.Equal(10f, root.GetWorldPosition().X, 0.001f);
            Assert.Equal(15f, child.GetWorldPosition().X, 0.001f);
        }

        [Fact]
        public void Clone_CreatesIndependentCopy()
        {
            var data = new PivotCoreData("Test");
            var root = new PivotPointData("root");
            var child = new PivotPointData("child");
            child.Parent = root;

            data.AddPoint(root);
            data.AddPoint(child);

            var clone = data.Clone();

            Assert.Equal(data.Name, clone.Name);
            Assert.Equal(data.PointCount, clone.PointCount);
            Assert.NotSame(data.GetPoint("root"), clone.GetPoint("root"));
        }
    }

    public class HierarchyManagerTests
    {
        [Fact]
        public void BuildHierarchy_AddsAllPoints()
        {
            var data = new PivotCoreData();
            var manager = new HierarchyManager(data);

            var root = new PivotPointData("root");
            var child = new PivotPointData("child");
            child.Parent = root;

            manager.BuildHierarchy(root);

            Assert.True(data.ContainsPoint("root"));
            Assert.True(data.ContainsPoint("child"));
        }

        [Fact]
        public void GetDepth_ReturnsCorrectDepth()
        {
            var data = new PivotCoreData();
            var manager = new HierarchyManager(data);

            var root = new PivotPointData("root");
            var child = new PivotPointData("child");
            var grandchild = new PivotPointData("grandchild");

            child.Parent = root;
            grandchild.Parent = child;

            data.AddPoint(root);
            data.AddPoint(child);
            data.AddPoint(grandchild);

            Assert.Equal(0, manager.GetDepth(root));
            Assert.Equal(1, manager.GetDepth(child));
            Assert.Equal(2, manager.GetDepth(grandchild));
        }

        [Fact]
        public void GetRoot_ReturnsRoot()
        {
            var data = new PivotCoreData();
            var manager = new HierarchyManager(data);

            var root = new PivotPointData("root");
            var child = new PivotPointData("child");
            child.Parent = root;

            data.AddPoint(root);
            data.AddPoint(child);

            Assert.Equal(root, manager.GetRoot(child));
        }

        [Fact]
        public void GetCommonAncestor_ReturnsCorrectAncestor()
        {
            var data = new PivotCoreData();
            var manager = new HierarchyManager(data);

            var root = new PivotPointData("root");
            var child1 = new PivotPointData("child1");
            var child2 = new PivotPointData("child2");

            child1.Parent = root;
            child2.Parent = root;

            data.AddPoint(root);
            data.AddPoint(child1);
            data.AddPoint(child2);

            Assert.Equal(root, manager.GetCommonAncestor(child1, child2));
        }

        [Fact]
        public void Reparent_ChangesParent()
        {
            var data = new PivotCoreData();
            var manager = new HierarchyManager(data);

            var root1 = new PivotPointData("root1");
            var root2 = new PivotPointData("root2");
            var child = new PivotPointData("child");

            child.Parent = root1;

            data.AddPoint(root1);
            data.AddPoint(root2);
            data.AddPoint(child);

            manager.Reparent(child, root2);

            Assert.Equal(root2, child.Parent);
        }

        [Fact]
        public void Reparent_ToDescendant_ThrowsException()
        {
            var data = new PivotCoreData();
            var manager = new HierarchyManager(data);

            var root = new PivotPointData("root");
            var child = new PivotPointData("child");
            child.Parent = root;

            data.AddPoint(root);
            data.AddPoint(child);

            Assert.Throws<ArgumentException>(() => manager.Reparent(root, child));
        }
    }
}