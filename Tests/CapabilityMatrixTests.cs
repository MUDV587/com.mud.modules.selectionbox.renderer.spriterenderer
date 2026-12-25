using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using MUD.Modules.Box;

namespace MUD.Modules.Box.Renderer.SpriteRendererBackend.Tests
{
    public sealed class CapabilityMatrixTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        private static BoxSnapshot VisibleSnapshot()
            => new BoxSnapshot
            {
                Rect = new BoxRectData { State = BoxState.Dragging, Space = BoxSpace.Screen, Rect = new Rect(0f, 0f, 100f, 100f) },
                Style = BoxStyle.DefaultScreen,
                Layering = BoxLayering.Default,
            };

        [Test]
        public void Supports_Exact_Matrix()
        {
            var go = new GameObject("SelectionBoxCapabilityTest");
            var r = go.AddComponent<SpriteSelectionBoxRenderer>();
            try
            {
                var expected = new[]
                {
                    BoxFeature.Screen,
                    BoxFeature.WorldXZ,
                    BoxFeature.Fill,
                    BoxFeature.Stroke,
                    BoxFeature.ScreenPixelStroke,
                    BoxFeature.WorldUnitStroke,
                    BoxFeature.Layering,
                    BoxFeature.NineSlice,
                    BoxFeature.DashedStroke,
                    BoxFeature.AnimatedDash,
                    BoxFeature.CornerRadius,
                    BoxFeature.DashShape,
                    BoxFeature.StrokeOffset,
                };

                foreach (BoxFeature f in System.Enum.GetValues(typeof(BoxFeature)))
                {
                    if (f == BoxFeature.None) continue;
                    bool want = System.Array.IndexOf(expected, f) >= 0;
                    Assert.AreEqual(want, r.Supports(f), f.ToString());
                }

                Assert.IsTrue(r.Supports(BoxFeature.Screen | BoxFeature.Stroke));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void IsSupported_Requires_References_And_Visibility_Gates()
        {
            var go = new GameObject("SpriteSelectionBoxRendererTest");
            var camGo = new GameObject("SpriteSelectionBoxRendererTestCamera");
            var fillGo = new GameObject("SpriteSelectionBoxRendererTestFill");
            var outlineGo = new GameObject("SpriteSelectionBoxRendererTestOutline");
            var r = go.AddComponent<SpriteSelectionBoxRenderer>();
            var cam = camGo.AddComponent<Camera>();
            var fill = fillGo.AddComponent<SpriteRenderer>();
            var outline = outlineGo.AddComponent<SpriteRenderer>();
            try
            {
                Assert.IsFalse(r.IsSupported);
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                r.GetType().GetField("fillRenderer", flags).SetValue(r, fill);
                r.GetType().GetField("outlineRenderer", flags).SetValue(r, outline);
                r.ConfigureWorld(cam);
                Assert.IsTrue(r.IsSupported);

                var visible = new BoxSnapshot
                {
                    Rect = new BoxRectData { State = BoxState.Dragging, Space = BoxSpace.Screen, Rect = new Rect(0f, 0f, 10f, 10f) },
                    Style = BoxStyle.DefaultScreen,
                    Layering = BoxLayering.Default,
                };
                Assert.IsFalse(r.IsVisible);
                r.Apply(visible);
                Assert.IsTrue(r.IsVisible);
                r.SetVisible(false);
                Assert.IsFalse(r.IsVisible);
                r.SetVisible(true);
                Assert.IsTrue(r.IsVisible);
                r.Apply(BoxSnapshot.Hidden);
                Assert.IsFalse(r.IsVisible);
                r.SetVisible(true);
                Assert.IsFalse(r.IsVisible);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(fillGo);
                Object.DestroyImmediate(outlineGo);
            }
        }

        [Test]
        public void LateUpdate_Refreshes_ScreenRect_AfterCameraMoves()
        {
            var host = new GameObject("SpriteSelectionBoxRendererRefreshTest");
            var camGo = new GameObject("SpriteSelectionBoxRendererRefreshTestCamera");
            var fillGo = new GameObject("SpriteSelectionBoxRendererRefreshTestFill");
            var outlineGo = new GameObject("SpriteSelectionBoxRendererRefreshTestOutline");
            var r = host.AddComponent<SpriteSelectionBoxRenderer>();
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            var fill = fillGo.AddComponent<SpriteRenderer>();
            var outline = outlineGo.AddComponent<SpriteRenderer>();
            try
            {
                var t = typeof(SpriteSelectionBoxRenderer);
                t.GetField("fillRenderer", PrivateInstance).SetValue(r, fill);
                t.GetField("outlineRenderer", PrivateInstance).SetValue(r, outline);
                r.ConfigureWorld(cam);

                r.Apply(VisibleSnapshot());
                var before = fill.transform.position;
                cam.transform.position = new Vector3(1f, 0f, -10f);
                t.GetMethod("LateUpdate", PrivateInstance).Invoke(r, null);
                var after = fill.transform.position;

                Assert.Greater(Vector3.Distance(before, after), 0.5f);
            }
            finally
            {
                r.Dispose();
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(fillGo);
                Object.DestroyImmediate(outlineGo);
            }
        }

        [Test]
        public void OnEnable_Disables_Renderers_While_Hidden()
        {
            var host = new GameObject("SpriteSelectionBoxRendererEnableTest");
            var camGo = new GameObject("SpriteSelectionBoxRendererEnableTestCamera");
            var fillGo = new GameObject("SpriteSelectionBoxRendererEnableTestFill");
            var outlineGo = new GameObject("SpriteSelectionBoxRendererEnableTestOutline");
            var r = host.AddComponent<SpriteSelectionBoxRenderer>();
            var cam = camGo.AddComponent<Camera>();
            var fill = fillGo.AddComponent<SpriteRenderer>();
            var outline = outlineGo.AddComponent<SpriteRenderer>();
            fill.enabled = true;
            outline.enabled = true;
            try
            {
                var t = typeof(SpriteSelectionBoxRenderer);
                t.GetField("fillRenderer", PrivateInstance).SetValue(r, fill);
                t.GetField("outlineRenderer", PrivateInstance).SetValue(r, outline);
                r.ConfigureWorld(cam);

                // No snapshot applied yet: enabling the renderer must hide both SpriteRenderers
                // instead of leaving whatever was enabled in the scene visible.
                t.GetMethod("OnEnable", PrivateInstance).Invoke(r, null);
                Assert.IsFalse(fill.enabled);
                Assert.IsFalse(outline.enabled);
            }
            finally
            {
                r.Dispose();
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(fillGo);
                Object.DestroyImmediate(outlineGo);
            }
        }

        [Test]
        public void Dispose_DoesNotDestroyHost_And_RestoresRenderers()
        {
            var host = new GameObject("SpriteSelectionBoxRendererDisposeTest");
            var camGo = new GameObject("SpriteSelectionBoxRendererDisposeTestCamera");
            var fillGo = new GameObject("SpriteSelectionBoxRendererDisposeTestFill");
            var outlineGo = new GameObject("SpriteSelectionBoxRendererDisposeTestOutline");
            var r = host.AddComponent<SpriteSelectionBoxRenderer>();
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            var fill = fillGo.AddComponent<SpriteRenderer>();
            var outline = outlineGo.AddComponent<SpriteRenderer>();
            fill.enabled = true;
            outline.enabled = true;
            try
            {
                var t = typeof(SpriteSelectionBoxRenderer);
                t.GetField("fillRenderer", PrivateInstance).SetValue(r, fill);
                t.GetField("outlineRenderer", PrivateInstance).SetValue(r, outline);
                r.ConfigureWorld(cam);

                r.Apply(VisibleSnapshot());
                Assert.IsTrue(fill.enabled);
                Assert.IsTrue(outline.enabled);
                Assert.IsNotNull(outline.sprite, "solid outline should use a runtime border sprite");

                r.Dispose();

                Assert.IsTrue(host != null, "Dispose must not destroy the host GameObject");
                Assert.IsFalse(r.IsVisible);
                Assert.IsFalse(fill.enabled);
                Assert.IsFalse(outline.enabled);
                Assert.IsNull(fill.sprite);
                Assert.IsNull(outline.sprite);
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(fillGo);
                Object.DestroyImmediate(outlineGo);
            }
        }

        [Test]
        public void Solid_Outline_Uses_Runtime_Ring_Even_When_Base_Sprite_Is_Filled()
        {
            var host = new GameObject("SpriteSelectionBoxRendererSolidColorTest");
            var camGo = new GameObject("SpriteSelectionBoxRendererSolidColorTestCamera");
            var fillGo = new GameObject("SpriteSelectionBoxRendererSolidColorTestFill");
            var outlineGo = new GameObject("SpriteSelectionBoxRendererSolidColorTestOutline");
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            var filled = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0,
                SpriteMeshType.FullRect, new Vector4(1f, 1f, 1f, 1f));
            var r = host.AddComponent<SpriteSelectionBoxRenderer>();
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            var fill = fillGo.AddComponent<SpriteRenderer>();
            var outline = outlineGo.AddComponent<SpriteRenderer>();
            // Demo scenes assign the same filled sprite to both renderers (and to outlineSprite).
            fill.sprite = filled;
            outline.sprite = filled;
            try
            {
                var t = typeof(SpriteSelectionBoxRenderer);
                t.GetField("fillRenderer", PrivateInstance).SetValue(r, fill);
                t.GetField("outlineRenderer", PrivateInstance).SetValue(r, outline);
                t.GetField("outlineSprite", PrivateInstance).SetValue(r, filled);
                r.ConfigureWorld(cam);

                var style = BoxStyle.DefaultScreen;
                style.FillColor = new Color(0.2f, 0.4f, 1f, 0.25f);
                style.StrokeColor = new Color(1f, 0.2f, 0.1f, 1f);
                style.StrokeWidth = 4f;
                r.Apply(new BoxSnapshot
                {
                    Rect = new BoxRectData { State = BoxState.Dragging, Space = BoxSpace.Screen, Rect = new Rect(0f, 0f, 100f, 100f) },
                    Style = style,
                    Layering = BoxLayering.Default,
                });

                Assert.IsTrue(fill.enabled);
                Assert.IsTrue(outline.enabled);
                Assert.AreNotSame(filled, outline.sprite, "solid outline must not reuse the filled base sprite as the outline shape");
                Assert.AreEqual("SelectionBoxSpriteBorder", outline.sprite.name);
                Assert.AreSame(filled, fill.sprite);
                Assert.AreEqual(new Color(0.2f, 0.4f, 1f, 0.25f), fill.color);
                Assert.AreEqual(new Color(1f, 0.2f, 0.1f, 1f), outline.color);

                r.Dispose();
                Assert.AreSame(filled, outline.sprite, "Dispose restores the scene-provided base sprite");
            }
            finally
            {
                r.Dispose();
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(fillGo);
                Object.DestroyImmediate(outlineGo);
                Object.DestroyImmediate(filled);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
