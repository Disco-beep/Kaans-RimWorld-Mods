using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansMartialArts
{
    [StaticConstructorOnStartup]
    public static class MartialAnimationSystem
    {
        private static readonly Material MatLeatherBag = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.58f, 0.20f, 0.18f));
        private static readonly Material MatOutline    = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.05f, 0.05f, 0.06f));
        private static readonly Material MatSwivel     = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.32f, 0.34f, 0.38f));

        // 8 Crisp RimWorld-native procedural limb & martial arts VFX textures!
        private static readonly Texture2D TexFistCircle;
        private static readonly Texture2D TexKnuckleBand;
        private static readonly Texture2D TexOpenPalm;
        private static readonly Texture2D TexFootBoot;
        private static readonly Texture2D TexElbowKnee;
        private static readonly Texture2D TexSlashArc;
        private static readonly Texture2D TexShockRing;
        private static readonly Texture2D TexPunchSpark;

        private static readonly Material MatPunchSpark;
        private static readonly Material MatFootBoot;

        private static readonly Dictionary<Color32, Material> SkinFistCache     = new Dictionary<Color32, Material>();
        private static readonly Dictionary<Color32, Material> KnuckleBandCache  = new Dictionary<Color32, Material>();
        private static readonly Dictionary<Color32, Material> SkinPalmCache     = new Dictionary<Color32, Material>();
        private static readonly Dictionary<Color32, Material> SkinElbowCache    = new Dictionary<Color32, Material>();
        private static readonly Dictionary<Color32, Material> SlashArcCache     = new Dictionary<Color32, Material>();
        private static readonly Dictionary<Color32, Material> ShockRingCache    = new Dictionary<Color32, Material>();

        static MartialAnimationSystem()
        {
            TexFistCircle  = BuildFistTexture(64);
            TexKnuckleBand = BuildKnuckleBandTexture(64);
            TexOpenPalm    = BuildOpenPalmTexture(64);
            TexFootBoot    = BuildFootBootTexture(64);
            TexElbowKnee   = BuildElbowKneeTexture(64);
            TexSlashArc    = BuildSlashArcTexture(128);
            TexShockRing   = BuildShockRingTexture(128);
            TexPunchSpark  = BuildSparkTexture(64);

            MatPunchSpark = MakeTexturedMat(TexPunchSpark, new Color(1.00f, 0.92f, 0.62f, 0.90f));
            MatFootBoot   = MakeTexturedMat(TexFootBoot,   new Color(0.96f, 0.96f, 0.98f, 1.00f));
        }

        // Soft, sleek satin knuckle-guard band hugging ONLY the front rim of the punching fist!
        private static Texture2D BuildKnuckleBandTexture(int size)
        {
            Texture2D tex = NewTex(size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / (size * 0.5f); // -1..1
                float ny = (y - half) / (size * 0.5f); // -1..1 (+ny = front knuckle edge)
                // Gentle curved metallic band sitting along the front ridge of the fist (ny ~ 0.10..0.52)
                float curveY = 0.28f - nx * nx * 0.18f;
                float distY = Mathf.Abs(ny - curveY) / 0.16f;
                float distX = Mathf.Abs(nx) / 0.72f;
                float d = Mathf.Sqrt(distX * distX * distX * distX + distY * distY);

                if (d > 1.08f) tex.SetPixel(x, y, Color.clear);
                else if (d > 0.78f)
                {
                    // Soft RimWorld charcoal border with smooth feathering
                    float aa = Mathf.Clamp01((1.08f - d) * 3.3f) * 0.86f;
                    tex.SetPixel(x, y, new Color(0.18f, 0.19f, 0.22f, aa));
                }
                else
                {
                    // Subtle 4-knuckle satin ridge highlights
                    float bump = 0.06f * Mathf.Cos(nx * Mathf.PI * 5.5f);
                    float sheen = 0.82f + Mathf.Clamp((ny - curveY) * 0.55f + bump, -0.14f, 0.16f);
                    tex.SetPixel(x, y, new Color(sheen, sheen * 0.99f, sheen * 0.97f, 0.92f));
                }
            }
            tex.Apply(false, true);
            return tex;
        }

        // ==================== PROCEDURAL TEXTURE BUILDERS ====================

        private static Texture2D BuildFistTexture(int size)
        {
            Texture2D tex = NewTex(size);
            float half = (size - 1) * 0.5f;
            float outerR = size * 0.44f;
            float innerR = size * 0.31f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - half, dy = y - half;
                float d = Mathf.Sqrt((dx * dx) / 1.08f + (dy * dy) / 0.94f);
                if (d > outerR + 1.2f) tex.SetPixel(x, y, Color.clear);
                else if (d > innerR)
                {
                    float aa = Mathf.Clamp01((outerR + 1.0f - d) * 0.85f);
                    tex.SetPixel(x, y, new Color(0.07f, 0.06f, 0.06f, aa));
                }
                else
                {
                    float shade = 0.92f + Mathf.Clamp((-dx * 0.008f + dy * 0.010f), -0.14f, 0.12f);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, 1f));
                }
            }
            tex.Apply(false, true);
            return tex;
        }

        // Open ridge-hand / Chi Sao palm / grappling hand (wider + extended fingers silhouette pointing +Z!)
        private static Texture2D BuildOpenPalmTexture(int size)
        {
            Texture2D tex = NewTex(size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / (size * 0.5f); // -1..1
                float ny = (y - half) / (size * 0.5f); // -1..1 (+ny = fingertips forward)

                // Palm ellipse + forward finger pad + side thumb lobe
                float palmD  = Mathf.Sqrt((nx * nx) / 0.34f + ((ny + 0.10f) * (ny + 0.10f)) / 0.42f);
                float fingD  = Mathf.Sqrt((nx * nx) / 0.24f + ((ny - 0.34f) * (ny - 0.34f)) / 0.22f);
                float thumbD = Mathf.Sqrt(((nx - 0.46f) * (nx - 0.46f)) / 0.08f + ((ny + 0.05f) * (ny + 0.05f)) / 0.10f);
                float d = Mathf.Min(palmD, Mathf.Min(fingD, thumbD));

                if (d > 1.04f) tex.SetPixel(x, y, Color.clear);
                else if (d > 0.78f)
                {
                    float aa = Mathf.Clamp01((1.04f - d) * 5.5f);
                    tex.SetPixel(x, y, new Color(0.07f, 0.06f, 0.06f, aa));
                }
                else
                {
                    float shade = 0.93f + Mathf.Clamp(-nx * 0.12f + ny * 0.12f, -0.14f, 0.12f);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, 1f));
                }
            }
            tex.Apply(false, true);
            return tex;
        }

        // Distinct elongated martial arts foot/shin boot pointing along +Z (forward kick vector!)
        private static Texture2D BuildFootBootTexture(int size)
        {
            Texture2D tex = NewTex(size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / (size * 0.5f); // width
                float ny = (y - half) / (size * 0.5f); // length (+ny = kicking sole/toe!)

                // Elongated rounded shin + slightly wider kicking foot sole at front
                float shinD = Mathf.Sqrt((nx * nx) / 0.11f + (ny * ny) / 0.74f);
                float toeD  = Mathf.Sqrt(((nx - 0.10f) * (nx - 0.10f)) / 0.16f + ((ny - 0.46f) * (ny - 0.46f)) / 0.14f);
                float d = Mathf.Min(shinD, toeD);

                if (d > 1.04f) tex.SetPixel(x, y, Color.clear);
                else if (d > 0.76f)
                {
                    float aa = Mathf.Clamp01((1.04f - d) * 5.0f);
                    tex.SetPixel(x, y, new Color(0.06f, 0.06f, 0.07f, aa));
                }
                else
                {
                    // Dark martial arts shin-guard / footwrap with clean cream ankle tape band!
                    bool ankleTape = ny > -0.15f && ny < 0.18f;
                    Color baseCol = ankleTape
                        ? new Color(0.90f, 0.86f, 0.78f, 1f)  // Athletic white shin/ankle wrap
                        : (ny >= 0.18f ? new Color(0.24f, 0.25f, 0.30f, 1f) : new Color(0.32f, 0.34f, 0.40f, 1f));
                    float shade = 0.94f + Mathf.Clamp(-nx * 0.22f + ny * 0.10f, -0.16f, 0.14f);
                    tex.SetPixel(x, y, new Color(baseCol.r * shade, baseCol.g * shade, baseCol.b * shade, 1f));
                }
            }
            tex.Apply(false, true);
            return tex;
        }

        // Sharp bent elbow / knee wedge pointing along +Z!
        private static Texture2D BuildElbowKneeTexture(int size)
        {
            Texture2D tex = NewTex(size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / (size * 0.5f);
                float ny = (y - half) / (size * 0.5f);

                // Tapered chevron / knee-cap wedge pointing toward +ny
                float halfWidthAtY = Mathf.Lerp(0.58f, 0.14f, Mathf.Clamp01((ny + 0.55f) / 1.35f));
                float dx = Mathf.Abs(nx) / Mathf.Max(0.08f, halfWidthAtY);
                float dy = (ny < -0.58f) ? (-0.58f - ny) * 3.5f : (ny > 0.72f ? (ny - 0.72f) * 3.5f : 0f);
                float d = Mathf.Sqrt(dx * dx * 0.85f + dy * dy);

                if (d > 1.04f) tex.SetPixel(x, y, Color.clear);
                else if (d > 0.76f)
                {
                    float aa = Mathf.Clamp01((1.04f - d) * 5.0f);
                    tex.SetPixel(x, y, new Color(0.06f, 0.06f, 0.07f, aa));
                }
                else
                {
                    float shade = 0.92f + Mathf.Clamp(ny * 0.16f - nx * 0.10f, -0.15f, 0.15f);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, 1f));
                }
            }
            tex.Apply(false, true);
            return tex;
        }

        // Sweeping crescent motion-blur arc for hooks, roundhouses, spinning kicks, slashing elbows & staff whirls!
        private static Texture2D BuildSlashArcTexture(int size)
        {
            Texture2D tex = NewTex(size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / (size * 0.5f);
                float ny = (y - half) / (size * 0.5f);
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float ang = Mathf.Atan2(ny, nx); // +PI/2 = +Z (forward)

                // Crescent band centered around +Z (from -55 deg to +55 deg around +PI/2)
                float relAng = Mathf.DeltaAngle(90f, ang * Mathf.Rad2Deg);
                float angNorm = Mathf.Abs(relAng) / 80f;
                if (angNorm >= 1f || r < 0.48f || r > 0.96f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                // Thickest at the apex (relAng == 0), tapering smoothly to razor tips
                float thickness = Mathf.Lerp(0.24f, 0.02f, angNorm * angNorm);
                float rDist = Mathf.Abs(r - 0.76f) / Mathf.Max(0.01f, thickness);
                float a = Mathf.Clamp01(1f - rDist) * Mathf.Clamp01(1f - angNorm * 0.85f);
                a = Mathf.Pow(a, 1.35f) * 0.90f;
                float core = Mathf.Clamp01(1f - rDist * 1.8f);
                tex.SetPixel(x, y, new Color(Mathf.Lerp(0.92f, 1f, core), Mathf.Lerp(0.92f, 1f, core), Mathf.Lerp(0.92f, 1f, core), a));
            }
            tex.Apply(false, true);
            return tex;
        }

        // Expanding radial shockwave ring (One-Inch Punch, Dim Mak, Earth Slam, Suplex, Stance Aura!)
        private static Texture2D BuildShockRingTexture(int size)
        {
            Texture2D tex = NewTex(size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / (size * 0.5f);
                float ny = (y - half) / (size * 0.5f);
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float ring1 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.78f) / 0.14f);
                float ring2 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.50f) / 0.08f) * 0.55f;
                float a = Mathf.Clamp01(ring1 * ring1 + ring2 * ring2) * 0.88f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildSparkTexture(int size)
        {
            Texture2D tex = NewTex(size);
            float half = (size - 1) * 0.5f;
            float maxR = size * 0.46f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - half, dy = y - half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float star = 0.58f + 0.42f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 2f)), 2.2f);
                float norm = d / (maxR * star);
                float a = Mathf.Clamp01(1f - norm);
                tex.SetPixel(x, y, new Color(1f, 0.97f, 0.82f, a * a));
            }
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D NewTex(int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }

        private static Material MakeTexturedMat(Texture2D tex, Color tint)
        {
            Material mat = new Material(ShaderDatabase.Transparent);
            mat.mainTexture = tex;
            mat.color = tint;
            return mat;
        }

        private static Material GetCachedMat(Dictionary<Color32, Material> cache, Texture2D tex, Color tint)
        {
            Color32 key = (Color32)tint;
            if (!cache.TryGetValue(key, out Material mat))
            {
                if (cache.Count > 64) cache.Clear();
                mat = MakeTexturedMat(tex, tint);
                cache[key] = mat;
            }
            return mat;
        }

        private static Color GetSkinColor(Pawn pawn)
        {
            Color c = pawn?.story?.SkinColor ?? new Color(0.92f, 0.78f, 0.66f, 1f);
            c.a = 1f;
            return c;
        }

        private static Material GetFistMat(Pawn pawn)  => GetCachedMat(SkinFistCache,  TexFistCircle, GetSkinColor(pawn));
        private static Material GetPalmMat(Pawn pawn)  => GetCachedMat(SkinPalmCache,  TexOpenPalm,   GetSkinColor(pawn));
        private static Material GetElbowMat(Pawn pawn) => GetCachedMat(SkinElbowCache, TexElbowKnee,  GetSkinColor(pawn));
        private static Material GetSlashMat(Color col) => GetCachedMat(SlashArcCache,  TexSlashArc,   new Color(col.r, col.g, col.b, 0.86f));
        private static Material GetRingMat(Color col)  => GetCachedMat(ShockRingCache, TexShockRing,  new Color(col.r, col.g, col.b, 0.84f));

        private static Material GetKnuckleMat(Pawn pawn)
        {
            Color c = pawn?.equipment?.Primary?.DrawColor ?? new Color(0.84f, 0.74f, 0.42f, 1f);
            c = Color.Lerp(c, new Color(0.90f, 0.88f, 0.84f, 1f), 0.18f);
            c.a = 0.94f;
            return GetCachedMat(KnuckleBandCache, TexKnuckleBand, c);
        }

        // ==================== MESH DRAW HELPERS ====================

        private static Material activeKnuckleMat;

        private static void DrawFist(Vector3 pos, float size, Material mat, bool brass = false)
        {
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.identity, new Vector3(size, 1f, size)), mat, 0);
            if (brass && activeKnuckleMat != null)
            {
                Vector3 gPos = new Vector3(pos.x, pos.y + 0.006f, pos.z + 0.01f);
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(gPos, Quaternion.identity, new Vector3(size * 0.98f, 1f, size * 0.96f)), activeKnuckleMat, 0);
            }
        }

        private static void DrawOrientedMesh(Vector3 pos, float width, float length, float angleDeg, Material mat)
        {
            Quaternion rot = Quaternion.AngleAxis(angleDeg, Vector3.up);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, rot, new Vector3(width, 1f, length)), mat, 0);
        }

        private static void DrawPalm(Vector3 pos, float size, float angleDeg, Material mat)
            => DrawOrientedMesh(pos, size * 1.10f, size * 1.24f, angleDeg, mat);

        private static void DrawFoot(Vector3 pos, float size, float angleDeg)
            => DrawOrientedMesh(pos, size * 1.15f, size * 1.95f, angleDeg, MatFootBoot);

        private static void DrawElbowKnee(Vector3 pos, float size, float angleDeg, Material mat)
            => DrawOrientedMesh(pos, size * 1.18f, size * 1.48f, angleDeg, mat);

        private static void DrawSlashArc(Vector3 pos, float radius, float angleDeg, Color tint)
            => DrawOrientedMesh(pos, radius, radius, angleDeg, GetSlashMat(tint));

        private static void DrawShockRing(Vector3 pos, float radius, Color tint)
            => DrawOrientedMesh(pos, radius, radius, 0f, GetRingMat(tint));

        private static void DrawImpactSpark(Vector3 pos, float size, float angleDeg = 0f)
            => DrawOrientedMesh(pos, size, size, angleDeg, MatPunchSpark);

        private static float DirToAngleDeg(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

        public static float GetAnimTime(int seed) => (Find.TickManager.TicksGame + (seed % 89)) / 60f;

        private static Vector3 OffsetPos(Building b, float dx, float dz, float y)
        {
            Vector3 c = b.DrawPos;
            return new Vector3(c.x + dx, y, c.z + dz);
        }

        private static bool TryGetActiveDojoJob(Pawn pawn, out Building bldg, out CompDojoStation st, out bool isSpar)
        {
            bldg = null; st = null; isSpar = false;
            if (pawn?.jobs?.curJob == null || !pawn.Spawned || pawn.Dead) return false;
            JobDef jdef = pawn.jobs.curJob.def;
            if (jdef != MartialArtsDefOf.MA_DojoTrain && jdef != MartialArtsDefOf.MA_LiveSpar) return false;

            bldg = pawn.jobs.curJob.targetA.Thing as Building;
            if (bldg == null || !bldg.Spawned) return false;
            if (pawn.pather != null && pawn.pather.MovingNow) return false;
            if (pawn.Position.DistanceToSquared(bldg.Position) > 12) return false;

            st = bldg.TryGetComp<CompDojoStation>();
            if (st == null) return false;
            isSpar = jdef == MartialArtsDefOf.MA_LiveSpar;
            return true;
        }

        private static bool TryGetCombatStrike(CompMartialArts comp, out float u, out int dt)
        {
            u = 0f; dt = 0;
            if (comp == null) return false;
            int dur = Mathf.Max(10, comp.LastStrikeDuration);
            dt = Find.TickManager.TicksGame - comp.LastStrikeTick;
            if (dt < 0 || dt >= dur) return false;
            u = dt / (float)dur;
            return true;
        }

        private static bool TryGetVictimReact(CompMartialArts comp, out float u)
        {
            u = 0f;
            if (comp == null || comp.LastVictimKind == VictimReactKind.None) return false;
            int dur = Mathf.Max(10, comp.LastVictimDuration);
            int dt = Find.TickManager.TicksGame - comp.LastVictimTick;
            if (dt < 0 || dt >= dur) return false;
            u = dt / (float)dur;
            return true;
        }

        // ==================== 1. BODY POSITION, LEAP, WEAVE & VICTIM THROW ARCS ====================

        public static void ApplyPawnPositionAndFacing(Pawn pawn, ref Vector3 drawLoc, ref Rot4? rotOverride)
        {
            CompMartialArts comp = pawn.GetComp<CompMartialArts>();
            if (comp != null)
            {
                // A. Live Combat Technique Body Motion (attacker!)
                if (TryGetCombatStrike(comp, out float u, out _))
                {
                    Vector3 fwd = comp.LastStrikeDir;
                    fwd.y = 0f;
                    if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward; else fwd.Normalize();
                    Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
                    float sign = comp.LastStrikeRightHand ? 1f : -1f;

                    switch (comp.LastStrikeKind)
                    {
                        case StrikeAnimKind.UppercutRise:
                        {
                            // Crouch dip first, then spring forward & upward!
                            float dip = u < 0.25f ? -0.10f * Mathf.Sin((u / 0.25f) * Mathf.PI) : 0.20f * Mathf.Sin(((u - 0.25f) / 0.75f) * Mathf.PI);
                            float lunge = Mathf.Sin(u * Mathf.PI) * 0.34f;
                            drawLoc += fwd * lunge + new Vector3(0f, 0f, dip);
                            return;
                        }
                        case StrikeAnimKind.DempseyWeave:
                        {
                            // Authentic figure-eight weaving bob + forward pressure!
                            float weaveX = Mathf.Sin(u * Mathf.PI * 4f) * 0.22f;
                            float bobZ = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)) * -0.08f;
                            drawLoc += fwd * (0.28f * Mathf.Sin(u * Mathf.PI)) + right * weaveX + new Vector3(0f, 0f, bobZ);
                            return;
                        }
                        case StrikeAnimKind.FrontPushKick:
                        {
                            // Slight step forward while hips counter-balance back
                            float push = Mathf.Sin(u * Mathf.PI) * 0.16f;
                            drawLoc += fwd * push;
                            return;
                        }
                        case StrikeAnimKind.SpinningKick360:
                        {
                            // Airborne spinning hop + forward surge!
                            float hopZ = Mathf.Sin(u * Mathf.PI) * 0.26f;
                            float surge = Mathf.Sin(u * Mathf.PI) * 0.36f;
                            drawLoc += fwd * surge + new Vector3(0f, 0f, hopZ);
                            return;
                        }
                        case StrikeAnimKind.FallingAxeKick:
                        {
                            // Lift up slightly then drop into crashing downward heel stomp!
                            float liftZ = u < 0.45f ? Mathf.Sin((u / 0.45f) * Mathf.PI * 0.5f) * 0.16f
                                                    : Mathf.Cos(((u - 0.45f) / 0.55f) * Mathf.PI * 0.5f) * 0.16f - 0.06f * Mathf.Sin(((u - 0.45f) / 0.55f) * Mathf.PI);
                            drawLoc += fwd * (0.24f * Mathf.Sin(u * Mathf.PI)) + new Vector3(0f, 0f, liftZ);
                            return;
                        }
                        case StrikeAnimKind.FlyingKneeLeap:
                        {
                            // High airborne flying knee launch!
                            float jumpZ = Mathf.Sin(u * Mathf.PI) * 0.36f;
                            float surge = Mathf.Sin(u * Mathf.PI) * 0.48f;
                            drawLoc += fwd * surge + new Vector3(0f, 0f, jumpZ);
                            return;
                        }
                        case StrikeAnimKind.DoubleLegTakedown:
                        {
                            // Low wrestling level-change bull rush!
                            float drive = u < 0.60f ? Mathf.Sin((u / 0.60f) * Mathf.PI * 0.5f) * 0.52f
                                                    : (1f - (u - 0.60f) / 0.40f) * 0.52f;
                            drawLoc += fwd * drive + new Vector3(0f, 0f, -0.10f * Mathf.Sin(u * Mathf.PI));
                            return;
                        }
                        case StrikeAnimKind.HipThrowSuplex:
                        {
                            // Step deep into hips, lift, then arch back slamming the target!
                            float stepIn = Mathf.Sin(u * Mathf.PI) * 0.34f;
                            float archBack = u > 0.45f ? -0.16f * Mathf.Sin(((u - 0.45f) / 0.55f) * Mathf.PI) : 0f;
                            drawLoc += fwd * (stepIn + archBack) + right * (0.08f * sign * Mathf.Sin(u * Mathf.PI));
                            return;
                        }
                        case StrikeAnimKind.ChokeOrJointLock:
                        {
                            // Latch tight onto opponent and wrench!
                            float closeIn = Mathf.Sin(u * Mathf.PI) * 0.38f;
                            float wrench = Mathf.Sin(u * Mathf.PI * 5f) * 0.05f;
                            drawLoc += fwd * closeIn + right * wrench;
                            return;
                        }
                        case StrikeAnimKind.StanceWeaveBuff:
                        {
                            // Boxing Bob & Weave head-slip figure-8!
                            float weave = Mathf.Sin(u * Mathf.PI * 4f) * 0.16f;
                            float dip = -Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)) * 0.08f;
                            drawLoc += right * weave + new Vector3(0f, 0f, dip);
                            return;
                        }
                        case StrikeAnimKind.StanceAuraBuff:
                        {
                            // Poised martial arts focus lift!
                            drawLoc += new Vector3(0f, 0f, 0.06f * Mathf.Sin(u * Mathf.PI));
                            return;
                        }
                        default:
                        {
                            float amp = comp.LastStrikeIsHeavy ? 0.30f : 0.16f;
                            drawLoc += fwd * (Mathf.Sin(u * Mathf.PI) * amp);
                            return;
                        }
                    }
                }

                // B. Victim Reaction Body Motion (thrown upside-down, slammed flat, knocked up!)
                if (TryGetVictimReact(comp, out float vu))
                {
                    Vector3 away = comp.LastVictimDir;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.001f) away = Vector3.forward; else away.Normalize();

                    switch (comp.LastVictimKind)
                    {
                        case VictimReactKind.FlippedThrow:
                        {
                            // Victim launches into a dramatic overhead throw arc!
                            float arcZ = Mathf.Sin(vu * Mathf.PI) * 0.56f;
                            float toss = Mathf.Sin(vu * Mathf.PI) * 0.34f;
                            drawLoc += away * toss + new Vector3(0f, 0.04f, arcZ);
                            return;
                        }
                        case VictimReactKind.SlammedFlat:
                        {
                            float slam = Mathf.Sin(vu * Mathf.PI) * 0.32f;
                            float dropZ = -0.10f * Mathf.Sin(vu * Mathf.PI);
                            drawLoc += away * slam + new Vector3(0f, 0f, dropZ);
                            return;
                        }
                        case VictimReactKind.KnockedUp:
                        {
                            float popZ = Mathf.Sin(vu * Mathf.PI) * 0.28f;
                            drawLoc += away * (0.16f * Mathf.Sin(vu * Mathf.PI)) + new Vector3(0f, 0.02f, popZ);
                            return;
                        }
                        case VictimReactKind.GrappleShudder:
                        {
                            Vector3 perp = new Vector3(away.z, 0f, -away.x);
                            drawLoc += perp * (Mathf.Sin(vu * Mathf.PI * 8f) * 0.06f);
                            return;
                        }
                        case VictimReactKind.StaggerBack:
                        {
                            drawLoc += away * (Mathf.Sin(vu * Mathf.PI) * 0.18f);
                            return;
                        }
                    }
                }
            }

            // C. Dojo Stations & Live 2-Pawn Sparring
            if (!TryGetActiveDojoJob(pawn, out Building bldg, out CompDojoStation st, out bool isSpar)) return;

            float t = GetAnimTime(isSpar ? bldg.thingIDNumber : pawn.thingIDNumber);
            float y = drawLoc.y + 0.04f;
            float sqSign = (bldg.Rotation == Rot4.South || bldg.Rotation == Rot4.West) ? -1f : 1f;

            if (isSpar)
            {
                if (!st.HasTwoFighters)
                {
                    // Solo warm-up bounce in center of ring while waiting for a sparring partner (no punching ghosts!)
                    rotOverride = Rot4.South;
                    float swayX = Mathf.Sin(t * 2.6f) * 0.14f;
                    float hopZ  = Mathf.Abs(Mathf.Sin(t * 6.5f)) * 0.045f;
                    drawLoc = OffsetPos(bldg, swayX, hopZ, y);
                    return;
                }

                bool isRight = st.IsSlotB(pawn);
                float spread = bldg.def.size.x >= 4 ? 0.92f : (bldg.def.size.x == 3 ? 0.76f : 0.56f);
                float cycle = (t * 0.90f) % 2f;
                float aAttack = cycle < 0.70f ? Mathf.Sin((cycle / 0.70f) * Mathf.PI) : 0f;
                float bAttack = (cycle >= 1.0f && cycle < 1.70f) ? Mathf.Sin(((cycle - 1.0f) / 0.70f) * Mathf.PI) : 0f;
                float footworkZ = Mathf.Sin(t * 3.2f + (isRight ? 1.8f : 0f)) * 0.22f;
                float bob = Mathf.Abs(Mathf.Sin(t * 8.5f)) * 0.04f;

                if (!isRight)
                {
                    rotOverride = Rot4.East;
                    float x = -spread + 0.44f * aAttack - 0.16f * bAttack;
                    drawLoc = OffsetPos(bldg, x, footworkZ + bob, y);
                }
                else
                {
                    rotOverride = Rot4.West;
                    float x = spread - 0.44f * bAttack + 0.16f * aAttack;
                    drawLoc = OffsetPos(bldg, x, footworkZ + bob, y);
                }
                return;
            }

            switch (st.Props.stationKind)
            {
                case DojoStationKind.SpeedBag:
                {
                    rotOverride = Rot4.North;
                    float rhythm = Mathf.Sin(t * 14f);
                    drawLoc = OffsetPos(bldg, 0.14f * sqSign + 0.04f * rhythm, -0.76f + 0.07f * Mathf.Abs(rhythm), y);
                    break;
                }
                case DojoStationKind.WoodenDummy:
                {
                    rotOverride = Rot4.North;
                    float burst = Mathf.Sin(t * 9.5f);
                    float step = Mathf.Sin(t * 2.4f) * 0.15f;
                    drawLoc = OffsetPos(bldg, step, -0.78f + 0.12f * Mathf.Abs(burst), y);
                    break;
                }
                case DojoStationKind.MakiwaraPost:
                {
                    rotOverride = Rot4.North;
                    float p = (t / 1.45f) % 1f;
                    float strike = p < 0.28f ? Mathf.Sin((p / 0.28f) * Mathf.PI) : 0f;
                    drawLoc = OffsetPos(bldg, 0.05f * strike, -0.76f + 0.18f * strike, y);
                    break;
                }
                case DojoStationKind.GrapplingDummy:
                {
                    rotOverride = Rot4.South;
                    float shift = Mathf.Sin(t * 2.8f);
                    drawLoc = OffsetPos(bldg, 0.15f * shift, -0.22f + 0.08f * Mathf.Abs(shift), y + 0.02f);
                    break;
                }
                case DojoStationKind.HeavyTire:
                {
                    rotOverride = Rot4.North;
                    float p = (t / 2.2f) % 1f;
                    float flip = p < 0.40f ? Mathf.Sin((p / 0.40f) * Mathf.PI) : 0f;
                    drawLoc = OffsetPos(bldg, 0f, -0.78f + 0.22f * flip, y);
                    break;
                }
            }
        }

        // ==================== 2. MULTI-LIMB & VFX CHOREOGRAPHY RENDERER ====================

        public static void DrawAnimatedHands(Pawn pawn, Vector3 drawLoc, Rot4? rotOverride)
        {
            if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Downed) return;

            float handY = drawLoc.y + 0.045f;
            float baseSize = 0.23f * Mathf.Clamp(pawn.BodySize, 0.75f, 1.35f);
            string eqDef = pawn.equipment?.Primary?.def?.defName;
            bool hasBrass = eqDef == "MA_BrassKnuckles" || eqDef == "MA_SpikedGrapplerRings";
            activeKnuckleMat = hasBrass ? GetKnuckleMat(pawn) : null;

            CompMartialArts comp = pawn.GetComp<CompMartialArts>();
            if (comp != null)
            {
                // A. LIVE COMBAT TECHNIQUE CHOREOGRAPHY (All 18 Biomechanical Moves!)
                if (TryGetCombatStrike(comp, out float u, out int dt))
                {
                    DrawCombatChoreography(pawn, comp, drawLoc, handY, baseSize, hasBrass, u, dt);
                    return;
                }

                // B. VICTIM IMPACT GROUND RING ON THROW/SLAM LANDING!
                if (TryGetVictimReact(comp, out float vu) &&
                    (comp.LastVictimKind == VictimReactKind.FlippedThrow || comp.LastVictimKind == VictimReactKind.SlammedFlat) &&
                    vu > 0.62f)
                {
                    float r = Mathf.Lerp(0.45f, 1.35f, (vu - 0.62f) / 0.38f);
                    DrawShockRing(new Vector3(drawLoc.x, handY - 0.02f, drawLoc.z - 0.12f), r, new Color(1f, 0.86f, 0.45f));
                }
            }

            // C. DOJO STATIONS & STYLE-SPECIFIC LIVE 2-PAWN SPARRING!
            if (!TryGetActiveDojoJob(pawn, out Building bldg, out CompDojoStation st, out bool isSpar)) return;

            float t = GetAnimTime(isSpar ? bldg.thingIDNumber : pawn.thingIDNumber);
            if (isSpar)
            {
                DrawStyleSpecificSparring(pawn, comp, st, drawLoc, handY, baseSize, hasBrass, t);
                return;
            }

            DrawSoloDojoStationHands(pawn, st, drawLoc, handY, baseSize, hasBrass, t);
        }

        private static void DrawCombatChoreography(Pawn pawn, CompMartialArts comp, Vector3 drawLoc, float handY, float sz, bool brass, float u, int dt)
        {
            Vector3 fwd = comp.LastStrikeDir;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward; else fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            float fwdDeg = DirToAngleDeg(fwd);
            float sign = comp.LastStrikeRightHand ? 1f : -1f;
            Vector3 center = new Vector3(drawLoc.x, handY, drawLoc.z - 0.06f);
            Color accent = comp.LastStrikeAccent;

            Material fistMat  = GetFistMat(pawn);
            Material palmMat  = GetPalmMat(pawn);
            Material elbowMat = GetElbowMat(pawn);

            float snapExt = u < 0.35f ? Mathf.Sin((u / 0.35f) * Mathf.PI * 0.5f)
                                      : Mathf.Cos(((u - 0.35f) / 0.65f) * Mathf.PI * 0.5f);

            switch (comp.LastStrikeKind)
            {
                // 1. STRAIGHT PUNCH
                case StrikeAnimKind.StraightPunch:
                {
                    float reach = (comp.LastStrikeIsHeavy ? 0.62f : 0.48f) * snapExt;
                    Vector3 punch = center + fwd * (0.18f + reach) + right * (0.17f * sign * (1f - 0.55f * snapExt));
                    Vector3 guard = center + fwd * 0.16f - right * (0.21f * sign);
                    DrawFist(guard, sz * 0.92f, fistMat, brass);
                    DrawFist(punch, sz * 1.06f, fistMat, brass);
                    if (snapExt > 0.78f) DrawImpactSpark(punch + fwd * 0.12f, 0.36f, dt * 19f);
                    break;
                }

                // 2. JAB-CROSS / PEEK-A-BOO MULTI-PUNCH COMBO
                case StrikeAnimKind.JabCrossCombo:
                {
                    int punches = Mathf.Clamp(comp.LastStrikeHits, 2, 3);
                    float seg = 1f / punches;
                    int idx = Mathf.Min(punches - 1, Mathf.FloorToInt(u / seg));
                    float lu = (u - idx * seg) / seg;
                    float ext = Mathf.Sin(lu * Mathf.PI);
                    float hSign = (idx % 2 == 0) ? -sign : sign;

                    Vector3 actPos = center + fwd * (0.18f + 0.58f * ext) + right * (0.18f * hSign * (1f - 0.65f * ext));
                    Vector3 grdPos = center + fwd * 0.16f - right * (0.20f * hSign);
                    DrawFist(grdPos, sz * 0.94f, fistMat, brass);
                    DrawFist(actPos, sz * (1.02f + 0.10f * ext), fistMat, brass);
                    if (ext > 0.80f) DrawImpactSpark(actPos + fwd * 0.11f, 0.34f, dt * 27f);
                    break;
                }

                // 3. WIDE CURVED HOOK SWEEP (Liver Rip, Check Hook, Iron Chin KO)
                case StrikeAnimKind.HookSweep:
                {
                    // Sweeps wide laterally then arcs sharply across the centerline!
                    float sweepRad = Mathf.Lerp(-1.15f, 1.05f, u) * sign;
                    float arcR = 0.62f * Mathf.Sin(u * Mathf.PI);
                    Vector3 hookPos = center + fwd * (0.22f + Mathf.Cos(sweepRad) * arcR) + right * (Mathf.Sin(sweepRad) * arcR + 0.10f * sign);
                    Vector3 guard   = center + fwd * 0.14f - right * (0.22f * sign);

                    DrawFist(guard, sz * 0.92f, fistMat, brass);
                    if (u > 0.18f && u < 0.82f)
                        DrawSlashArc(center + fwd * 0.24f, 1.15f, fwdDeg + sweepRad * 26f, accent);
                    DrawFist(hookPos, sz * 1.18f, fistMat, brass);
                    if (u > 0.42f && u < 0.72f)
                        DrawImpactSpark(hookPos + fwd * 0.10f, 0.48f, dt * 23f);
                    break;
                }

                // 4. EXPLOSIVE RISING UPPERCUT / GAZELLE PUNCH
                case StrikeAnimKind.UppercutRise:
                {
                    float wind = u < 0.25f ? (u / 0.25f) : 1f;
                    float rise = u >= 0.25f ? Mathf.Sin(((u - 0.25f) / 0.75f) * Mathf.PI) : 0f;
                    Vector3 upperPos = center
                        + fwd * (0.16f + 0.48f * rise)
                        + right * (0.14f * sign * (1f - 0.7f * rise))
                        + new Vector3(0f, 0.01f, -0.18f * (1f - rise) * wind + 0.36f * rise);
                    Vector3 guard = center + fwd * 0.15f - right * (0.22f * sign);

                    DrawFist(guard, sz * 0.92f, fistMat, brass);
                    if (rise > 0.40f)
                        DrawSlashArc(center + fwd * 0.36f + new Vector3(0f, 0.005f, 0.16f * rise), 0.95f, fwdDeg, accent);
                    DrawFist(upperPos, sz * (1.05f + 0.18f * rise), fistMat, brass);
                    if (rise > 0.78f)
                        DrawImpactSpark(upperPos + new Vector3(0f, 0.01f, 0.12f), 0.50f, dt * 31f);
                    break;
                }

                // 5. DEMPSEY ROLL (4 Alternating Figure-8 Power Hooks!)
                case StrikeAnimKind.DempseyWeave:
                {
                    float phase = u * 4f;
                    int idx = Mathf.Min(3, Mathf.FloorToInt(phase));
                    float lu = phase - idx;
                    float hSign = (idx % 2 == 0) ? 1f : -1f;
                    float sweep = Mathf.Lerp(-1.10f, 0.95f, lu) * hSign;
                    float ext = Mathf.Sin(lu * Mathf.PI);

                    Vector3 hookPos = center + fwd * (0.20f + Mathf.Cos(sweep) * 0.58f * ext) + right * (Mathf.Sin(sweep) * 0.58f * ext);
                    Vector3 offPos  = center + fwd * 0.18f - right * (0.24f * hSign);

                    DrawSlashArc(center + fwd * 0.26f, 1.20f, fwdDeg + sweep * 32f, accent);
                    DrawFist(offPos, sz * 0.96f, fistMat, brass);
                    DrawFist(hookPos, sz * 1.16f, fistMat, brass);
                    if (ext > 0.78f) DrawImpactSpark(hookPos + fwd * 0.10f, 0.44f, dt * 35f);
                    break;
                }

                // 6. FRONT / TEEP / SIDE THRUST / GROIN / SPARTAN PUSH KICK!
                case StrikeAnimKind.FrontPushKick:
                {
                    // Both fists pull tight to chest guard; kicking FOOT/SHIN pistons straight out!
                    Vector3 guardL = center + fwd * 0.12f - right * 0.20f;
                    Vector3 guardR = center + fwd * 0.12f + right * 0.20f;
                    DrawFist(guardL, sz * 0.88f, fistMat, brass);
                    DrawFist(guardR, sz * 0.88f, fistMat, brass);

                    Vector3 kickPos = center + fwd * (0.24f + 0.68f * snapExt) + right * (0.06f * sign) + new Vector3(0f, 0.008f, -0.05f);
                    DrawFoot(kickPos, sz * (1.00f + 0.14f * snapExt), fwdDeg);
                    if (snapExt > 0.75f)
                    {
                        DrawImpactSpark(kickPos + fwd * 0.18f, 0.46f, fwdDeg);
                        DrawShockRing(kickPos + fwd * 0.16f, 0.45f + 0.45f * (1f - snapExt), accent);
                    }
                    break;
                }

                // 7. LOW CALF KICK / ACOUSTIC FOOTWORK SWEEP / TRIP!
                case StrikeAnimKind.LowShinChop:
                {
                    Vector3 guardL = center + fwd * 0.12f - right * 0.22f;
                    Vector3 guardR = center + fwd * 0.12f + right * 0.22f;
                    DrawFist(guardL, sz * 0.86f, fistMat, brass);
                    DrawFist(guardR, sz * 0.86f, fistMat, brass);

                    float sweepRad = Mathf.Lerp(-1.25f, 0.90f, u) * sign;
                    float r = 0.68f * Mathf.Sin(u * Mathf.PI);
                    Vector3 footPos = center + fwd * (0.14f + Mathf.Cos(sweepRad) * r) + right * (Mathf.Sin(sweepRad) * r) + new Vector3(0f, 0.002f, -0.22f);
                    if (u > 0.15f && u < 0.85f)
                        DrawSlashArc(center + fwd * 0.20f + new Vector3(0f, 0f, -0.18f), 1.25f, fwdDeg + sweepRad * 30f, accent);
                    DrawFoot(footPos, sz * 1.05f, fwdDeg + sweepRad * Mathf.Rad2Deg * 0.65f);
                    if (u > 0.45f && u < 0.75f) DrawImpactSpark(footPos + fwd * 0.10f, 0.36f, dt * 21f);
                    break;
                }

                // 8. HIGH ROUNDHOUSE / SWITCH BODY KICK / TWIN DOUBLE-KICK!
                case StrikeAnimKind.RoundhouseKick:
                {
                    int kicks = Mathf.Clamp(comp.LastStrikeHits, 1, 2);
                    float seg = 1f / kicks;
                    int idx = Mathf.Min(kicks - 1, Mathf.FloorToInt(u / seg));
                    float lu = (u - idx * seg) / seg;
                    float kSign = (idx % 2 == 0) ? sign : -sign;
                    float sweepRad = Mathf.Lerp(-1.35f, 1.15f, lu) * kSign;
                    float ext = Mathf.Sin(lu * Mathf.PI);

                    DrawFist(center + fwd * 0.10f - right * (0.24f * kSign), sz * 0.86f, fistMat, brass);
                    DrawFist(center + fwd * 0.12f + right * (0.18f * kSign), sz * 0.86f, fistMat, brass);

                    Vector3 footPos = center + fwd * (0.18f + Mathf.Cos(sweepRad) * 0.74f * ext) + right * (Mathf.Sin(sweepRad) * 0.74f * ext) + new Vector3(0f, 0.01f, 0.05f * idx);
                    DrawSlashArc(center + fwd * 0.24f, 1.42f, fwdDeg + sweepRad * 35f, accent);
                    DrawFoot(footPos, sz * 1.15f, fwdDeg + sweepRad * Mathf.Rad2Deg * 0.7f);
                    if (ext > 0.78f) DrawImpactSpark(footPos + fwd * 0.12f, 0.48f, dt * 24f);
                    break;
                }

                // 9. SPINNING BACK KICK / TORNADO KICK / DRAGON KICK (360° AIRBORNE SPIN!)
                case StrikeAnimKind.SpinningKick360:
                {
                    float spinDeg = u * 360f * sign;
                    float ext = Mathf.Sin(u * Mathf.PI);
                    Vector3 spinDir = Quaternion.AngleAxis(spinDeg, Vector3.up) * fwd;

                    // Giant circular wind-slash arc + whipping kicking foot!
                    DrawSlashArc(center + fwd * 0.16f, 1.55f, fwdDeg + spinDeg, accent);
                    Vector3 footPos = center + spinDir * (0.28f + 0.56f * ext) + new Vector3(0f, 0.012f, 0.10f * ext);
                    DrawFoot(footPos, sz * 1.22f, DirToAngleDeg(spinDir));
                    if (u > 0.42f && u < 0.78f)
                    {
                        DrawImpactSpark(center + fwd * 0.72f, 0.58f, spinDeg);
                        DrawShockRing(center + fwd * 0.62f, Mathf.Lerp(0.40f, 1.30f, (u - 0.42f) / 0.36f), accent);
                    }
                    break;
                }

                // 10. FALLING AXE KICK (High overhead lift -> crashing downward heel smash!)
                case StrikeAnimKind.FallingAxeKick:
                {
                    DrawFist(center + fwd * 0.10f - right * 0.22f, sz * 0.86f, fistMat, brass);
                    DrawFist(center + fwd * 0.10f + right * 0.22f, sz * 0.86f, fistMat, brass);

                    float lift = u < 0.45f ? Mathf.Sin((u / 0.45f) * Mathf.PI * 0.5f) : 1f;
                    float slam = u >= 0.45f ? Mathf.Clamp01((u - 0.45f) / 0.35f) : 0f;
                    float heightZ = Mathf.Lerp(0f, 0.58f, lift) - Mathf.Lerp(0f, 0.72f, slam * slam);
                    float reachF  = Mathf.Lerp(0.18f, 0.68f, Mathf.Clamp01(u * 1.5f));

                    Vector3 footPos = center + fwd * reachF + new Vector3(0f, 0.014f, heightZ);
                    DrawFoot(footPos, sz * 1.18f, fwdDeg);
                    if (u >= 0.48f && u < 0.85f)
                        DrawSlashArc(center + fwd * 0.56f + new Vector3(0f, 0.008f, 0.10f), 1.10f, fwdDeg, accent);
                    if (u >= 0.68f)
                    {
                        DrawImpactSpark(center + fwd * 0.64f, 0.56f, dt * 15f);
                        DrawShockRing(center + fwd * 0.64f, Mathf.Lerp(0.35f, 1.25f, (u - 0.68f) / 0.32f), accent);
                    }
                    break;
                }

                // 11. MUAY THAI PLUM CLINCH KNEE (Dual hands pull neck + twin rising knees!)
                case StrikeAnimKind.ClinchKnee:
                {
                    float pull = Mathf.Sin(u * Mathf.PI);
                    // Both open palms lock forward on enemy neck and pull downward/inward!
                    Vector3 handL = center + fwd * (0.48f - 0.14f * pull) - right * 0.17f + new Vector3(0f, 0f, 0.10f);
                    Vector3 handR = center + fwd * (0.48f - 0.14f * pull) + right * 0.17f + new Vector3(0f, 0f, 0.10f);
                    DrawPalm(handL, sz * 0.96f, fwdDeg + 20f, palmMat);
                    DrawPalm(handR, sz * 0.96f, fwdDeg - 20f, palmMat);

                    // Twin alternating rising knees!
                    float phase = u * 2f;
                    int kIdx = phase < 1f ? 0 : 1;
                    float ku = phase - kIdx;
                    float kExt = Mathf.Sin(ku * Mathf.PI);
                    float kSign = kIdx == 0 ? 1f : -1f;
                    Vector3 kneePos = center + fwd * (0.18f + 0.46f * kExt) + right * (0.10f * kSign) + new Vector3(0f, 0.01f, -0.10f + 0.16f * kExt);
                    DrawElbowKnee(kneePos, sz * 1.12f, fwdDeg, elbowMat);
                    if (kExt > 0.78f) DrawImpactSpark(kneePos + fwd * 0.12f, 0.42f, dt * 25f);
                    break;
                }

                // 12. FLYING KNEE / TIGER KNEE LEAP!
                case StrikeAnimKind.FlyingKneeLeap:
                {
                    // Arms flung back for aerodynamic knee launch; massive pointed knee surges forward!
                    DrawFist(center - fwd * 0.10f - right * 0.28f, sz * 0.90f, fistMat, brass);
                    DrawFist(center + fwd * 0.08f + right * 0.26f, sz * 0.90f, fistMat, brass);

                    Vector3 kneePos = center + fwd * (0.22f + 0.56f * snapExt) + new Vector3(0f, 0.015f, 0.08f * snapExt);
                    DrawSlashArc(center + fwd * 0.34f, 1.25f, fwdDeg, accent);
                    DrawElbowKnee(kneePos, sz * 1.32f, fwdDeg, elbowMat);
                    if (snapExt > 0.72f)
                    {
                        DrawImpactSpark(kneePos + fwd * 0.16f, 0.62f, dt * 18f);
                        DrawShockRing(kneePos + fwd * 0.14f, Mathf.Lerp(0.40f, 1.30f, u), accent);
                    }
                    break;
                }

                // 13. SLASHING ELBOW (Tight razor-sharp horizontal elbow cut!)
                case StrikeAnimKind.SlashingElbow:
                {
                    float sweepRad = Mathf.Lerp(-1.10f, 1.10f, u) * sign;
                    float ext = Mathf.Sin(u * Mathf.PI);
                    DrawFist(center + fwd * 0.14f - right * (0.20f * sign), sz * 0.90f, fistMat, brass);

                    Vector3 elbPos = center + fwd * (0.20f + Mathf.Cos(sweepRad) * 0.46f * ext) + right * (Mathf.Sin(sweepRad) * 0.46f * ext);
                    DrawSlashArc(center + fwd * 0.24f, 1.05f, fwdDeg + sweepRad * 32f, new Color(1f, 0.32f, 0.26f));
                    DrawElbowKnee(elbPos, sz * 1.15f, fwdDeg + sweepRad * Mathf.Rad2Deg * 0.65f, elbowMat);
                    if (ext > 0.78f) DrawImpactSpark(elbPos + fwd * 0.10f, 0.42f, dt * 29f);
                    break;
                }

                // 14. SPINNING BACK ELBOW (360° Blindside Spin!)
                case StrikeAnimKind.SpinningElbow360:
                {
                    float spinDeg = u * 360f * sign;
                    float ext = Mathf.Sin(u * Mathf.PI);
                    Vector3 spinDir = Quaternion.AngleAxis(spinDeg, Vector3.up) * fwd;
                    DrawSlashArc(center + fwd * 0.18f, 1.35f, fwdDeg + spinDeg, new Color(1f, 0.36f, 0.22f));
                    Vector3 elbPos = center + spinDir * (0.22f + 0.42f * ext);
                    DrawElbowKnee(elbPos, sz * 1.24f, DirToAngleDeg(spinDir), elbowMat);
                    if (u > 0.45f && u < 0.78f) DrawImpactSpark(center + fwd * 0.56f, 0.54f, spinDeg);
                    break;
                }

                // 15. EIGHT-LIMBS BARRAGE (4-Phase: 1=Punch -> 2=Elbow -> 3=Knee -> 4=Roundhouse Kick!)
                case StrikeAnimKind.EightLimbsCombo:
                {
                    float phase = u * 4f;
                    int step = Mathf.Min(3, Mathf.FloorToInt(phase));
                    float lu = phase - step;
                    float ext = Mathf.Sin(lu * Mathf.PI);

                    if (step == 0) // Phase 1: Snappy Straight Punch
                    {
                        Vector3 p = center + fwd * (0.18f + 0.54f * ext) + right * (0.14f * sign);
                        DrawFist(p, sz * 1.08f, fistMat, brass);
                        if (ext > 0.75f) DrawImpactSpark(p + fwd * 0.10f, 0.36f, dt * 20f);
                    }
                    else if (step == 1) // Phase 2: Slashing Elbow
                    {
                        float sw = Mathf.Lerp(-0.9f, 0.9f, lu) * -sign;
                        Vector3 e = center + fwd * (0.20f + Mathf.Cos(sw) * 0.46f * ext) + right * (Mathf.Sin(sw) * 0.46f * ext);
                        DrawSlashArc(center + fwd * 0.22f, 1.05f, fwdDeg + sw * 30f, accent);
                        DrawElbowKnee(e, sz * 1.16f, fwdDeg + sw * 45f, elbowMat);
                        if (ext > 0.75f) DrawImpactSpark(e + fwd * 0.10f, 0.42f, dt * 25f);
                    }
                    else if (step == 2) // Phase 3: Driving Knee
                    {
                        Vector3 k = center + fwd * (0.20f + 0.50f * ext) + new Vector3(0f, 0.01f, 0.08f * ext);
                        DrawElbowKnee(k, sz * 1.22f, fwdDeg, elbowMat);
                        if (ext > 0.75f) DrawImpactSpark(k + fwd * 0.12f, 0.46f, dt * 30f);
                    }
                    else // Phase 4: Finishing Roundhouse Kick!
                    {
                        float sw = Mathf.Lerp(-1.3f, 1.1f, lu) * sign;
                        Vector3 f = center + fwd * (0.20f + Mathf.Cos(sw) * 0.72f * ext) + right * (Mathf.Sin(sw) * 0.72f * ext);
                        DrawSlashArc(center + fwd * 0.24f, 1.40f, fwdDeg + sw * 35f, accent);
                        DrawFoot(f, sz * 1.18f, fwdDeg + sw * 45f);
                        if (ext > 0.75f)
                        {
                            DrawImpactSpark(f + fwd * 0.12f, 0.56f, dt * 35f);
                            DrawShockRing(f + fwd * 0.10f, 0.50f + 0.55f * lu, accent);
                        }
                    }
                    break;
                }

                // 16. DOUBLE-LEG TAKEDOWN / PHALANX RAM (Dual open hands scoop wide & slam!)
                case StrikeAnimKind.DoubleLegTakedown:
                {
                    float reach = Mathf.Sin(u * Mathf.PI);
                    float spread = Mathf.Lerp(0.38f, 0.15f, Mathf.Clamp01(u * 1.6f));
                    Vector3 hL = center + fwd * (0.22f + 0.46f * reach) - right * spread + new Vector3(0f, 0f, -0.10f);
                    Vector3 hR = center + fwd * (0.22f + 0.46f * reach) + right * spread + new Vector3(0f, 0f, -0.10f);
                    DrawPalm(hL, sz * 1.08f, fwdDeg + 28f, palmMat);
                    DrawPalm(hR, sz * 1.08f, fwdDeg - 28f, palmMat);
                    if (u > 0.55f)
                    {
                        DrawShockRing(center + fwd * 0.58f, Mathf.Lerp(0.45f, 1.35f, (u - 0.55f) / 0.45f), accent);
                        if (u < 0.78f) DrawImpactSpark(center + fwd * 0.62f, 0.52f, dt * 14f);
                    }
                    break;
                }

                // 17. JUDO HIP TOSS / GERMAN SUPLEX / HERAKLES EARTH-SLAM!
                case StrikeAnimKind.HipThrowSuplex:
                {
                    float grip = Mathf.Sin(u * Mathf.PI);
                    float liftZ = Mathf.Sin(u * Mathf.PI) * 0.24f;
                    Vector3 hL = center + fwd * (0.28f + 0.22f * grip) - right * 0.20f + new Vector3(0f, 0.01f, liftZ);
                    Vector3 hR = center + fwd * (0.28f + 0.22f * grip) + right * 0.20f + new Vector3(0f, 0.01f, liftZ);
                    DrawPalm(hL, sz * 1.06f, fwdDeg + 35f, palmMat);
                    DrawPalm(hR, sz * 1.06f, fwdDeg - 35f, palmMat);
                    if (u > 0.25f && u < 0.85f)
                        DrawSlashArc(center + fwd * 0.25f + new Vector3(0f, 0.008f, 0.18f), 1.45f, fwdDeg + (u - 0.5f) * 140f, accent);
                    if (u > 0.62f)
                    {
                        DrawShockRing(center + fwd * 0.65f, Mathf.Lerp(0.50f, 1.55f, (u - 0.62f) / 0.38f), accent);
                        if (u < 0.82f) DrawImpactSpark(center + fwd * 0.65f, 0.62f, dt * 22f);
                    }
                    break;
                }

                // 18. CHOKE OR JOINT LOCK (RNC, Guillotine, Kimura, Armbar, Heel Hook, Apopnixis)
                case StrikeAnimKind.ChokeOrJointLock:
                {
                    float squeeze = Mathf.Sin(u * Mathf.PI);
                    float pulse = Mathf.Sin(u * Mathf.PI * 6f) * 0.06f;
                    Vector3 hL = center + fwd * (0.30f + 0.26f * squeeze) - right * (0.16f - pulse);
                    Vector3 hR = center + fwd * (0.30f + 0.26f * squeeze) + right * (0.16f - pulse);
                    DrawPalm(hL, sz * 1.04f, fwdDeg + 42f, palmMat);
                    DrawPalm(hR, sz * 1.04f, fwdDeg - 42f, palmMat);
                    if (u > 0.30f && u < 0.80f)
                        DrawShockRing(center + fwd * 0.52f, 0.42f + 0.22f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)), accent);
                    break;
                }

                // 19. OPEN PALM / RIDGE-HAND / ONE-INCH PUNCH / CHI SAO / DIM MAK!
                case StrikeAnimKind.OpenPalmShock:
                {
                    int strikes = Mathf.Clamp(comp.LastStrikeHits, 1, 4);
                    float seg = 1f / strikes;
                    int idx = Mathf.Min(strikes - 1, Mathf.FloorToInt(u / seg));
                    float lu = (u - idx * seg) / seg;
                    float ext = Mathf.Sin(lu * Mathf.PI);
                    float hSign = (idx % 2 == 0) ? sign : -sign;

                    Vector3 strikePos = center + fwd * (0.18f + 0.54f * ext) + right * (0.14f * hSign * (1f - 0.7f * ext));
                    Vector3 bridgePos = center + fwd * 0.24f - right * (0.18f * hSign);
                    DrawPalm(bridgePos, sz * 0.96f, fwdDeg - 18f * hSign, palmMat);
                    DrawPalm(strikePos, sz * 1.14f, fwdDeg, palmMat);
                    if (ext > 0.74f)
                    {
                        DrawImpactSpark(strikePos + fwd * 0.14f, 0.44f, fwdDeg);
                        DrawShockRing(strikePos + fwd * 0.16f, Mathf.Lerp(0.35f, 1.25f, lu), accent);
                    }
                    break;
                }

                // 20. WHIRLING STAFF / BLUNT POWER SWEEP (360° Full Arc!)
                case StrikeAnimKind.StaffBluntWhirl:
                {
                    float spinDeg = u * 360f * sign;
                    DrawSlashArc(center + fwd * 0.14f, 1.72f, fwdDeg + spinDeg, accent);
                    DrawSlashArc(center + fwd * 0.14f, 1.32f, fwdDeg + spinDeg + 180f, accent);
                    if (u > 0.42f && u < 0.80f)
                    {
                        DrawImpactSpark(center + fwd * 0.70f, 0.58f, spinDeg);
                        DrawShockRing(center + fwd * 0.64f, Mathf.Lerp(0.45f, 1.40f, (u - 0.42f) / 0.38f), accent);
                    }
                    break;
                }

                // 21. STANCE: BOB & WEAVE / HIGH BOXING GUARD
                case StrikeAnimKind.StanceWeaveBuff:
                {
                    float bob = Mathf.Sin(u * Mathf.PI * 4f) * 0.06f;
                    DrawFist(center + fwd * 0.18f - right * 0.20f + new Vector3(0f, 0f, 0.08f + bob), sz * 0.98f, fistMat, brass);
                    DrawFist(center + fwd * 0.18f + right * 0.20f + new Vector3(0f, 0f, 0.08f - bob), sz * 0.98f, fistMat, brass);
                    DrawShockRing(center, Mathf.Lerp(0.55f, 1.15f, Mathf.Sin(u * Mathf.PI)), accent);
                    break;
                }

                // 22. STANCE: CRANE / ECHO-STEP AWARENESS / PHILLY SHELL / SHIN CHECK / GUARD!
                case StrikeAnimKind.StanceAuraBuff:
                {
                    float poise = Mathf.Sin(u * Mathf.PI);
                    DrawPalm(center + fwd * 0.22f - right * (0.28f * poise), sz * 1.00f, fwdDeg - 35f, palmMat);
                    DrawPalm(center + fwd * 0.22f + right * (0.28f * poise), sz * 1.00f, fwdDeg + 35f, palmMat);
                    // Double expanding focus / acoustic sonar rings!
                    DrawShockRing(center, Mathf.Lerp(0.40f, 1.45f, u), accent);
                    if (u > 0.35f)
                        DrawShockRing(center, Mathf.Lerp(0.35f, 1.35f, (u - 0.35f) / 0.65f), accent);
                    break;
                }
            }
        }

        // ==================== 3. STYLE-SPECIFIC LIVE 2-PAWN SPARRING ====================

        private static void DrawStyleSpecificSparring(Pawn pawn, CompMartialArts comp, CompDojoStation st, Vector3 drawLoc, float handY, float sz, bool brass, float t)
        {
            Material fistMat  = GetFistMat(pawn);
            Material palmMat  = GetPalmMat(pawn);
            Material elbowMat = GetElbowMat(pawn);

            // Solo warm-up guard in center of ring while waiting for a partner (ZERO empty-air impact sparks!)
            if (!st.HasTwoFighters)
            {
                float bob = Mathf.Sin(t * 6.5f) * 0.03f;
                DrawFist(new Vector3(drawLoc.x - 0.19f, handY, drawLoc.z - 0.14f + bob), sz * 0.94f, fistMat, brass);
                DrawFist(new Vector3(drawLoc.x + 0.19f, handY, drawLoc.z - 0.14f - bob), sz * 0.94f, fistMat, brass);
                return;
            }

            bool isRight = st.IsSlotB(pawn);
            float dirX = isRight ? -1f : 1f;
            float fwdDeg = isRight ? -90f : 90f;
            float cycle = (t * 0.90f) % 2f;
            bool attacking = isRight ? (cycle >= 1.0f && cycle < 1.72f) : (cycle < 0.72f);
            bool defending = isRight ? (cycle < 0.72f) : (cycle >= 1.0f && cycle < 1.72f);

            float localU = attacking ? ((isRight ? cycle - 1.0f : cycle) / 0.72f) : 0f;
            int exchangeIdx = Mathf.FloorToInt(t * 0.45f) + (isRight ? 1 : 0);

            MartialStyle style = comp != null ? comp.ActiveStyle : MartialStyle.Boxing;
            Color styleCol = MartialTechniqueCatalog.GetStyleColor(style);

            float guardBob = Mathf.Sin(t * 9f) * 0.03f;
            float blockTight = defending ? 0.06f : 0f;

            // Alternate authentic techniques for each style during live sparring!
            bool doKick = attacking && (
                (style == MartialStyle.KarateTaekwondo && exchangeIdx % 2 == 0) ||
                (style == MartialStyle.Savate && exchangeIdx % 2 == 0) ||
                (style == MartialStyle.Bartitsu && exchangeIdx % 3 == 0) ||
                (style == MartialStyle.MuayThai && exchangeIdx % 3 == 0) ||
                (style == MartialStyle.Pankration && exchangeIdx % 3 == 0) ||
                (style == MartialStyle.KravMaga && exchangeIdx % 3 == 1));

            bool doElbowKnee = attacking && (
                (style == MartialStyle.MuayThai && exchangeIdx % 3 == 1));

            bool doPalmChiSao = (style == MartialStyle.BlindMushin) || (style == MartialStyle.KravMaga && exchangeIdx % 3 == 0);
            bool doGrapple    = (style == MartialStyle.BJJWrestling)
                             || (style == MartialStyle.Wrestling)
                             || (style == MartialStyle.Pankration && exchangeIdx % 3 == 1)
                             || (style == MartialStyle.Bartitsu && exchangeIdx % 3 == 2);

            if (doKick)
            {
                // Tight guard + crisp snapping front/roundhouse kick!
                float kExt = Mathf.Sin(localU * Mathf.PI);
                DrawFist(new Vector3(drawLoc.x + dirX * 0.16f, handY, drawLoc.z + 0.06f), sz * 0.88f, fistMat, brass);
                DrawFist(new Vector3(drawLoc.x + dirX * 0.14f, handY, drawLoc.z - 0.10f), sz * 0.88f, fistMat, brass);

                bool roundhouse = (exchangeIdx % 4 == 0);
                float sweep = roundhouse ? Mathf.Lerp(-0.9f, 0.8f, localU) * dirX : 0f;
                Vector3 footPos = new Vector3(
                    drawLoc.x + dirX * (0.22f + 0.62f * kExt),
                    handY + 0.008f,
                    drawLoc.z - 0.06f + Mathf.Sin(sweep) * 0.24f);
                if (roundhouse && kExt > 0.35f)
                    DrawSlashArc(new Vector3(drawLoc.x + dirX * 0.28f, handY + 0.004f, drawLoc.z), 1.15f, fwdDeg + sweep * 24f, styleCol);
                DrawFoot(footPos, sz * 1.10f, fwdDeg + sweep * 32f);
                if (kExt > 0.84f) DrawImpactSpark(footPos + new Vector3(dirX * 0.14f, 0.01f, 0f), 0.38f, t * 90f);
                return;
            }

            if (doElbowKnee)
            {
                // Muay Thai slashing elbow -> driving knee combo!
                float elb  = localU < 0.48f ? Mathf.Sin((localU / 0.48f) * Mathf.PI) : 0f;
                float knee = localU >= 0.46f ? Mathf.Sin(((localU - 0.46f) / 0.54f) * Mathf.PI) : 0f;
                DrawFist(new Vector3(drawLoc.x + dirX * 0.16f, handY, drawLoc.z + 0.06f), sz * 0.90f, fistMat, brass);
                if (elb > 0.05f)
                {
                    Vector3 ePos = new Vector3(drawLoc.x + dirX * (0.20f + 0.44f * elb), handY + 0.008f, drawLoc.z + 0.02f);
                    DrawSlashArc(new Vector3(drawLoc.x + dirX * 0.26f, handY + 0.004f, drawLoc.z), 0.95f, fwdDeg, styleCol);
                    DrawElbowKnee(ePos, sz * 1.12f, fwdDeg, elbowMat);
                    if (elb > 0.82f) DrawImpactSpark(ePos + new Vector3(dirX * 0.10f, 0.01f, 0f), 0.34f, t * 110f);
                }
                else if (knee > 0.05f)
                {
                    Vector3 kPos = new Vector3(drawLoc.x + dirX * (0.20f + 0.48f * knee), handY + 0.01f, drawLoc.z - 0.04f + 0.12f * knee);
                    DrawElbowKnee(kPos, sz * 1.16f, fwdDeg, elbowMat);
                    if (knee > 0.82f) DrawImpactSpark(kPos + new Vector3(dirX * 0.12f, 0.01f, 0f), 0.38f, -t * 110f);
                }
                return;
            }

            if (doGrapple)
            {
                // BJJ / Wrestling / Pankration collar-tie & takedown hand-fighting!
                float shoot = attacking ? Mathf.Sin(localU * Mathf.PI) : 0f;
                Vector3 h1 = new Vector3(drawLoc.x + dirX * (0.22f + 0.38f * shoot), handY, drawLoc.z + 0.10f - 0.04f * shoot);
                Vector3 h2 = new Vector3(drawLoc.x + dirX * (0.22f + 0.38f * shoot), handY + 0.004f, drawLoc.z - 0.10f + 0.04f * shoot);
                DrawPalm(h1, sz * 1.02f, fwdDeg + 24f, palmMat);
                DrawPalm(h2, sz * 1.02f, fwdDeg - 24f, palmMat);
                if (shoot > 0.85f) DrawShockRing(new Vector3(drawLoc.x + dirX * 0.56f, handY, drawLoc.z), 0.55f, styleCol);
                return;
            }

            // Default / Boxing / Chi Sao rapid 1-2 striking exchange!
            float jab   = (attacking && localU < 0.45f) ? Mathf.Sin((localU / 0.45f) * Mathf.PI) : 0f;
            float cross = (attacking && localU >= 0.42f && localU < 0.95f) ? Mathf.Sin(((localU - 0.42f) / 0.53f) * Mathf.PI) : 0f;

            Vector3 leadPos = new Vector3(drawLoc.x + dirX * (0.24f - blockTight + 0.46f * jab), handY, drawLoc.z + 0.05f + guardBob + 0.05f * jab);
            Vector3 rearPos = new Vector3(drawLoc.x + dirX * (0.16f - blockTight * 0.5f + 0.54f * cross), handY + 0.004f, drawLoc.z - 0.11f - guardBob + 0.10f * cross);

            if (doPalmChiSao)
            {
                DrawPalm(leadPos, sz * 1.02f, fwdDeg, palmMat);
                DrawPalm(rearPos, sz * (1.02f + 0.08f * cross), fwdDeg, palmMat);
                if (cross > 0.84f) DrawShockRing(rearPos + new Vector3(dirX * 0.12f, 0.005f, 0f), 0.52f, styleCol);
            }
            else
            {
                DrawFist(leadPos, sz, fistMat, brass);
                DrawFist(rearPos, sz * (1f + 0.08f * cross), fistMat, brass);
                if (cross > 0.45f) DrawSlashArc(new Vector3(drawLoc.x + dirX * 0.28f, handY, drawLoc.z), 0.92f, fwdDeg, styleCol);
            }

            if (jab > 0.86f) DrawImpactSpark(leadPos + new Vector3(dirX * 0.10f, 0.01f, 0f), 0.28f, t * 90f);
            else if (cross > 0.86f) DrawImpactSpark(rearPos + new Vector3(dirX * 0.12f, 0.01f, 0f), 0.36f, -t * 90f);
        }

        // ==================== 4. SOLO DOJO STATION HANDS & KICKS ====================

        private static void DrawSoloDojoStationHands(Pawn pawn, CompDojoStation st, Vector3 drawLoc, float handY, float sz, bool brass, float t)
        {
            Material fistMat = GetFistMat(pawn);
            Material palmMat = GetPalmMat(pawn);

            switch (st.Props.stationKind)
            {
                case DojoStationKind.SpeedBag:
                {
                    float lPunch = Mathf.Max(0f, Mathf.Sin(t * 14f));
                    float rPunch = Mathf.Max(0f, -Mathf.Sin(t * 14f));
                    DrawFist(new Vector3(drawLoc.x - 0.19f + 0.08f * lPunch, handY, drawLoc.z + 0.18f + 0.36f * lPunch), sz, fistMat, brass);
                    DrawFist(new Vector3(drawLoc.x + 0.19f - 0.08f * rPunch, handY, drawLoc.z + 0.18f + 0.36f * rPunch), sz, fistMat, brass);
                    break;
                }
                case DojoStationKind.WoodenDummy:
                {
                    // Authentic Wing Chun open-palm Pak Sao / Chi Sao strikes!
                    float lSnap = Mathf.Max(0f, Mathf.Sin(t * 11f));
                    float rSnap = Mathf.Max(0f, Mathf.Sin(t * 11f + Mathf.PI));
                    Vector3 lPos = new Vector3(drawLoc.x - 0.22f + 0.12f * lSnap, handY, drawLoc.z + 0.12f + 0.42f * lSnap);
                    Vector3 rPos = new Vector3(drawLoc.x + 0.22f - 0.12f * rSnap, handY, drawLoc.z + 0.12f + 0.42f * rSnap);
                    DrawPalm(lPos, sz * 1.02f, -12f, palmMat);
                    DrawPalm(rPos, sz * 1.02f,  12f, palmMat);
                    if (lSnap > 0.90f) DrawImpactSpark(lPos + new Vector3(0f, 0.01f, 0.08f), 0.24f, 20f);
                    if (rSnap > 0.90f) DrawImpactSpark(rPos + new Vector3(0f, 0.01f, 0.08f), 0.24f, -20f);
                    break;
                }
                case DojoStationKind.MakiwaraPost:
                {
                    // Alternates Karate gyaku-zuki punch AND snapping front kick!
                    float rep = t / 1.45f;
                    int repIdx = Mathf.FloorToInt(rep);
                    float p = rep - repIdx;
                    float strike = p < 0.28f ? Mathf.Sin((p / 0.28f) * Mathf.PI) : 0f;

                    if (repIdx % 2 == 1)
                    {
                        DrawFist(new Vector3(drawLoc.x - 0.22f, handY, drawLoc.z + 0.04f), sz * 0.90f, fistMat, brass);
                        DrawFist(new Vector3(drawLoc.x + 0.22f, handY, drawLoc.z + 0.04f), sz * 0.90f, fistMat, brass);
                        Vector3 kickPos = new Vector3(drawLoc.x + 0.04f, handY + 0.008f, drawLoc.z + 0.14f + 0.56f * strike);
                        DrawFoot(kickPos, sz * 1.12f, 0f);
                        if (strike > 0.85f) DrawImpactSpark(kickPos + new Vector3(0f, 0.01f, 0.14f), 0.38f, 0f);
                    }
                    else
                    {
                        Vector3 chamberL = new Vector3(drawLoc.x - 0.24f, handY, drawLoc.z - 0.05f - 0.08f * strike);
                        Vector3 powerR   = new Vector3(drawLoc.x + 0.20f - 0.14f * strike, handY, drawLoc.z + 0.06f + 0.52f * strike);
                        DrawFist(chamberL, sz * 0.94f, fistMat, brass);
                        DrawFist(powerR, sz * (1f + 0.12f * strike), fistMat, brass);
                        if (strike > 0.85f) DrawImpactSpark(powerR + new Vector3(0f, 0.01f, 0.10f), 0.38f, 45f);
                    }
                    break;
                }
                case DojoStationKind.GrapplingDummy:
                {
                    float shift = Mathf.Sin(t * 2.8f);
                    DrawPalm(new Vector3(drawLoc.x - 0.20f + 0.07f * shift, handY, drawLoc.z - 0.16f - 0.06f * shift), sz * 1.02f, 155f, palmMat);
                    DrawPalm(new Vector3(drawLoc.x + 0.20f + 0.07f * shift, handY, drawLoc.z - 0.16f + 0.06f * shift), sz * 1.02f, -155f, palmMat);
                    break;
                }
                case DojoStationKind.HeavyTire:
                {
                    float p = (t / 2.2f) % 1f;
                    float flip = p < 0.40f ? Mathf.Sin((p / 0.40f) * Mathf.PI) : 0f;
                    DrawPalm(new Vector3(drawLoc.x - 0.26f, handY, drawLoc.z + 0.14f + 0.34f * flip), sz * 1.06f, 0f, palmMat);
                    DrawPalm(new Vector3(drawLoc.x + 0.26f, handY, drawLoc.z + 0.14f + 0.34f * flip), sz * 1.06f, 0f, palmMat);
                    break;
                }
            }
        }

        // ==================== 5. LIVE 60 FPS BODY ANGLES (SPINS, SUPLEX ARCH, VICTIM FLIPS!) ====================

        public static bool TryGetPawnBodyAngle(Pawn pawn, out float angle)
        {
            angle = 0f;
            CompMartialArts comp = pawn.GetComp<CompMartialArts>();
            if (comp != null)
            {
                // A. Live Combat Technique Body Rotation (360° Spins, Suplex Arch, Counterbalance Leans!)
                if (TryGetCombatStrike(comp, out float u, out _))
                {
                    float sign = comp.LastStrikeRightHand ? 1f : -1f;
                    float sideSign = comp.LastStrikeDir.x < -0.1f ? -1f : 1f;

                    switch (comp.LastStrikeKind)
                    {
                        case StrikeAnimKind.SpinningKick360:
                        case StrikeAnimKind.SpinningElbow360:
                        case StrikeAnimKind.StaffBluntWhirl:
                            angle = u * 360f * sign;
                            return true;

                        case StrikeAnimKind.DempseyWeave:
                            angle = Mathf.Sin(u * Mathf.PI * 4f) * 26f;
                            return true;

                        case StrikeAnimKind.StanceWeaveBuff:
                            angle = Mathf.Sin(u * Mathf.PI * 4f) * 20f;
                            return true;

                        case StrikeAnimKind.FrontPushKick:
                            // Authentic kick counterbalance lean BACK!
                            angle = -24f * sideSign * Mathf.Sin(u * Mathf.PI);
                            return true;

                        case StrikeAnimKind.RoundhouseKick:
                            angle = -34f * sideSign * Mathf.Sin(u * Mathf.PI);
                            return true;

                        case StrikeAnimKind.LowShinChop:
                            angle = 22f * sideSign * Mathf.Sin(u * Mathf.PI);
                            return true;

                        case StrikeAnimKind.FallingAxeKick:
                            angle = u < 0.45f
                                ? -26f * sideSign * Mathf.Sin((u / 0.45f) * Mathf.PI * 0.5f)
                                : Mathf.Lerp(-26f, 24f, (u - 0.45f) / 0.55f) * sideSign;
                            return true;

                        case StrikeAnimKind.FlyingKneeLeap:
                            angle = 32f * sideSign * Mathf.Sin(u * Mathf.PI);
                            return true;

                        case StrikeAnimKind.DoubleLegTakedown:
                            angle = 40f * sideSign * Mathf.Sin(u * Mathf.PI);
                            return true;

                        case StrikeAnimKind.HipThrowSuplex:
                            // Dramatic backward German Suplex / Judo Hip Toss arch!
                            angle = u < 0.40f
                                ? 24f * sideSign * (u / 0.40f)
                                : -52f * sideSign * Mathf.Sin(((u - 0.40f) / 0.60f) * Mathf.PI);
                            return true;

                        case StrikeAnimKind.HookSweep:
                        case StrikeAnimKind.SlashingElbow:
                            angle = 26f * sideSign * Mathf.Sin(u * Mathf.PI);
                            return true;

                        case StrikeAnimKind.ChokeOrJointLock:
                            angle = 18f * sideSign + Mathf.Sin(u * Mathf.PI * 6f) * 10f;
                            return true;

                        case StrikeAnimKind.EightLimbsCombo:
                            angle = Mathf.Sin(u * Mathf.PI * 4f) * 24f;
                            return true;

                        default:
                            angle = 14f * sideSign * Mathf.Sin(u * Mathf.PI);
                            return true;
                    }
                }

                // B. Victim Reaction Body Rotation (180° Flipped Throw / Horizontal Takedown Slam!)
                if (TryGetVictimReact(comp, out float vu))
                {
                    float awaySign = comp.LastVictimDir.x < -0.1f ? -1f : 1f;
                    switch (comp.LastVictimKind)
                    {
                        case VictimReactKind.FlippedThrow:
                            // Visually flips the victim 180 deg upside-down mid-air!
                            angle = Mathf.Sin(vu * Mathf.PI) * 185f * awaySign;
                            return true;
                        case VictimReactKind.SlammedFlat:
                            angle = Mathf.Sin(vu * Mathf.PI) * 84f * awaySign;
                            return true;
                        case VictimReactKind.KnockedUp:
                            angle = Mathf.Sin(vu * Mathf.PI) * 32f * awaySign;
                            return true;
                        case VictimReactKind.GrappleShudder:
                            angle = Mathf.Sin(vu * Mathf.PI * 8f) * 14f;
                            return true;
                        case VictimReactKind.StaggerBack:
                            angle = Mathf.Sin(vu * Mathf.PI) * 20f * awaySign;
                            return true;
                    }
                }
            }

            // C. Dojo Stations & Live Sparring
            if (!TryGetActiveDojoJob(pawn, out Building bldg, out CompDojoStation st, out bool isSpar)) return false;

            float t = GetAnimTime(isSpar ? bldg.thingIDNumber : pawn.thingIDNumber);
            if (isSpar)
            {
                if (!st.HasTwoFighters)
                {
                    angle = Mathf.Sin(t * 2.6f) * 6f;
                    return true;
                }

                bool isRight = st.IsSlotB(pawn);
                float cycle = (t * 0.90f) % 2f;
                float aAttack = cycle < 0.70f ? Mathf.Sin((cycle / 0.70f) * Mathf.PI) : 0f;
                float bAttack = (cycle >= 1.0f && cycle < 1.70f) ? Mathf.Sin(((cycle - 1.0f) / 0.70f) * Mathf.PI) : 0f;
                angle = isRight ? (-20f * bAttack + 12f * aAttack) : (20f * aAttack - 12f * bAttack);
                return true;
            }

            switch (st.Props.stationKind)
            {
                case DojoStationKind.SpeedBag:
                    angle = 8f * Mathf.Sin(t * 14f);
                    return true;
                case DojoStationKind.WoodenDummy:
                    angle = 14f * Mathf.Sin(t * 9.5f);
                    return true;
                case DojoStationKind.MakiwaraPost:
                {
                    float rep = t / 1.45f;
                    int repIdx = Mathf.FloorToInt(rep);
                    float p = rep - repIdx;
                    float strike = p < 0.28f ? Mathf.Sin((p / 0.28f) * Mathf.PI) : 0f;
                    angle = (repIdx % 2 == 1 ? -18f : 16f) * strike;
                    return true;
                }
                case DojoStationKind.GrapplingDummy:
                    angle = 32f * Mathf.Sin(t * 2.8f);
                    return true;
                case DojoStationKind.HeavyTire:
                {
                    float p = (t / 2.2f) % 1f;
                    float flip = p < 0.40f ? Mathf.Sin((p / 0.40f) * Mathf.PI) : 0f;
                    angle = 15f * (1f - flip);
                    return true;
                }
            }
            return false;
        }

        // ==================== 6. STATION OVERLAYS ====================

        public static void DrawStationOverlay(Building bldg, CompDojoStation st)
        {
            float altOver = AltitudeLayer.PawnState.AltitudeFor() + 0.08f;

            if (st.Props.stationKind == DojoStationKind.SpeedBag && st.FighterA != null)
            {
                float t = GetAnimTime(st.FighterA.thingIDNumber);
                float sqSign = (bldg.Rotation == Rot4.South || bldg.Rotation == Rot4.West) ? -1f : 1f;
                float bounce = Mathf.Sin(t * 14f);
                float bx = 0.14f * sqSign + 0.12f * bounce;
                float bz = 0.10f + 0.08f * Mathf.Abs(bounce);
                DrawBox(bldg, 0.14f * sqSign, 0.28f, altOver - 0.01f, 0.10f, 0.08f, MatSwivel);
                DrawOutlinedBox(bldg, bx, bz, altOver, 0.26f, 0.34f, MatLeatherBag);
                if (Mathf.Abs(bounce) > 0.85f)
                    DrawImpactSpark(OffsetPos(bldg, bx, bz - 0.12f, altOver + 0.015f), 0.30f, t * 120f);
            }
        }

        private static void DrawBox(Building b, float dx, float dz, float y, float w, float h, Material mat)
        {
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(OffsetPos(b, dx, dz, y), Quaternion.identity, new Vector3(w, 1f, h)), mat, 0);
        }

        private static void DrawOutlinedBox(Building b, float dx, float dz, float y, float w, float h, Material mat)
        {
            Vector3 p = OffsetPos(b, dx, dz, y);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(new Vector3(p.x, y - 0.008f, p.z), Quaternion.identity, new Vector3(w + 0.05f, 1f, h + 0.05f)), MatOutline, 0);
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(p, Quaternion.identity, new Vector3(w, 1f, h)), mat, 0);
        }
    }
}
