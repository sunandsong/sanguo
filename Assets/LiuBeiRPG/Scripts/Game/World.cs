using System.Collections.Generic;
using UnityEngine;
using Puppet;

namespace LiuBeiRPG.Game
{
    /// <summary>
    /// 世界层：每帧（LateUpdate 里）用 Graphics.DrawMesh 把贴片交给相机画，后处理才能作用在地图和人物上。
    /// 坐标：1 单位 = 1 格，x 向右，y 向上（格子 (x,y) 在世界里是 x..x+1, -y-1..-y）。
    /// 先提交的在下面：每画一片 z 往相机方向挪一点，相机按正交距离从后往前排。
    /// </summary>
    public static class World
    {
        static Mesh quad;
        static Material mat;
        static MaterialPropertyBlock mpb;
        static float z;
        static readonly List<PuppetDraw> draws = new List<PuppetDraw>();

        static Rect view;            // 相机看得到的世界范围（y 向上），画之前先比一下，看不到的不提交
        static bool cull;
        const float CullPad = 2f;    // 留 2 格余量：植物摆动、人被挤开、描边偏移都在顶点着色器里，包围盒算不到

        /// <summary>每帧开头调。view 是相机看得到的世界范围（y 向上）；不传就不裁剪。</summary>
        public static void Begin(Rect? cameraView = null)
        {
            z = 50f;
            batchMeshUsed = 0;
            cull = cameraView.HasValue;
            if (cull) view = cameraView.Value;
        }

        /// <summary>单位方块经 m 变换后的包围盒完全在视野外：quad 的包围盒设成了 10000（剪切变换），Unity 自己剔不掉，这里替它剔。</summary>
        static bool Offscreen(Matrix4x4 m)
        {
            if (!cull) return false;
            float x0 = m.m03 + Mathf.Min(0, m.m00) + Mathf.Min(0, m.m01), x1 = m.m03 + Mathf.Max(0, m.m00) + Mathf.Max(0, m.m01);
            float y0 = m.m13 + Mathf.Min(0, m.m10) + Mathf.Min(0, m.m11), y1 = m.m13 + Mathf.Max(0, m.m10) + Mathf.Max(0, m.m11);
            return x1 < view.xMin - CullPad || x0 > view.xMax + CullPad || y1 < view.yMin - CullPad || y0 > view.yMax + CullPad;
        }

        /// <summary>按格子坐标（y 向下，和 Rect 一样）贴一张图。uv 只取贴图的一部分（0..1，y 向上），默认整张。
        /// fx 让它动（见 World.shader：x 幅度，y 频率，z 相位，w 模式），水面模式要带 mask。</summary>
        public static void Quad(Texture tex, Rect r, Color c, Rect? uv = null, Vector4 fx = default(Vector4), Texture mask = null, float push = 0)
        {
            var u = uv ?? new Rect(0, 0, 1, 1);
            Draw(tex, Matrix4x4.TRS(new Vector3(r.x, -r.yMax, 0), Quaternion.identity, new Vector3(r.width, r.height, 1)), c, 0,
                new Vector4(u.width, u.height, u.x, u.y), fx, mask, default(Vector4), push);
        }

        public const float Plant = 1, Hang = 2, Flag = 3, Water = 4;   // fx.w 的几种模式

        static Material addMat, mulMat;

        /// <summary>叠加光：灯笼、篝火的光晕，夜里压暗之后再画，才亮得起来。</summary>
        public static void Glow(Texture tex, Rect r, Color c)
        {
            if (batching && batchAdd && tex == batchTex) { AddBatch(Matrix4x4.TRS(new Vector3(r.x, -r.yMax, 0), Quaternion.identity, new Vector3(r.width, r.height, 1)), c, new Vector4(1, 1, 0, 0)); return; }
            DrawBlend(tex, r, c, ref addMat, 0, UnityEngine.Rendering.BlendMode.SrcAlpha, UnityEngine.Rendering.BlendMode.One);
        }

