using UnityEngine;
using UnityEngine.Rendering;

namespace EachOneCoin.Gameplay
{
    // Runtime-only, collider-free visuals; the same sector dimensions are used by combat.
    [DefaultExecutionOrder(100)]
    public sealed class AttackVisual : MonoBehaviour
    {
        private const int Segments = 32;
        private const float SwingDuration = 0.22f;
        private static readonly Color AimColdColor = new Color(0.1f, 0.8f, 1f, 0.3f);
        private static readonly Color AimHotColor = new Color(1f, 0.6f, 0.15f, 0.45f);
        private static readonly Color ChargeFillColor = new Color(1f, 0.75f, 0.3f, 0.35f);
        private static readonly Color ChargeFullColor = new Color(1f, 0.3f, 0.1f, 0.6f);
        private MatchCoordinator match;
        private Transform aim;
        private Transform swing;
        private Mesh mesh;
        private Material material;
        private MeshRenderer aimRenderer;
        private MeshRenderer swingRenderer;
        private MaterialPropertyBlock block;
        private float configuredRange = -1f;
        private float configuredAngle = -1f;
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
            mesh = new Mesh { name = "Attack Sector" };
            block = new MaterialPropertyBlock();
            aim = CreateSector("Attack Aim", AimColdColor, out aimRenderer);
            swing = CreateSector("Attack Swing", new Color(1f, 0.85f, 0.35f, 0.65f), out swingRenderer);
            chargeFill = CreateSector("Attack Charge", ChargeFillColor, out chargeFillRenderer);
            aim.gameObject.SetActive(false);
            swing.gameObject.SetActive(false);
            chargeFill.gameObject.SetActive(false);
        }

        private Transform CreateSector(string label, Color color, out MeshRenderer renderer)
        {
            var go = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform.parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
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
            if (Mathf.Approximately(configuredRange, range) && Mathf.Approximately(configuredAngle, angle)) return;
            configuredRange = range;
            configuredAngle = angle;
            var vertices = new Vector3[Segments + 2];
            var triangles = new int[Segments * 3];
            for (int i = 0; i <= Segments; i++)
            {
                float radians = Mathf.Lerp(-angle * 0.5f, angle * 0.5f, (float)i / Segments) * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Sin(radians) * range, 0f, Mathf.Cos(radians) * range);
                if (i == Segments) continue;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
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
            Place(chargeFill, direction, 0.065f);
            float scale = Mathf.Max(0.02f, charge);
            chargeFill.localScale = new Vector3(scale, 1f, scale);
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
            target.position = new Vector3(position.x, height, position.z);
            if (direction.sqrMagnitude > 0.000001f) target.rotation = Quaternion.LookRotation(direction, Vector3.up);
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
            if (material != null) Destroy(material);
        }
    }
}
