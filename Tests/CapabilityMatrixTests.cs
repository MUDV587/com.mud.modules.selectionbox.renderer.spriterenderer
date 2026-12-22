using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using MUD.Modules.SelectionBox;

namespace MUD.Modules.SelectionBox.Renderer.SpriteRendererBackend.Tests
{
    public sealed class CapabilityMatrixTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        private static SelectionBoxSnapshot VisibleSnapshot()
            => new SelectionBoxSnapshot
            {
                Rect = new SelectionBoxRectData { State = SelectionBoxState.Dragging, Space = SelectionBoxSpace.Screen, Rect = new Rect(0f, 0f, 100f, 100f) },
                Style = SelectionBoxStyle.DefaultScreen,
                Layering = SelectionBoxLayering.Default,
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
                    SelectionBoxFeature.Screen,
                    SelectionBoxFeature.WorldXZ,
                    SelectionBoxFeature.Fill,
                    SelectionBoxFeature.Stroke,
                    SelectionBoxFeature.ScreenPixelStroke,
                    SelectionBoxFeature.WorldUnitStroke,
                    SelectionBoxFeature.Layering,
                    SelectionBoxFeature.NineSlice,
                    SelectionBoxFeature.DashedStroke,
                    SelectionBoxFeature.AnimatedDash,
                    SelectionBoxFeature.CornerRadius,
                    SelectionBoxFeature.DashShape,
                    SelectionBoxFeature.StrokeOffset,
                };

                foreach (SelectionBoxFeature f in System.Enum.GetValues(typeof(SelectionBoxFeature)))
                {
                    if (f == SelectionBoxFeature.None) continue;
                    bool want = System.Array.IndexOf(expected, f) >= 0;
                    Assert.AreEqual(want, r.Supports(f), f.ToString());
                }

                Assert.IsTrue(r.Supports(SelectionBoxFeature.Screen | SelectionBoxFeature.Stroke));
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

                var visible = new SelectionBoxSnapshot
                {
                    Rect = new SelectionBoxRectData { State = SelectionBoxState.Dragging, Space = SelectionBoxSpace.Screen, Rect = new Rect(0f, 0f, 10f, 10f) },
                    Style = SelectionBoxStyle.DefaultScreen,
                    Layering = SelectionBoxLayering.Default,
                };
                Assert.IsFalse(r.IsVisible);
                r.Apply(visible);
                Assert.IsTrue(r.IsVisible);
                r.SetVisible(false);
                Assert.IsFalse(r.IsVisible);
                r.SetVisible(true);
                Assert.IsTrue(r.IsVisible);
                r.Apply(SelectionBoxSnapshot.Hidden);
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
    }
}
