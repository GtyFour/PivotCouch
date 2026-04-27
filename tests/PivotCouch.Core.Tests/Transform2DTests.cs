using System;
using Xunit;
using PivotCouch.Core.Data;

namespace PivotCouch.Core.Tests
{
    public class Transform2DTests
    {
        [Fact]
        public void Identity_HasCorrectValues()
        {
            var identity = Transform2D.Identity;
            Assert.Equal(0f, identity.Position.X);
            Assert.Equal(0f, identity.Position.Y);
            Assert.Equal(0f, identity.Rotation);
            Assert.Equal(1f, identity.Scale.X);
            Assert.Equal(1f, identity.Scale.Y);
        }

        [Fact]
        public void TransformPoint_AppliesCorrectly()
        {
            var transform = new Transform2D(new System.Numerics.Vector2(10, 20), 0f, System.Numerics.Vector2.One);
            var point = new System.Numerics.Vector2(5, 5);
            var result = transform.TransformPoint(point);

            Assert.Equal(15f, result.X, 0.001f);
            Assert.Equal(25f, result.Y, 0.001f);
        }

        [Fact]
        public void TransformPoint_WithRotation_AppliesCorrectly()
        {
            var transform = new Transform2D(System.Numerics.Vector2.Zero, MathHelper.ToRadians(90), System.Numerics.Vector2.One);
            var point = new System.Numerics.Vector2(1, 0);
            var result = transform.TransformPoint(point);

            Assert.Equal(0f, result.X, 0.001f);
            Assert.Equal(1f, result.Y, 0.001f);
        }

        [Fact]
        public void TransformPoint_WithScale_AppliesCorrectly()
        {
            var transform = new Transform2D(System.Numerics.Vector2.Zero, 0f, new System.Numerics.Vector2(2, 3));
            var point = new System.Numerics.Vector2(1, 1);
            var result = transform.TransformPoint(point);

            Assert.Equal(2f, result.X, 0.001f);
            Assert.Equal(3f, result.Y, 0.001f);
        }

        [Fact]
        public void Inverse_ReturnsCorrectInverse()
        {
            var transform = new Transform2D(new System.Numerics.Vector2(10, 20), 0f, System.Numerics.Vector2.One);
            var inverse = transform.Inverse();
            var result = inverse.TransformPoint(new System.Numerics.Vector2(15, 25));

            Assert.Equal(5f, result.X, 0.001f);
            Assert.Equal(5f, result.Y, 0.001f);
        }

        [Fact]
        public void ToMatrix_And_FromMatrix_RoundTrip()
        {
            var original = new Transform2D(new System.Numerics.Vector2(5, 10), MathHelper.ToRadians(45), new System.Numerics.Vector2(2, 2));
            var matrix = original.ToMatrix();
            var reconstructed = Transform2D.FromMatrix(matrix);

            Assert.Equal(original.Position.X, reconstructed.Position.X, 0.01f);
            Assert.Equal(original.Position.Y, reconstructed.Position.Y, 0.01f);
            Assert.Equal(original.Rotation, reconstructed.Rotation, 0.01f);
            Assert.Equal(original.Scale.X, reconstructed.Scale.X, 0.01f);
            Assert.Equal(original.Scale.Y, reconstructed.Scale.Y, 0.01f);
        }

        [Fact]
        public void Multiply_CombinesTransforms()
        {
            var parent = new Transform2D(new System.Numerics.Vector2(10, 0), 0f, System.Numerics.Vector2.One);
            var child = new Transform2D(new System.Numerics.Vector2(5, 0), 0f, System.Numerics.Vector2.One);
            var combined = parent * child;

            Assert.Equal(15f, combined.Position.X, 0.001f);
            Assert.Equal(0f, combined.Position.Y, 0.001f);
        }
    }

    public class MathHelperTests
    {
        [Fact]
        public void ToRadians_ConvertsCorrectly()
        {
            Assert.Equal((float)Math.PI, MathHelper.ToRadians(180f), 0.0001f);
            Assert.Equal((float)(Math.PI / 2), MathHelper.ToRadians(90f), 0.0001f);
        }

        [Fact]
        public void ToDegrees_ConvertsCorrectly()
        {
            Assert.Equal(180f, MathHelper.ToDegrees((float)Math.PI), 0.0001f);
            Assert.Equal(90f, MathHelper.ToDegrees((float)(Math.PI / 2)), 0.0001f);
        }

        [Fact]
        public void Clamp_ClampsCorrectly()
        {
            Assert.Equal(5f, MathHelper.Clamp(5f, 0f, 10f));
            Assert.Equal(0f, MathHelper.Clamp(-5f, 0f, 10f));
            Assert.Equal(10f, MathHelper.Clamp(15f, 0f, 10f));
        }

        [Fact]
        public void WrapAngle_NormalizesCorrectly()
        {
            float wrapped = MathHelper.WrapAngle((float)(Math.PI * 2));
            Assert.Equal(0f, wrapped, 0.0001f);

            wrapped = MathHelper.WrapAngle((float)(Math.PI * 3));
            Assert.Equal((float)Math.PI, wrapped, 0.0001f);
        }

        [Fact]
        public void DeltaAngle_CalculatesCorrectly()
        {
            float delta = MathHelper.DeltaAngle(0f, (float)(Math.PI / 2));
            Assert.Equal((float)(Math.PI / 2), delta, 0.0001f);

            delta = MathHelper.DeltaAngle((float)(Math.PI / 2), 0f);
            Assert.Equal(-(float)(Math.PI / 2), delta, 0.0001f);
        }
    }
}