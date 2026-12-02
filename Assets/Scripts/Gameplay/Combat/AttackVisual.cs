using UnityEngine;
using UnityEngine.Rendering;

namespace EachOneCoin.Gameplay
{
    // Runtime-only, collider-free visuals; the same sector dimensions are used by combat.
    [DefaultExecutionOrder(100)]
    public sealed class AttackVisual : MonoBehaviour
    {
        private const int Segments = 32;
        private const int RadialSegments = 8;
        private const int ArcPoints = (Segments + 1) * 2;
        private const int ArcSegments = ArcPoints - 1;
        private const float SwingDuration = 0.22f;
        private static readonly Color AimColdColor = new Color(0.1f, 0.8f, 1f, 0.3f);
        private static readonly Color AimHotColor = new Color(1f, 0.6f, 0.15f, 0.45f);
        private static readonly Color ChargeFillColor = new Color(1f, 0.75f, 0.3f, 0.35f);
        private static readonly Color ChargeFullColor = new Color(1f, 0.3f, 0.1f, 0.6f);
        private MatchCoordinator match;
        private Transform aim;
        private Transform swing;
        private Mesh mesh;
        private Mesh swingMesh;
        private Mesh chargeMesh;
        private Vector3[] baseVertices;
        private Vector3[] aimVertices;
        private Vector3[] swingVertices;
        private Vector3[] chargeVertices;
        private Material material;
        private MeshRenderer aimRenderer;
        private MeshRenderer swingRenderer;
        private MaterialPropertyBlock block;
        private float configuredRange = -1f;
        private float configuredAngle = -1f;
        private float configuredCloseRadius = -1f;
        private Transform chargeFill;
        private MeshRenderer chargeFillRenderer;
        private float swingRemaining;
        private float swingCharge = 1f;
        private Vector3 swingDirection;
        private Transform characterVisual;
        private ArenaCharacter character;
        private Vector3 visualPosition;
        private Vector3 visualOffset;

        public void Initialize(MatchCoordinator coordinator, Transform visual)
        {
            match = coordinator;
            characterVisual = visual;
            character = GetComponent<ArenaCharacter>();
            if (visual != null) visualPosition = visual.localPosition;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            material = new Material(shader);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent + 10;
            mesh = CreateMesh("Attack Aim Sector");
            swingMesh = CreateMesh("Attack Swing Sector");
            chargeMesh = CreateMesh("Attack Charge Sector");
            int vertexCount = 1 + RadialSegments * ArcPoints;
            baseVertices = new Vector3[vertexCount];
            aimVertices = new Vector3[vertexCount];
            swingVertices = new Vector3[vertexCount];
            chargeVertices = new Vector3[vertexCount];
            block = new MaterialPropertyBlock();
            aim = CreateSector("Attack Aim", AimColdColor, mesh, out aimRenderer);
            swing = CreateSector("Attack Swing", new Color(1f, 0.85f, 0.35f, 0.65f), swingMesh, out swingRenderer);
            chargeFill = CreateSector("Attack Charge", ChargeFillColor, chargeMesh, out chargeFillRenderer);
            aim.gameObject.SetActive(false);
            swing.gameObject.SetActive(false);
            chargeFill.gameObject.SetActive(false);
        }

        private static Mesh CreateMesh(string name)
        {
            var result = new Mesh { name = name };
            result.MarkDynamic();
            return result;
        }

        private Transform CreateSector(string label, Color color, Mesh sectorMesh, out MeshRenderer renderer)
        {
            var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform.parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = sectorMesh;
            renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            SetColor(renderer, color);
            return go.transform;
        }

        private void SetColor(Renderer renderer, Color color)
        {
            block.Clear();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }

        private void Configure(float range, float angle)
        {
            float closeRadius = match != null && match.Combat != null ? match.Combat.CloseAttackRadius : 0f;
            if (Mathf.Approximately(configuredRange, range) && Mathf.Approximately(configuredAngle, angle) && Mathf.Approximately(configuredCloseRadius, closeRadius)) return;
            configuredRange = range;
            configuredAngle = angle;
            configuredCloseRadius = closeRadius;
            var triangles = new int[ArcSegments * 3 + (RadialSegments - 1) * ArcSegments * 6];
            int triangle = 0;
            for (int ring = 1; ring <= RadialSegments; ring++)
            {
                for (int i = 0; i < ArcPoints; i++)
                {
                    // Duplicate the sector boundary at both radii so the union has a sharp edge
                    // without drawing the transparent circle over the transparent sector.
                    bool sector = i <= Segments;
                    float degrees = sector ? Mathf.Lerp(-angle * 0.5f, angle * 0.5f, (float)i / Segments) :
                        Mathf.Lerp(angle * 0.5f, 360f - angle * 0.5f, (float)(i - Segments - 1) / Segments);
                    float radius = (sector ? Mathf.Max(range, closeRadius) : closeRadius) * ring / RadialSegments;
                    float radians = degrees * Mathf.Deg2Rad;
                    int index = 1 + (ring - 1) * ArcPoints + i;
                    baseVertices[index] = new Vector3(Mathf.Sin(radians) * radius, 0f, Mathf.Cos(radians) * radius);
                    if (i == ArcSegments) continue;
                    if (ring == 1)
                    {
                        triangles[triangle++] = 0;
                        triangles[triangle++] = index;
                        triangles[triangle++] = index + 1;
                    }
                    else
                    {
                        int inner = index - ArcPoints;
                        triangles[triangle++] = inner;
                        triangles[triangle++] = index;
                        triangles[triangle++] = index + 1;
                        triangles[triangle++] = inner;
                        triangles[triangle++] = index + 1;
                        triangles[triangle++] = inner + 1;
                    }
                }
            }
            foreach (var sectorMesh in new[] { mesh, swingMesh, chargeMesh })
            {
                sectorMesh.Clear();
                sectorMesh.vertices = baseVertices;
                sectorMesh.triangles = triangles;
            }
        }

