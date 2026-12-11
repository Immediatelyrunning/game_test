#nullable enable
using System;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>刚性距离关节（软绳 / 摆锤的最简形式）。</summary>
    public sealed class DistanceJoint2 : IJoint2
    {
        public Body2 A { get; }
        public Body2 B { get; }
        public Vector2 LocalA, LocalB;
        public float Length;
        Vector2 _rA, _rB, _n;
        float _mass, _bias;

        public DistanceJoint2(Body2 a, Vector2 la, Body2 b, Vector2 lb)
        {
            A = a; B = b; LocalA = la; LocalB = lb;
            Length = (b.Position + lb - a.Position - la).Length();
        }
        public void Prepare(float dt)
        {
            _rA = V2.Rotate(LocalA, A.Angle); _rB = V2.Rotate(LocalB, B.Angle);
            Vector2 d = (B.Position + _rB) - (A.Position + _rA);
            float dist = d.Length();
            _n = dist > 1e-8f ? d / dist : new Vector2(1f, 0f);
            float rnA = V2.Cross(_rA, _n), rnB = V2.Cross(_rB, _n);
            float k = A.InvMass + B.InvMass + rnA * rnA * A.InvInertia + rnB * rnB * B.InvInertia;
            _mass = k > 0f ? 1f / k : 0f;
            _bias = -0.2f / dt * (dist - Length);
            A.Wake(); B.Wake();
        }
        public void SolveVelocity()
        {
            Vector2 dv = (B.Velocity + V2.Cross(B.AngularVelocity, _rB))
                       - (A.Velocity + V2.Cross(A.AngularVelocity, _rA));
            float cdot = Vector2.Dot(dv, _n);
            float lambda = -_mass * (cdot + _bias);
            Vector2 P = lambda * _n;
            A.ApplyImpulse(-P, _rA); B.ApplyImpulse(P, _rB);
        }
        public bool SolvePosition()
        {
            _rA = V2.Rotate(LocalA, A.Angle); _rB = V2.Rotate(LocalB, B.Angle);
            Vector2 d = (B.Position + _rB) - (A.Position + _rA);
            float dist = d.Length();
            float C = dist - Length;
            if (MathF.Abs(C) < 0.01f) return true;
            Vector2 n = dist > 1e-8f ? d / dist : new Vector2(1f, 0f);
            float k = A.InvMass + B.InvMass;
            if (k <= 0f) return true;
            Vector2 corr = n * (0.3f * C / k);
            A.Position -= corr * A.InvMass;
            B.Position += corr * B.InvMass;
            return false;
        }
    }
}
