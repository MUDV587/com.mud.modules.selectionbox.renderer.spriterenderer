using UnityEngine;

namespace MUD.Modules.Box.Renderer.SpriteRendererBackend
{
    /// <summary>
    /// Thin <see cref="SpriteRenderer"/> adapter: a fill sprite + a ring outline sprite.
    /// The outline is drawn by a procedural shader (solid, dashed, dotted, rounded corners); a 9-sliced
    /// ring sprite is used only when the shader is unavailable.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("MUD/SelectionBox/SpriteRenderer Selection Box Renderer")]
    public sealed class SpriteSelectionBoxRenderer : MonoBehaviour, IBoxRenderer, IWorldRectCapable, IScreenOverlayCapable, ISpriteLayeredCapable, INineSliceCapable, IStyleCapable, IDashAnimatedCapable
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float worldY = 0f;
        [SerializeField] private float screenDistance = 10f;
        [SerializeField] private SpriteRenderer fillRenderer;
        [SerializeField] private SpriteRenderer outlineRenderer;
        [SerializeField] private Sprite defaultSprite;
        [SerializeField] private Sprite outlineSprite;

        private const BoxFeature Features =
            BoxFeature.Screen | BoxFeature.WorldXZ |
            BoxFeature.Fill | BoxFeature.Stroke |
            BoxFeature.ScreenPixelStroke | BoxFeature.WorldUnitStroke |
            BoxFeature.Layering | BoxFeature.NineSlice |
            BoxFeature.DashedStroke | BoxFeature.AnimatedDash |
            BoxFeature.CornerRadius | BoxFeature.DashShape | BoxFeature.StrokeOffset;

        private const int RuntimeBorderPx = 8;

        private static readonly int RectSizeId = Shader.PropertyToID("_RectSize");
        private static readonly int StrokeWidthId = Shader.PropertyToID("_StrokeWidth");
        private static readonly int DashLengthId = Shader.PropertyToID("_DashLength");
        private static readonly int GapLengthId = Shader.PropertyToID("_GapLength");
        private static readonly int DashOffsetId = Shader.PropertyToID("_DashOffset");
        private static readonly int LineModeId = Shader.PropertyToID("_LineMode");
        private static readonly int CornerRadiusId = Shader.PropertyToID("_CornerRadius");
        private static readonly int DashShapeId = Shader.PropertyToID("_DashShape");

        private BoxSnapshot _snapshot;
        private bool _visible;
        private BoxLayering _layering = BoxLayering.Default;
        private Sprite _nineSliceSprite;
        private Vector4 _nineSliceBorder;
        private Sprite _nineSliceCacheSource;
        private Vector4 _nineSliceCacheBorder;
        private float _ppu = 1f;
        private bool _xz;
        private float _animOffset;

        private Texture2D _runtimeBorderTex;
        private Sprite _runtimeBorderSprite;
        private float _runtimeBorderPpu = -1f;
        private Vector2 _rectSize;
        private Material _baseOutlineMaterial;
        private Material _dashMaterial;
        private Material _fillMaterial;
        private Material _baseFillMaterial;
        private MaterialPropertyBlock _block;
        private MaterialPropertyBlock _fillBlock;
        private Texture2D _whiteTex;
        private Sprite _whiteSprite;
        private Vector3 _baseOutlineScale = Vector3.one;
        private Vector3 _baseFillScale = Vector3.one;
        private Sprite _baseFillSprite;
        private Sprite _baseOutlineSprite;
        private SpriteDrawMode _baseOutlineDrawMode = SpriteDrawMode.Simple;
        private bool _baseCaptured;

        private bool IsCurrentlyVisible => _visible && _snapshot.IsVisible;

        public bool IsSupported => ResolveCamera() != null && fillRenderer != null && outlineRenderer != null;