        /// <summary>正片叠底：整块乘一个颜色（天色、夜色、雨天）。</summary>
        public static void Tint(Rect r, Color c) { DrawBlend(Texture2D.whiteTexture, r, c, ref mulMat, 1, UnityEngine.Rendering.BlendMode.DstColor, UnityEngine.Rendering.BlendMode.Zero); }

        static void DrawBlend(Texture tex, Rect r, Color c, ref Material m, float mode, UnityEngine.Rendering.BlendMode src, UnityEngine.Rendering.BlendMode dst)
        {
            if (tex == null) return;
            if (quad == null) Init();
            if (m == null)
            {
                m = new Material(Resources.Load<Shader>("Shaders/WorldBlend")) { hideFlags = HideFlags.HideAndDontSave };
                m.SetFloat("_Mode", mode);
                m.SetFloat("_SrcBlend", (float)src);
                m.SetFloat("_DstBlend", (float)dst);
            }
            var mtx = Matrix4x4.TRS(new Vector3(r.x, -r.yMax, z), Quaternion.identity, new Vector3(r.width, r.height, 1));
            if (Offscreen(mtx)) return;
            z -= 0.001f;
            blendMpb.Clear();
            blendMpb.SetTexture("_MainTex", tex);
            blendMpb.SetColor("_Color", c);
            Graphics.DrawMesh(quad, mtx, m, 0, null, 0, blendMpb);
        }

        static readonly MaterialPropertyBlock blendMpb = new MaterialPropertyBlock();

        /// <summary>
        /// 投影：把贴图压扁、斜着铺在地上（太阳方向），染成半透明黑。r 是物件本身在格子坐标里的框（y 向下），
        /// shx = 影子往右斜多少（按高度算，负数往左），sy = 压扁到多高。
        /// </summary>
        public static void CastShadow(Texture tex, Rect r, float shx, float sy, float alpha, Rect? uv = null)
        {
            var u = uv ?? new Rect(0, 0, 1, 1);
            var m = Matrix4x4.identity;
            m.m00 = r.width; m.m01 = r.height * shx; m.m03 = r.x;
            m.m11 = r.height * sy; m.m13 = -r.yMax;
            Draw(tex, m, new Color(0, 0, 0, alpha), 0, new Vector4(u.width, u.height, u.x, u.y));
        }

        /// <summary>同一张贴图上取第 frame 帧（横排 frames 帧），flip 左右翻。小动物、篝火用。</summary>
        public static void Frame(Texture tex, Rect r, int frame, int frames, bool flip, Color c)
        {
            float w = 1f / frames;
            Quad(tex, r, c, flip ? new Rect((frame + 1) * w, 0, -w, 1) : new Rect(frame * w, 0, w, 1));
        }

        /// <summary>以中心点（世界坐标）贴一张旋转的小图：花瓣、落叶。</summary>
        public static void Sprite(Texture tex, Vector2 center, Vector2 size, float angle, Color c, Rect? uv = null)
        {
            var m = Matrix4x4.TRS(center, Quaternion.Euler(0, 0, angle), new Vector3(size.x, size.y, 1))
                    * Matrix4x4.Translate(new Vector3(-0.5f, -0.5f, 0));
            var u = uv ?? new Rect(0, 0, 1, 1);
            var st = new Vector4(u.width, u.height, u.x, u.y);
            if (batching && !batchAdd && tex == batchTex) { AddBatch(m, c, st); return; }
            Draw(tex, m, c, 0, st);
        }

        // ---------------- 合批 ----------------
        // 雨、花瓣、落叶、扬尘、灯光：一帧几百片，原来一片一个 draw call，手机上主要卡在这。
        // BeginBatch 之后同一张贴图的 Sprite（普通透明）或 Glow（additive = true）不立即画，攒成一个网格，EndBatch 一次画完。
        // 整批共用一个前后层次（EndBatch 时的 z），只用于互相不分前后的飘落物、光点。

