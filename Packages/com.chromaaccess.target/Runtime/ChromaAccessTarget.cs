using UnityEngine;
using UnityEngine.Rendering;

namespace ChromaAccess.Targets
{
    [AddComponentMenu("ChromaAccess/ChromaAccess Target")]
    [DisallowMultipleComponent]
    public sealed class ChromaAccessTarget : MonoBehaviour
    {
        [SerializeField] private TargetCategory category;
        [SerializeField, Tooltip("Optional. Leave empty to use the MeshRenderer on this GameObject.")]
        private MeshRenderer sourceRenderer;

        private MeshRenderer source;
        private MeshFilter sourceFilter;
        private MeshFilter outlineFilter;
        private MeshRenderer outline;
        private Material outlineMaterial;
        private int materialSlots;

        public TargetCategory Category
        {
            get => category;
            set
            {
                if (category == value)
                    return;

                category = value;
                if (isActiveAndEnabled && Application.isPlaying)
                    ApplyStyle(TargetStyles.Get(category));
            }
        }

        private void OnEnable()
        {
            source = sourceRenderer ? sourceRenderer : GetComponent<MeshRenderer>();
            sourceFilter = source ? source.GetComponent<MeshFilter>() : null;
            if (!sourceFilter)
            {
                Debug.LogWarning("ChromaAccess Target needs a MeshRenderer with a MeshFilter on the same object or an assigned child.", this);
                return;
            }

            if (outline && outline.transform.parent != source.transform)
                outline.transform.SetParent(source.transform, false);

            TargetStyles.Changed += OnStyleChanged;
            ApplyStyle(TargetStyles.Get(category));
        }

        private void OnDisable()
        {
            TargetStyles.Changed -= OnStyleChanged;
            if (outline)
                outline.enabled = false;
        }

        private void OnDestroy()
        {
            if (outline)
                Destroy(outline.gameObject);
        }

        private void LateUpdate()
        {
            if (outline && outline.enabled)
                SyncSource();
        }

        private void OnStyleChanged(TargetCategory changed, TargetStyle style)
        {
            if (category == changed)
                ApplyStyle(style);
        }

        private void ApplyStyle(TargetStyle style)
        {
            if (!style.Enabled || !sourceFilter)
            {
                if (outline)
                    outline.enabled = false;
                return;
            }

            Material material = OutlineMaterials.For(category, style);
            if (!material)
                return;

            if (!outline)
                CreateOutline();

            if (outlineMaterial != material)
            {
                outlineMaterial = material;
                materialSlots = 0;
            }

            SyncSource();
            outline.enabled = true;
        }

        private void CreateOutline()
        {
            var proxy = new GameObject("ChromaAccess Outline") { hideFlags = HideFlags.DontSave };
            proxy.transform.SetParent(source.transform, false);
            outlineFilter = proxy.AddComponent<MeshFilter>();
            outline = proxy.AddComponent<MeshRenderer>();
            outline.enabled = false;
            outline.shadowCastingMode = ShadowCastingMode.Off;
            outline.receiveShadows = false;
            outline.lightProbeUsage = LightProbeUsage.Off;
            outline.reflectionProbeUsage = ReflectionProbeUsage.Off;
            outline.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            outline.allowOcclusionWhenDynamic = source.allowOcclusionWhenDynamic;
            materialSlots = 0;
        }

        private void SyncSource()
        {
            Mesh mesh = sourceFilter ? sourceFilter.sharedMesh : null;
            bool hidden = !source || !source.enabled || source.forceRenderingOff || !mesh;
            if (outline.forceRenderingOff != hidden)
                outline.forceRenderingOff = hidden;
            if (source && outline.gameObject.layer != source.gameObject.layer)
                outline.gameObject.layer = source.gameObject.layer;
            if (outlineFilter.sharedMesh != mesh)
                outlineFilter.sharedMesh = mesh;

            int subMeshes = mesh ? mesh.subMeshCount : 0;
            if (subMeshes == materialSlots)
                return;

            var slots = new Material[subMeshes];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = outlineMaterial;
            outline.sharedMaterials = slots;
            materialSlots = subMeshes;
        }
    }
}
