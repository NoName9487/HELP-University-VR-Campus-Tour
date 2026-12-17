using UnityEngine;
using UnityEngine.Rendering;

namespace FLH27
{
    // One alpha-blended quad, not a lower-resolution image effect or video copy.
    // The shader covers each eye independently and leaves the centre clear.
    public sealed class FLHComfortVignette : MonoBehaviour
    {
        public const float MaximumOpacity = .32f;
        public float Opacity { get; private set; }
        public bool Visible => overlayRenderer != null && overlayRenderer.enabled;
        Material material;
        Mesh mesh;
        GameObject overlay;
        MeshRenderer overlayRenderer;

        void Awake()
        {
            var shader = Resources.Load<Shader>("FLHComfortVignette");
            if (shader == null || !shader.isSupported)
            {
                Debug.LogError("FLH_COMFORT_SHADER_UNAVAILABLE: motion vignette could not initialize.");
                return;
            }
            material = new Material(shader) { name = "Light motion comfort edges", enableInstancing = true };
            mesh = new Mesh { name = "Per-eye comfort quad" };
            mesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0), new Vector3(1, -1, 0) };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            // Prevent CPU culling of a clip-space quad during tracked head movement.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20);
            overlay = new GameObject("Motion comfort edges");
            overlay.layer = gameObject.layer;
            overlay.transform.SetParent(transform, false);
            overlay.AddComponent<MeshFilter>().sharedMesh = mesh;
            overlayRenderer = overlay.AddComponent<MeshRenderer>();
            overlayRenderer.sharedMaterial = material;
            overlayRenderer.shadowCastingMode = ShadowCastingMode.Off;
            overlayRenderer.receiveShadows = false;
            overlayRenderer.allowOcclusionWhenDynamic = false;
            overlayRenderer.lightProbeUsage = LightProbeUsage.Off;
            overlayRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Clear();
        }

        public void UpdateEffect(bool moving, float deltaTime)
        {
            if (material == null) return;
            Opacity = Mathf.MoveTowards(Opacity, moving ? MaximumOpacity : 0,
                MaximumOpacity * Mathf.Max(0, deltaTime) / .18f);
            material.SetFloat("_Opacity", Opacity);
            overlayRenderer.enabled = Opacity > 0;
        }

        public void Clear()
        {
            Opacity = 0;
            if (material != null) material.SetFloat("_Opacity", 0);
            if (overlayRenderer != null) overlayRenderer.enabled = false;
        }
        void OnDisable() => Clear();
        void OnDestroy()
        {
            if (overlay != null) Destroy(overlay);
            if (material != null) Destroy(material);
            if (mesh != null) Destroy(mesh);
        }
    }
}
