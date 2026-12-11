# Physics2D 按类拆分说明（含 RectangleF 形状层）

本目录是 `Physics2D.cs` 的**按类拆分结果**，命名空间统一为 `game_test.Physics_2D`。
本轮新增了 **`RectangleFShape`**：物理体可以直接用 `RectangleF` 拥有形状、直接把项目里
`Collider.Collider_rectangle` / `Block.Block_restangle` 喂进来，渲染层也能 `g.FillRectangle(brush, body.Rect)`。

## 替换方式

1. 把整个 `Physics2D/` 目录加入项目（.NET SDK 风格项目会自动包含所有 `.cs`，旧式 csproj 需手动「添加现有项」）。
2. **删除原来那个单文件 `Physics2D.cs`**——它和本目录是同一套类型，同时编译会报重复定义。
3. 上级目录的 `Physics2D_Demo.cs`（`game_test.Demo` 命名空间）**一行都不用改**，`using game_test.Physics_2D;` 照常生效；`2D刚体物理引擎说明.md` 里的接口说明也继续适用。
4. 每个文件顶部都独立写了 `#nullable enable`，不依赖项目级 nullable 设置；编译顺序无关，C# 是全项目一起编译。
5. `RectangleF_使用示例.cs` 是**可选示例**（零外部依赖，可编译），不需要可直接删。

## 先说清楚：为什么 RectangleF 不能直接当物理形状

`RectangleF` 是**轴对齐**矩形，只有 `X/Y/W/H`；刚体有 `Angle`，旋转后真实形状是 OBB，一个 RectangleF 装不下。
所以拆成两层：

| | 用什么 | 作用 |
|---|---|---|
| 描述 / 渲染 / 编辑器 | `RectangleF` | `LocalRect`（局部，相对质心）、`WorldRect` / `body.Rect`（世界 AABB） |
| 物理判定 | 4 顶点 + 外法线的凸多边形 | SAT / 裁剪、接触点、warm starting |

`RectangleFShape` 内部缓存一个**复用的** `PolygonShape` 代理，局部几何与 `LocalRect` 严格同步（`Shift` 时一起挪）。
`NarrowPhase2.Collide` 在查表前把可归一化的形状换成代理，于是：

- `(Rectangle, Rectangle)` → 两个都变 `Polygon` → `PolygonPolygonAlgorithm`
- `(Circle, Rectangle)` → `Rectangle` 变 `Polygon` → `CirclePolygonAlgorithm`
- `(Rectangle, Circle)` → 内部 flip 后仍走 `CirclePolygonAlgorithm`，法线翻转回 A→B

**零新算法类、零每帧分配、接触点特征 Id 仍稳定**（warm starting 不受影响）。`ShapeKind.Rectangle` 只是个标记，
`CollisionRegistry` 依旧只注册三张表，`PhysicsWorld2D` 构造函数不用改。

> 旋转时的坑：`body.Rect` 是**外接 AABB**，会画得比真实物体大。要「画得和撞得一致」，
> 用 `((RectangleFShape)body.Shapes[0]).WorldCorners` 配 `g.DrawPolygon`。

## 唯一的三处结构性改名

原来三个碰撞算法是 `NarrowPhase2` 的嵌套类 `CC / CP / PP`，拆文件时提成了顶层类并改成可读名字：

| 原嵌套类 | 新文件 / 新类名 |
|---|---|
| `NarrowPhase2.CC` | `CircleCircleAlgorithm.cs` / `CircleCircleAlgorithm` |
| `NarrowPhase2.CP` | `CirclePolygonAlgorithm.cs` / `CirclePolygonAlgorithm` |
| `NarrowPhase2.PP` | `PolygonPolygonAlgorithm.cs` / `PolygonPolygonAlgorithm` |

## RectangleF 新增 / 改动的 API

**`Shape2`**（两个扩展钩子）

```csharp
public virtual RectangleF? AsRectangle() => null;        // 能用 RectangleF 描述则返回局部矩形
public virtual PolygonShape? AsConvexPolygon() => null;  // 复用的凸多边形代理，窄相归一化用
```

**`RectangleFShape`**

| 成员 | 说明 |
|---|---|
| `RectangleF LocalRect` | 局部矩形（相对质心） |
| `RectangleF WorldRect` | 世界 AABB，`UpdateWorld` 后有效 |
| `PointF[] WorldCorners` | 旋转后精确四角，顺时针 |
| `static RectangleF Centered(w,h)` | 生成居中局部矩形 |
| `static RectangleF FromWorld(worldRect, out center)` | 由世界矩形拆出中心 + 居中局部矩形 |

**`Body2`**

