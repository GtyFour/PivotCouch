using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace PivotCouch.Core.Data
{
    /// <summary>
    /// Represents a 2D transformation with position, rotation, and scale.
    /// This structure is engine-agnostic and can be used across different game engines.
    /// </summary>
    public struct Transform2D : IEquatable<Transform2D>
    {
        /// <summary>
        /// The position in 2D space.
        /// </summary>
        public Vector2 Position;

        /// <summary>
        /// The rotation angle in radians.
        /// </summary>
        public float Rotation;

        /// <summary>
        /// The scale factors for X and Y axes.
        /// </summary>
        public Vector2 Scale;

        /// <summary>
        /// Gets the identity transform (no translation, rotation, or scaling).
        /// </summary>
        public static Transform2D Identity => new Transform2D(Vector2.Zero, 0f, Vector2.One);

        /// <summary>
        /// Creates a new Transform2D with the specified values.
        /// </summary>
        public Transform2D(Vector2 position, float rotation, Vector2 scale)
        {
            Position = position;
            Rotation = rotation;
            Scale = scale;
        }

        /// <summary>
        /// Creates a Transform2D from a 3x2 transformation matrix.
        /// </summary>
        public static Transform2D FromMatrix(Matrix3x2 matrix)
        {
            // Extract scale from the basis vectors
            float scaleX = new Vector2(matrix.M11, matrix.M12).Length();
            float scaleY = new Vector2(matrix.M21, matrix.M22).Length();

            // Extract rotation from the basis vectors
            float rotation = (float)Math.Atan2(matrix.M12, matrix.M11);

            // Extract position from the translation components
            Vector2 position = new Vector2(matrix.M31, matrix.M32);

            return new Transform2D(position, rotation, new Vector2(scaleX, scaleY));
        }

        /// <summary>
        /// Converts this transform to a 3x2 transformation matrix.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Matrix3x2 ToMatrix()
        {
            float cos = (float)Math.Cos(Rotation);
            float sin = (float)Math.Sin(Rotation);

            return new Matrix3x2(
                cos * Scale.X, sin * Scale.X,
                -sin * Scale.Y, cos * Scale.Y,
                Position.X, Position.Y
            );
        }

        /// <summary>
        /// Computes the inverse of this transform.
        /// </summary>
        public Transform2D Inverse()
        {
            float cos = (float)Math.Cos(-Rotation);
            float sin = (float)Math.Sin(-Rotation);

            // Inverse scale
            Vector2 invScale = new Vector2(
                Scale.X != 0 ? 1f / Scale.X : 0,
                Scale.Y != 0 ? 1f / Scale.Y : 0
            );

            // Inverse rotation matrix applied to negative position
            float invPosX = (-Position.X * cos - Position.Y * sin) * invScale.X;
            float invPosY = (Position.X * sin - Position.Y * cos) * invScale.Y;

            return new Transform2D(
                new Vector2(invPosX, invPosY),
                -Rotation,
                invScale
            );
        }

        /// <summary>
        /// Transforms a point by this transform.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector2 TransformPoint(Vector2 point)
        {
            float cos = (float)Math.Cos(Rotation);
            float sin = (float)Math.Sin(Rotation);

            return new Vector2(
                (point.X * cos - point.Y * sin) * Scale.X + Position.X,
                (point.X * sin + point.Y * cos) * Scale.Y + Position.Y
            );
        }

        /// <summary>
        /// Transforms a direction by this transform (ignores position).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector2 TransformDirection(Vector2 direction)
        {
            float cos = (float)Math.Cos(Rotation);
            float sin = (float)Math.Sin(Rotation);

            return new Vector2(
                (direction.X * cos - direction.Y * sin) * Scale.X,
                (direction.X * sin + direction.Y * cos) * Scale.Y
            );
        }

        /// <summary>
        /// Multiplies two transforms together (combines them).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Transform2D operator *(Transform2D a, Transform2D b)
        {
            // Transform b by a
            return new Transform2D(
                a.TransformPoint(b.Position),
                a.Rotation + b.Rotation,
                new Vector2(a.Scale.X * b.Scale.X, a.Scale.Y * b.Scale.Y)
            );
        }

        /// <summary>
        /// Checks if two transforms are equal.
        /// </summary>
        public bool Equals(Transform2D other)
        {
            return Position == other.Position &&
                   Math.Abs(Rotation - other.Rotation) < 0.0001f &&
                   Scale == other.Scale;
        }

        /// <summary>
        /// Checks if two transforms are equal.
        /// </summary>
        public override bool Equals(object? obj)
        {
            return obj is Transform2D transform && Equals(transform);
        }

        /// <summary>
        /// Gets the hash code for this transform.
        /// </summary>
        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 23 + Position.GetHashCode();
                hash = hash * 23 + Rotation.GetHashCode();
                hash = hash * 23 + Scale.GetHashCode();
                return hash;
            }
        }

        /// <summary>
        /// Checks if two transforms are equal.
        /// </summary>
        public static bool operator ==(Transform2D left, Transform2D right)
        {
            return left.Equals(right);
        }

        /// <summary>
        /// Checks if two transforms are not equal.
        /// </summary>
        public static bool operator !=(Transform2D left, Transform2D right)
        {
            return !(left == right);
        }

        /// <summary>
        /// Returns a string representation of this transform.
        /// </summary>
        public override string ToString()
        {
            return $"Transform2D(Position={Position}, Rotation={MathHelper.ToDegrees(Rotation)}°, Scale={Scale})";
        }
    }

    /// <summary>
    /// Math helper utilities.
    /// </summary>
    public static class MathHelper
    {
        public const float Deg2Rad = (float)(Math.PI / 180.0);
        public const float Rad2Deg = (float)(180.0 / Math.PI);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float ToRadians(float degrees) => degrees * Deg2Rad;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float ToDegrees(float radians) => radians * Rad2Deg;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp(t, 0f, 1f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t)
        {
            return Vector2.Lerp(a, b, Clamp(t, 0f, 1f));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float WrapAngle(float angle)
        {
            while (angle > Math.PI) angle -= 2 * (float)Math.PI;
            while (angle < -Math.PI) angle += 2 * (float)Math.PI;
            return angle;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float DeltaAngle(float from, float to)
        {
            return WrapAngle(to - from);
        }
    }
}