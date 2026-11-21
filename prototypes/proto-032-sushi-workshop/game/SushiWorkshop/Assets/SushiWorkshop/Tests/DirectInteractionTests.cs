using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PrototypeKit;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.TestTools;

namespace SushiWorkshop.Tests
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
            var type = Type.GetType("SushiWorkshop.SushiRuntime, Assembly-CSharp", true);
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
        public void ScreenDragReturnsToolOffTableAndInstallsItInAnEmptyStation()
        {
            var tools = (Transform[])Field(view, "stationRoots");
            Vector3 oldPosition = tools[4].position;
            Vector2 source = camera.WorldToScreenPoint(oldPosition + Vector3.up * .21f);
            Vector2 target = camera.WorldToScreenPoint(tools[0].position + Vector3.up * .21f);
            var before = session.State;
            Assert.AreNotEqual(StationKind.None, before.Stations[4]);
            Assert.AreEqual(StationKind.None, before.Stations[0]);

            Call(runtime, "ReadPointer", source, true, true, false, false, true);
            Call(runtime, "ReadPointer", target, false, true, false, false, true);
            Assert.Greater(Vector3.Distance(tools[4].position, oldPosition), .1f);
            Call(runtime, "ReadPointer", new Vector2(-20, -20), false, false, true, false, true);
            Assert.AreEqual(oldPosition, tools[4].position);
            CollectionAssert.AreEqual(before.Stations, session.State.Stations);
            Assert.AreEqual(before.Wallet, session.State.Wallet);

            Call(runtime, "ReadPointer", source, true, true, false, false, true);
            Call(runtime, "ReadPointer", target, false, true, false, false, true);
            Call(runtime, "ReadPointer", target, false, false, true, false, true);
            Assert.AreEqual(StationKind.None, session.State.Stations[4]);
            Assert.AreEqual(before.Stations[4], session.State.Stations[0]);
            Assert.Less(session.State.Wallet, before.Wallet);
        }
    }
}
