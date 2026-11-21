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

        void MouseEdge(Vector2 screen, EventType type)
        {
            var e = new Event { type=type, button=0, mousePosition=new Vector2(screen.x,Screen.height-screen.y) };
            Assert.IsTrue((bool)Call(runtime, "HandlePointerEvent", e, true),
                "event="+e.type+" raw="+e.rawType+" button="+e.button+" target="+screen+" GUI="+e.mousePosition+
                " size="+Screen.width+"x"+Screen.height+" view="+((Camera)Field(view,"camera")).pixelRect+
                " flags="+Field(runtime,"help")+"/"+Field(runtime,"history")+"/"+Field(runtime,"quit"));
        }

        [Test]
        public void BothRowsPickTheVisibleToolWhereTheirBoxesOverlap()
        {
            var tools=(Transform[])Field(view,"stationRoots");
            // Pair 5/6 includes the lower edge of the visible knife (854,340 at 1280x720).
            // Pair 3/2 checks the same overlap on the other side of the counter.
            foreach (var pair in new[] { new[] {4,5}, new[] {2,1} })
            {
                Vector2 back=camera.WorldToScreenPoint(tools[pair[0]].position+Vector3.up*.21f);
                Vector2 front=camera.WorldToScreenPoint(tools[pair[1]].position+Vector3.up*.21f);
                foreach (float fraction in new[] {.18f,.72f})
                {
                    Vector2 point=Vector2.Lerp(back,front,fraction);
                    object[] args={point,false};
                    Assert.AreEqual(fraction<.5f ? pair[0] : pair[1],Call(view,"Pick",args));
                    Assert.AreEqual(true,args[1]);
                }
            }
            // Where an outer conveyor collider covers station 1 it keeps receiving plate input.
            Vector2 center=camera.WorldToScreenPoint(tools[0].position+Vector3.up*.21f);
            Vector2 outer=(Vector3)Call(view,"SlotScreenPoint",0);
            object[] slotArgs={Vector2.Lerp(center,outer,.80f),false};
            Assert.AreEqual(0,Call(view,"Pick",slotArgs));
            Assert.AreEqual(false,slotArgs[1]);
        }

        [Test]
        public void RapidDropUsesBothEventPositionsWithoutANewFrameOrDragSample()
        {
            var tools=(Transform[])Field(view,"stationRoots");
            Vector2 source=camera.WorldToScreenPoint(tools[4].position+Vector3.up*.21f);
            Vector2 target=camera.WorldToScreenPoint(tools[0].position+Vector3.up*.21f);
            var before=session.State;
            MouseEdge(source,EventType.MouseDown);
            MouseEdge(target,EventType.MouseUp);
            Assert.AreEqual(before.Stations[4],session.State.Stations[0]);
            Assert.AreEqual(StationKind.None,session.State.Stations[4]);
            Assert.AreEqual(before.Wallet-Rules.MoveStationCost,session.State.Wallet);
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
