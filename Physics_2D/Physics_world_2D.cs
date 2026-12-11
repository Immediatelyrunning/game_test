#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using game_test.Base_class_floder;

namespace game_test.Physics_2D
{
    /// <summary>
    /// 物理世界：唯一的驱动者。
    /// 继承 Base_class → 构造时注册进 Object_manager，
    /// Object_parallel_runner 每帧调 Update(dt) == Step(dt)。也可自己手动调 Step。
    /// 二选一，别双跑。
    /// </summary>
    public sealed class Physics_world_2D : Base_class
    {
        // ---- 全局参数（量纲：像素 / 秒）----
        public Vector2 Gravity = new Vector2(0f, 980f);
        public const float FixedDt = 1f / 120f;
        public int MaxSubSteps = 5;
        public int VelocityIterations = 8;
        public int PositionIterations = 3;
        public float Baumgarte = 0.22f;
        public float PenetrationSlop = 0.5f;       // 像素
        public float RestitutionThreshold = 10f;   // px/s，低于此不弹
        public float LinSleepTol = 8f, AngSleepTol = 0.15f, SleepDelay = 0.5f;
        public bool AllowSleep = true;
        public IContactListener2? Listener;

        /// <summary>
        /// 每帧 Step 开头（所有固定子步之前）回调一次，运行在物理 worker 线程上。
        /// 这里增删刚体绝对安全（不在 Simulate 的遍历中），用于：
        /// 消费输入意图、按角色位置同步区块加载/卸载并注册/移除静态体。
        /// </summary>
        public Action? BeforeStep;

        /// <summary>
        /// 每帧（所有固定子步跑完）回调一次。相机 / Invalidate 挂这里，
        /// 保证「物理先写完、渲染后读」。同样在 worker 线程上，
        /// 跨线程碰 WinForms 控件请自行 BeginInvoke。
        /// </summary>
        public Action? AfterStep;

        public readonly CollisionRegistry Algorithms = new CollisionRegistry();
        public readonly List<Body2> Bodies = new List<Body2>();
        public readonly List<IJoint2> Joints = new List<IJoint2>();

        // key =(BodyA.Id, ShapeIndexA, BodyB.Id, ShapeIndexB)，复合刚体的每对 fixture 独立缓存
        readonly Dictionary<(int, int, int, int), Contact2> _contacts = new();
        readonly HashSet<(int, int, int, int)> _activePairs = new();
        readonly List<Contact2> _live = new();
        double _accumulator;
        public float Alpha { get; private set; }   // 渲染插值系数 [0,1]

        public Physics_world_2D()
        {
            Algorithms.Register(ShapeKind.Circle, ShapeKind.Circle, new CircleCircleAlgorithm());
            Algorithms.Register(ShapeKind.Circle, ShapeKind.Polygon, new CirclePolygonAlgorithm());
            Algorithms.Register(ShapeKind.Polygon, ShapeKind.Polygon, new PolygonPolygonAlgorithm());
        }

        public Body2 Add(Body2 b)
        {
            Bodies.Add(b);
            b.World = this;
            b.UpdateTransform();
            return b;
        }
        public void Remove(Body2 b)
        {
            Bodies.Remove(b);
            b.World = null;
            foreach (var key in new List<(int, int, int, int)>(_contacts.Keys))
                if (key.Item1 == b.Id || key.Item3 == b.Id) _contacts.Remove(key);
        }
        public void AddJoint(IJoint2 j) { Joints.Add(j); j.A.Wake(); j.B.Wake(); }

        // ---- 工厂：直接吃【世界】RectangleF，最贴合项目里 Collider / Block 的用法 ----
        /// <summary>世界矩形 → 静止体。可直接传 Collider.Collider_rectangle / Block.Block_restangle。</summary>
        public StaticBody2 AddStaticRect(RectangleF worldRect, Material2? mat = null, float angle = 0f)
        {
            var local = RectangleFShape.FromWorld(worldRect, out var center);
            return (StaticBody2)Add(new StaticBody2(center, angle)
                .AddShape(new RectangleFShape(local, mat ?? Material2.Ground)));
        }

        /// <summary>世界矩形 → 动力学体（Position 自动取矩形中心）。</summary>
        public DynamicBody2 AddRect(RectangleF worldRect, Material2? mat = null, float angle = 0f)
        {
            var local = RectangleFShape.FromWorld(worldRect, out var center);
            return (DynamicBody2)Add(new DynamicBody2(center, angle)
                .AddShape(new RectangleFShape(local, mat ?? Material2.Default)));
        }

