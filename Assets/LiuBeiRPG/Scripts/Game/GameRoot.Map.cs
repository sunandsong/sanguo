using System.Collections.Generic;
using UnityEngine;
using LiuBeiRPG.Core;
using LiuBeiRPG.World;
using Puppet;

namespace LiuBeiRPG.Game
{
    /// <summary>大地图：移动、跟随队列、调查、随机遇敌、绘制。</summary>
    public partial class GameRoot
    {
        const float MoveInterval = 0.44f;

        MapData map;
        int px, py;
        int faceX, faceY = 1;
        /// <summary>大地图上跟在领头后面的人数：队伍再多，外面也只走 3 个（领头 + 2）。</summary>
        int MapFollowers { get { return Mathf.Clamp(party.Members.Count - 1, 0, 2); } }
        readonly List<Vector2Int> trail = new List<Vector2Int>();   // 跟随武将的位置（吞食天地式一字长蛇）
        int stepsSinceBattle;
        int smokeSteps;  // 烟幕弹：还剩几步不遇敌（ponytail: 不存档，读档就散了）
        bool showGrid;   // 格子线，调试对齐用（G 键开关）
        float nextMoveTime;
        InputKey? queuedMove;   // 上一格还没滑完时按下的方向，滑完再走（轻点一下不会丢）
        int prevX, prevY;              // 上一格，画的时候从这里滑到 px/py
        float lastStepTime = -10f;
        readonly List<Vector2Int> prevTrail = new List<Vector2Int>();   // 跟随武将上一步的位置，同样滑过来
        readonly Dictionary<string, PuppetActor> puppets = new Dictionary<string, PuppetActor>();

        /// <summary>按武将 Id 取骨骼动画角色；包里没有这个角色返回 null，照旧画字块。</summary>
        PuppetActor Puppet(string id, string skin = null)
        {
            PuppetActor a;
            if (puppets.TryGetValue(id, out a)) return a;
            try
            {
                a = PuppetActor.Load(skin ?? id);
                a.Speed = 0.8f;   // walk 一循环两步 0.7 秒，一步 0.35 秒 ÷ 每格 0.44 秒
            }
            catch (System.Exception) { a = null; }
            return puppets[id] = a;
        }

        PuppetActor Puppet(General g) { return Puppet(g.Def.Id, g.Def.Skin); }

        static string FacingOf(int dx, int dy) { return dx > 0 ? "side" : dx < 0 ? "left" : dy < 0 ? "back" : "front"; }

        public void PlaceFollowers(string facing, params int[] cells)
        {
            trail.Clear();
            prevTrail.Clear();
            for (int i = 0; i * 2 + 1 < cells.Length && i < MapFollowers; i++)
            {
                var c = new Vector2Int(cells[i * 2], cells[i * 2 + 1]);
                trail.Add(c); prevTrail.Add(c);
                var fp = Puppet(party.Members[i + 1]);
                if (fp != null) fp.Facing = facing;
            }
        }

        public void Warp(MapData target, int x, int y)
        {
            bool newMap = map != target;
            map = target;
            px = x; py = y;
            prevX = x; prevY = y;
            queuedMove = null;
            trail.Clear();
            prevTrail.Clear();
            stepsSinceBattle = 0;
            mode = Mode.Map;
            if (target.EncounterRate <= 0 && flags != null) flags.Set("visited_" + target.Id);   // 去过的城，飞鸟扇能飞回来
            OnEnterMap(newMap);
        }

        // ---------------- 输入 ----------------

        void MapKeyDown(InputKey key)
        {
            int dx, dy;
            if (DirOf(key, out dx, out dy))
            {
                // 上一格还没滑完不许插队：摇杆斜着推时轴会来回跳，每跳一次都立刻走一格，斜着走就比直着走快
                if (Time.time < nextMoveTime) { queuedMove = key; return; }
                Walk(dx, dy);
                return;
            }
            if (key == InputKey.Confirm) Investigate();
            else if (key == InputKey.Cancel && !UiBusy) OpenMenu();
        }

