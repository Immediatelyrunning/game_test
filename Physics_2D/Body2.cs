#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 刚体基类（扩展点）。
    /// 注意：Body2 刻意不继承 Base_class —— 每个碰撞箱都注册进 Object_manager 会被
    /// 并行 runner 空转 Update。只有 PhysicsWorld2D 是 Base_class，刚体是纯数据。
    /// </summary>
    public abstract class Body2
    {
        static int _nextId;
        public int Id { get; } = ++_nextId;
        public BodyType2 Type { get; }
        public object? Tag { get; set; }
        /// <summary>由 PhysicsWorld2D.Add 注入，供 OnPostStep 里做射线 / 查询；Remove 时清空。</summary>
        internal Physics_world_2D? World;

        // ---- 状态（Position 是质心世界坐标）----
        /// <summary>
        /// Velocity为刚体的速度，单位为像素/秒。它是由物理引擎计算得出的（下一帧运动的像素值，计算公式position+=velocity*dt）
        /// </summary>
        public Vector2 Position, PrevPosition, Velocity;
        public float Angle, PrevAngle, AngularVelocity;
        public Vector2 Force;
        public float Torque;

        // ---- 质量属性 ----
        public float Mass, InvMass, Inertia, InvInertia;
        public bool FixedRotation;

        // ---- 调参 ----
        public float GravityScale = 1f;
        public float LinearDamping = 0.02f;
        public float AngularDamping = 0.06f;
        public Material2 Material = Material2.Default;

        // ---- 休眠 ----
        public bool Awake = true, AllowSleep = true;
        public float SleepTime;

        // ---- 形状与宽相 ----
        public readonly List<Shape2> Shapes = new List<Shape2>();
        public Aabb2 Aabb, FatAabb;

        /// <summary>
        /// 【世界矩形描述】由 Aabb 转出的 RectangleF，渲染层可直接 g.FillRectangle(brush, body.Rect)。
        /// 注意：刚体旋转后这是外接 AABB，不是真实四边形；要画得与碰撞一致请用
        /// ((RectangleFShape)body.Shapes[0]).WorldCorners 配合 DrawPolygon。
        /// </summary>
        public RectangleF Rect => new RectangleF(Aabb.Min.X, Aabb.Min.Y,
                                                 Aabb.Max.X - Aabb.Min.X,
                                                 Aabb.Max.Y - Aabb.Min.Y);

        /// <summary>
        /// 【局部矩形描述】单矩形刚体返回它的局部 RectangleF（相对质心），
        /// 圆 / 任意多边形 / 复合刚体返回 null。编辑器里改尺寸用这个。
        /// </summary>
        public RectangleF? LocalRect =>
            Shapes.Count == 1 && Shapes[0] is RectangleFShape r ? r.LocalRect : (RectangleF?)null;

        /// <summary>该刚体的形状是否由 RectangleF 描述。</summary>
        public bool HasRectangle => Shapes.Count == 1 && Shapes[0] is RectangleFShape;

        protected Body2(Vector2 position, float angle, BodyType2 type)
        {
            Position = PrevPosition = position;
            Angle = PrevAngle = angle;
            Type = type;
            InvMass = InvInertia = 0f;
            Awake = type != BodyType2.Static;
        }

        public bool IsDynamic => Type == BodyType2.Dynamic;

        public Body2 AddShape(Shape2 s)
        {
            Shapes.Add(s);
            Material = s.Material;          // 体级默认值；实际接触材质仍以形状为准
            RebuildMass();
            UpdateTransform();
            return this;
        }

        /// <summary>
        /// 直接用一个【局部】RectangleF 给刚体加形状（相对质心）。
        /// 常用写法：body.AddRectangle(RectangleFShape.Centered(w, h))。
        /// 若手上是世界矩形，请用 PhysicsWorld2D.AddRect / AddStaticRect 或本类的 SetRect。
        /// </summary>
        public Body2 AddRectangle(RectangleF localRect, Material2? mat = null) =>
            AddShape(new RectangleFShape(localRect, mat ?? Material));

        /// <summary>按宽高加一个居中矩形，最省事的写法。</summary>
        public Body2 AddRectangle(float w, float h, Material2? mat = null) =>
            AddRectangle(RectangleFShape.Centered(w, h), mat);

        /// <summary>
        /// 用【世界】RectangleF 重设单矩形刚体的位置与尺寸。
        /// 会重建形状并重算质量/惯量，改完不需要再手动调 RebuildMass。
        /// </summary>
        public void SetRect(RectangleF worldRect)
        {
            if (Shapes.Count != 1 || !(Shapes[0] is RectangleFShape))
                throw new InvalidOperationException("SetRect 只适用于单个 RectangleFShape 刚体");
            var mat = Shapes[0].Material;
            Position = new Vector2(worldRect.X + worldRect.Width / 2f,
                                   worldRect.Y + worldRect.Height / 2f);
            Shapes[0] = new RectangleFShape(
                RectangleFShape.Centered(worldRect.Width, worldRect.Height), mat);
            RebuildMass();
            UpdateTransform();
            Wake();
        }

        /// <summary>把多形状复合体的质心归一到 Position，并按平行轴定理累加转动惯量。</summary>
        public void RebuildMass()
        {
            if (!IsDynamic)
            {
                Mass = 0f; InvMass = 0f; Inertia = 0f; InvInertia = 0f;
                return;
            }
            float m = 0f;
            Vector2 c = Vector2.Zero;
            foreach (var s in Shapes) { m += s.Mass; c += s.Centroid * s.Mass; }
            if (m <= 0f) { Mass = 0f; InvMass = 0f; Inertia = 0f; InvInertia = 0f; return; }
            c /= m;
            foreach (var s in Shapes) s.Shift(-c);       // 局部原点 = 刚体质心

            float I = 0f;
            foreach (var s in Shapes)
                I += s.Inertia + s.Mass * s.Centroid.LengthSquared();
            Mass = m; InvMass = 1f / m;
            Inertia = I;
            InvInertia = FixedRotation || I <= 0f ? 0f : 1f / I;
            if (FixedRotation) AngularVelocity = 0f;
        }

        public void ApplyForce(Vector2 f, Vector2 worldPoint)
        {
            if (!IsDynamic) return;
            Force += f;
            Torque += V2.Cross(worldPoint - Position, f);
            Wake();
        }
        public void ApplyImpulse(Vector2 impulse, Vector2 r)
        {
            if (!IsDynamic) return;
            Velocity += impulse * InvMass;
            if (!FixedRotation) AngularVelocity += InvInertia * V2.Cross(r, impulse);
        }
        public void SetVelocity(Vector2 v, float w = 0f)
        {
            Velocity = v; AngularVelocity = FixedRotation ? 0f : w; Wake();
        }
        public void Wake()
        {
            if (Type == BodyType2.Static) return;
            Awake = true; SleepTime = 0f;
        }
        public void Sleep()
        {
            Awake = false; SleepTime = 0f;
            Velocity = Vector2.Zero; AngularVelocity = 0f;
            Force = Vector2.Zero; Torque = 0f;
        }

        public void UpdateTransform()
        {
            var t = new Transform2(Position, Angle);
            Aabb = Shapes.Count == 0 ? new Aabb2(Position, Position) : Shapes[0].ComputeAabb(t);
            for (int i = 1; i < Shapes.Count; i++) Aabb = Aabb2.Union(Aabb, Shapes[i].ComputeAabb(t));
            float size = MathF.Max(Aabb.Max.X - Aabb.Min.X, Aabb.Max.Y - Aabb.Min.Y);
            // fat AABB：小幅位移不重排；再按「本帧预计位移」外扩，避免高速体被宽相漏掉
            float travel = Velocity.Length() / 60f;
            float margin = 0.08f * size + 0.5f + travel * 1.5f
                         + (Type == BodyType2.Kinematic ? 16f : 0f);
            FatAabb = Aabb.Fatten(margin);
            foreach (var s in Shapes) s.UpdateWorld(t);
        }

        /// <summary>渲染插值：避免固定步长与刷新率不一致时的抖动。</summary>
        public Vector2 Interpolated(float alpha) => Vector2.Lerp(PrevPosition, Position, alpha);
        public float InterpolatedAngle(float alpha) => PrevAngle + (Angle - PrevAngle) * alpha;

        // ---- 生命周期钩子（扩展点）----
        public virtual void OnPreStep(float dt) { }
        public virtual void OnPostStep(float dt) { }
        public virtual void OnContact(Contact2 c) { }
    }
}