        // ---- 工厂：直接吃项目里已有的 Base_block / Platform 尺寸 ----
        public StaticBody2 AddGround(Vector2 center, float w, float h, Material2? mat = null) =>
            (StaticBody2)Add(new StaticBody2(center).AddShape(PolygonShape.Box(w, h, mat ?? Material2.Ground)));
        public DynamicBody2 AddBox(Vector2 pos, float w, float h, Material2? mat = null, float angle = 0f) =>
            (DynamicBody2)Add(new DynamicBody2(pos, angle).AddShape(PolygonShape.Box(w, h, mat ?? Material2.Default)));
        public DynamicBody2 AddCircle(Vector2 pos, float r, Material2? mat = null) =>
            (DynamicBody2)Add(new DynamicBody2(pos).AddShape(new CircleShape(r, mat ?? Material2.Default)));

        /// <summary>帧入口：由 Object_parallel_runner 调用，也可自己手动调。</summary>
        public override void Update(float Deltatime) => Step(Deltatime);

        public void Step(float rawDt)
        {
            BeforeStep?.Invoke();              // 帧首：输入意图 + 区块同步（此时可安全 Add/Remove）
            if (rawDt <= 0f) return;
            if (rawDt > 0.25f) rawDt = 0.25f;
            _accumulator += rawDt;
            int n = 0;
            while (_accumulator >= FixedDt && n++ < MaxSubSteps)
            {
                Simulate(FixedDt);
                _accumulator -= FixedDt;
            }
            if (n >= MaxSubSteps) _accumulator = 0;       // 防死亡螺旋
            Alpha = (float)(_accumulator / FixedDt);
            AfterStep?.Invoke();                           // 每帧一次，物理已全部结算完
        }

        void Simulate(float dt)
        {
            // ① 帧初：保存插值用的上一状态 + 生命周期钩子
            foreach (var b in Bodies)
            {
                b.PrevPosition = b.Position; b.PrevAngle = b.Angle;
                b.OnPreStep(dt);
            }

            // ② 力 → 速度（半隐式欧拉），并更新世界变换 / fat AABB
            foreach (var b in Bodies)
            {
                if (!b.IsDynamic || !b.Awake) { b.Force = Vector2.Zero; b.Torque = 0f; continue; }
                b.Velocity += (Gravity * b.GravityScale + b.Force * b.InvMass) * dt;
                if (!b.FixedRotation) b.AngularVelocity += b.Torque * b.InvInertia * dt;
                b.Velocity *= 1f / (1f + dt * b.LinearDamping);
                b.AngularVelocity *= 1f / (1f + dt * b.AngularDamping);
                b.Force = Vector2.Zero; b.Torque = 0f;
            }
            foreach (var b in Bodies) b.UpdateTransform();

            // ③ 宽相：Sweep & Prune（帧间近似有序 → 插入排序接近 O(n)）
            var pairs = BroadPhase();

            // ④ 窄相：生成流形、继承上一帧冲量、发 Begin/End 事件
            BuildContacts(pairs);
            WakeIslands();

            // ⑤ 约束准备 + 预热
            foreach (var j in Joints) j.Prepare(dt);
            foreach (var c in _live)
            {
                if (!c.Enabled) continue;
                c.PrepareBias(1f / dt, Baumgarte, PenetrationSlop, RestitutionThreshold);
                c.WarmStart(V2.Right(c.Manifold.Normal));
                Listener?.PreSolve(c);
                c.A.OnContact(c); c.B.OnContact(c);
            }

            // ⑥ 速度迭代：关节 + 顺序冲量（法向 → 摩擦）
            for (int it = 0; it < VelocityIterations; it++)
            {
                foreach (var j in Joints) j.SolveVelocity();
                foreach (var c in _live)
                    if (c.Enabled) c.SolveVelocity(V2.Right(c.Manifold.Normal));
            }

            // ⑦ 位置积分
            foreach (var b in Bodies)
            {
                if (!b.IsDynamic || !b.Awake) continue;
                b.Position += b.Velocity * dt;
                if (!b.FixedRotation) b.Angle += b.AngularVelocity * dt;
            }
            foreach (var b in Bodies) b.UpdateTransform();

            // ⑧ 位置修正：重新窄相取当前穿透，按 invMass 比例分离
            for (int it = 0; it < PositionIterations; it++)
            {
                bool clean = true;
                foreach (var j in Joints) if (!j.SolvePosition()) clean = false;
                foreach (var c in _live) if (c.Enabled && !SolvePosition(c)) clean = false;
                if (clean) break;
            }
            foreach (var b in Bodies) b.UpdateTransform();

            // ⑨ 事件 / 休眠 / 帧末钩子
            foreach (var c in _live) { Listener?.PostSolve(c); }
            UpdateSleep(dt);
            foreach (var b in Bodies) b.OnPostStep(dt);
        }