        public void SetAim(bool visible, Vector3 direction, float range, float angle, float chargeRatio = 0f)
        {
            if (aim == null) return;
            float charge = float.IsNaN(chargeRatio) ? 0f : Mathf.Clamp01(chargeRatio);
            if (visible)
            {
                Configure(range, angle);
                Place(aim, direction, 0.06f);
                // The aim sector turns from cyan to hot orange as the swing charges up.
                SetColor(aimRenderer, Color.Lerp(AimColdColor, AimHotColor, charge));
                ShowChargeFill(direction, charge);
            }
            else if (chargeFill != null) chargeFill.gameObject.SetActive(false);
            aim.gameObject.SetActive(visible);
        }

        // The fill sector is a charge meter: it grows inside the fixed aim sector and peaks at full force.
        private void ShowChargeFill(Vector3 direction, float charge)
        {
            if (chargeFill == null) return;
            if (charge <= 0.001f)
            {
                chargeFill.gameObject.SetActive(false);
                return;
            }
            float scale = Mathf.Max(0.02f, charge);
            chargeFill.localScale = new Vector3(scale, 1f, scale);
            Place(chargeFill, direction, 0.065f);
            SetColor(chargeFillRenderer, Color.Lerp(ChargeFillColor, ChargeFullColor, charge));
            chargeFill.gameObject.SetActive(true);
        }

        public void Play(Vector3 direction, float range, float angle, float chargeRatio = 1f)
        {
            Configure(range, angle);
            swingDirection = direction;
            swingRemaining = SwingDuration;
            swingCharge = float.IsNaN(chargeRatio) ? 1f : Mathf.Clamp01(chargeRatio);
            Place(swing, direction, 0.07f);
            swing.localScale = Vector3.one;
            SetColor(swingRenderer, SwingColor(swingCharge, 0f));
            swing.gameObject.SetActive(true);
            if (aim != null) aim.gameObject.SetActive(false);
            if (chargeFill != null) chargeFill.gameObject.SetActive(false);
            if (characterVisual != null)
                visualOffset = characterVisual.parent.InverseTransformDirection(direction.normalized) * 0.12f;
        }

        private static Color SwingColor(float charge, float fadeProgress)
        {
            Color color = Color.Lerp(new Color(0.75f, 0.95f, 1f), new Color(1f, 0.55f, 0.2f), charge);
            color.a = Mathf.Lerp(0.5f, 0.8f, charge) * (1f - fadeProgress);
            return color;
        }

        public void Clear()
        {
            if (aim != null) aim.gameObject.SetActive(false);
            if (swing != null) swing.gameObject.SetActive(false);
            if (chargeFill != null) chargeFill.gameObject.SetActive(false);
            swingRemaining = 0f;
            if (characterVisual != null) characterVisual.localPosition = visualPosition + (character != null ? character.LocalNetworkPresentationOffset : Vector3.zero);
        }

        private void Place(Transform target, Vector3 direction, float height)
        {
            Vector3 position = transform.position + (character != null ? character.NetworkPresentationOffset : Vector3.zero);
            float ground = match != null && match.Grid != null ? match.Grid.SurfaceHeightAt(position) : 0f;
            target.position = new Vector3(position.x, ground + height, position.z);
            if (direction.sqrMagnitude > 0.000001f) target.rotation = Quaternion.LookRotation(direction, Vector3.up);

            Mesh sectorMesh = target == aim ? mesh : target == swing ? swingMesh : chargeMesh;
            Vector3[] vertices = target == aim ? aimVertices : target == swing ? swingVertices : chargeVertices;
            for (int i = 0; i < baseVertices.Length; i++)
            {
                Vector3 world = target.TransformPoint(baseVertices[i]);
                world.y = (match != null && match.Grid != null ? match.Grid.SurfaceHeightAt(world) : 0f) + height;
                vertices[i] = target.InverseTransformPoint(world);
            }
            sectorMesh.vertices = vertices;
            sectorMesh.RecalculateBounds();
        }

        private void LateUpdate()
        {
            if (aim != null && aim.gameObject.activeSelf) Place(aim, aim.forward, 0.06f);
            if (chargeFill != null && chargeFill.gameObject.activeSelf) Place(chargeFill, chargeFill.forward, 0.065f);
            if (swingRemaining <= 0f || match == null || match.IsPaused) return;
            swingRemaining = Mathf.Max(0f, swingRemaining - Time.deltaTime);
            float progress = 1f - swingRemaining / SwingDuration;
            Place(swing, swingDirection, 0.07f);
            SetColor(swingRenderer, SwingColor(swingCharge, progress));
            if (characterVisual != null) characterVisual.localPosition = visualPosition + (character != null ? character.LocalNetworkPresentationOffset : Vector3.zero) + visualOffset * Mathf.Sin(progress * Mathf.PI);
            if (swingRemaining <= 0f) { swing.gameObject.SetActive(false); if (characterVisual != null) characterVisual.localPosition = visualPosition + (character != null ? character.LocalNetworkPresentationOffset : Vector3.zero); }
        }

        private void OnDestroy()
        {
            if (aim != null) Destroy(aim.gameObject);
            if (swing != null) Destroy(swing.gameObject);
            if (chargeFill != null) Destroy(chargeFill.gameObject);
            if (mesh != null) Destroy(mesh);
            if (swingMesh != null) Destroy(swingMesh);
            if (chargeMesh != null) Destroy(chargeMesh);
            if (material != null) Destroy(material);
        }
    }
}
