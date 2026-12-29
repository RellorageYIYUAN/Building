using System;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Workshop.Integration.Editor.WorkshopLayout;

namespace Workshop.Integration.Editor
{
    // Temporary off-screen view of the running test. No camera or encoder survives the check.
    internal sealed class R2Recording : IDisposable
    {
        const int Width = 1280, Height = 720;
        readonly MediaEncoder encoder;
        readonly Camera camera;
        readonly RenderTexture target;
        readonly Texture2D image;
        int frames;

        internal R2Recording()
        {
            encoder = new MediaEncoder("Logs/Workshop-R2.mp4", new VideoTrackAttributes
            {
                width = Width, height = Height, frameRate = new MediaRational(24), includeAlpha = false
            });
            camera = new GameObject("R2 test capture").AddComponent<Camera>();
            camera.enabled = false;
            camera.aspect = Width / (float)Height;
            camera.nearClipPlane = .025f;
            target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        }

        // Frame the delivered lintel and post bases in both screenshots and footage.
        internal static readonly Vector3 GateCamera = new(.07f, 1.54f, 17.60f);
        internal static readonly Vector3 GateCenter = new(0, 1.50f, 21);
        internal const float GateFov = 57;
        internal void Gate(int count) => Record(GateCamera, GateCenter, GateFov, count);
        internal void Inspect(int count) => Record(new(0, 1.67f, 23.5f), new(0, 4.6f, 29), 68, count);

        internal void Record(Vector3 position, Vector3 lookAt, float fov, int count)
        {
            camera.transform.position = position;
            camera.transform.LookAt(lookAt);
            camera.fieldOfView = fov;
            var previous = RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                for (int i = 0; i < count; ++i)
                {
                    Require(encoder.AddFrame(image), "Video encoder rejected a frame.");
                    frames++;
                }
            }
            finally { RenderTexture.active = previous; }
        }

        public void Dispose()
        {
            encoder.Dispose();
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(image);
            UnityEngine.Object.Destroy(camera.gameObject);
            Debug.Log($"[R2] Recorded {frames} frames at 24 fps to Logs/Workshop-R2.mp4.");
        }
    }
}
