#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 持久接触对：缓存跨帧的累积冲量（warm starting），是堆叠稳定的核心。
    /// 接触材质取形状级别的 Material2，因此地面与弹球可以各自独立。
    /// </summary>
    public sealed class Contact2
    {
        public Body2 A = null!, B = null!;
        public Shape2 ShapeA = null!, ShapeB = null!;
        public Manifold2 Manifold = new Manifold2 { Count = 0 };
        public bool Touching, WasTouching, Enabled = true;
        public float Friction, Restitution;

        /// <summary>用特征 id 把上一帧的累积冲量搬到新流形 —— 堆叠稳定的关键。</summary>
        public void Refresh(Manifold2 fresh)
        {
            var old = new Dictionary<int, (float pn, float pt)>();
            for (int i = 0; i < Manifold.Count; i++)
            {
                var p = Manifold.Points[i];
                old[p.Id] = (p.Pn, p.Pt);
            }
            for (int i = 0; i < fresh.Count; i++)
                if (old.TryGetValue(fresh.Points[i].Id, out var v))
                { fresh.Points[i].Pn = v.pn; fresh.Points[i].Pt = v.pt; }

            WasTouching = Touching;
            Touching = fresh.Count > 0;
            Manifold = fresh;
            // 材质归属 fixture（形状），不是 body —— 地面用 Ground、球用 Bouncy 才能各自生效
            Friction = MathF.Sqrt(MathF.Max(0f, ShapeA.Material.Friction) * MathF.Max(0f, ShapeB.Material.Friction));
            Restitution = MathF.Max(ShapeA.Material.Restitution, ShapeB.Material.Restitution);

            Vector2 n = fresh.Normal, t = V2.Right(n);
            for (int i = 0; i < fresh.Count; i++)
            {
                var p = fresh.Points[i];
                p.RA = p.Point - A.Position;
                p.RB = p.Point - B.Position;
                float rnA = V2.Cross(p.RA, n), rnB = V2.Cross(p.RB, n);
                float kn = A.InvMass + B.InvMass + rnA * rnA * A.InvInertia + rnB * rnB * B.InvInertia;
                p.MassNormal = kn > 0f ? 1f / kn : 0f;
                float rtA = V2.Cross(p.RA, t), rtB = V2.Cross(p.RB, t);
                float kt = A.InvMass + B.InvMass + rtA * rtA * A.InvInertia + rtB * rtB * B.InvInertia;
                p.MassTangent = kt > 0f ? 1f / kt : 0f;
            }
        }

        /// <summary>预热：把上一帧的冲量先施加一次，让静止堆叠从第一帧就"顶得住"。</summary>
        public void WarmStart(Vector2 t)
        {
            Vector2 n = Manifold.Normal;
            for (int i = 0; i < Manifold.Count; i++)
            {
                var p = Manifold.Points[i];
                Vector2 P = p.Pn * n + p.Pt * t;
                A.ApplyImpulse(-P, p.RA);
                B.ApplyImpulse(P, p.RB);
            }
        }

        public void SolveVelocity(Vector2 t)
        {
            Vector2 n = Manifold.Normal;
            for (int i = 0; i < Manifold.Count; i++)
            {
                var p = Manifold.Points[i];
                // ---- 法向 ----
                Vector2 dv = (B.Velocity + V2.Cross(B.AngularVelocity, p.RB))
                           - (A.Velocity + V2.Cross(A.AngularVelocity, p.RA));
                float vn = Vector2.Dot(dv, n);
                float dPn = p.MassNormal * (-vn + p.Bias + p.Bounce);
                float old = p.Pn;
                p.Pn = MathF.Max(old + dPn, 0f);          // 只允许推开，不允许拉回
                dPn = p.Pn - old;
                Vector2 Pn = dPn * n;
                A.ApplyImpulse(-Pn, p.RA); B.ApplyImpulse(Pn, p.RB);

                // ---- 切向（Coulomb 摩擦锥 |Pt| ≤ μ·Pn）----
                dv = (B.Velocity + V2.Cross(B.AngularVelocity, p.RB))
                   - (A.Velocity + V2.Cross(A.AngularVelocity, p.RA));
                float vt = Vector2.Dot(dv, t);
                float dPt = p.MassTangent * (-vt);
                float maxPt = Friction * p.Pn;
                float oldT = p.Pt;
                p.Pt = V2.Clamp(oldT + dPt, -maxPt, maxPt);
                dPt = p.Pt - oldT;
                Vector2 Pt = dPt * t;
                A.ApplyImpulse(-Pt, p.RA); B.ApplyImpulse(Pt, p.RB);
            }
        }

        /// <summary>Baumgarte 穿透偏置 + 速度阈值恢复系数，每个子步算一次。</summary>
        public void PrepareBias(float invDt, float baumgarte, float slop, float restitutionThreshold)
        {
            Vector2 n = Manifold.Normal;
            for (int i = 0; i < Manifold.Count; i++)
            {
                var p = Manifold.Points[i];
                p.Bias = -baumgarte * invDt * MathF.Min(0f, p.Separation + slop);
                Vector2 dv = (B.Velocity + V2.Cross(B.AngularVelocity, p.RB))
                           - (A.Velocity + V2.Cross(A.AngularVelocity, p.RA));
                float vn = Vector2.Dot(dv, n);
                p.Bounce = vn < -restitutionThreshold ? -Restitution * vn : 0f;
            }
        }
    }
}
