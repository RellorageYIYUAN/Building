using UnityEngine;
using UnityEngine.Rendering;

namespace Workshop
{
    // A transient overlay for the original FBX mesh. The base renderer, texture,
    // material slots and property block are never replaced, even during a grab.
    [DisallowMultipleComponent, Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PartOutline : MonoBehaviour
    {
        static Material mask, halo, rim;
        static int clients;
        MeshRenderer surface;
        Mesh mesh;

        public bool Visible => isActiveAndEnabled && surface && surface.enabled && mesh && rim;

        public static PartOutline Show(Renderer target)
        {
            if (target is not MeshRenderer || !target.enabled ||
                !target.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) return null;
            if (!target.TryGetComponent<PartOutline>(out var outline))
                outline = target.gameObject.AddComponent<PartOutline>();
            outline.enabled = true;
            return outline;
        }

        void Awake()
        {
            surface = GetComponent<MeshRenderer>();
            mesh = GetComponent<MeshFilter>().sharedMesh;
            clients++;
            if (rim) return;
            var shader = Resources.Load<Shader>("WorkshopPartOutline");
            if (!shader)
            {
                Debug.LogError("Missing WorkshopPartOutline shader.", this);
                return;
            }
            // Queue the original silhouettes first. The two back-face shells then
            // affect only pixels outside the silhouettes, behind any closer geometry.
            mask = Pass(2970, 0, Color.clear);
            halo = Pass(2971, 4.2f, new Color(1.5f, .48f, .04f, .32f));
            rim = Pass(2972, 2.2f, new Color(2.5f, 1.28f, .16f, .96f));

            Material Pass(int queue, float pixels, Color color)
            {
                bool writeMask = pixels == 0;
                var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, renderQueue = queue };
                m.SetInt("_Cull", (int)(writeMask ? CullMode.Back : CullMode.Front));
                m.SetInt("_ColorMask", writeMask ? 0 : 15);
                m.SetInt("_Compare", (int)(writeMask ? CompareFunction.Always : CompareFunction.NotEqual));
                m.SetInt("_Pass", (int)(writeMask ? StencilOp.Replace : StencilOp.Keep));
                m.SetFloat("_Pixels", pixels);
                m.SetColor("_Tint", color);
                return m;
            }
        }

        // Submit before URP culls each camera, including editor captures which
        // can run before LateUpdate. One draw per camera, never accumulate draws.
        void OnEnable() => RenderPipelineManager.beginCameraRendering += Draw;
        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;

        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (!Visible || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var bounds = surface.bounds;
            bounds.Expand(.06f);
            var draw = new RenderParams(mask)
            {
                camera = camera, layer = gameObject.layer, worldBounds = bounds,
                shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false
            };
            var matrix = surface.localToWorldMatrix;
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                draw.material = mask;
                Graphics.RenderMesh(draw, mesh, i, matrix);
                draw.material = halo;
                Graphics.RenderMesh(draw, mesh, i, matrix);
                draw.material = rim;
                Graphics.RenderMesh(draw, mesh, i, matrix);
            }
        }

        void OnDestroy()
        {
            if (--clients != 0) return;
            Destroy(mask);
            Destroy(halo);
            Destroy(rim);
            mask = halo = rim = null;
        }
    }
}
