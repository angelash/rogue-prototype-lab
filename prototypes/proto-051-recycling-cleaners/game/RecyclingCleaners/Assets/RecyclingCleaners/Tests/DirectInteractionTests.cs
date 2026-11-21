using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PrototypeKit;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.TestTools;

namespace RecyclingCleaners.Tests
{
    public sealed class DirectInteractionTests
    {
        const BindingFlags InstanceMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        Component runtime, view;
        Session session;
        Camera camera;
        string saveDirectory;

        [UnitySetUp]
        public IEnumerator StartGame()
        {
            yield return new EnterPlayMode();
            yield return null;
            var type = Type.GetType("RecyclingCleaners.CleanerRuntime, RecyclingCleaners.Presentation", true);
            runtime = (Component)UnityEngine.Object.FindObjectOfType(type);
            Assert.IsNotNull(runtime);
            view = (Component)Field(runtime, "scene");
            camera = (Camera)Field(view, "camera");
            session = (Session)Field(runtime, "session");
            saveDirectory = System.IO.Path.Combine(Application.temporaryCachePath, "direct-input-" + Guid.NewGuid().ToString("N"));
            type.GetField("saves", InstanceMembers).SetValue(runtime, new CheckpointStore<RoundSnapshot>(saveDirectory));
            Physics.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator LeaveGame()
        {
            if (saveDirectory != null && System.IO.Directory.Exists(saveDirectory))
                System.IO.Directory.Delete(saveDirectory, true);
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        static object Field(object target, string name)
        {
            return target.GetType().GetField(name, InstanceMembers).GetValue(target);
        }

        static object Call(object target, string name, params object[] args)
        {
            return target.GetType().GetMethod(name, InstanceMembers).Invoke(target, args);
        }

        [Test]
        public void ScreenStrokeOnStartingDebrisCleansAndStoresItsMaterial()
        {
            Vector3 position = (Vector3)Call(view, "CellPosition", 1, 0);
            Vector2 screen = camera.WorldToScreenPoint(position + Vector3.up * .12f);
            var before = session.State;
            Call(runtime, "ReadFloor", screen, true, true, false, false, false);
            Assert.AreEqual(before.RemainingDirt, session.State.RemainingDirt);
            Call(runtime, "ReadFloor", screen, true, true, false, false, true);
            var after = session.State;
            Assert.Less(after.RemainingDirt, before.RemainingDirt);
            Assert.Greater(after.Ordinary, before.Ordinary);
            Assert.Less(after.ActionsRemaining, before.ActionsRemaining);
            Assert.AreEqual(true, Field(runtime, "sweeping"));
            Call(runtime, "ReadFloor", screen, false, false, false, false, true);
            Assert.AreEqual(false, Field(runtime, "sweeping"));
            Assert.AreEqual(after.ActionsRemaining, session.State.ActionsRemaining);
        }
    }
}
