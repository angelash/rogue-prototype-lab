using System;
using System.Collections;
using System.IO;
using System.Reflection;
using MagnetShift;
using NUnit.Framework;
using PrototypeKit;
using UnityEngine;
using UnityEngine.TestTools;

namespace MagnetScavenger.Tests
{
    public class RigPointerTests
    {
        [UnitySetUp] public IEnumerator Enter() { yield return new EnterPlayMode(); }
        [UnityTearDown] public IEnumerator Leave() { yield return new ExitPlayMode(); }

        [UnityTest]
        public IEnumerator WinFirstTicketWithProjectedPointerAndRemovableGrip()
        {
            yield return null;
            // Presentation lives in the normal player assembly. Keep the test assembly editor-only.
            var type=Type.GetType("MagnetScavenger.MagnetRuntime, Assembly-CSharp",true);
            var runtime=UnityEngine.Object.FindObjectOfType(type);
            Assert.NotNull(runtime);
            const BindingFlags instance=BindingFlags.NonPublic|BindingFlags.Instance;
            string scratch=Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N"));
            type.GetField("store",instance).SetValue(runtime,new CheckpointStore<ShiftProgress>(scratch));
            type.GetField("progress",instance).SetValue(runtime,ShiftProgress.Fresh());
            type.GetMethod("OpenJob",instance).Invoke(runtime,new object[]{0});
            var game=(ShiftGame)type.GetField("game",instance).GetValue(runtime);
            var process=(Action<Vector2,bool,bool,bool>)Delegate.CreateDelegate(typeof(Action<Vector2,bool,bool,bool>),
                runtime,type.GetMethod("ProcessRigPointer"));
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            Vector2 Pixel(int x,int y) => new Vector2((Screen.width-1280*scale)/2+x*scale,(Screen.height+720*scale)/2-y*scale);
            void Drag(Vector2 start,Vector2 end) {process(start,true,false,false);process(end,false,false,false);process(end,false,true,false);}
            var car=Pixel(422,171);var neighbor=Pixel(503,171);var rod=Pixel(422,311);
            var core=Pixel(422,441);var tail=Pixel(422,375);var hopper=Pixel(483,171);
            try
            {
                Drag(car,neighbor);Assert.AreEqual(4,game.CarX);yield return null;
                Drag(neighbor,car);Assert.AreEqual(3,game.CarX);yield return null;
                Drag(rod,rod);Assert.AreEqual(1,game.Chain.Count);yield return null;
                Drag(core,core);Assert.AreEqual(2,game.Chain.Count);yield return null;
                Drag(tail,Pixel(700,460));Assert.AreEqual(2,game.Chain.Count);yield return null;
                Drag(tail,hopper);Assert.That(game.Won,Is.True);
                Assert.AreEqual(1,game.Delivered);
                Debug.Log("SCENE_INPUT_QA 121 drag-out, drag-back, rod, core, cancel, unload; moves="+game.History);
            }
            finally {if(Directory.Exists(scratch))Directory.Delete(scratch,true);}
        }
    }
}
