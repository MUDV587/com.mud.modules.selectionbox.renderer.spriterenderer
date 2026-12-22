using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MUD.Modules.SelectionBox.Renderer.SpriteRendererBackend.Tests.PlayMode
{
    public sealed class SpriteSelectionBoxPixelTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [UnityTest]
        public IEnumerator WorldXZ_Stroke_Renders_Pixels()
        {
            var camGo = new GameObject("cam");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.SetPositionAndRotation(new Vector3(0f, 10f, 0f), Quaternion.Euler(90f, 0f, 0f));
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var rt = new RenderTexture(128, 128, 24);
            cam.targetTexture = rt;

            var host = new GameObject("boxHost");
            var fillGo = new GameObject("fill");
            var outlineGo = new GameObject("outline");
            fillGo.transform.SetParent(host.transform, false);
            outlineGo.transform.SetParent(host.transform, false);
            var fill = fillGo.AddComponent<SpriteRenderer>();
            var outline = outlineGo.AddComponent<SpriteRenderer>();
            var r = host.AddComponent<SpriteSelectionBoxRenderer>();
            var t = typeof(SpriteSelectionBoxRenderer);
            t.GetField("targetCamera", PrivateInstance).SetValue(r, cam);
            t.GetField("fillRenderer", PrivateInstance).SetValue(r, fill);
            t.GetField("outlineRenderer", PrivateInstance).SetValue(r, outline);

            var style = SelectionBoxStyle.DefaultWorld;
            style.FillEnabled = false;
            style.StrokeColor = Color.white;
            style.StrokeWidth = 0.2f;
            style.StrokeSpace = StrokeSpace.WorldUnits;
            style.LineMode = SelectionBoxLineMode.Solid;
            r.Apply(new SelectionBoxSnapshot
            {
                Rect = new SelectionBoxRectData { State = SelectionBoxState.Confirmed, Space = SelectionBoxSpace.WorldXZ, Rect = new Rect(-2f, -2f, 4f, 4f) },
                Style = style,
                Layering = SelectionBoxLayering.Default,
            });

            yield return null;
            yield return null;

            int lit = CountLitPixels(rt);

            Object.Destroy(rt);
            Object.Destroy(camGo);
            Object.Destroy(host);

            Assert.Greater(lit, 0, "the selection box stroke should cover some pixels");
        }

        private static int CountLitPixels(RenderTexture rt)
        {
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            int lit = 0;
            for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                    if (tex.GetPixel(x, y).maxColorComponent > 0.2f) lit++;
            Object.Destroy(tex);
            return lit;
        }
    }
}