        /// <summary>SAP：按 fat AABB 的 MinX 排序后扫掠，只保留「至少一方动态且醒着」的对。</summary>
        List<(Body2 A, Body2 B, int IA, int IB)> BroadPhase()
        {
            var sorted = new List<Body2>(Bodies);
            for (int i = 1; i < sorted.Count; i++)       // 插入排序，帧间几乎有序
            {
                var cur = sorted[i]; int j = i - 1;
                while (j >= 0 && sorted[j].FatAabb.MinX > cur.FatAabb.MinX)
                { sorted[j + 1] = sorted[j]; j--; }
                sorted[j + 1] = cur;
            }
            var res = new List<(Body2 A, Body2 B, int IA, int IB)>();
            for (int i = 0; i < sorted.Count; i++)
            {
                var a = sorted[i];
                for (int j = i + 1; j < sorted.Count && sorted[j].FatAabb.MinX <= a.FatAabb.MaxX; j++)
                {
                    var b = sorted[j];
                    if (!a.IsDynamic && !b.IsDynamic) continue;       // 静/运动学之间无需解算
                    if (!a.FatAabb.Overlaps(b.FatAabb)) continue;
                    if (!a.Awake && !b.Awake) continue;
                    if (!a.Aabb.Overlaps(b.Aabb)) continue;
                    for (int ia = 0; ia < a.Shapes.Count; ia++)
                        for (int ib = 0; ib < b.Shapes.Count; ib++)
                            res.Add((a, b, ia, ib));
                }
            }
            return res;
        }

        void BuildContacts(List<(Body2 A, Body2 B, int IA, int IB)> pairs)
        {
            _activePairs.Clear(); _live.Clear();
            foreach (var (a, b, ia, ib) in pairs)
            {
                // 统一 A/B 顺序，保证 key 与法线方向跨帧稳定；形状索引跟着一起换
                bool swap = a.Id > b.Id;
                Body2 A = swap ? b : a, B = swap ? a : b;
                int iA = swap ? ib : ia, iB = swap ? ia : ib;
                var key = (A.Id, iA, B.Id, iB);
                Shape2 SA = A.Shapes[iA], SB = B.Shapes[iB];

                var ta = new Transform2(A.Position, A.Angle);
                var tb = new Transform2(B.Position, B.Angle);
                // Collide 内部按 (小 Kind, 大 Kind) 查表并在必要时翻转法线，
                // 返回的 Normal 恒为「第一个参数 → 第二个参数」= A → B，这里绝不能再换形状。
                bool hit = NarrowPhase2.Collide(SA, ta, SB, tb, Algorithms, out var mf)
                           && mf.Count > 0;

                if (!hit)
                {
                    if (_contacts.TryGetValue(key, out var dead) && dead.WasTouching)
                        Listener?.EndContact(dead);
                    _contacts.Remove(key);
                    continue;
                }

                _activePairs.Add(key);
                if (!_contacts.TryGetValue(key, out var c))
                {
                    c = new Contact2 { A = A, B = B, ShapeA = SA, ShapeB = SB };
                    _contacts[key] = c;
                }
                c.Refresh(mf);
                if (c.Touching && !c.WasTouching) Listener?.BeginContact(c);
                if (c.Touching) _live.Add(c);
                else _contacts.Remove(key);
            }
            // 本帧完全没被宽相命中的旧对 → End
            foreach (var key in new List<(int, int, int, int)>(_contacts.Keys))
                if (!_activePairs.Contains(key))
                {
                    var c = _contacts[key];
                    if (c.WasTouching) Listener?.EndContact(c);
                    _contacts.Remove(key);
                }
        }

