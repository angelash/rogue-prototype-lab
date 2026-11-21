using System;
using System.IO;
using UnityEngine;
namespace RingToss.Presentation { public sealed partial class PrototypeRuntime {
        private void Capture()
        {
            string directory = Path.Combine(UnityEngine.Application.persistentDataPath, "Screenshots");
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-ringEvidence") directory = Path.GetFullPath(args[i + 1]);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "ring-toss-3d-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".png");
            ScreenCapture.CaptureScreenshot(path); Debug.Log("RING_SCREENSHOT " + path);
        }
        private void CaptureSceneOnly()
        {
            string directory = Path.Combine(UnityEngine.Application.persistentDataPath, "Screenshots");
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-ringEvidence") directory = Path.GetFullPath(args[i + 1]);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "ring-toss-3d-scene-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".png");
            var target = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32);
            var oldTarget = view.Camera.targetTexture; var oldActive = RenderTexture.active;
            var pixels = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                view.Camera.targetTexture = target; view.Camera.Render(); RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); pixels.Apply();
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                Debug.Log("RING_SCENE_RENDER " + path + " cameraOnly=true inputQA=false");
            }
            finally
            {
                view.Camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(target); Destroy(pixels);
            }
        }
} }