| 成员 | 说明 |
|---|---|
| `RectangleF Rect` | 世界轴对齐矩形，可直接渲染 |
| `RectangleF? LocalRect` | 单矩形刚体的局部描述，否则 null |
| `bool HasRectangle` | 是否由 RectangleF 描述 |
| `AddRectangle(RectangleF local, mat)` / `AddRectangle(w,h,mat)` | 用局部矩形加形状 |
| `SetRect(RectangleF world)` | 运行时重设位置+尺寸，自动重建质量/惯量 |

**`PhysicsWorld2D`**

| 成员 | 说明 |
|---|---|
| `AddStaticRect(RectangleF world, mat, angle)` | 世界矩形 → 静止体 |
| `AddRect(RectangleF world, mat, angle)` | 世界矩形 → 动力学体，Position 自动取中心 |
| `QueryPoint` | 已通过 `AsConvexPolygon()` 统一支持矩形点选 |

三种用法速查：

```csharp
// ① 最直观：手里是世界 RectangleF
var ground = world.AddStaticRect(new RectangleF(0, 680, 1280, 40));
var hero   = world.AddRect(new RectangleF(100, 100, 50, 50));
hero.FixedRotation = true; hero.RebuildMass();

// ② 接项目旧数据（Collider / Base_block 本来就是 RectangleF）
world.AddStaticRect(kv.Value.Block_restangle);
world.AddStaticRect(new RectangleF(b.position.X, b.position.Y,
                                   Base_block.width, Base_block.height));

// ③ 在已有刚体上挂形状（局部矩形）
var body = new DynamicBody2(new Vector2(300, 200))
    .AddRectangle(RectangleFShape.Centered(50, 50), Material2.Default);
body.SetRect(new RectangleF(400, 300, 80, 60));   // 改尺寸/位置

// 渲染
g.FillRectangle(brush, body.Rect);                 // 无旋转
g.DrawPolygon(pen, ((RectangleFShape)body.Shapes[0]).WorldCorners); // 有旋转
```

完整可编译示例见 `RectangleF_使用示例.cs`（`game_test.Physics_2D.Examples`）。

## 文件 ↔ 类型对照

### 0. 基础值类型与枚举

| 文件 | 类型 | 职责 |
|---|---|---|
| `V2.cs` | `V2` | 叉积、旋转、法线、归一化、Clamp |
| `Aabb2.cs` | `Aabb2` | 包围盒 / 相交 / 外扩 / 合并 |
| `Transform2.cs` | `Transform2` | 局部↔世界坐标变换 |
| `Material2.cs` | `Material2` | 密度 / 摩擦 / 弹性，带 4 个预设 |
| `BodyType2.cs` | `BodyType2` | Static / Dynamic / Kinematic |
| `ShapeKind.cs` | `ShapeKind` | Circle / Polygon / **Rectangle**，算法表分派键 |

### 1. 形状层

| 文件 | 类型 | 职责 |
|---|---|---|
| `Shape2.cs` | `Shape2` | **形状基类**，5 个抽象方法 + `AsRectangle` / `AsConvexPolygon` 两个钩子 |
| `CircleShape.cs` | `CircleShape` | 圆，质量/惯量/射线 |
| `PolygonShape.cs` | `PolygonShape` | 凸多边形，三角扇积分算质心惯量，自动修正顶点序；`AsConvexPolygon() => this` |
| **`RectangleFShape.cs`** | **`RectangleFShape`** | **RectangleF 描述的矩形，内嵌复用凸多边形代理，暴露 WorldRect / WorldCorners** |

### 2. 刚体层

| 文件 | 类型 | 职责 |
|---|---|---|
| `Body2.cs` | `Body2` | **刚体基类**，质量属性 / 力与冲量 / 休眠 / 插值 / 3 个钩子 + **Rect 系列 RectangleF 描述 API** |
| `StaticBody2.cs` | `StaticBody2` | 地面、墙 |
| `DynamicBody2.cs` | `DynamicBody2` | 角色、箱子、掉落物 |
| `KinematicBody2.cs` | `KinematicBody2` | 脚本驱动的移动平台，`MoveTo` |

### 3. 碰撞检测

| 文件 | 类型 | 职责 |
|---|---|---|
| `ContactPoint2.cs` | `ContactPoint2` | 接触点 + 累积冲量 Pn/Pt + 特征 Id |
| `Manifold2.cs` | `Manifold2` | 接触流形，Normal 恒为 A→B，最多 2 点 |
| `ICollisionAlgorithm.cs` | `ICollisionAlgorithm` | 算法接口，扩展点 |
| `CollisionRegistry.cs` | `CollisionRegistry` | `(KindA,KindB) → 算法` 双分派表 |
| `NarrowPhase2.cs` | `NarrowPhase2` | 统一入口，**先转凸多边形代理**，再交换形状 + 翻转法线 |
| `CircleCircleAlgorithm.cs` | `CircleCircleAlgorithm` | 圆-圆 |
| `CirclePolygonAlgorithm.cs` | `CirclePolygonAlgorithm` | 圆-凸多边形（含矩形代理） |
| `PolygonPolygonAlgorithm.cs` | `PolygonPolygonAlgorithm` | SAT + Sutherland–Hodgman 裁剪（含矩形代理） |