        void UpdateMap()
        {
            if (UiBusy || map == null) { queuedMove = null; return; }   // 踩出对话、战斗时排着的那一步作废
            if (Time.time < nextMoveTime) return;
            int dx, dy;
            if (queuedMove != null)
            {
                DirOf(queuedMove.Value, out dx, out dy);
                queuedMove = null;
                Walk(dx, dy);
                return;
            }
            // 按住方向键连续移动
            foreach (var k in new[] { InputKey.Up, InputKey.Down, InputKey.Left, InputKey.Right })
            {
                if (!held.Contains(k)) continue;
                DirOf(k, out dx, out dy);
                Walk(dx, dy);
                return;
            }
        }

        /// <summary>
        /// 走一格并排好下一格的时间。紧接着上一格走时从上一格「该滑完」的那一刻算起，
        /// 不把这一帧的迟到算进去：以前每格都多等最多一帧、人在格子上停一下，连走就一顿一顿的。
        /// </summary>
        void Walk(int dx, int dy)
        {
            float start = Time.time - nextMoveTime < 0.1f ? Mathf.Min(nextMoveTime, Time.time) : Time.time;
            TryMove(dx, dy);
            if (lastStepTime == Time.time) lastStepTime = start;   // 真走出去了：滑动从 start 算，画面接得上
            nextMoveTime = start + MoveInterval;
        }

        static bool DirOf(InputKey key, out int dx, out int dy)
        {
            dx = 0; dy = 0;
            switch (key)
            {
                case InputKey.Up: dy = -1; return true;
                case InputKey.Down: dy = 1; return true;
                case InputKey.Left: dx = -1; return true;
                case InputKey.Right: dx = 1; return true;
            }
            return false;
        }

        void TryMove(int dx, int dy)
        {
            if (mode != Mode.Map || UiBusy) return;
            faceX = dx; faceY = dy;
            var leaderPuppet = Puppet(party.Members[0]);
            if (leaderPuppet != null) leaderPuppet.Facing = FacingOf(dx, dy);
            int nx = px + dx, ny = py + dy;

            // 路人挡在前面：和他换个位置，不然城里十字路口常被路人堵死
            var walker = map.NpcAt(nx, ny);
            if (walker != null && walker.Route != null)
            {
                walker.PrevX = walker.X; walker.PrevY = walker.Y;
                walker.X = px; walker.Y = py;
                walker.StepTime = Time.time;
                walker.Facing = FacingOf(-dx, -dy);
            }

            if (!map.IsWalkable(nx, ny))
            {
                // 撞到营寨、城门之类的特殊地块
                if (map.NpcAt(nx, ny) == null && map.OnTouch != null) map.OnTouch(nx, ny);
                return;
            }

            var oldTrail = new List<Vector2Int>(trail);
            trail.Insert(0, new Vector2Int(px, py));
            while (trail.Count > MapFollowers) trail.RemoveAt(trail.Count - 1);
            prevTrail.Clear();
            for (int i = 0; i < trail.Count; i++)
            {
                var from = i < oldTrail.Count ? oldTrail[i] : trail[i];   // 刚入队的就地出现
                prevTrail.Add(from);
                var fp = i + 1 < party.Members.Count ? Puppet(party.Members[i + 1]) : null;
                if (fp != null && from != trail[i]) fp.Facing = FacingOf(trail[i].x - from.x, trail[i].y - from.y);
            }
            prevX = px; prevY = py;
            px = nx; py = ny;
            lastStepTime = Time.time;
            stepsSinceBattle++;
            if (smokeSteps > 0) smokeSteps--;
            Sfx.Play(StepSfx(map.At(nx, ny)), 0.5f, 0.12f);

            var currentMap = map;
            if (map.OnStep != null && map.OnStep(px, py)) return;
            if (map != currentMap || mode != Mode.Map || UiBusy) return;

            // 随机遇敌
            var tile = Tiles.Get(map.At(px, py));
            if (!DevWalkOn && tile.Encounter && stepsSinceBattle >= 8 && smokeSteps == 0 && rng.NextDouble() < map.EncounterRate)
            {
                stepsSinceBattle = 0;
                StartBattle(GameDatabase.RandomEncounter(rng, party.Level, party.Fighters().Count, map.EnemyLevel, map.EnemyPool), false, null);
            }
        }

