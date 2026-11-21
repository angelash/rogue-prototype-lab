using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PrototypeKit;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.TestTools;

namespace SnakeHatchery.Tests
{
    public sealed class DirectInteractionTests
    {
        const BindingFlags InstanceMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        Component runtime, view;
        Session session;
        string saveDirectory;

        [UnitySetUp]
        public IEnumerator StartGame()
        {
            yield return new EnterPlayMode();
            yield return null;
            var type = Type.GetType("SnakeHatchery.SnakeRuntime, Assembly-CSharp", true);
            runtime = (Component)UnityEngine.Object.FindObjectOfType(type);
            Assert.IsNotNull(runtime);
            view = (Component)Field(runtime, "scene");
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

        void MouseEdge(Vector2 screen, EventType type)
        {
            var e = new Event { type=type, button=0, mousePosition=new Vector2(screen.x,Screen.height-screen.y) };
            Assert.IsTrue((bool)Call(runtime, "HandlePointerEvent", e, true),
                "event="+e.type+" raw="+e.rawType+" button="+e.button+" target="+screen+" GUI="+e.mousePosition+
                " size="+Screen.width+"x"+Screen.height+" view="+((Camera)Field(view,"camera")).pixelRect+
                " flags="+Field(runtime,"help")+"/"+Field(runtime,"history")+"/"+Field(runtime,"quit"));
        }

        [Test]
        public void RapidStrokeKeepsTailOriginWhenBothEdgesArriveInOneFrame()
        {
            var initial=session.State;
            var tail=initial.Main.Segments[Rules.MinMainSegments];
            Vector2 origin=(Vector3)Call(view,"CellScreenPoint",tail.X,tail.Y);
            Vector2 neighbor=(Vector3)Call(view,"CellScreenPoint",tail.X,tail.Y+1);
            MouseEdge(origin,EventType.MouseDown);
            MouseEdge(neighbor,EventType.MouseUp);
            Assert.AreEqual(true,Field(runtime,"splitPrompt"));
            Assert.AreEqual(initial.Main.HeadX,session.State.Main.HeadX);
            Assert.AreEqual(initial.Main.HeadY,session.State.Main.HeadY);
            Assert.AreEqual(initial.ActionsRemaining,session.State.ActionsRemaining);
            MouseEdge(origin,EventType.MouseDown);
            Assert.AreEqual(1,session.State.Clones.Length);
            Assert.AreEqual(initial.ActionsRemaining-1,session.State.ActionsRemaining);
        }

        [Test]
        public void ScreenStrokeFromTailCanBeCancelledThenConfirmedAtItsOrigin()
        {
            var before = session.State;
            var tail = before.Main.Segments[Rules.MinMainSegments];
            Vector2 origin = (Vector3)Call(view, "CellScreenPoint", tail.X, tail.Y);
            Vector2 next = (Vector3)Call(view, "CellScreenPoint", tail.X, tail.Y + 1);
            Call(runtime, "ReadTray", origin, true, false, false, false, false);
            Assert.AreEqual(false, Field(runtime, "drawing"));
            Call(runtime, "ReadTray", origin, true, false, false, false, true);
            Call(runtime, "ReadTray", next, false, false, false, false, true);
            Call(runtime, "OnApplicationFocus", false);
            Assert.AreEqual(false, Field(runtime, "drawing"));
            Assert.AreEqual(before.ActionsRemaining, session.State.ActionsRemaining);

            Call(runtime, "ReadTray", origin, true, false, false, false, true);
            Call(runtime, "ReadTray", next, false, true, false, false, true);
            Assert.AreEqual(true, Field(runtime, "splitPrompt"));
            Assert.AreEqual(0, session.State.Clones.Length);
            Call(runtime, "ConfirmAt", next);
            Assert.AreEqual(0, session.State.Clones.Length);
            Call(runtime, "ConfirmAt", origin);
            var after = session.State;
            Assert.AreEqual(1, after.Clones.Length);
            Assert.AreEqual(2, after.Clones[0].Route.Length);
            Assert.Less(after.Main.Length, before.Main.Length);
            Assert.Less(after.ActionsRemaining, before.ActionsRemaining);
        }
    }
}
