using UnityEngine;
using IronCircuit.Audio;
using IronCircuit.Effects;

namespace IronCircuit.Animation
{
    /// <summary>
    /// 2D skeletal locomotion for a single painted fighter illustration.
    /// Unity's 2D Animation package is installed, but these characters were never
    /// authored as bone rigs, so the skeleton is generated from the sprite.
    /// The rigidbody owns translation. The cycle advances by distance traveled and
    /// planted feet stay fixed in the world, which is what removes foot sliding.
    /// Root motion is intentionally not used: hitstun, block, and throw already
    /// own the body. This is a side-view fight, so there is no strafe axis.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class FighterSkeletalRig : MonoBehaviour
    {
        const int Cols = 16;
        const int Rows = 26;

        public bool useIllustration;
        public float weaponAngle;
        public float crouch;

        SpriteRenderer _sprite;
        Rigidbody2D _body;
        MeshFilter _filter;
        MeshRenderer _meshRenderer;
        Mesh _mesh;
        Material _material;
        Transform _visual;
        Transform _shadow;

        Vector3[] _bind;
        Vector3[] _posed;
        Vector2[] _uv;
        int[] _region;
        Vector2 _hipL, _kneeL, _footL;
        Vector2 _hipR, _kneeR, _footR;
        Vector2 _hilt;
        float _hipY01 = 0.52f;
        float _soleY;
        bool _hasWeapon;
        bool _ready;
        Sprite _idleSprite;

        float _cycleL = 0.5f;
        float _cycleR;
        float _pose;
        float _squash = 1f;
        float _squashVel;
        bool _wasAir;
        Vector2 _plantL;
        Vector2 _plantR;
        bool _plantsReady;
        int _lastStepL = -1;
        int _lastStepR = -1;

        static Sprite _shadowSprite;

        void Awake()
        {
            _sprite = GetComponent<SpriteRenderer>();
            _body = GetComponent<Rigidbody2D>();
            var visualGo = new GameObject("SkeletalVisual");
            _visual = visualGo.transform;
            _visual.SetParent(transform, false);
            _filter = visualGo.AddComponent<MeshFilter>();
            _meshRenderer = visualGo.AddComponent<MeshRenderer>();
            _mesh = new Mesh { name = "FighterSkin" };
            _mesh.MarkDynamic();
            _filter.sharedMesh = _mesh;

            var shadowGo = new GameObject("ContactShadow");
            _shadow = shadowGo.transform;
            var shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = ShadowSprite();
            shadowRenderer.color = new Color(0f, 0f, 0f, 0.38f);
            shadowRenderer.sortingOrder = -2;
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
            if (_shadow != null) Destroy(_shadow.gameObject);
        }

        void LateUpdate()
        {
            if (_sprite == null || _sprite.sprite == null)
            {
                if (_meshRenderer != null) _meshRenderer.enabled = false;
                return;
            }

            if (_idleSprite == null) _idleSprite = _sprite.sprite;
            bool drawnPose = useIllustration || (_idleSprite != null && _sprite.sprite != _idleSprite);
            if (drawnPose)
            {
                _sprite.forceRenderingOff = false;
                _meshRenderer.enabled = false;
                PlaceShadow();
                return;
            }
            if (!_ready || _mesh.vertexCount == 0) Build(_idleSprite);
            if (!_ready)
            {
                _sprite.forceRenderingOff = false;
                return;
            }

            _sprite.forceRenderingOff = true;
            _meshRenderer.enabled = true;
            _meshRenderer.sortingLayerID = _sprite.sortingLayerID;
            _meshRenderer.sortingOrder = _sprite.sortingOrder;
            if (_material != null) _material.color = _sprite.color;

            float flip = _sprite.flipX ? -1f : 1f;
            _visual.localScale = new Vector3(flip, 1f, 1f);
            Pose(Time.deltaTime, flip);
            PlaceShadow();
        }

        void PlaceShadow()
        {
            if (_shadow == null) return;
            float foot = transform.position.y + _soleY * Mathf.Abs(transform.lossyScale.y);
            if (_soleY == 0f) foot = -1.55f;
            _shadow.position = new Vector3(transform.position.x, foot + 0.02f, 0f);
            _shadow.rotation = Quaternion.identity;
            float speed = _body != null ? Mathf.Abs(_body.linearVelocity.x) : 0f;
            float stretch = 1f + Mathf.Clamp(speed / 8f, 0f, 0.35f);
            _shadow.localScale = new Vector3(1.15f * stretch, 0.28f, 1f);
        }

        void Pose(float dt, float flip)
        {
            float vx = _body != null ? _body.linearVelocity.x : 0f;
            float vy = _body != null ? _body.linearVelocity.y : 0f;
            bool airborne = transform.position.y > -1.18f;
            float speed = Mathf.Abs(vx);
            float targetPose = crouch > 0.4f || airborne || speed > 0.35f ? 1f : 0f;
            _pose = Mathf.Lerp(_pose, targetPose, 1f - Mathf.Exp(-8f * dt));

            if (_wasAir && !airborne)
            {
                _plantsReady = false;
                if (vy <= 0.6f)
                {
                    _squash = 0.93f;
                    CombatSparks.Burst(new Vector3(transform.position.x, transform.position.y + _soleY, 0f), new Color(0.75f, 0.72f, 0.66f, 0.7f), 3);
                    ProceduralAudio.PlayFootstep(0.7f);
                }
            }
            _wasAir = airborne;
            _squash = Mathf.SmoothDamp(_squash, 1f, ref _squashVel, 0.08f);

            float artSpeed = vx * flip;
            float step = Mathf.Lerp(0.58f, 1.05f, Mathf.Clamp01(speed / 7f));
            if (crouch > 0.4f) step *= 0.75f;
            if (artSpeed < -0.2f) step *= 0.72f;
            float worldDir = vx < -0.05f ? -1f : 1f;

            if (!airborne && speed > 0.35f)
            {
                EnsurePlants();
                float advance = speed * dt / Mathf.Max(0.25f, step);
                AdvanceLeg(ref _cycleL, ref _plantL, ref _lastStepL, advance, step, worldDir);
                AdvanceLeg(ref _cycleR, ref _plantR, ref _lastStepR, advance, step, worldDir);
            }

            float bob = airborne ? 0f : Mathf.Abs(Mathf.Sin(_cycleR * Mathf.PI * 2f)) * 0.035f * _pose;
            float lean = airborne ? Mathf.Clamp(vy * -0.012f, -0.18f, 0.2f) : -Mathf.Sign(artSpeed == 0f ? 1f : artSpeed) * Mathf.Clamp01(speed / 6f) * 0.1f * _pose;
            float breath = Mathf.Sin(Time.time * 2.1f) * 0.012f * (1f - _pose);
            float swing = Mathf.Sin(_cycleR * Mathf.PI * 2f) * 0.12f * _pose;
            float weapon = weaponAngle + swing * (1f - Mathf.Clamp01(Mathf.Abs(weaponAngle)));

            Vector2 hipLift = new Vector2(0f, bob - crouch * 0.07f);
            Vector2 footL = airborne ? Tuck(_footL, _hipL, 1f) : FootLocal(_plantL, _cycleL, step, _footL);
            Vector2 footR = airborne ? Tuck(_footR, _hipR, -1f) : FootLocal(_plantR, _cycleR, step, _footR);
            if (_pose < 0.98f && !airborne && crouch < 0.4f)
            {
                footL = Vector2.Lerp(_footL, footL, _pose);
                footR = Vector2.Lerp(_footR, footR, _pose);
            }
            if (crouch > 0.4f && !airborne)
            {
                footL += new Vector2(-0.06f, 0.05f);
                footR += new Vector2(0.08f, 0.05f);
            }

            Vector2 hipLS = _hipL + hipLift;
            Vector2 hipRS = _hipR + hipLift;
            Vector2 kneeL = SolveKnee(hipLS, footL, Vector2.Distance(_hipL, _kneeL), Vector2.Distance(_kneeL, _footL));
            Vector2 kneeR = SolveKnee(hipRS, footR, Vector2.Distance(_hipR, _kneeR), Vector2.Distance(_kneeR, _footR));
            Vector2 pivot = (_hipL + _hipR) * 0.5f + hipLift;

            for (int i = 0; i < _bind.Length; i++)
            {
                Vector2 p = _bind[i];
                Vector2 skinned = p;
                int region = _region[i];
                if (region == 3 && _hasWeapon)
                {
                    skinned = RotateAround(_hilt, p, weapon);
                }
                else if (region == 1)
                {
                    skinned = p.y >= _kneeL.y
                        ? MapSegment(p, _hipL, _kneeL, hipLS, kneeL)
                        : MapSegment(p, _kneeL, _footL, kneeL, footL);
                }
                else if (region == 2)
                {
                    skinned = p.y >= _kneeR.y
                        ? MapSegment(p, _hipR, _kneeR, hipRS, kneeR)
                        : MapSegment(p, _kneeR, _footR, kneeR, footR);
                }
                else
                {
                    skinned = RotateAround(pivot, p, lean);
                    skinned.y += bob + breath + (p.y > pivot.y ? breath : 0f);
                    skinned.y -= crouch * 0.04f;
                    skinned.y = Mathf.Lerp(pivot.y, skinned.y, _squash);
                }

                float blend = region == 3 && Mathf.Abs(weaponAngle) > 0.05f ? 1f : _pose;
                if (region == 0) blend = Mathf.Max(blend, 0.35f);
                Vector2 final = Vector2.Lerp(p, skinned, blend);
                _posed[i] = new Vector3(final.x, final.y, 0f);
            }

            _mesh.vertices = _posed;
            _mesh.RecalculateBounds();
        }

        void EnsurePlants()
        {
            if (_plantsReady) return;
            _plantL = MeshToWorld(_footL);
            _plantR = MeshToWorld(_footR);
            _plantsReady = true;
        }

        void AdvanceLeg(ref float cycle, ref Vector2 plant, ref int lastBucket, float advance, float step, float worldDir)
        {
            float before = cycle;
            cycle = Mathf.Repeat(cycle + advance, 1f);
            if (cycle < before)
            {
                plant = new Vector2(plant.x + worldDir * step, plant.y);
                ProceduralAudio.PlayFootstep(1f);
                lastBucket = 0;
            }
        }

        Vector2 FootLocal(Vector2 plant, float cycle, float step, Vector2 bindFoot)
        {
            if (!_plantsReady) return bindFoot;
            float worldDir = _body != null && _body.linearVelocity.x < -0.05f ? -1f : 1f;
            Vector2 next = new Vector2(plant.x + worldDir * step, plant.y);
            Vector2 world = plant;
            if (cycle >= 0.58f)
            {
                float u = Mathf.SmoothStep(0f, 1f, (cycle - 0.58f) / 0.42f);
                float lift = Mathf.Sin(u * Mathf.PI) * (0.14f + step * 0.1f);
                world = Vector2.Lerp(plant, next, u) + new Vector2(0f, lift);
            }
            return WorldToMesh(world);
        }

        static Vector2 Tuck(Vector2 foot, Vector2 hip, float side)
        {
            return Vector2.Lerp(foot, hip + new Vector2(0.12f * side, -0.18f), 0.62f);
        }

        static Vector2 SolveKnee(Vector2 hip, Vector2 foot, float thigh, float shin)
        {
            thigh = Mathf.Max(0.05f, thigh);
            shin = Mathf.Max(0.05f, shin);
            Vector2 delta = foot - hip;
            float dist = delta.magnitude;
            float maxReach = thigh + shin - 0.01f;
            if (dist > maxReach && dist > 0.001f)
            {
                foot = hip + delta / dist * maxReach;
                delta = foot - hip;
                dist = maxReach;
            }
            dist = Mathf.Max(dist, 0.001f);
            float a = (thigh * thigh - shin * shin + dist * dist) / (2f * dist);
            float hSq = thigh * thigh - a * a;
            float h = Mathf.Sqrt(Mathf.Max(0.0001f, hSq));
            Vector2 dir = delta / dist;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            if (perp.x < 0f) perp = -perp;
            return hip + dir * a + perp * h;
        }

        static Vector2 MapSegment(Vector2 p, Vector2 a0, Vector2 b0, Vector2 a1, Vector2 b1)
        {
            Vector2 axis0 = b0 - a0;
            float len0 = axis0.magnitude;
            if (len0 < 0.0001f) return p;
            Vector2 t0 = axis0 / len0;
            Vector2 n0 = new Vector2(-t0.y, t0.x);
            Vector2 d = p - a0;
            float along = Vector2.Dot(d, t0);
            float side = Vector2.Dot(d, n0);
            Vector2 axis1 = b1 - a1;
            float len1 = axis1.magnitude;
            if (len1 < 0.0001f) return a1;
            Vector2 t1 = axis1 / len1;
            Vector2 n1 = new Vector2(-t1.y, t1.x);
            return a1 + t1 * (along / len0 * len1) + n1 * side;
        }

        static Vector2 RotateAround(Vector2 pivot, Vector2 p, float radians)
        {
            float c = Mathf.Cos(radians);
            float s = Mathf.Sin(radians);
            Vector2 d = p - pivot;
            return pivot + new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
        }

        Vector2 WorldToMesh(Vector2 world)
        {
            Vector3 local = transform.InverseTransformPoint(new Vector3(world.x, world.y, transform.position.z));
            float sx = _visual.localScale.x == 0f ? 1f : _visual.localScale.x;
            float sy = _visual.localScale.y == 0f ? 1f : _visual.localScale.y;
            return new Vector2(local.x / sx, local.y / sy);
        }

        Vector2 MeshToWorld(Vector2 meshLocal)
        {
            float sx = _visual.localScale.x == 0f ? 1f : _visual.localScale.x;
            float sy = _visual.localScale.y == 0f ? 1f : _visual.localScale.y;
            return transform.TransformPoint(new Vector3(meshLocal.x * sx, meshLocal.y * sy, 0f));
        }

        void Build(Sprite sprite)
        {
            _ready = false;
            if (sprite == null || sprite.texture == null) return;

            Bounds bounds = sprite.bounds;
            int vx = Cols + 1;
            int vy = Rows + 1;
            int count = vx * vy;
            _bind = new Vector3[count];
            _posed = new Vector3[count];
            _uv = new Vector2[count];
            _region = new int[count];

            Rect tr = sprite.textureRect;
            float texW = sprite.texture.width;
            float texH = sprite.texture.height;
            bool readable = false;
            try
            {
                sprite.texture.GetPixel(0, 0);
                readable = true;
            }
            catch (System.Exception)
            {
                readable = false;
            }

            var alpha = new bool[count];
            var bright = new bool[count];
            for (int y = 0; y < vy; y++)
            {
                for (int x = 0; x < vx; x++)
                {
                    int i = x + y * vx;
                    float x01 = x / (float)Cols;
                    float y01 = y / (float)Rows;
                    _bind[i] = new Vector3(
                        Mathf.Lerp(bounds.min.x, bounds.max.x, x01),
                        Mathf.Lerp(bounds.min.y, bounds.max.y, y01),
                        0f);
                    _uv[i] = new Vector2(
                        Mathf.Lerp(tr.x, tr.xMax, x01) / texW,
                        Mathf.Lerp(tr.y, tr.yMax, y01) / texH);
                    if (!readable) continue;
                    Color c = sprite.texture.GetPixelBilinear(_uv[i].x, _uv[i].y);
                    alpha[i] = c.a > 0.25f;
                    bool cyan = c.b > c.r * 1.15f && c.g > c.r * 0.85f && c.maxColorComponent > 0.72f;
                    bool warm = c.r > 0.75f && c.g > 0.28f && c.b < 0.38f && c.r > c.b * 1.8f;
                    bright[i] = alpha[i] && (cyan || warm);
                }
            }

            _hipY01 = 0.52f;
            float footLx = 0.34f;
            float footRx = 0.66f;
            float footY = 0.06f;
            if (readable) MeasureBody(alpha, vx, vy, ref footLx, ref footRx, ref footY);

            _soleY = Mathf.Lerp(bounds.min.y, bounds.max.y, footY);
            float hipY = Mathf.Lerp(bounds.min.y, bounds.max.y, _hipY01);
            float kneeY = Mathf.Lerp(_soleY, hipY, 0.46f);
            float legLX = Mathf.Lerp(bounds.min.x, bounds.max.x, footLx);
            float legRX = Mathf.Lerp(bounds.min.x, bounds.max.x, footRx);
            _hipL = new Vector2(legLX, hipY);
            _hipR = new Vector2(legRX, hipY);
            _kneeL = new Vector2(legLX, kneeY);
            _kneeR = new Vector2(legRX, kneeY);
            _footL = new Vector2(legLX, _soleY);
            _footR = new Vector2(legRX, _soleY);

            int weaponCount = 0;
            Vector2 hiltSum = Vector2.zero;
            int hiltCount = 0;
            float weaponTop = 0f;
            float weaponBot = 1f;
            if (readable)
            {
                var thick = new bool[count];
                for (int i = 0; i < count; i++)
                    thick[i] = bright[i] && NeighborCount(bright, i, vx, vy) >= 4;
                bright = thick;
                for (int y = 0; y < vy; y++)
                {
                    for (int x = 0; x < vx; x++)
                    {
                        int i = x + y * vx;
                        if (!bright[i]) continue;
                        weaponCount++;
                        float y01 = y / (float)Rows;
                        if (y01 > weaponTop) weaponTop = y01;
                        if (y01 < weaponBot) weaponBot = y01;
                    }
                }
                float hiltCut = weaponBot + (weaponTop - weaponBot) * 0.72f;
                for (int y = 0; y < vy; y++)
                {
                    float y01 = y / (float)Rows;
                    if (y01 < hiltCut) continue;
                    for (int x = 0; x < vx; x++)
                    {
                        int i = x + y * vx;
                        if (!bright[i]) continue;
                        hiltSum += (Vector2)_bind[i];
                        hiltCount++;
                    }
                }
            }

            int opaque = 0;
            for (int i = 0; i < count; i++) if (alpha[i]) opaque++;
            _hasWeapon = hiltCount > 0 && weaponCount > 12 && (opaque == 0 || weaponCount < opaque * 0.45f);
            _hilt = hiltCount > 0 ? hiltSum / hiltCount : (_hipL + _hipR) * 0.5f;

            float midX = (legLX + legRX) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                if (_hasWeapon && bright[i]) _region[i] = 3;
                else if (_bind[i].y < hipY && _bind[i].x <= midX) _region[i] = 1;
                else if (_bind[i].y < hipY) _region[i] = 2;
                else _region[i] = 0;
            }

            int quads = Cols * Rows;
            var tris = new int[quads * 6];
            int t = 0;
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Cols; x++)
                {
                    int i = x + y * vx;
                    tris[t++] = i;
                    tris[t++] = i + vx;
                    tris[t++] = i + 1;
                    tris[t++] = i + 1;
                    tris[t++] = i + vx;
                    tris[t++] = i + vx + 1;
                }
            }

            _mesh.Clear();
            _mesh.vertices = _bind;
            _mesh.uv = _uv;
            _mesh.triangles = tris;
            _mesh.RecalculateBounds();

            if (_material == null)
            {
                Shader shader = _sprite.sharedMaterial != null ? _sprite.sharedMaterial.shader : null;
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                if (shader != null)
                {
                    _material = new Material(shader);
                    _material.mainTexture = sprite.texture;
                    if (_material.HasProperty("_Cull")) _material.SetInt("_Cull", 0);
                    _meshRenderer.sharedMaterial = _material;
                }
            }
            else
            {
                _material.mainTexture = sprite.texture;
            }
            _ready = true;
            _plantsReady = false;
        }

        void MeasureBody(bool[] alpha, int vx, int vy, ref float footLx, ref float footRx, ref float footY)
        {
            int bestRow = 1;
            float bestGap = -1f;
            for (int y = 1; y < vy / 2; y++)
            {
                int first = -1;
                int last = -1;
                int gap = 0;
                bool inGap = false;
                for (int x = 0; x < vx; x++)
                {
                    bool on = alpha[x + y * vx];
                    if (on)
                    {
                        if (first < 0) first = x;
                        last = x;
                        if (inGap) gap++;
                        inGap = false;
                    }
                    else if (first >= 0)
                    {
                        inGap = true;
                    }
                }
                if (first >= 0 && gap > bestGap)
                {
                    bestGap = gap;
                    bestRow = y;
                    footLx = first / (float)Cols;
                    footRx = last / (float)Cols;
                    footY = y / (float)Rows;
                }
            }

            for (int y = bestRow; y < vy * 2 / 3; y++)
            {
                int spans = 0;
                bool on = false;
                for (int x = 0; x < vx; x++)
                {
                    bool a = alpha[x + y * vx];
                    if (a && !on) spans++;
                    on = a;
                }
                if (spans <= 1)
                {
                    _hipY01 = Mathf.Clamp(y / (float)Rows + 0.02f, 0.4f, 0.62f);
                    break;
                }
            }
        }

        static int NeighborCount(bool[] mask, int index, int vx, int vy)
        {
            int x = index % vx;
            int y = index / vx;
            int n = 0;
            for (int oy = -1; oy <= 1; oy++)
            {
                int yy = y + oy;
                if (yy < 0 || yy >= vy) continue;
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (ox == 0 && oy == 0) continue;
                    int xx = x + ox;
                    if (xx < 0 || xx >= vx) continue;
                    if (mask[xx + yy * vx]) n++;
                }
            }
            return n;
        }

        static Sprite ShadowSprite()
        {
            if (_shadowSprite != null) return _shadowSprite;
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pix = new Color[s * s];
            var center = new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - center.x) / center.x;
                    float dy = (y - center.y) / center.y;
                    float d = dx * dx + dy * dy;
                    float a = Mathf.Clamp01(1f - d);
                    a *= a;
                    pix[x + y * s] = new Color(0f, 0f, 0f, a);
                }
            }
            tex.SetPixels(pix);
            tex.Apply(false, true);
            _shadowSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
            return _shadowSprite;
        }
    }
}