### 4. 求解层

| 文件 | 类型 | 职责 |
|---|---|---|
| `IContactListener2.cs` | `IContactListener2` | Begin / End / PreSolve / PostSolve |
| `Contact2.cs` | `Contact2` | warm starting、法向冲量 clamp≥0、Coulomb 摩擦锥、Baumgarte 偏置 |
| `IJoint2.cs` | `IJoint2` | 约束接口，扩展点 |
| `DistanceJoint2.cs` | `DistanceJoint2` | 距离关节 / 摆锤 |

### 5. 查询与世界

| 文件 | 类型 | 职责 |
|---|---|---|
| `RayHit2.cs` | `RayHit2` | 射线命中结果 |
| `PhysicsWorld2D.cs` | `PhysicsWorld2D` | **唯一驱动者**：固定步长、SAP 宽相、接触缓存、迭代求解、休眠、查询 + **AddRect / AddStaticRect**。`Base_class` 子类 |

### 6. 可选示例

| 文件 | 类型 | 职责 |
|---|---|---|
| `RectangleF_使用示例.cs` | `RectangleFExamples` | 建场景 / 接旧 Collider / 改尺寸 / 渲染 / 调试描述，零外部依赖 |

共 **29 个 `.cs`**（28 个引擎文件 + 1 个可选示例），每个文件一个顶层类型。

## 依赖方向（无循环引用）

```
V2 / Aabb2 / Transform2 / Material2 / 枚举
        ↑
    Shape2 ← CircleShape, PolygonShape, RectangleFShape ──(复用代理)──┐
        ↑                                                            │
    Body2 ← StaticBody2, DynamicBody2, KinematicBody2                 │
        ↑                                                            │
    ContactPoint2 / Manifold2 → Contact2 → IContactListener2           │
    ICollisionAlgorithm → CollisionRegistry → NarrowPhase2 ←───────────┘
                                              ↓
                              三个算法类（表仍是三张）
    IJoint2 → DistanceJoint2
    RayHit2
        ↑
    PhysicsWorld2D  ← 引用以上全部 + game_test.Base_class_floder.Base_class
                          （RectangleFExamples 只依赖 World / Body2 / RectangleFShape）
```

`KinematicBody2._world` 反向指回 `PhysicsWorld2D`（仅用于 MoveTo 时唤醒附近刚体），这是唯一一处刻意保留的双向引用，放在同一个程序集里没有问题。

## 本轮引擎层增量（配合真实项目改造）

| 文件 | 变化 |
|---|---|
| `Body2.cs` | 新增 `internal PhysicsWorld2D? World`，由 `Add/Remove` 注入/清空，供 `OnPostStep` 做查询 |
| `KinematicBody2.cs` | 删掉自己的 `_world`，统一用基类 `World` |
| `PhysicsWorld2D.cs` | 新增 `BeforeStep`（每帧 Step 开头，可安全增删刚体）；`Add/Remove` 统一维护 `World` 引用 |
| `DynamicBody2.cs` | 去掉 `sealed`，允许派生 `CharacterBody2` |
| `PolygonShape.cs` | 修 `RayCast` 起点落在形状内部时漏检（返回 hitT=0 + 最浅面外法线） |
| 全部文件 | 命名空间统一为 **`game_test.Physics_2D`**（与真实项目 `Program.cs` / `Character.cs` 一致） |

> 注意：`CharacterBody2` 放在项目补丁目录里，命名空间也是 `game_test.Physics_2D`，
> 与引擎同层；它**不在** `Physics2D/` 目录内，避免引擎依赖具体游戏角色类。

## 自查

- 所有文件括号平衡、每个文件恰好一个顶层类型、无重复类型名；`ShapeKind.Rectangle` 通过代理归一化，未新增算法类。
- 材质仍取 `Contact2.ShapeA/ShapeB`（原始 `RectangleFShape`），不是代理，所以 `AddRect(worldRect, Material2.Bouncy)` 的弹性/摩擦生效。
- `RectangleFShape.UpdateWorld` 与算法内部对代理的 `UpdateWorld` 是幂等的，重复调用不会出错。
- 沙盒内没有 .NET 编译器，因此**未做实机编译**；第一次接入建议先单独编译 `Physics2D_Demo.cs` 跑一遍沙盒。
- 与 `game_test.Physics`（上一版平台角色控制器 `PhysicsEngine.cs`）命名空间不同，两套可以共存，不冲突。