        static bool batching, batchAdd;
        static Texture batchTex;
        static readonly List<Vector3> bVerts = new List<Vector3>();
        static readonly List<Vector2> bUvs = new List<Vector2>();
        static readonly List<Color> bCols = new List<Color>();
        static readonly List<int> bTris = new List<int>();
        static readonly List<Mesh> batchMeshes = new List<Mesh>();   // Graphics.DrawMesh 到渲染时才读网格：同一帧每批用各自的网格
        static int batchMeshUsed;
        static Material batchMat, batchAddMat;
        static readonly MaterialPropertyBlock batchMpb = new MaterialPropertyBlock();

        public static void BeginBatch(Texture tex, bool additive = false)
        {
            if (batching) EndBatch();
            batching = tex != null; batchTex = tex; batchAdd = additive;
            bVerts.Clear(); bUvs.Clear(); bCols.Clear(); bTris.Clear();
        }

        static void AddBatch(Matrix4x4 m, Color c, Vector4 uvST)
        {
            if (Offscreen(m)) return;
            int n = bVerts.Count;
            if (n >= 65000) return;
            bVerts.Add(m.MultiplyPoint3x4(new Vector3(0, 0))); bUvs.Add(new Vector2(uvST.z, uvST.w));
            bVerts.Add(m.MultiplyPoint3x4(new Vector3(1, 0))); bUvs.Add(new Vector2(uvST.z + uvST.x, uvST.w));
            bVerts.Add(m.MultiplyPoint3x4(new Vector3(1, 1))); bUvs.Add(new Vector2(uvST.z + uvST.x, uvST.w + uvST.y));
            bVerts.Add(m.MultiplyPoint3x4(new Vector3(0, 1))); bUvs.Add(new Vector2(uvST.z, uvST.w + uvST.y));
            for (int i = 0; i < 4; i++) bCols.Add(c);
            bTris.Add(n); bTris.Add(n + 2); bTris.Add(n + 1);
            bTris.Add(n); bTris.Add(n + 3); bTris.Add(n + 2);
        }

