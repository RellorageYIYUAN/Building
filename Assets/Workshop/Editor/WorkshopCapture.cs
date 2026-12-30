using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Workshop.Integration.Editor
{
    // Temporary camera, never serialized into Workshop. Only batch checks write images.
    internal static class WorkshopCapture
    {
        internal static void Opening()
        {
            Shot("Opening", new(0, 1.82f, -2.79f), new(0, 1.04f, .12f), 58f);
            Shot("Sign", new(-.38f, 1.5f, -.52f), new(-.91f, 1.46f, 1.14f), 39f);
            var player = Camera.main;
            Shot("FirstLook", player.transform.position, player.transform.position + player.transform.forward, player.fieldOfView);
            var boards = GameObject.Find("WorkshopUI/OpeningCredits");
            if (boards)
                Shot("Team", boards.transform.position - boards.transform.forward * 1.86f, boards.transform.position, 39f);
        }

        internal static void Finished()
        {
            Shot("Finished", new(-.27f, 1.49f, -.88f), new(0, .995f, 0), 34f);
            Shot("Result", new(0, 1.43f, -1.86f), new(-.16f, 1.15f, 0), 39f);
        }

        internal static void Shot(string name, Vector3 position, Vector3 target, float fov)
        {
            const int w = 1600, h = 900;
            var camera = new GameObject("Workshop check camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.position = position;
            camera.transform.LookAt(target);
            camera.nearClipPlane = .025f;
            camera.fieldOfView = fov;
            camera.aspect = (float)w/h;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            bool async = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                Canvas.ForceUpdateCanvases();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                image.Apply();
                File.WriteAllBytes("Logs/Workshop-" + name + ".png", image.EncodeToPNG());
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(image);
                Object.Destroy(camera.gameObject);
            }
        }
    }
}