        /// <summary>接触图上的唤醒传播：一个醒着的动态体会把睡着的一串都带醒。</summary>
        void WakeIslands()
        {
            var adj = new Dictionary<int, List<int>>();
            foreach (var c in _live)
            {
                if (!adj.ContainsKey(c.A.Id)) adj[c.A.Id] = new List<int>();
                if (!adj.ContainsKey(c.B.Id)) adj[c.B.Id] = new List<int>();
                adj[c.A.Id].Add(c.B.Id); adj[c.B.Id].Add(c.A.Id);
            }
            var byId = new Dictionary<int, Body2>();
            foreach (var b in Bodies) byId[b.Id] = b;
            var queue = new Queue<int>(); var seen = new HashSet<int>();
            foreach (var b in Bodies)
                if (b.Awake && b.IsDynamic && adj.ContainsKey(b.Id)) { queue.Enqueue(b.Id); seen.Add(b.Id); }
            while (queue.Count > 0)
            {
                int id = queue.Dequeue();
                foreach (int nb in adj[id])
                {
                    if (seen.Contains(nb)) continue;
                    seen.Add(nb);
                    if (byId.TryGetValue(nb, out var body) && body.Type != BodyType2.Static)
                    { body.Wake(); queue.Enqueue(nb); }
                }
            }
        }

        /// <summary>分离式位置修正：比纯 Baumgarte 更不容易"沉进地面"。</summary>
        bool SolvePosition(Contact2 c)
        {
            var ta = new Transform2(c.A.Position, c.A.Angle);
            var tb = new Transform2(c.B.Position, c.B.Angle);
            if (!NarrowPhase2.Collide(c.ShapeA, ta, c.ShapeB, tb, Algorithms, out var mf) || mf.Count == 0)
                return true;
            float worst = 0f;
            for (int i = 0; i < mf.Count; i++) worst = MathF.Min(worst, mf.Points[i].Separation);
            float C = -worst - PenetrationSlop;
            if (C <= 0f) return true;
            float k = c.A.InvMass + c.B.InvMass;
            if (k <= 0f) return true;
            Vector2 corr = mf.Normal * (0.35f * C / k);
            c.A.Position -= corr * c.A.InvMass;
            c.B.Position += corr * c.B.InvMass;
            return false;
        }

        void UpdateSleep(float dt)
        {
            if (!AllowSleep) return;
            foreach (var b in Bodies)
            {
                if (!b.IsDynamic || !b.AllowSleep) continue;
                bool slow = b.Velocity.LengthSquared() < LinSleepTol * LinSleepTol
                         && (b.FixedRotation || b.AngularVelocity * b.AngularVelocity < AngSleepTol * AngSleepTol);
                b.SleepTime = slow ? b.SleepTime + dt : 0f;
                if (b.SleepTime >= SleepDelay) b.Sleep();
            }
        }

        // ---- 查询 ----
        public RayHit2 RayCast(Vector2 origin, Vector2 dir, float maxDist = 10000f)
        {
            Vector2 d = V2.SafeNormalize(dir);
            Vector2 end = origin + d * maxDist;
            var rayBox = new Aabb2(Vector2.Min(origin, end), Vector2.Max(origin, end));
            float best = maxDist; Body2? hitBody = null; Shape2? hitShape = null; Vector2 hitN = default;
            foreach (var b in Bodies)
            {
                if (!b.Aabb.Overlaps(rayBox)) continue;
                var t = new Transform2(b.Position, b.Angle);
                foreach (var s in b.Shapes)
                {
                    if (!s.ComputeAabb(t).Overlaps(rayBox)) continue;
                    if (!s.RayCast(origin, d, best, t, out float tt, out var n)) continue;
                    if (tt >= best) continue;
                    best = tt; hitBody = b; hitShape = s; hitN = n;
                }
            }
            if (hitBody == null) return default;
            return new RayHit2(hitBody, hitShape, origin + d * best, hitN, best / maxDist);
        }

        public List<Body2> QueryAabb(in Aabb2 area)
        {
            var r = new List<Body2>();
            foreach (var b in Bodies) if (b.Aabb.Overlaps(area)) r.Add(b);
            return r;
        }
        public Body2? QueryPoint(Vector2 p)
        {
            foreach (var b in Bodies)
            {
                if (!b.Aabb.Contains(p)) continue;
                var t = new Transform2(b.Position, b.Angle);
                Vector2 lp = t.ToLocal(p);
                foreach (var s in b.Shapes)
                {
                    if (s is CircleShape c && (lp - c.LocalCenter).LengthSquared() <= c.Radius * c.Radius) return b;
                    // RectangleFShape 与 PolygonShape 共用同一份世界顶点/法线代理
                    var poly = s.AsConvexPolygon();
                    if (poly == null) continue;
                    poly.UpdateWorld(t);
                    bool inside = true;
                    for (int i = 0; i < poly.Count; i++)
                        if (Vector2.Dot(poly.WorldNormals[i], p - poly.WorldVerts[i]) > 0f) { inside = false; break; }
                    if (inside) return b;
                }
            }
            return null;
        }
    }
}