        public static void EndBatch()
        {
            if (!batching) return;
            batching = false;
            if (bVerts.Count == 0) return;
            if (batchMeshUsed >= batchMeshes.Count)
            {
                var nm = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                nm.MarkDynamic();
                batchMeshes.Add(nm);
            }
            var mesh = batchMeshes[batchMeshUsed++];
            mesh.Clear();
            mesh.SetVertices(bVerts);
            mesh.SetUVs(0, bUvs);
            mesh.SetColors(bCols);
            mesh.SetTriangles(bTris, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
            var m = batchAdd ? batchAddMat : batchMat;
            if (m == null)
            {
                m = new Material(Resources.Load<Shader>("Shaders/WorldBatch")) { hideFlags = HideFlags.HideAndDontSave };
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)(batchAdd ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                if (batchAdd) batchAddMat = m; else batchMat = m;
            }
            batchMpb.Clear();
            batchMpb.SetTexture("_MainTex", batchTex);
            Graphics.DrawMesh(mesh, Matrix4x4.Translate(new Vector3(0, 0, z)), m, 0, null, 0, batchMpb);
            z -= 0.001f;
        }

        /// <summary>骨骼角色：foot = 脚底中点（世界坐标），s = 原图 1 像素多少格。</summary>
        /// <summary>waterY 不是 NaN 时人站在浅水里：世界 y 低于它的部分染水色、淡出。</summary>
        public static void Puppet(PuppetActor a, Vector2 foot, float s, Color tint, float waterY = float.NaN)
        {
            PuppetOutlined(a, foot, s, tint, waterY, null, 0, default(Color));
        }

        /// <summary>带深色描边的骨骼角色：剪影朝 outlineDirs 个方向各偏 outlineOffset 先画一遍，再画本体。
        /// 姿势只算一次（原来每个方向调一次 Puppet，同一个姿势要算 9 遍）。</summary>
        public static void PuppetOutlined(PuppetActor a, Vector2 foot, float s, Color tint, float waterY, Vector2[] outlineDirs, float outlineOffset, Color outline)
        {
            var clip = float.IsNaN(waterY) ? Vector4.zero : new Vector4(waterY, 1, 0, 0);
            PuppetPose.Pose(a.Rig, a.Skin, a.Clip, a.Facing, a.Time, draws, a.Weapon);
            bool ready = true;
            foreach (var d in draws) ready &= PuppetTex(d.tex) != null;   // 部件没下齐就整个人先不画，免得只露半个身子
            if (!ready) return;
            if (outlineDirs != null)
                foreach (var dir in outlineDirs) PuppetParts(a, foot + dir * outlineOffset, s, outline, clip);
            PuppetParts(a, foot, s, tint, clip);
        }

        static void PuppetParts(PuppetActor a, Vector2 foot, float s, Color tint, Vector4 clip)
        {
            foreach (var d in draws)
            {
                var tex = PuppetTex(d.tex);
                float px = Remote.PixelScale(tex), w = tex.width * px, h = tex.height * px;   // 云上的图缩过一半：按原图尺寸摆
                // 单位方块 (qx,qy) → 部件像素 (qx·w, (1-qy)·h) → 角色空间 (a·u + c·v + tx, b·u + d·v + ty) → 世界
                var m = Matrix4x4.identity;
                m.m00 = s * d.a * w; m.m01 = -s * d.c * h; m.m03 = foot.x + s * (d.c * h + d.tx);
                m.m10 = s * d.b * w; m.m11 = -s * d.d * h; m.m13 = foot.y + s * (d.d * h + d.ty);
                // ponytail: 压暗直接乘在 Gamma 空间，和 PuppetActor.DrawGUI 一致；改 Linear 色彩空间时要换成 k^2.2
                Draw(tex, m, new Color(tint.r * d.k, tint.g * d.k, tint.b * d.k, tint.a), a.Flash, new Vector4(1, 1, 0, 0), default(Vector4), null, clip);
            }
        }

        static void Draw(Texture tex, Matrix4x4 m, Color c, float flash, Vector4 uvST, Vector4 fx = default(Vector4), Texture mask = null, Vector4 clip = default(Vector4), float push = 0)
        {
            if (tex == null) return;   // 云上的图没下完
            if (Offscreen(m)) return;
            if (quad == null) Init();
            m.m23 = z;
            z -= 0.001f;
            mpb.SetTexture("_MainTex", tex);
            mpb.SetColor("_Color", c);
            mpb.SetFloat("_Flash", flash);
            mpb.SetVector("_MainTex_ST", uvST);
            mpb.SetVector("_Fx", fx);
            mpb.SetVector("_Clip", clip);
            mpb.SetFloat("_Push", push);
            mpb.SetTexture("_Mask", mask != null ? mask : Texture2D.blackTexture);
            Graphics.DrawMesh(quad, m, mat, 0, null, 0, mpb);   // 属性块在调用时就拷贝了，可以复用
        }

        static void Init()
        {
            quad = new Mesh
            {
                vertices = new[] { new Vector3(0, 0), new Vector3(1, 0), new Vector3(1, 1), new Vector3(0, 1) },
                uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
                hideFlags = HideFlags.HideAndDontSave,
            };
            quad.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);   // 变换矩阵会剪切缩放，别让相机按原始包围盒剔掉
            mat = new Material(Resources.Load<Shader>("Shaders/World")) { hideFlags = HideFlags.HideAndDontSave };
            mpb = new MaterialPropertyBlock();
        }

        static Texture2D PuppetTex(string path) { return Remote.Tex("Puppets/" + path); }
    }
}
