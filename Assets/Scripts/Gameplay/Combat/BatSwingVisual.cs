using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EachOneCoin.Gameplay
{
    // Procedural baseball bat with a three-part body (grip, tape band, barrel) and a layered swing
    // animation. Geometry and materials are generated once; nothing here touches physics.
    public sealed class BatSwingVisual : MonoBehaviour
    {
        private const int Sides = 12;
        private const int TrailSegments = 14;
        private const float SwingSeconds = 0.18f;
        private const float TrailSeconds = 0.16f;
        private const float RestYaw = 26f;
        private const float WindupYaw = -62f;
        private const float FollowThroughYaw = 84f;
        private const float SwingOvershoot = 12f;
        // Pitches are elevations: negative raises the barrel, positive drops it.
        private const float RestPitch = 20f;
        private const float WindupPitch = -70f;
        private const float SwingPitch = 20f;
        private const float RecoverDegreesPerSecond = 1800f;
        private const float TrailRadius = 0.92f;
        private static readonly Color BarrelRest = new Color(0.82f, 0.66f, 0.44f, 1f);
        private static readonly Color BarrelHot = new Color(1f, 0.5f, 0.2f, 1f);

        // z along the bat, radius of each ring; the profile is what makes the silhouette read as a bat.
        private static readonly float[] ProfileZ = { 0f, 0.02f, 0.045f, 0.075f, 0.28f, 0.34f, 0.37f, 0.46f, 0.56f, 0.66f, 0.76f, 0.86f, 0.91f, 0.95f, 0.975f, 0.99f };
        private static readonly float[] ProfileRadius = { 0.03f, 0.042f, 0.03f, 0.024f, 0.026f, 0.03f, 0.042f, 0.058f, 0.072f, 0.084f, 0.094f, 0.1f, 0.098f, 0.086f, 0.06f, 0.03f };
        private const int GripLastPair = 4;
        private const int BandFirstPair = 4;
        private const int BandLastPair = 6;

        private Mesh batMesh;
        private readonly Material[] batMaterials = new Material[3];
        private MeshRenderer batRenderer;
        private Transform trail;
        private Mesh trailMesh;
        private Material trailMaterial;
        private MeshRenderer trailRenderer;
        private readonly Vector3[] trailVertices = new Vector3[TrailSegments * 2 + 2];
        private readonly int[] trailTriangles = new int[TrailSegments * 6];
        private float basePitch;
        private float yawSign = 1f;
        private float aimYaw;
        private float yaw;
        private float pitch;
        private float targetYaw;
        private float targetPitch;
        private float targetPush;
        private float push;
        private float swingRemaining;
        private float swingFromYaw;
        private float swingCharge = 1f;
        private float trailRemaining;
        private float trailFromYaw;
        private Vector3 restLocalPosition;
        private bool visible = true;
        private Transform pivotParent;

        public void Initialize()
        {
            pivotParent = transform.parent;
            restLocalPosition = transform.localPosition;
            if (pivotParent != null)
            {
                float tilt = pivotParent.localEulerAngles.x;
                if (tilt > 180f) tilt -= 360f;
                basePitch = -tilt;
                yawSign = pivotParent.lossyScale.x < 0f ? -1f : 1f;
            }
            if (batMesh == null) batMesh = BuildBatMesh();
            var filter = GetComponent<MeshFilter>();
            if (filter == null) filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = batMesh;
            batRenderer = GetComponent<MeshRenderer>();
            if (batRenderer == null) batRenderer = gameObject.AddComponent<MeshRenderer>();
            if (batMaterials[0] == null)
            {
                batMaterials[0] = CreateLitMaterial("Bat Grip", new Color(0.16f, 0.16f, 0.18f), 0.55f);
                batMaterials[1] = CreateLitMaterial("Bat Tape", new Color(0.93f, 0.9f, 0.82f), 0.75f);
                batMaterials[2] = CreateLitMaterial("Bat Barrel", BarrelRest, 0.42f);
            }
            batRenderer.sharedMaterials = batMaterials;
            batRenderer.shadowCastingMode = ShadowCastingMode.Off;
            batRenderer.receiveShadows = false;
            var colliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
            BuildTrail();
            yaw = targetYaw = RestYaw;
            pitch = targetPitch = RestPitch;
            push = targetPush = 0f;
            SetColor(BarrelRest);
            ApplyPose();
            SetVisible(visible);
        }

        private static Material CreateLitMaterial(string label, Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            var material = new Material(shader) { name = label };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0.05f);
            return material;
        }

        private void BuildTrail()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            trailMaterial = new Material(shader) { name = "Bat Trail" };
            if (trailMaterial.HasProperty("_Surface")) trailMaterial.SetFloat("_Surface", 1f);
            trailMaterial.SetOverrideTag("RenderType", "Transparent");
            trailMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            trailMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            trailMaterial.SetInt("_ZWrite", 0);
            trailMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            trailMaterial.renderQueue = (int)RenderQueue.Transparent + 12;
            trailMesh = new Mesh { name = "Bat Trail Arc" };
            trailMesh.MarkDynamic();
            for (int i = 0; i < TrailSegments; i++)
            {
                trailTriangles[i * 6] = i * 2;
                trailTriangles[i * 6 + 1] = i * 2 + 1;
                trailTriangles[i * 6 + 2] = i * 2 + 3;
                trailTriangles[i * 6 + 3] = i * 2;
                trailTriangles[i * 6 + 4] = i * 2 + 3;
                trailTriangles[i * 6 + 5] = i * 2 + 2;
            }
            // Triangles need a matching vertex buffer, otherwise the index assignment is discarded.
            trailMesh.vertices = trailVertices;
            trailMesh.triangles = trailTriangles;
            var go = new GameObject("Bat Trail", typeof(MeshFilter), typeof(MeshRenderer));
            // The visual root is tilted for the 2.5D look; the arc must stay in a horizontal plane.
            var trailParent = transform.parent != null ? transform.parent.parent : null;
            go.transform.SetParent(trailParent != null ? trailParent : transform.parent, false);
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.GetComponent<MeshFilter>().sharedMesh = trailMesh;
            trailRenderer = go.GetComponent<MeshRenderer>();
            trailRenderer.sharedMaterial = trailMaterial;
            trailRenderer.shadowCastingMode = ShadowCastingMode.Off;
            trailRenderer.receiveShadows = false;
            trail = go.transform;
            trail.gameObject.SetActive(false);
        }

        public void SetVisible(bool value)
        {
            visible = value;
            if (batRenderer != null) batRenderer.enabled = value;
            if (!value)
            {
                swingRemaining = 0f;
                trailRemaining = 0f;
                if (trail != null) trail.gameObject.SetActive(false);
                yaw = targetYaw = RestYaw;
                pitch = targetPitch = RestPitch;
                push = targetPush = 0f;
            }
        }

        // Charging pulls the bat back and up and pushes the hands forward; the barrel heats up.
        public void SetAim(bool aiming, Vector3 direction, float chargeRatio)
        {
            if (!visible) return;
            UpdateAimYaw(direction);
            float charge = float.IsNaN(chargeRatio) ? 0f : Mathf.Clamp01(chargeRatio);
            if (aiming)
            {
                float eased = Mathf.SmoothStep(0f, 1f, charge);
                targetYaw = aimYaw + Mathf.Lerp(RestYaw, WindupYaw, eased);
                targetPitch = Mathf.Lerp(RestPitch, WindupPitch, eased);
                targetPush = Mathf.Lerp(0f, 0.06f, eased);
                SetColor(Color.Lerp(BarrelRest, BarrelHot, eased));
            }
            else
            {
                targetYaw = aimYaw + RestYaw;
                targetPitch = RestPitch;
                targetPush = 0f;
                SetColor(BarrelRest);
            }
        }

        public void Play(Vector3 direction, float chargeRatio)
        {
            if (!visible) return;
            UpdateAimYaw(direction);
            swingCharge = float.IsNaN(chargeRatio) ? 1f : Mathf.Clamp01(chargeRatio);
            swingFromYaw = yaw;
            trailFromYaw = yaw;
            swingRemaining = SwingSeconds;
            trailRemaining = TrailSeconds;
            targetYaw = aimYaw + FollowThroughYaw;
            targetPitch = SwingPitch;
            targetPush = 0f;
            SetColor(Color.Lerp(BarrelRest, BarrelHot, swingCharge));
        }

        // A short recoil when the swing lands, so a full-charge hit feels heavier than a light one.
        public void PlayImpact(float chargeRatio)
        {
            if (!visible) return;
            float charge = float.IsNaN(chargeRatio) ? 1f : Mathf.Clamp01(chargeRatio);
            pitch -= Mathf.Lerp(6f, 18f, charge);
            yaw -= Mathf.Lerp(3f, 10f, charge);
            ApplyPose();
        }

        public void ResetPose()
        {
            swingRemaining = 0f;
            trailRemaining = 0f;
            if (trail != null) trail.gameObject.SetActive(false);
            yaw = targetYaw = RestYaw;
            pitch = targetPitch = RestPitch;
            push = targetPush = 0f;
            if (pivotParent != null) yawSign = pivotParent.lossyScale.x < 0f ? -1f : 1f;
            if (visible) SetColor(BarrelRest);
            ApplyPose();
        }

        private void UpdateAimYaw(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.000001f)
                aimYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        private void SetColor(Color color)
        {
            if (batRenderer == null || batMaterials[2] == null) return;
            batMaterials[2].SetColor("_BaseColor", color);
            batMaterials[2].SetColor("_Color", color);
            if (trailMaterial != null)
            {
                var trailColor = Color.Lerp(new Color(0.95f, 0.97f, 1f), new Color(1f, 0.55f, 0.2f), swingCharge);
                trailMaterial.SetColor("_BaseColor", trailColor);
                trailMaterial.SetColor("_Color", trailColor);
            }
        }

        private void ApplyPose()
        {
            transform.localRotation = Quaternion.Euler(basePitch + pitch, yaw * yawSign, 0f);
            transform.localPosition = restLocalPosition + Vector3.forward * push;
        }

        private void LateUpdate()
        {
            if (!visible) return;
            if (pivotParent != null) yawSign = pivotParent.lossyScale.x < 0f ? -1f : 1f;
            float deltaTime = Time.deltaTime;
            if (swingRemaining > 0f)
            {
                swingRemaining = Mathf.Max(0f, swingRemaining - deltaTime);
                float progress = 1f - swingRemaining / SwingSeconds;
                // Cubic ease-out: the barrel snaps through the swing and settles on the follow-through.
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                yaw = Mathf.Lerp(swingFromYaw, aimYaw + FollowThroughYaw + SwingOvershoot * swingCharge, eased);
                pitch = Mathf.Lerp(WindupPitch, SwingPitch, eased);
                push = Mathf.Lerp(targetPush, 0.02f, eased);
                ApplyPose();
            }
            else if (!Mathf.Approximately(yaw, targetYaw) || !Mathf.Approximately(pitch, targetPitch) || !Mathf.Approximately(push, targetPush))
            {
                float step = RecoverDegreesPerSecond * deltaTime;
                yaw = Mathf.MoveTowards(yaw, targetYaw, step);
                pitch = Mathf.MoveTowards(pitch, targetPitch, step);
                push = Mathf.MoveTowards(push, targetPush, deltaTime * 0.4f);
                ApplyPose();
            }
            UpdateTrail(deltaTime);
        }

        private void UpdateTrail(float deltaTime)
        {
            if (trail == null) return;
            if (trailRemaining <= 0f)
            {
                if (trail.gameObject.activeSelf) trail.gameObject.SetActive(false);
                return;
            }
            trailRemaining = Mathf.Max(0f, trailRemaining - deltaTime);
            float life = 1f - trailRemaining / TrailSeconds;
            // The arc keeps its full swept span and only fades, so the swing reads as one blur.
            float fromYaw = trailFromYaw;
            if (Mathf.Abs(Mathf.DeltaAngle(fromYaw, yaw)) < 2f)
            {
                trail.gameObject.SetActive(false);
                return;
            }
            Vector3 origin = transform.position;
            Vector3 localOrigin = trail.parent != null ? trail.parent.InverseTransformPoint(origin) : origin;
            float plane = localOrigin.y;
            for (int i = 0; i <= TrailSegments; i++)
            {
                float angle = Mathf.Lerp(fromYaw, yaw, (float)i / TrailSegments);
                Vector3 outward = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                trailVertices[i * 2] = new Vector3(localOrigin.x, plane, localOrigin.z);
                trailVertices[i * 2 + 1] = new Vector3(localOrigin.x + outward.x * TrailRadius, plane, localOrigin.z + outward.z * TrailRadius);
            }
            trailMesh.vertices = trailVertices;
            trailMesh.SetTriangles(trailTriangles, 0);
            trailMesh.RecalculateBounds();
            if (trailMaterial != null)
            {
                float alpha = Mathf.Clamp01(1f - life) * 0.85f;
                var color = trailMaterial.GetColor("_BaseColor");
                color.a = alpha;
                trailMaterial.SetColor("_BaseColor", color);
                trailMaterial.SetColor("_Color", color);
            }
            trail.gameObject.SetActive(true);
        }

        private static Mesh BuildBatMesh()
        {
            int ringCount = ProfileZ.Length;
            var vertices = new List<Vector3>(ringCount * Sides + 2);
            for (int ring = 0; ring < ringCount; ring++)
            {
                for (int i = 0; i < Sides; i++)
                {
                    float radians = i * Mathf.PI * 2f / Sides;
                    vertices.Add(new Vector3(Mathf.Cos(radians) * ProfileRadius[ring], Mathf.Sin(radians) * ProfileRadius[ring], ProfileZ[ring]));
                }
            }
            int knobCenter = vertices.Count;
            vertices.Add(new Vector3(0f, 0f, -0.012f));
            int capCenter = vertices.Count;
            vertices.Add(new Vector3(0f, 0f, ProfileZ[ringCount - 1] + 0.012f));

            var grip = new List<int>();
            var band = new List<int>();
            var barrel = new List<int>();
            for (int ring = 0; ring < ringCount - 1; ring++)
            {
                var target = ring < GripLastPair ? grip : ring < BandLastPair ? band : barrel;
                for (int i = 0; i < Sides; i++)
                {
                    int next = (i + 1) % Sides;
                    int a = ring * Sides + i, b = ring * Sides + next, c = (ring + 1) * Sides + i, d = (ring + 1) * Sides + next;
                    target.Add(a); target.Add(c); target.Add(b);
                    target.Add(b); target.Add(c); target.Add(d);
                }
            }
            for (int i = 0; i < Sides; i++)
            {
                int next = (i + 1) % Sides;
                // Knob cap belongs to the grip, barrel cap to the barrel.
                grip.Add(knobCenter); grip.Add(next); grip.Add(i);
                int last = (ringCount - 1) * Sides;
                barrel.Add(last + i); barrel.Add(capCenter); barrel.Add(last + next);
            }

            var mesh = new Mesh { name = "Bat" };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(grip, 0, true);
            mesh.SetTriangles(band, 1, true);
            mesh.SetTriangles(barrel, 2, true);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            if (batMesh != null) Destroy(batMesh);
            if (trailMesh != null) Destroy(trailMesh);
            if (trailMaterial != null) Destroy(trailMaterial);
            for (int i = 0; i < batMaterials.Length; i++) if (batMaterials[i] != null) Destroy(batMaterials[i]);
            if (trail != null) Destroy(trail.gameObject);
        }
    }
}