        private Camera ResolveCamera()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            return targetCamera;
        }
        public bool IsVisible => IsCurrentlyVisible;
        public bool Supports(BoxFeature feature) => (Features & feature) == feature;

        private void OnEnable()
        {
            ApplyVisibility();
            if (IsCurrentlyVisible && IsSupported)
            {
                ApplyTransform();
                ApplyVisuals();
            }
        }

        private void OnDisable() => Cleanup();
        private void OnDestroy() => Cleanup();

        private void Update()
        {
            if (!IsCurrentlyVisible || !IsSupported) return;
            BoxRenderMath.AdvanceDash(ref _animOffset, _snapshot.Style);
        }

        private void LateUpdate()
        {
            if (!IsCurrentlyVisible) return;
            if (!IsSupported)
            {
                ApplyVisibility();
                return;
            }
            ApplyTransform();
            ApplyVisuals();
        }

        public void SetDashAnimation(bool enabled, float speed, float direction, DashTimeSource timeSource)
        {
            var s = _snapshot.Style;
            s.DashAnimated = enabled; s.DashSpeed = speed;
            s.DashDirection = direction == 0f ? 1f : direction; s.DashTimeSource = timeSource;
            _snapshot.Style = s;
            if (IsCurrentlyVisible && IsSupported) ApplyVisuals();
        }

        public void ConfigureWorld(Camera worldCamera, float worldY = 0f) { targetCamera = worldCamera; this.worldY = worldY; }
        public void ConfigureScreenOverlay(Canvas canvas)
        {
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera != null)
            { targetCamera = canvas.worldCamera; }
        }

        public void SetLayering(BoxLayering layering) { _layering = layering; ApplyLayering(); }

        public void SetNineSlice(Sprite sprite, Vector4 border)
        {
            _nineSliceSprite = sprite;
            _nineSliceBorder = border;
            if (IsCurrentlyVisible) ApplyVisuals();
        }

        public void SetStyle(BoxStyle style)
        {
            _snapshot.Style = style;
            if (IsCurrentlyVisible && IsSupported)
            {
                ApplyTransform();
                ApplyVisuals();
            }
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            ApplyVisibility();
            if (IsCurrentlyVisible && IsSupported)
            {
                ApplyTransform();
                ApplyVisuals();
            }
        }

        public void Apply(in BoxSnapshot snapshot)
        {
            _snapshot = snapshot;
            _visible = snapshot.IsVisible;
            _layering = snapshot.Layering;
            ApplyLayering();
            ApplyVisibility();
            if (!IsCurrentlyVisible || !IsSupported) return;
            ApplyTransform();
            ApplyVisuals();
        }

        public void Dispose()
        {
            _visible = false;
            Cleanup();
        }

        private void CaptureBase()
        {
            if (_baseCaptured) return;
            _baseCaptured = true;
            if (fillRenderer != null)
            {
                _baseFillSprite = fillRenderer.sprite;
                _baseFillMaterial = fillRenderer.sharedMaterial;
            }
            if (outlineRenderer != null)
            {
                _baseOutlineSprite = outlineRenderer.sprite;
                _baseOutlineMaterial = outlineRenderer.sharedMaterial;
                _baseOutlineDrawMode = outlineRenderer.drawMode;
                _baseOutlineScale = outlineRenderer.transform.localScale;
                _baseFillScale = fillRenderer != null ? fillRenderer.transform.localScale : Vector3.one;
            }
        }

        private void Cleanup()
        {
            if (fillRenderer != null)
            {
                fillRenderer.enabled = false;
                fillRenderer.SetPropertyBlock(null);
                if (_baseCaptured)
                {
                    fillRenderer.sprite = _baseFillSprite;
                    fillRenderer.sharedMaterial = _baseFillMaterial;
                    fillRenderer.transform.localScale = _baseFillScale;
                }
            }
            if (outlineRenderer != null)
            {
                outlineRenderer.enabled = false;
                outlineRenderer.SetPropertyBlock(null);
                if (_baseCaptured)
                {
                    outlineRenderer.sprite = _baseOutlineSprite;
                    outlineRenderer.sharedMaterial = _baseOutlineMaterial;
                    outlineRenderer.drawMode = _baseOutlineDrawMode;
                    outlineRenderer.transform.localScale = _baseOutlineScale;
                }
            }
            DestroyRuntimeBorder();
            DestroyDashAssets();
        }

        private void ApplyVisibility()
        {
            if (fillRenderer == null || outlineRenderer == null) return;
            bool visible = IsCurrentlyVisible && IsSupported;
            var style = _snapshot.Style;
            fillRenderer.enabled = visible && style.FillEnabled;
            outlineRenderer.enabled = visible && style.StrokeEnabled;
        }

        private void ApplyLayering()
        {
            if (fillRenderer == null || outlineRenderer == null) return;
            fillRenderer.sortingLayerID = _layering.Fill.SortingLayerId;
            fillRenderer.sortingOrder = _layering.Fill.SortingOrder;
            outlineRenderer.sortingLayerID = _layering.Outline.SortingLayerId;
            outlineRenderer.sortingOrder = _layering.Outline.SortingOrder;
        }

        private void ApplyTransform()
        {
            var cam = ResolveCamera();
            if (cam == null) return;
            // Apply the serialized fallback sprites before capturing the base state, otherwise
            // _baseFillSprite stays null and the ApplyFill fallback would clear the sprite again.
            if (fillRenderer.sprite == null && defaultSprite != null) fillRenderer.sprite = defaultSprite;
            if (outlineRenderer.sprite == null && outlineSprite != null) outlineRenderer.sprite = outlineSprite;
            CaptureBase();
            var rect = _snapshot.Rect.Rect;
            _xz = _snapshot.Rect.Space == BoxSpace.WorldXZ;

            Vector3 fillPos, outlinePos;
            float width, height;

            if (_xz)
            {
                fillPos = new Vector3(rect.center.x, worldY + _layering.Fill.ZOffset, rect.center.y);
                outlinePos = new Vector3(rect.center.x, worldY + _layering.Outline.ZOffset, rect.center.y);
                width = Mathf.Max(BoxRenderMath.MinSize, rect.width);
                height = Mathf.Max(BoxRenderMath.MinSize, rect.height);
                _ppu = BoxRenderMath.PixelsPerUnitOnXZ(cam, new Vector3(rect.center.x, worldY, rect.center.y));
                var rot = Quaternion.Euler(90f, 0f, 0f);
                fillRenderer.transform.SetPositionAndRotation(fillPos, rot);
                outlineRenderer.transform.SetPositionAndRotation(outlinePos, rot);
            }
            else
            {
                float dist = Mathf.Max(0.01f, screenDistance);
                var quad = BoxQuad.FromScreenRect(cam, rect, dist);

                fillPos = outlinePos = quad.Center;
                width = quad.Width;
                height = quad.Height;
                var rot = quad.FacingRotation(cam);
                _ppu = BoxRenderMath.PixelsPerUnitFacingCamera(cam, quad.Center, dist);
                fillRenderer.transform.SetPositionAndRotation(fillPos, rot);
                outlineRenderer.transform.SetPositionAndRotation(outlinePos, rot);
            }

            var size = new Vector2(width, height);
            _rectSize = size;
            fillRenderer.drawMode = SpriteDrawMode.Sliced;
            fillRenderer.size = size;
        }

        private void ApplyVisuals()
        {
            if (fillRenderer == null || outlineRenderer == null) return;
            CaptureBase();
            var style = _snapshot.Style;
            float opacity = BoxRenderMath.ResolveOpacity(style);
            Color fillColor = BoxRenderMath.WithOpacity(style.FillColor, opacity);
            Color strokeColor = BoxRenderMath.WithOpacity(style.StrokeColor, opacity);

            bool visible = IsCurrentlyVisible && IsSupported;
            float thicknessWorld = style.StrokeEnabled
                ? BoxRenderMath.LengthFromPixels(style.StrokeWidth, style.StrokeSpace, _ppu)
                : 0f;
            float offsetWorld = BoxRenderMath.LengthFromPixels(style.StrokeOffset, style.StrokeSpace, _ppu);
            bool strokeVisible = visible && style.StrokeEnabled && strokeColor.a > 0.001f && thicknessWorld > 0.0001f;
            float cornerWorld = Mathf.Max(0f, _xz ? style.CornerRadius : style.CornerRadius / Mathf.Max(BoxRenderMath.MinSize, _ppu));
            float fillInset = strokeVisible ? Mathf.Max(0f, thicknessWorld + offsetWorld) : 0f;

            ApplyFill(fillColor, visible && style.FillEnabled && fillColor.a > 0.001f, fillInset, Mathf.Max(0f, cornerWorld - fillInset));

            outlineRenderer.color = strokeColor;
            outlineRenderer.enabled = strokeVisible;
            if (!strokeVisible) return;

            var dashMaterial = EnsureDashMaterial();
            if (dashMaterial != null && (style.LineMode != BoxLineMode.Solid || (cornerWorld > 0.0001f && _nineSliceSprite == null)))
            {
                EnsureWhiteSprite();
                outlineRenderer.sprite = _whiteSprite;
                outlineRenderer.drawMode = SpriteDrawMode.Simple;
                outlineRenderer.sharedMaterial = dashMaterial;
                outlineRenderer.transform.localScale =
                    new Vector3(_baseOutlineScale.x * _rectSize.x, _baseOutlineScale.y * _rectSize.y, _baseOutlineScale.z);
                ApplyDashBlock(style, thicknessWorld, cornerWorld);
                return;
            }

            outlineRenderer.transform.localScale = _baseOutlineScale;
            outlineRenderer.SetPropertyBlock(null);
            outlineRenderer.sharedMaterial = _baseOutlineMaterial;
            outlineRenderer.drawMode = SpriteDrawMode.Sliced;
            outlineRenderer.size = _rectSize;
            if (_nineSliceSprite != null)
            {
                outlineRenderer.sprite = BuildNineSliceSprite();
            }
            else
            {
                // The scene-provided base sprite is only a placeholder (the demos assign the same
                // filled sprite to both renderers). Using it as the outline would paint the whole
                // rect with the stroke color and hide the fill, so the square solid outline always
                // uses the runtime ring, which also bakes StrokeWidth into its border.
                EnsureRuntimeBorderSprite(thicknessWorld);
                outlineRenderer.sprite = _runtimeBorderSprite;
            }
        }

        private void ApplyFill(Color fill, bool enabled, float inset, float corner)
        {
            fillRenderer.color = fill;
            fillRenderer.enabled = enabled;
            if (!enabled) return;

            float w = Mathf.Max(BoxRenderMath.MinSize, _rectSize.x - inset * 2f);
            float h = Mathf.Max(BoxRenderMath.MinSize, _rectSize.y - inset * 2f);

            var outlineMaterial = corner > 0.0001f ? EnsureDashMaterial() : null;
            if (outlineMaterial == null)
            {
                fillRenderer.drawMode = SpriteDrawMode.Sliced;
                fillRenderer.size = new Vector2(w, h);
                fillRenderer.transform.localScale = _baseFillScale;
                fillRenderer.sharedMaterial = _baseFillMaterial;
                if (_baseCaptured) fillRenderer.sprite = _baseFillSprite;
                fillRenderer.SetPropertyBlock(null);
                return;
            }

            if (_fillMaterial == null)
            {
                _fillMaterial = new Material(outlineMaterial)
                {
                    name = "SelectionBoxSpriteFill (Instance)",
                    hideFlags = HideFlags.HideAndDontSave,
                };
            }
            EnsureWhiteSprite();
            fillRenderer.sprite = _whiteSprite;
            fillRenderer.drawMode = SpriteDrawMode.Simple;
            fillRenderer.sharedMaterial = _fillMaterial;
            fillRenderer.transform.localScale = new Vector3(_baseFillScale.x * w, _baseFillScale.y * h, _baseFillScale.z);

            _fillBlock ??= new MaterialPropertyBlock();
            _fillBlock.Clear();
            _fillBlock.SetVector(RectSizeId, new Vector4(w, h, 0f, 0f));
            // A stroke at least as wide as the rect turns the ring into a solid rounded rect.
            _fillBlock.SetFloat(StrokeWidthId, Mathf.Max(w, h));
            _fillBlock.SetFloat(CornerRadiusId, corner);
            _fillBlock.SetFloat(LineModeId, 0f);
            _fillBlock.SetFloat(DashLengthId, 1f);
            _fillBlock.SetFloat(GapLengthId, 1f);
            _fillBlock.SetFloat(DashOffsetId, 0f);
            _fillBlock.SetFloat(DashShapeId, 0f);
            fillRenderer.SetPropertyBlock(_fillBlock);
        }

        private void ApplyDashBlock(in BoxStyle style, float thicknessWorld, float cornerWorld)
        {
            float scale = Mathf.Max(0.0001f, style.DashScale);
            float dash, gap;
            if (style.LineMode == BoxLineMode.Dotted)
            {
                dash = thicknessWorld;
                gap = thicknessWorld * 1.5f;
            }
            else
            {
                dash = BoxRenderMath.LengthFromPixels(style.DashLength, style.StrokeSpace, _ppu);
                gap = BoxRenderMath.LengthFromPixels(style.GapLength, style.StrokeSpace, _ppu);
            }
            dash = Mathf.Max(0.0001f, dash * scale);
            gap = Mathf.Max(0.0001f, gap * scale);
            float offset = BoxRenderMath.LengthFromPixels(_animOffset + style.DashOffset, style.StrokeSpace, _ppu);

            _block ??= new MaterialPropertyBlock();
            _block.Clear();
            _block.SetVector(RectSizeId, new Vector4(Mathf.Max(0.0001f, _rectSize.x), Mathf.Max(0.0001f, _rectSize.y), 0f, 0f));
            _block.SetFloat(StrokeWidthId, Mathf.Max(0.0001f, thicknessWorld));
            _block.SetFloat(DashLengthId, dash);
            _block.SetFloat(GapLengthId, gap);
            _block.SetFloat(DashOffsetId, offset);
            _block.SetFloat(LineModeId, style.LineMode == BoxLineMode.Dotted ? 2f : style.LineMode == BoxLineMode.Solid ? 0f : 1f);
            _block.SetFloat(CornerRadiusId, cornerWorld);
            _block.SetFloat(DashShapeId, (float)style.DashShape);
            outlineRenderer.SetPropertyBlock(_block);
        }

        private Material EnsureDashMaterial()
        {
            if (_dashMaterial != null) return _dashMaterial;
            Material source = Resources.Load<Material>("SelectionBoxSpriteOutline");
            Shader shader = source != null ? source.shader : Shader.Find("MUD/SelectionBox/SpriteOutline");
            if (shader == null) return null;
            _dashMaterial = new Material(shader)
            {
                name = "SelectionBoxSpriteOutline (Instance)",
                hideFlags = HideFlags.HideAndDontSave,
            };
            return _dashMaterial;
        }

        private void EnsureWhiteSprite()
        {
            if (_whiteSprite != null) return;
            _whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
            _whiteSprite = Sprite.Create(_whiteTex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f, 0,
                SpriteMeshType.FullRect);
            _whiteSprite.name = "SelectionBoxSpriteWhite";
            _whiteSprite.hideFlags = HideFlags.HideAndDontSave;
        }

        private void DestroyDashAssets()
        {
            DestroyAsset(_dashMaterial);
            DestroyAsset(_fillMaterial);
            DestroyAsset(_whiteSprite);
            DestroyAsset(_whiteTex);
            _dashMaterial = null;
            _fillMaterial = null;
            _whiteSprite = null;
            _whiteTex = null;
        }

        private Sprite BuildNineSliceSprite()
        {
            // Border override creates a runtime copy; a zero border keeps the supplied sprite as-is.
            if (_nineSliceSprite == null) return null;
            if (_nineSliceBorder == Vector4.zero)
                return _nineSliceSprite;
            if (_runtimeBorderSprite != null && _runtimeBorderSprite.name == "SelectionBoxNineSlice"
                && _nineSliceCacheSource == _nineSliceSprite && _nineSliceCacheBorder == _nineSliceBorder)
                return _runtimeBorderSprite;
            DestroyRuntimeBorder();
            var s = Sprite.Create(_nineSliceSprite.texture, _nineSliceSprite.textureRect, new Vector2(0.5f, 0.5f),
                _nineSliceSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect, _nineSliceBorder);
            s.name = "SelectionBoxNineSlice";
            _runtimeBorderSprite = s;
            _nineSliceCacheSource = _nineSliceSprite;
            _nineSliceCacheBorder = _nineSliceBorder;
            return s;
        }

        private void EnsureRuntimeBorderSprite(float thicknessWorld)
        {
            float ppu = RuntimeBorderPx / Mathf.Max(0.0001f, thicknessWorld);
            // Quantize to 5% steps so camera zoom does not rebuild the sprite every frame.
            const float Step = 1.05f;
            ppu = Mathf.Pow(Step, Mathf.Round(Mathf.Log(ppu) / Mathf.Log(Step)));
            if (_runtimeBorderSprite != null && Mathf.Abs(_runtimeBorderPpu - ppu) <= Mathf.Max(1e-4f, ppu * 1e-4f))
                return;

            _runtimeBorderPpu = ppu;
            if (_runtimeBorderTex == null)
            {
                int size = RuntimeBorderPx * 2 + 1;
                _runtimeBorderTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Point,
                    hideFlags = HideFlags.HideAndDontSave,
                };
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        bool border = x < RuntimeBorderPx || x >= size - RuntimeBorderPx || y < RuntimeBorderPx || y >= size - RuntimeBorderPx;
                        _runtimeBorderTex.SetPixel(x, y, border ? Color.white : Color.clear);
                    }
                _runtimeBorderTex.Apply();
            }

            DestroyAsset(_runtimeBorderSprite);
            int texSize = RuntimeBorderPx * 2 + 1;
            _runtimeBorderSprite = Sprite.Create(_runtimeBorderTex, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), ppu, 0,
                SpriteMeshType.FullRect, new Vector4(RuntimeBorderPx, RuntimeBorderPx, RuntimeBorderPx, RuntimeBorderPx));
            _runtimeBorderSprite.name = "SelectionBoxSpriteBorder";
        }

        private static void DestroyAsset(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void DestroyRuntimeBorder()
        {
            DestroyAsset(_runtimeBorderSprite);
            DestroyAsset(_runtimeBorderTex);
            _runtimeBorderSprite = null;
            _runtimeBorderTex = null;
            _runtimeBorderPpu = -1f;
            _nineSliceCacheSource = null;
            _nineSliceCacheBorder = default;
        }
    }
}
