using System.Collections.Generic;
using ShatteredAge.Combat;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShatteredAge.DebugTools
{
    /// <summary>
    /// Draws hitboxes over the game view (the user, 2026-12-02), switched on from the <see cref="DebugMenu"/>.
    /// With <see cref="ShowHitboxes"/>: the outline of every body collider in view on the body layers (Ren green,
    /// enemies yellow, or orange when touching them hurts; shots and spikes red), and every attack box at the moment it's
    /// checking for hits (<see cref="IHitboxSource"/>: Ren's cyan, enemies' red, filled). With <see cref="ShowSenses"/>:
    /// what enemies with <see cref="Senses"/> notice (sight box, hearing circle, touch circle). With
    /// <see cref="ShowWorld"/> (the user, 2026-12-02): the world's collision, solid ground white, jump-through floors and
    /// stairs blue, interactable triggers (doors, rest points, pickups) violet. It finds what to draw
    /// with a physics query over the camera's view, and draws with GL after each game camera renders, lines
    /// <c>lineWidth</c> pixels wide.
    /// Development builds only (D12).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HitboxOverlay : MonoBehaviour
    {
        [Tooltip("Layers whose colliders it outlines: bodies (Player, Enemy), shots (EnemyHitbox), spikes (Hazard).")]
        [SerializeField] LayerMask bodyLayers;
        [Tooltip("Which of those are the player's (drawn in the player's colours).")]
        [SerializeField] LayerMask playerLayers;
        [Tooltip("Which of those are shots and hazards (drawn red).")]
        [SerializeField] LayerMask dangerLayers;
        [Tooltip("Layers of the world's collision it outlines with Show World: ground, jump-through floors, interactables.")]
        [SerializeField] LayerMask worldLayers;
        [Tooltip("Which of those are jump-through (drawn blue).")]
        [SerializeField] LayerMask oneWayLayers;
        [Tooltip("Which of those are interactable triggers (drawn violet).")]
        [SerializeField] LayerMask interactableLayers;
        [Tooltip("Line width, screen pixels.")]
        [SerializeField, Min(1f)] float lineWidth = 2f;

        public bool ShowHitboxes { get; set; }
        public bool ShowSenses { get; set; }
        public bool ShowWorld { get; set; }

        static readonly Color PlayerBody = new Color(0.35f, 1f, 0.45f);
        static readonly Color EnemyBody = new Color(1f, 0.85f, 0.2f);
        static readonly Color EnemyBodyThatHurts = new Color(1f, 0.55f, 0.1f);
        static readonly Color Danger = new Color(1f, 0.3f, 0.4f);
        static readonly Color PlayerAttack = new Color(0.3f, 0.95f, 1f);
        static readonly Color EnemyAttack = new Color(1f, 0.15f, 0.15f);
        static readonly Color Sight = new Color(1f, 0.95f, 0.4f, 0.6f);
        static readonly Color Hearing = new Color(0.35f, 0.7f, 1f, 0.7f);
        static readonly Color Touch = new Color(1f, 0.4f, 0.9f, 0.9f);
        static readonly Color Solid = new Color(0.95f, 0.95f, 0.95f, 0.9f);
        static readonly Color JumpThrough = new Color(0.45f, 0.75f, 1f, 0.95f);
        static readonly Color Interactable = new Color(0.75f, 0.5f, 1f, 0.9f);

        Material lineMaterial;
        readonly List<Collider2D> found = new List<Collider2D>(64);
        readonly List<Collider2D> world = new List<Collider2D>(64);
        readonly List<Vector2> path = new List<Vector2>(16);
        readonly HashSet<GameObject> owners = new HashSet<GameObject>();
        readonly List<IHitboxSource> sources = new List<IHitboxSource>();
        readonly List<Rect> boxes = new List<Rect>();

        /// <summary>Set up from code (builders).</summary>
        public void Configure(LayerMask bodies, LayerMask players, LayerMask dangers)
        {
            bodyLayers = bodies;
            playerLayers = players;
            dangerLayers = dangers;
        }

        /// <summary>Set up the world's collision for <see cref="ShowWorld"/> from code (builders).</summary>
        public void ConfigureWorld(LayerMask worldColliders, LayerMask oneWay, LayerMask interactables)
        {
            worldLayers = worldColliders;
            oneWayLayers = oneWay;
            interactableLayers = interactables;
        }

        void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            lineMaterial = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            lineMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            lineMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            lineMaterial.SetInt("_Cull", (int)CullMode.Off);
            lineMaterial.SetInt("_ZWrite", 0);
            lineMaterial.SetInt("_ZTest", (int)CompareFunction.Always);
        }

        void OnEnable() => RenderPipelineManager.endCameraRendering += Draw;

        void OnDisable() => RenderPipelineManager.endCameraRendering -= Draw;

        void OnDestroy()
        {
            if (lineMaterial != null) Destroy(lineMaterial);
        }

        void Draw(ScriptableRenderContext context, Camera cam)
        {
            if ((!ShowHitboxes && !ShowSenses && !ShowWorld) || lineMaterial == null || cam.cameraType != CameraType.Game || !cam.orthographic) return;

            Vector2 centre = cam.transform.position;
            Vector2 half = new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize) + Vector2.one;
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(bodyLayers);
            found.Clear();
            Physics2D.OverlapArea(centre - half, centre + half, filter, found);

            halfWidth = lineWidth * cam.orthographicSize / cam.pixelHeight; // half the line, in world units
            GL.PushMatrix();
            lineMaterial.SetPass(0);
            GL.LoadProjectionMatrix(cam.projectionMatrix);
            GL.modelview = cam.worldToCameraMatrix;
            GL.Begin(GL.QUADS);
            if (ShowWorld) DrawWorld(centre, half);
            if (ShowSenses) DrawSenses();
            if (ShowHitboxes)
            {
                CollectAttacks();
                foreach (var (box, isPlayer) in attackBoxes) Fill(box, WithAlpha(isPlayer ? PlayerAttack : EnemyAttack, 0.22f));
                foreach (Collider2D c in found) Outline(c, BodyColour(c));
                foreach (var (box, isPlayer) in attackBoxes) Rectangle(box, isPlayer ? PlayerAttack : EnemyAttack);
            }
            GL.End();
            GL.PopMatrix();
        }

        readonly List<(Rect, bool)> attackBoxes = new List<(Rect, bool)>();

        void CollectAttacks()
        {
            attackBoxes.Clear();
            owners.Clear();
            foreach (Collider2D c in found)
            {
                GameObject owner = c.attachedRigidbody != null ? c.attachedRigidbody.gameObject : c.gameObject;
                if (!owners.Add(owner)) continue;
                bool isPlayer = InMask(playerLayers, owner.layer);
                owner.GetComponents(sources);
                foreach (IHitboxSource source in sources)
                {
                    boxes.Clear();
                    source.GetActiveHitboxes(boxes);
                    foreach (Rect box in boxes) attackBoxes.Add((box, isPlayer));
                }
            }
        }

        void DrawWorld(Vector2 centre, Vector2 half)
        {
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(worldLayers);
            world.Clear();
            Physics2D.OverlapArea(centre - half, centre + half, filter, world);
            foreach (Collider2D c in world)
            {
                if (!c.enabled) continue;
                int layer = c.gameObject.layer;
                Outline(c, InMask(interactableLayers, layer) ? Interactable : InMask(oneWayLayers, layer) ? JumpThrough : Solid);
            }
        }

        void DrawSenses()
        {
            owners.Clear();
            foreach (Collider2D c in found)
            {
                if (!c.TryGetComponent(out Senses senses) || !owners.Add(senses.gameObject) || !senses.isActiveAndEnabled) continue;
                Rectangle(senses.SightBox, Sight);
                Circle(senses.Middle, senses.HearingRange, Hearing);
                Circle(senses.Middle, senses.TouchRadius, Touch);
            }
        }

        Color BodyColour(Collider2D c)
        {
            int layer = c.gameObject.layer;
            if (InMask(playerLayers, layer)) return PlayerBody;
            if (InMask(dangerLayers, layer)) return Danger;
            ContactDamage hurts = c.GetComponentInParent<ContactDamage>(); // a hurtbox's is on its owner
            return hurts != null && hurts.enabled ? EnemyBodyThatHurts : EnemyBody;
        }

        static bool InMask(LayerMask mask, int layer) => (mask.value & (1 << layer)) != 0;

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // --- shapes (GL.QUADS must be open; a line is a thin quad) ---

        float halfWidth = 0.01f; // half a line, world units: set each draw from the camera

        void Outline(Collider2D c, Color colour)
        {
            switch (c)
            {
                case BoxCollider2D box:
                    Polygon(BoxCorners(box), colour);
                    break;
                case CircleCollider2D circle:
                    Circle(circle.transform.TransformPoint(circle.offset), circle.radius * MaxScale(circle.transform), colour);
                    break;
                case CapsuleCollider2D capsule:
                    Capsule(capsule, colour);
                    break;
                case PolygonCollider2D polygon:
                    for (int i = 0; i < polygon.pathCount; i++)
                    {
                        polygon.GetPath(i, path);
                        Path(polygon.transform, polygon.offset, closed: true, colour);
                    }
                    break;
                case EdgeCollider2D edge:
                    edge.GetPoints(path);
                    Path(edge.transform, edge.offset, closed: false, colour);
                    break;
                default:
                    Bounds b = c.bounds;
                    Rectangle(new Rect(b.min, b.size), colour);
                    break;
            }
        }

        readonly Vector2[] corners = new Vector2[4];

        Vector2[] BoxCorners(BoxCollider2D box)
        {
            Vector2 h = box.size * 0.5f;
            Transform t = box.transform;
            corners[0] = t.TransformPoint(box.offset + new Vector2(-h.x, -h.y));
            corners[1] = t.TransformPoint(box.offset + new Vector2(h.x, -h.y));
            corners[2] = t.TransformPoint(box.offset + new Vector2(h.x, h.y));
            corners[3] = t.TransformPoint(box.offset + new Vector2(-h.x, h.y));
            return corners;
        }

        void Capsule(CapsuleCollider2D capsule, Color colour)
        {
            // Upright or sideways capsules, unrotated (the player's is upright): two half circles joined by sides.
            Transform t = capsule.transform;
            Vector2 centre = t.TransformPoint(capsule.offset);
            Vector2 size = Vector2.Scale(capsule.size, t.lossyScale);
            size = new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y));
            bool upright = capsule.direction == CapsuleDirection2D.Vertical;
            float r = (upright ? size.x : size.y) * 0.5f;
            float straight = Mathf.Max(0f, (upright ? size.y : size.x) * 0.5f - r);
            Vector2 axis = upright ? Vector2.up : Vector2.right, side = upright ? Vector2.right : Vector2.up;
            Vector2 a = centre + axis * straight, b = centre - axis * straight;
            Line(a + side * r, b + side * r, colour);
            Line(a - side * r, b - side * r, colour);
            float start = upright ? 0f : -90f;
            Arc(a, r, start, start + 180f, colour);
            Arc(b, r, start + 180f, start + 360f, colour);
        }

        /// <summary>The points in <see cref="path"/>, local to <paramref name="t"/> plus <paramref name="offset"/>, joined up.</summary>
        void Path(Transform t, Vector2 offset, bool closed, Color colour)
        {
            int count = path.Count;
            for (int i = 0; i < count - (closed ? 0 : 1); i++)
                Line(t.TransformPoint(path[i] + offset), t.TransformPoint(path[(i + 1) % count] + offset), colour);
        }

        static float MaxScale(Transform t) => Mathf.Max(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y));

        void Rectangle(Rect r, Color colour)
        {
            corners[0] = new Vector2(r.xMin, r.yMin);
            corners[1] = new Vector2(r.xMax, r.yMin);
            corners[2] = new Vector2(r.xMax, r.yMax);
            corners[3] = new Vector2(r.xMin, r.yMax);
            Polygon(corners, colour);
        }

        void Fill(Rect r, Color colour)
        {
            GL.Color(colour);
            GL.Vertex3(r.xMin, r.yMin, 0f);
            GL.Vertex3(r.xMax, r.yMin, 0f);
            GL.Vertex3(r.xMax, r.yMax, 0f);
            GL.Vertex3(r.xMin, r.yMax, 0f);
        }

        void Polygon(Vector2[] points, Color colour)
        {
            for (int i = 0; i < points.Length; i++) Line(points[i], points[(i + 1) % points.Length], colour);
        }

        void Circle(Vector2 centre, float radius, Color colour) => Arc(centre, radius, 0f, 360f, colour);

        void Arc(Vector2 centre, float radius, float fromDegrees, float toDegrees, Color colour)
        {
            const int stepsPerCircle = 48;
            int steps = Mathf.Max(4, Mathf.CeilToInt(stepsPerCircle * Mathf.Abs(toDegrees - fromDegrees) / 360f));
            Vector2 previous = centre + Direction(fromDegrees) * radius;
            for (int i = 1; i <= steps; i++)
            {
                Vector2 next = centre + Direction(Mathf.Lerp(fromDegrees, toDegrees, (float)i / steps)) * radius;
                Line(previous, next, colour);
                previous = next;
            }
        }

        static Vector2 Direction(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        void Line(Vector2 a, Vector2 b, Color colour)
        {
            Vector2 along = b - a;
            if (along.sqrMagnitude < 1e-8f) return;
            Vector2 n = new Vector2(-along.y, along.x).normalized * halfWidth;
            along = along.normalized * halfWidth; // past the ends a little, so corners close
            GL.Color(colour);
            GL.Vertex3(a.x - along.x - n.x, a.y - along.y - n.y, 0f);
            GL.Vertex3(b.x + along.x - n.x, b.y + along.y - n.y, 0f);
            GL.Vertex3(b.x + along.x + n.x, b.y + along.y + n.y, 0f);
            GL.Vertex3(a.x - along.x + n.x, a.y - along.y + n.y, 0f);
        }

        void OnGUI()
        {
            if (!ShowHitboxes && !ShowSenses && !ShowWorld) return;
            var style = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 15, padding = new RectOffset(10, 10, 6, 6) };
            string legend = "";
            if (ShowHitboxes)
                legend += "<color=#59ff73>Ren</color>   <color=#ffd933>enemy</color>   <color=#ff8c1a>enemy, hurts on touch</color>   " +
                          "<color=#ff4d66>shot / hazard</color>\n<color=#4df2ff>Ren's attack</color>   <color=#ff2626>enemy attack</color>";
            if (ShowSenses)
                legend += (legend.Length > 0 ? "\n" : "") +
                          "<color=#fff266>sight</color>   <color=#59b3ff>hearing</color>   <color=#ff66e6>touch</color>";
            if (ShowWorld)
                legend += (legend.Length > 0 ? "\n" : "") +
                          "<color=#f2f2f2>solid</color>   <color=#73bfff>jump-through</color>   <color=#bf80ff>interactable</color>";
            Vector2 size = style.CalcSize(new GUIContent(legend));
            // Bottom right: the bottom left holds the development notes (DebugHud).
            var panel = new Rect(Screen.width - size.x - 16f, Screen.height - size.y - 16f, size.x, size.y);
            Color tint = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = tint;
            GUI.Label(panel, legend, style);
        }
    }
}
