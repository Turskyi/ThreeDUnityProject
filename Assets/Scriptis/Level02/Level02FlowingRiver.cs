using UnityEngine;
/// <summary>
/// Stylized flowing river surface: scrolls two layered ripple normal bands
/// through the motion vectors, adds turquoise depth tint, procedural foam and
/// an optional waterfall streak overlay. Single pass, unlit-friendly so it
/// reads crisp and bright in the morning river light.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class Level02FlowingRiver : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private Vector2 flowDirection = new Vector2(0.0f, -0.35f);
    [SerializeField] private float flowSpeed = 0.9f;
    [SerializeField] private float rippleScale = 0.55f;
    [SerializeField] private float foamAmount = 0.42f;
    [SerializeField] private float foamSpeed = 1.8f;
    [Header("Waterfall")]
    [SerializeField] private bool waterfallMode = false;
    [SerializeField] private Vector2 waterfallScroll = new Vector2(0f, 2.4f);
    public Vector2 FlowDirection { get => flowDirection; set => flowDirection = value; }
    public float FlowSpeed { get => flowSpeed; set => flowSpeed = value; }
    public float RippleScale { get => rippleScale; set => rippleScale = value; }
    public float FoamAmount { get => foamAmount; set => foamAmount = value; }
    public float FoamSpeed { get => foamSpeed; set => foamSpeed = value; }
    public bool WaterfallMode { get => waterfallMode; set => waterfallMode = value; }
    public Vector2 WaterfallScroll { get => waterfallScroll; set => waterfallScroll = value; }
    private static readonly int FlowDirId = Shader.PropertyToID("_FlowDir");
    private static readonly int FlowSpeedId = Shader.PropertyToID("_FlowSpeed");
    private static readonly int RippleScaleId = Shader.PropertyToID("_RippleScale");
    private static readonly int FoamAmountId = Shader.PropertyToID("_FoamAmount");
    private static readonly int FoamSpeedId = Shader.PropertyToID("_FoamSpeed");
    private static readonly int WaterfallModeId = Shader.PropertyToID("_WaterfallMode");
    private static readonly int WaterfallScrollId = Shader.PropertyToID("_WaterfallScroll");
    private static readonly int FlowTimeId = Shader.PropertyToID("_FlowTime");
    private Renderer cachedRenderer;
    private MaterialPropertyBlock propertyBlock;
    private void OnEnable()
    {
        ApplyToMaterialBlock();
    }
    private void Start()
    {
        ApplyToMaterialBlock();
    }
    private void Update()
    {
        ApplyToMaterialBlock();
    }
    private void OnValidate()
    {
        ApplyToMaterialBlock();
    }
    private void ApplyToMaterialBlock()
    {
        if (cachedRenderer == null)
        {
            cachedRenderer = GetComponent<Renderer>();
        }
        if (cachedRenderer == null)
        {
            return;
        }
        if (propertyBlock == null)
        {
            propertyBlock = new MaterialPropertyBlock();
        }
        cachedRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetVector(FlowDirId, new Vector4(flowDirection.x, flowDirection.y, 0f, 0f));
        propertyBlock.SetFloat(FlowSpeedId, flowSpeed);
        propertyBlock.SetFloat(RippleScaleId, rippleScale);
        propertyBlock.SetFloat(FoamAmountId, foamAmount);
        propertyBlock.SetFloat(FoamSpeedId, foamSpeed);
        propertyBlock.SetFloat(WaterfallModeId, waterfallMode ? 1f : 0f);
        propertyBlock.SetVector(WaterfallScrollId, new Vector4(waterfallScroll.x, waterfallScroll.y, 0f, 0f));
        propertyBlock.SetFloat(FlowTimeId, Time.time);
        cachedRenderer.SetPropertyBlock(propertyBlock);
    }
}