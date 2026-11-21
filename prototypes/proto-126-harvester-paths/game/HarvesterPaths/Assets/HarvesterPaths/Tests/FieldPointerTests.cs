using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PrototypeKit;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarvesterPaths.Tests
{
    public class FieldPointerTests
    {
        [UnitySetUp] public IEnumerator Enter() { yield return new EnterPlayMode(); }
        [UnityTearDown] public IEnumerator Leave() { yield return new ExitPlayMode(); }

        [UnityTest]
        public IEnumerator ProjectedFarmClicksCutDeliverUnloadRefuelAndDrive()
        {
            yield return null;
            var type=Type.GetType("HarvesterPaths.HarvesterRuntime, Assembly-CSharp",true);
            var runtime=UnityEngine.Object.FindObjectOfType(type);
            Assert.NotNull(runtime);
            const BindingFlags instance=BindingFlags.NonPublic|BindingFlags.Instance;
            string scratch=Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N"));
            type.GetField("saves",instance).SetValue(runtime,new CheckpointStore<RoundSnapshot>(scratch));
            var session=(Session)type.GetField("session",instance).GetValue(runtime);
            var camera=(Camera)type.GetField("camera",instance).GetValue(runtime);
            var process=(Action<Vector2,int,int,float>)Delegate.CreateDelegate(typeof(Action<Vector2,int,int,float>),
                runtime,type.GetMethod("ProcessFieldPointer"));
            void Click(Vector2 pixel,int button=0) {process(pixel,button,-1,0);process(pixel,-1,button,0);}
            Vector2 ScreenPoint(string objectName)
            {
                var obj=GameObject.Find(objectName);
                Assert.NotNull(obj,objectName);
                return camera.WorldToScreenPoint(obj.GetComponent<BoxCollider>().bounds.center);
            }
            try
            {
                Physics.SyncTransforms();
                var cell=GameObject.Find("FieldCell_3_2");
                var heads=cell.GetComponentsInChildren<BoxCollider>().Single(x=>x.name=="PickWheatHeads");
                Click(camera.WorldToScreenPoint(heads.bounds.center));Assert.AreEqual(1,session.State.Vehicle.Grain);yield return null;
                Click(ScreenPoint("DepotBarnOutsideGrid"));Assert.AreEqual(1,session.State.DeliveredTotal);yield return null;
                Click(ScreenPoint("StrawReceivingRack"));Assert.AreEqual(1,session.State.StoredStraw);yield return null;
                Click(ScreenPoint("FuelPump"));Assert.AreEqual(Rules.MaxFuel,session.State.Vehicle.Fuel);yield return null;
                Click(ScreenPoint("PickFieldCell_12"));Assert.AreEqual(2,session.State.Vehicle.X);yield return null;
                Click(ScreenPoint("PickFieldCell_22"));Assert.AreEqual(Direction.Up,session.State.Vehicle.Facing);yield return null;
                Debug.Log("SCENE_INPUT_QA 126 cut, deliver, unload, refuel, drive, turn; actionsLeft="+session.State.ActionsRemaining);
            }
            finally {if(Directory.Exists(scratch))Directory.Delete(scratch,true);}
        }
    }
}
