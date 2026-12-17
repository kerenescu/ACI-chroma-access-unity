using System.Collections.Generic;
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

        [Header("Configurable role")]
        [SerializeField] private ChromaRoleDefinition role;
        [SerializeField] private ChromaStyleController styleController;
        [SerializeField, Tooltip("Renderers affected by surface tint. The source renderer is used when this is empty.")]
        private Renderer[] surfaceRenderers;
        [SerializeField] private Transform symbolAnchor;
        [SerializeField] private SpriteRenderer symbolRenderer;

        private MeshRenderer source;
        private MeshFilter sourceFilter;
        private MeshFilter outlineFilter;
        private MeshRenderer outline;
        private Material outlineMaterial;
        private int materialSlots;
        private TargetStyle? roleOutlineStyle;
        private readonly List<SurfaceMaterialBinding> surfaceBindings = new();
        private bool billboard;
        private Camera billboardCamera;

        public ChromaRoleDefinition Role => role;

        public TargetCategory Category
        {
            get => category;
            set
            {
                if (category == value)
                    return;

                category = value;
                if (!role && isActiveAndEnabled && Application.isPlaying)
                    ApplyStyle(TargetStyles.Get(category));
            }
        }

        private void OnEnable()
        {
            source = sourceRenderer ? sourceRenderer : GetComponent<MeshRenderer>();
            sourceFilter = source ? source.GetComponent<MeshFilter>() : null;
            if (outline && source && outline.transform.parent != source.transform)
                outline.transform.SetParent(source.transform, false);

            if (role)
            {
                BindSurfaceRenderers();
                if (styleController)
                    styleController.Register(this);
                else
                    ApplyRoleStyle(ChromaStyleResolver.Resolve(role, null, false, false));
                return;
            }

            if (!sourceFilter)
            {
                Debug.LogWarning("ChromaAccess Target needs a MeshRenderer with a MeshFilter on the same object or an assigned child.", this);
                return;
            }

            TargetStyles.Changed += OnStyleChanged;
            ApplyStyle(TargetStyles.Get(category));
        }

        private void OnDisable()
        {
            TargetStyles.Changed -= OnStyleChanged;
            if (outline)
                outline.enabled = false;
            if (styleController)
                styleController.Unregister(this);
            ReleaseRoleOutline();
            foreach (var binding in surfaceBindings)
                binding.Restore();
            surfaceBindings.Clear();
            SetSymbolVisible(false);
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
            if (billboard)
                FaceCamera();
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

            ApplyOutlineMaterial(OutlineMaterials.For(category, style));
        }

        internal void ApplyRoleStyle(in ChromaResolvedStyle style)
        {
            foreach (var binding in surfaceBindings)
            {
                if (style.applySurfaceColor)
                    binding.Apply(role.SurfaceColor.colorProperty, style.surfaceColor);
                else
                    binding.Restore();
            }

            ApplyRoleOutline(style);
            ApplySymbol(style);
        }

        private void BindSurfaceRenderers()
        {
            if (surfaceRenderers == null || surfaceRenderers.Length == 0)
            {
                if (source)
                    surfaceBindings.Add(new SurfaceMaterialBinding(source));
                return;
            }

            var added = new HashSet<Renderer>();
            foreach (var renderer in surfaceRenderers)
            {
                if (renderer && renderer != symbolRenderer && added.Add(renderer))
                    surfaceBindings.Add(new SurfaceMaterialBinding(renderer));
            }
        }

        private void ApplyRoleOutline(in ChromaResolvedStyle resolved)
        {
            if (!resolved.applyOutline || !sourceFilter)
            {
                if (outline)
                    outline.enabled = false;
                ReleaseRoleOutline();
                return;
            }

            var style = new TargetStyle(true, resolved.outlineColor, resolved.outlineIntensity, resolved.outlineThickness);
            if (roleOutlineStyle.HasValue && roleOutlineStyle.Value.Equals(style))
            {
                ApplyOutlineMaterial(outlineMaterial);
                return;
            }

            ReleaseRoleOutline();
            var material = OutlineMaterials.AcquireRoleStyle(style);
            if (material)
                roleOutlineStyle = style;
            ApplyOutlineMaterial(material);
        }

        private void ReleaseRoleOutline()
        {
            if (!roleOutlineStyle.HasValue)
                return;

            OutlineMaterials.ReleaseRoleStyle(roleOutlineStyle.Value);
            roleOutlineStyle = null;
            outlineMaterial = null;
        }

        private void ApplySymbol(in ChromaResolvedStyle resolved)
        {
            if (!resolved.showSymbol || !symbolRenderer || symbolRenderer.gameObject == gameObject)
            {
                SetSymbolVisible(false);
                return;
            }

            var symbol = symbolRenderer.transform;
            if (symbolAnchor && symbol != symbolAnchor && !symbolAnchor.IsChildOf(symbol) && symbol.parent != symbolAnchor)
                symbol.SetParent(symbolAnchor, false);
            if (symbol != symbolAnchor)
            {
                symbol.localPosition = resolved.symbolOffset;
                symbol.localRotation = Quaternion.identity;
            }
            symbol.localScale = Vector3.one * resolved.symbolScale;
            symbolRenderer.sprite = resolved.symbolSprite;
            SetSymbolVisible(true);
            billboard = resolved.symbolPlacement == SymbolPlacementMode.BillboardToCamera;
            if (billboard)
                FaceCamera();
        }

        private void SetSymbolVisible(bool visible)
        {
            if (!visible)
                billboard = false;
            if (symbolRenderer && symbolRenderer.gameObject != gameObject)
                symbolRenderer.enabled = visible;
        }

        private void FaceCamera()
        {
            if (!symbolRenderer)
                return;
            if (!billboardCamera || !billboardCamera.isActiveAndEnabled)
                billboardCamera = Camera.main;
            if (billboardCamera)
                symbolRenderer.transform.rotation = billboardCamera.transform.rotation;
        }

        private void ApplyOutlineMaterial(Material material)
        {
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