        /// <summary>脚步声：室内（没有飘落物）踩木地板，屋外草地沙沙响，其余（道路、城门）是土路。</summary>
        string StepSfx(char tile)
        {
            if (map.Weather == null) return "step_wood";
            return tile == '.' || tile == ',' || tile == 'f' ? "step_grass" : "step";
        }

        void Investigate()
        {
            int tx = px + faceX, ty = py + faceY;
            var npc = map.NpcAt(tx, ty);
            // 路人刚迈步、身子还在前一格：对着他看上去站的那格也能搭上话
            if (npc == null)
                foreach (var n in map.Npcs)
                    if (n.Route != null && n.Visible() && n.PrevX == tx && n.PrevY == ty && Time.time - n.StepTime < n.StepSeconds) { npc = n; break; }
            if (npc != null)
            {
                var np = npc.Id == null ? null : Puppet(npc.Id, npc.Skin);
                if (np != null) np.Facing = FacingOf(-faceX, -faceY);   // 转过来面朝刘备
                if (npc.Talk != null) npc.Talk();
                return;
            }
            if (map.OnTouch != null) map.OnTouch(tx, ty);
        }

        // ---------------- 绘制 ----------------

        Camera cam;
        PostFx postFx;

        /// <summary>主相机改成正交、按距离从后往前排透明物，挂上后处理。场景里没有相机就建一个。</summary>
        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
                DontDestroyOnLoad(go);
            }
            cam.orthographic = true;
            cam.transparencySortMode = TransparencySortMode.Orthographic;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            postFx = cam.GetComponent<PostFx>();
            if (postFx == null) postFx = cam.gameObject.AddComponent<PostFx>();
        }

        void LateUpdate()
        {
            bool onMap = (mode == Mode.Map || mode == Mode.Battle) && map != null;   // 战斗时地图照画，当战场背景
            postFx.enabled = onMap;
            SetWorldTarget(onMap);
            if (onMap) DrawWorld();
        }

        // ---------------- 地图降分辨率画 ----------------
        // 微信里（WebGL）地图和人物先画进一张小一点的图（长边最多 WorldMaxPixels），OnGUI 开头拉满全屏贴上去；
        // 界面（按钮、字）照旧按屏幕原分辨率画，清楚。地图糊一点，填充像素和后处理少好几倍。
        const int WorldMaxPixels = 1024;
        RenderTexture worldRT;

        void SetWorldTarget(bool on)
        {
            if (!on || Application.platform != RuntimePlatform.WebGLPlayer) { if (cam.targetTexture != null) cam.targetTexture = null; return; }
            float k = Mathf.Min(1f, WorldMaxPixels / (float)Mathf.Max(Screen.width, Screen.height));
            int w = Mathf.Max(16, Mathf.RoundToInt(Screen.width * k)), h = Mathf.Max(16, Mathf.RoundToInt(Screen.height * k));
            if (worldRT == null || worldRT.width != w || worldRT.height != h)
            {
                if (worldRT != null) { cam.targetTexture = null; worldRT.Release(); Destroy(worldRT); }
                worldRT = new RenderTexture(w, h, 0, RenderTextureFormat.Default) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "WorldRT" };
            }
            cam.targetTexture = worldRT;
        }

        /// <summary>OnGUI 开头：地图画在小图里时，拉满全屏贴上去（界面画在它上面）。</summary>
        void BlitWorld()
        {
            if (cam == null || cam.targetTexture == null || Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), cam.targetTexture, ScaleMode.StretchToFill, false);
        }

        /// <summary>地图、人物、前景、飘落物：交给相机画（才吃得到后处理）。</summary>
        void DrawWorld()
        {
            LayoutMap();
            // 相机对准 LayoutMap 算出来的画面：屏幕高 VH 虚拟像素 = VH / tile 格
            cam.orthographicSize = Gfx.VH / tile * 0.5f;
            cam.transform.position = new Vector3((Gfx.VW * 0.5f - origin.x) / tile, -(Gfx.VH * 0.5f - origin.y) / tile, -100f);
            postFx.Grade = Gfx.Hex(map.Grade) * CandleFlicker;
            float halfH = cam.orthographicSize, halfW = halfH * Gfx.VW / Gfx.VH;
            World.Begin(new Rect(cam.transform.position.x - halfW, cam.transform.position.y - halfH, halfW * 2, halfH * 2));
            UpdateSky(Time.deltaTime);
            UpdateWind();
            UpdateCritters(mode == Mode.Map ? Time.deltaTime : 0);

            // 整张原画：宽 = 格子宽 + 1 格（布局图左右各留半格边）。有水面遮罩的，水那部分起波纹
            var art = Gfx.Tex(map.Art == null ? null : "Art/" + map.Art);
            var artRect = new Rect(-map.ArtMargin, 0, map.Width + map.ArtMargin * 2, map.Height);
            var waterMask = map.WaterMask == null ? null : Gfx.Tex(map.WaterMask);
            if (art != null) World.Quad(art, artRect, Color.white, null, waterMask == null ? Vector4.zero : new Vector4(0.0012f, 1, 0, World.Water), waterMask);

            // 地块：有贴图画贴图（透明的先垫地面），没有贴图退回色块
            var groundTex = Gfx.Tex(Tiles.Get(map.Ground).Sprite);
            int frame = (int)(Time.time * 3f);
            for (int y = 0; art == null && y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    var info = Tiles.Get(map.At(x, y));
                    var r = new Rect(x, y, 1, 1);
                    if (groundTex != null)
                    {
                        World.Quad(groundTex, r, Color.white);
                        var tex = Gfx.Tex(info.Frames > 1 ? info.Sprite + "_" + (frame % info.Frames) : info.Sprite);
                        if (tex != null) World.Quad(tex, r, Color.white);
                        continue;
                    }
                    var c = Gfx.Hex(info.Color);
                    if (((x + y) & 1) == 1) c *= 0.95f;
                    if (!info.Walkable) c *= 0.88f;
                    c.a = 1f;
                    World.Quad(Texture2D.whiteTexture, r, c);
                }
            }

            // 房屋、营寨等整张贴图
            foreach (var p in map.Props)
            {
                var tex = art == null ? Gfx.Tex(p.Sprite) : null;
                if (tex != null) World.Quad(tex, new Rect(p.X, p.Y, p.W, p.H), Color.white);
            }

            // 贴着地面的：物件投影、树下光斑、水下的鱼、水面涟漪，在人和物件下面
            foreach (var d in map.Decor) if (d.Ground) DrawDecor(d);
            DrawCastShadows();
            DrawLeafFlecks();
            DrawUnderwater();
            DrawRipples();
            DrawPuffs();

            // 人物、物件、小动物先收集起来，按脚底的 y 从上往下画，和前景遮挡层交错（见下）
            var actors = new List<KeyValuePair<float, System.Action>>();
            bool battle = mode == Mode.Battle;   // 战斗时地图当战场背景：物件照画，人和小动物不画（战场上另有站位）
            System.Action<Vector2, System.Action> add = (cell, draw) =>
            {
                if (!battle) actors.Add(new KeyValuePair<float, System.Action>(cell.y + 0.92f + actors.Count * 1e-5f, draw));
            };
            foreach (var d in map.Decor)
            {
                var dd = d;
                if (d.Ground) continue;   // 贴地的（桥）在上面已经画过
                actors.Add(new KeyValuePair<float, System.Action>(d.Y + actors.Count * 1e-5f, () => DrawDecor(dd)));
            }
            if (!battle) AddCritterDraws(actors);

            // NPC（没有骨骼角色的退回字块，在 OnGUI 里画）
            foreach (var n in map.Npcs)
            {
                if (!n.Visible()) continue;
                var tex = Gfx.Tex(n.Sprite);
                if (tex != null)
                {
                    // 手绘物件（告示牌、宝箱）按 Size 格大画，底边踩在格子底边；和人物一样垫影子、描深色边，免得和地面糊成一片
                    var npc = n;
                    float s = n.Size;
                    add(new Vector2(n.X, n.Y), () =>
                    {
                        var rect = ChestRect(npc, new Rect(npc.X + 0.5f - s / 2, npc.Y + 0.95f - s, s, s));
                        World.Quad(ShadowTex(), new Rect(npc.X + 0.5f - s * 0.4f, npc.Y + 0.95f - s * 0.12f, s * 0.8f, s * 0.2f), Color.white);
                        float o = 1.5f / tile;
                        foreach (var dir in OutlineDirs)
                            World.Quad(tex, new Rect(rect.x + dir.x * o, rect.y + dir.y * o, rect.width, rect.height), new Color(0.14f, 0.09f, 0.06f));
                        World.Quad(tex, rect, Color.white);
                    });
                    continue;
                }
                var np = n.Id == null ? null : Puppet(n.Id, n.Skin);
                if (np == null) continue;
                if (!UiBusy) np.Facing = n.Facing;   // 对话时转向刘备，聊完转回原来的朝向
                np.Equip(n.Weapon);
                var cell = WalkerCell(n);
                if (n.Route != null) { np.Play(Time.time - n.StepTime < n.StepSeconds ? "walk" : "idle"); np.Speed = 0.8f * 0.6f / n.StepSeconds; }   // 步子跟着走速
                add(cell, () => DrawPuppet(np, cell));
            }

            // 队伍：后面的武将先画
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                int memberIndex = i + 1;
                if (memberIndex >= party.Members.Count) continue;
                var m = party.Members[memberIndex];
                var mp = Puppet(m);
                var cell = Slide(prevTrail[i], trail[i]);
                if (mp != null) add(cell, () => DrawPuppet(mp, cell, !m.Alive));
            }
            var lPuppet = Puppet(party.Members[0]);
            var lp = LeaderPos();
            if (lPuppet != null) add(lp, () => DrawPuppet(lPuppet, lp));
            actors.Sort((a, b) => a.Key.CompareTo(b.Key));

            // 前景遮挡层（树冠、屋檐）按格子行切成横条：第 y 行的人画在第 y 行横条之上、y+1 行之下。
            // 站在树前面不被挡，走到树后面（树在下一行）才被挡。
            // ponytail: 按整行判断，树冠伸进人所在那一行时人会压在树冠上；要更准得给前景图标每棵树的根部所在行
            var fg = art == null ? null : Gfx.Tex("Art/" + map.Art + "_fg");
            int next = 0;
            for (int y = 0; y < map.Height; y++)
            {
                if (fg != null)
                    World.Quad(fg, new Rect(artRect.x, y, artRect.width, 1), Color.white,
                        new Rect(0, 1f - (y + 1f) / map.Height, 1, 1f / map.Height));
                for (; next < actors.Count && actors[next].Key < y + 1; next++) actors[next].Value();
            }
            for (; next < actors.Count; next++) actors[next].Value();

            DrawEmitters();
            if (!battle) DrawFlyers();
            DrawWeather();
            DrawSkyAndLights(artRect);   // 最后整张乘天色，再加灯光
        }

        /// <summary>户外：飘落的花瓣 / 落叶，加几团慢慢飘过的云影。粒子按地图铺，跟着地面走，不跟镜头。</summary>
        void DrawWeather()
        {
            if (map.Weather == null) return;
            bool petal = map.Weather == "petal";
            var tex = PetalTex();
            float t = Time.time, w = map.Width, h = map.Height;
            int count = petal ? 70 : 40;
            var prng = new System.Random(11);
            World.BeginBatch(tex);
            for (int i = 0; i < count; i++)
            {
                float bx = (float)prng.NextDouble() * w, phase = (float)prng.NextDouble();
                float speed = 0.35f + (float)prng.NextDouble() * 0.35f;   // 格/秒
                float sway = 0.3f + (float)prng.NextDouble() * 0.5f, freq = 0.8f + (float)prng.NextDouble();
                float y = Mathf.Repeat(phase * (h + 2) + t * speed, h + 2) - 1;        // 从上往下，落出底边绕回顶上
                float x = Mathf.Repeat(bx + Mathf.Sin(t * freq + phase * 6.28f) * sway + t * 0.15f, w);   // 左右摆，带一点风
                var c = petal ? new Color(1f, 0.72f, 0.82f, 0.85f)
                              : (i % 3 == 0 ? new Color(0.85f, 0.7f, 0.3f, 0.8f) : new Color(0.55f, 0.72f, 0.3f, 0.8f));
                var size = petal ? new Vector2(0.24f, 0.16f) : new Vector2(0.26f, 0.15f);
                World.Sprite(tex, new Vector2(x, -y), size, (t * (60 + i % 5 * 25) + i * 47) % 360f, c);
            }
            World.EndBatch();
            // 云影：大团的软阴影从左往右飘
            for (int i = 0; i < 3; i++)
            {
                float x = Mathf.Repeat(t * 0.25f + i * (w + 12) / 3f, w + 12) - 6;
                float y = h * (0.2f + 0.3f * i);
                World.Quad(ShadowTex(), new Rect(x - 4.5f, y - 3f, 9, 6), new Color(1, 1, 1, 0.35f * Sun));   // 阴天、夜里没有云影
            }
        }

        static Texture2D petalTex;

        /// <summary>花瓣 / 落叶共用：白色软边椭圆，画的时候染色。</summary>
        static Texture2D PetalTex()
        {
            if (petalTex != null) return petalTex;
            const int n = 16;
            petalTex = new Texture2D(n, n) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                    petalTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - d) * 3f)));
                }
            petalTex.Apply();
            return petalTex;
        }

        /// <summary>OnGUI 部分：没有骨骼角色的字块、格子线、地名牌。地图本身在 DrawWorld。</summary>
        void DrawMap()
        {
            if (map == null) return;
            foreach (var n in map.Npcs)
            {
                if (!n.Visible() || Gfx.Tex(n.Sprite) != null || (n.Id != null && Puppet(n.Id, n.Skin) != null)) continue;
                Gfx.Token(Inset(TileRect(n.X, n.Y), 3), n.Glyph, Gfx.Hex(n.Color));
            }
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                if (i + 1 >= party.Members.Count) continue;
                var m = party.Members[i + 1];
                if (Puppet(m) == null) Gfx.Token(Inset(TileRect(trail[i].x, trail[i].y), 5), m.Def.Glyph, Gfx.Hex(m.Def.Color), !m.Alive);
            }
            var leader = party.Members[0];
            if (Puppet(leader) == null) Gfx.Token(Inset(TileRect(px, py), 2), leader.Def.Glyph, Gfx.Hex(leader.Def.Color));

            // 任务记号：头顶一个金色“！”（有任务可接）或绿色“？”（可以交差），上下轻轻跳
            foreach (var n in map.Npcs)
            {
                if (n.Mark == null || !n.Visible()) continue;
                string mk = n.Mark();
                if (mk == null) continue;
                var cell = WalkerCell(n);
                float headY = cell.y + 1f - 0.08f - 1.1f * map.ActorScale;
                var c = origin + new Vector2((cell.x + 0.5f) * tile, (headY - 0.3f) * tile + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * -6f);
                var old = GUI.color;
                GUI.color = new Color(1f, 0.85f, 0.4f, 0.5f);
                Gfx.Image(new Rect(c.x - 26, c.y - 26, 52, 52), GlowTex());
                GUI.color = old;
                Gfx.FxText(new Rect(c.x - 30, c.y - 24, 60, 48), mk, 34, mk == "？" ? new Color(0.55f, 1f, 0.5f) : new Color(1f, 0.82f, 0.25f));
            }

            DrawChestFx();

            // 格子线（G 键开关）：极淡的纯黑，只把底下压暗一点，草地上偏深绿、土路上偏深黄，自动随背景
            if (showGrid)
            {
                var line = new Color(0, 0, 0, 0.07f);
                for (int x = 0; x <= map.Width; x++) Gfx.Rect(new Rect(origin.x + x * tile, origin.y, 1, map.Height * tile), line);
                for (int y = 0; y <= map.Height; y++) Gfx.Rect(new Rect(origin.x, origin.y + y * tile, map.Width * tile, 1), line);
            }

            DrawHud();
            DrawSettingsButton();
        }
        float tile;       // 每格多大（虚拟像素）
        Vector2 origin;   // 格子 (0,0) 的左上角在屏幕上的位置

        /// <summary>地图铺满屏幕（竖屏格子更大），镜头跟着主角，到地图边缘停住。</summary>
        void LayoutMap()
        {
            // 格子大小统一按 20×14 的大地图铺满屏幕算，室内等小地图人物不会跟着放大
            // ponytail: 写死 21×14，以后有更大的地图也照样是这个格子大小
            tile = Mathf.Max(Gfx.VW / 21f, Gfx.VH / 14f);
            // 镜头拉远 CamZoom 倍（看得到更多格子），但不拉到比地图还大：大地图拉远，涿县（14 行）、室内这些小图照旧，四周不露黑边
            float fill = Mathf.Max(Gfx.VH / map.Height, Gfx.VW / (map.Width + map.ArtMargin * 2));
            tile = Mathf.Min(tile, Mathf.Max(tile / CamZoom, fill));
            var lp = camFocus;   // 镜头缓动跟着主角，见 GameRoot.Camera
            float mg = map.ArtMargin, artW = (map.Width + mg * 2) * tile, artH = map.Height * tile;
            // 比屏幕大就跟着主角滚动（夹在边上），比屏幕小就居中，四周留黑
            float ox = artW <= Gfx.VW ? (Gfx.VW - artW) * 0.5f + tile * mg
                : Mathf.Clamp(Gfx.VW * 0.5f - (lp.x + 0.5f) * tile, Gfx.VW - (map.Width + mg) * tile, tile * mg);
            float oy = artH <= Gfx.VH ? (Gfx.VH - artH) * 0.5f
                : Mathf.Clamp(Gfx.VH * 0.5f - (lp.y + 0.5f) * tile, Gfx.VH - artH, 0f);
            origin = new Vector2(ox, oy);
        }

        /// <summary>主角画在哪（格子坐标，小数）：走一格的 MoveInterval 内从上一格滑过来。</summary>
        Vector2 LeaderPos() { return Slide(new Vector2Int(prevX, prevY), new Vector2Int(px, py)); }

        Vector2 Slide(Vector2Int from, Vector2Int to)
        {
            float t = Mathf.Clamp01((Time.time - lastStepTime) / MoveInterval);
            return Vector2.Lerp(from, to, t);
        }

        /// <summary>骨骼动画角色，脚底踩在格子底边（原图角色高约 950 像素，画出来约 1.1 格高）。</summary>
        void DrawPuppet(PuppetActor a, Vector2 cell, bool dead = false)
        {
            var foot = new Vector2(cell.x + 0.5f, -(cell.y + 1f - 0.08f));
            float k = map.ActorScale, scale = 1.1f * k / 950f;
            // 站在浅水里：水面以下染水色淡出、脚边冒涟漪，不画影子
            float waterY = WadeWaterY(a, cell, foot, k, Time.time - lastStepTime < MoveInterval);
            if (float.IsNaN(waterY))
            {
                // 影子两层：外面一大圈淡的软影，脚底下再压一小团实的（踩实了地）
                World.Quad(ShadowTex(), new Rect(foot.x - 0.46f * k, -foot.y - 0.13f * k, 0.92f * k, 0.26f * k), Color.white);
                World.Quad(ShadowTex(), new Rect(foot.x - 0.26f * k, -foot.y - 0.07f * k, 0.52f * k, 0.14f * k), Color.white);
            }
            // 深色描边：剪影朝 8 个方向各偏一点先画，贴近地图像素画的粗描边（偏 1.2 虚拟像素）
            // 身上乘这张地图的环境光，室内压暗、户外略暖；阵亡压灰
            // 描边只给主角身边的人（队友一直在 3 格内）：每个人每个部件要多画 4～8 遍，是人物最大的开销。
            // 4 格外 1 格内淡出、5 格外不画，走过去时不会一下冒出来；远处的人小，没描边也看不出
            float ol = Mathf.Clamp01(OutlineFar - (cell - LeaderPos()).magnitude);
            World.PuppetOutlined(a, foot, scale, dead ? new Color(0.5f, 0.5f, 0.5f) : Gfx.Hex(map.Light), waterY,
                ol > 0 ? OutlineDirs : null, 1.2f / tile, new Color(0.14f, 0.09f, 0.06f, ol));
        }
        const float CamZoom = 1.3f;    // 地图镜头拉远倍数（1 = 原来的 21×14 格大小）
        const float OutlineFar = 5f;   // 离主角几格以外不描边（再往里 1 格是淡出区）
        /// <summary>描边方向：电脑上 8 个方向；手机上只取 4 个斜方向，人物的 draw call 少一半，1 像素多的描边看不出差别。</summary>
        static readonly Vector2[] OutlineDirs = Application.isMobilePlatform
            ? new[] { new Vector2(0.7071f, 0.7071f), new Vector2(-0.7071f, 0.7071f), new Vector2(-0.7071f, -0.7071f), new Vector2(0.7071f, -0.7071f) }
            : new[] { new Vector2(1, 0), new Vector2(0.7071f, 0.7071f), new Vector2(0, 1), new Vector2(-0.7071f, 0.7071f), new Vector2(-1, 0), new Vector2(-0.7071f, -0.7071f), new Vector2(0, -1), new Vector2(0.7071f, -0.7071f) };

        static Texture2D shadowTex;

        /// <summary>脚下的软阴影：中间深、边缘渐隐的椭圆（画的时候压扁）。</summary>
        static Texture2D ShadowTex()
        {
            if (shadowTex != null) return shadowTex;
            const int n = 32;
            shadowTex = new Texture2D(n, n) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n / 2f + 0.5f, y - n / 2f + 0.5f).magnitude / (n / 2f);
                    shadowTex.SetPixel(x, y, new Color(0, 0, 0, 0.4f * Mathf.Clamp01(1 - d * d)));
                }
            shadowTex.Apply();
            return shadowTex;
        }

        void TickLeader()
        {
            if (map == null) return;
            bool walking = Time.time - lastStepTime < MoveInterval * 1.5f;
            for (int i = 0; i < party.Members.Count; i++)
            {
                var a = Puppet(party.Members[i]);
                // 队伍不满时跟随者原地不动（trail 还没轮到他）就待机
                bool moving = walking && (i == 0 ? new Vector2Int(prevX, prevY) != new Vector2Int(px, py)
                                                 : i - 1 < trail.Count && prevTrail[i - 1] != trail[i - 1]);
                if (a == null) continue;
                a.Play(moving ? "walk" : "idle");
                a.Equip(party.Members[i].WeaponSprite);   // 受赠之前空手
            }
            foreach (var a in puppets.Values) if (a != null) a.Tick(Time.deltaTime);   // 菜单、对话时也照样 Tick，待机呼吸不停
        }

        Rect TileRect(int x, int y) { return new Rect(origin.x + x * tile, origin.y + y * tile, tile, tile); }
        static Rect Inset(Rect r, float d) { return new Rect(r.x + d, r.y + d, r.width - d * 2, r.height - d * 2); }

        /// <summary>左上角地名牌（皮影剪纸风格），微信里和胶囊同一行。</summary>
        void DrawHud()
        {
            // 微信里竖直中线对齐右上角胶囊；其它平台照旧 y 8～68
            float cy = 38;
            Rect cap;
            if (Gfx.TryCapsule(out cap)) cy = cap.center.y;
            // Q 萌糖果胶囊（Theme）：天蓝软糖名牌，白字深蓝描边
            var r = Theme.Surface(new Rect(Gfx.SafeArea.x + 16, cy - 28, 180, 56), Theme.Plate);
            Theme.Outlined(new Rect(r.x, r.y - 1, r.width, r.height), map.Name, map.Name.Length > 4 ? 22 : 27, Theme.Ink, Theme.EdgeOf(Theme.Plate));
        }
    }
}
