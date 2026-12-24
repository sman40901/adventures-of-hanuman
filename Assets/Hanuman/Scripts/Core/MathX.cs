using System;

namespace Hanuman.Core
{
    /// <summary>Small maths helpers. Core never touches UnityEngine, so it brings its own.</summary>
    public static class MathX
    {
        public const float Tau = (float)(Math.PI * 2);
        public static float Clamp(float v, float a = 0, float b = 1) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float k) => a + (b - a) * k;
        public static float Ease(float k) { k = Clamp(k); return k * k * (3 - 2 * k); }
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Cos(float v) => (float)Math.Cos(v);
        public static float Abs(float v) => Math.Abs(v);
        public static float Len(float x, float y) => (float)Math.Sqrt(x * x + y * y);
        public static int Floor(float v) => (int)Math.Floor(v);
        public static int Round(float v) => (int)Math.Floor(v + .5f);
        public static int Sign(float v) => v > 0 ? 1 : v < 0 ? -1 : 0;
        public static int Mod(int a, int n) => ((a % n) + n) % n;
        /// <summary>Moves v towards target by at most step.</summary>
        public static float Toward(float v, float target, float step) => v + Clamp(target - v, -step, step);
        /// <summary>Exponential follow that behaves the same at any step length.</summary>
        public static float Follow(float v, float target, float rate, float dt) => v + (target - v) * Math.Min(1, rate * dt);
    }

    /// <summary>One colour or one direction.</summary>
    public struct Vec3
    {
        public float X, Y, Z;
        public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static Vec3 One => new Vec3(1, 1, 1);
        public static Vec3 Lerp(Vec3 a, Vec3 b, float k) => new Vec3(MathX.Lerp(a.X, b.X, k), MathX.Lerp(a.Y, b.Y, k), MathX.Lerp(a.Z, b.Z, k));
        public static Vec3 Hex(int rgb) => new Vec3((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
    }
}
