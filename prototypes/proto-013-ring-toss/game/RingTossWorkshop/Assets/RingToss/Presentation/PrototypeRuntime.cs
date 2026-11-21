using System;
using System.Collections.Generic;
using RingToss.Application;
using RingToss.Core;
using UnityEngine;

namespace RingToss.Presentation
{
    public sealed partial class PrototypeRuntime : MonoBehaviour
    {
        enum Grip { None, Throw, Prize, Mechanism, Basket, Keys }
        StageSession session;
        StallSceneView view;
        Flight3D replay;
        readonly List<Vector3> trail = new List<Vector3>();
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource sound;
        Font font;
        Grip grip;
        int held = -1, hover = -1, keySlot, finger = -1, transaction, observedEvents, captureFrames;
        bool paused, help, slow, muted, confirmEnd, confirmRestart, captureOnce, moved, keyboardAim, touchBlocked;
        Vector2 pointer, press, lastMouse;
        Vector3 aim;
        float pull, keyStarted, fingerStarted;
        double touchArc;
        static bool TouchDevice => UnityEngine.Application.isMobilePlatform;
        double elevation, accumulated;
        string notice;
        float noticeUntil;
        const float Width = 1280, Height = 720;
        static readonly double[] FanAngles = { -30, 0, 30, 150, 180, 210 };
        bool Busy => session.Phase == StagePhase.Flying || replay != null;
        bool Modal => paused || help || confirmEnd || confirmRestart || session.Phase == StagePhase.Ended;
        int Pending => session.Phase == StagePhase.AwaitingDisposition ? session.LastFlight3D.HitSlotIndex : -1;
        int Selected => Pending >= 0 ? Pending : held >= 0 ? held : keyboardAim ? keySlot : hover;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindObjectOfType<PrototypeRuntime>() == null) new GameObject("Riverside ring stall").AddComponent<PrototypeRuntime>();
        }
        void Awake()
        {
            captureOnce = Array.IndexOf(Environment.GetCommandLineArgs(), "-ringCaptureOnce") >= 0;
            if (captureOnce) UnityEngine.Application.runInBackground = true;
            UnityEngine.Application.targetFrameRate = 60;
            font=Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");
            view=new StallSceneView(font);
            sound=gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false;
            foreach(var id in new[]{"launch","hit","bounce","cash","retain","miss","ui_confirm"})
            {
                var clip=Resources.Load<AudioClip>("Audio/"+id);
                if(clip!=null) clips[id]=clip;
            }
            NewStall();
            Debug.Log("RING_PLAYER_READY mode=Riverside-0.7 font="+(font!=null)+" audio="+clips.Count);
        }
        void NewStall()
        {
            session=StageSession.CreatePrototype3D(Guid.NewGuid().ToString("N"));
            session.OpenStage(session.StageId+"/open");
            CancelGrip();
            replay=null; paused=help=confirmEnd=confirmRestart=false; trail.Clear();
            transaction=observedEvents=0; accumulated=0;
            keySlot=1; aim=AtSlot(keySlot); elevation=ThrowGesture.DefaultElevation; notice=null;
        }
        void CancelGrip() { grip=Grip.None; held=-1; pull=0; moved=false; }
        void OnApplicationFocus(bool focus) { if (!focus) { CancelGrip(); finger=-1; touchBlocked=true; } }
        static Vector3 World(Double3 p) => new Vector3((float)p.X,(float)p.Y,(float)p.Z);
        static Vector3 AtSlot(int slot) => World(Rules3D.SlotPosition(slot));
        void Say(string message) { notice=message; noticeUntil=Time.unscaledTime+3.5f; }
        void Play(string id) { if(!muted && clips.TryGetValue(id,out var clip)) sound.PlayOneShot(clip,.55f); }
        bool Command(Func<string,CommandResult> callback, string feedback, string cue)
        {
            var result=callback(session.StageId+"/action/"+(++transaction));
            if(!result.Success) { Say(result.Message); return false; }
            if(result.AlreadyApplied) return false;
            Say(feedback); Play(cue);
            Debug.Log("RING_ACTION "+result.Event.Kind+" phase="+session.Phase+" rings="+session.RingsRemaining+
                " receipts="+session.StageReceipts+" wallet="+session.Wallet+" tricks="+session.AssistedHits);
            return true;
        }
        ThrowInput3D InputForGrip() => ThrowGesture.Read(aim.x,aim.z,pull,elevation);
        void Throw()
        {
            if(pull<ThrowGesture.MinimumPull) { Say("按住向下拉，影圈对准奖品的圈口时松手。"); return; }
            var input=InputForGrip();
            if(!Command(tx=>session.Launch3D(input,tx),"圈出手了。","launch")) return;
            trail.Clear(); observedEvents=0; accumulated=0;
            Debug.Log("RING_THROW az="+input.AzimuthDegrees+" el="+input.ElevationDegrees+" speed="+input.Speed);
        }
        void Cash(bool keep)
        {
            if(Pending<0) return;
            var item=session.Slots[Pending];
            string msg=keep ? StallSceneView.PrizeName(item)+"留下，改成了"+Kind(item)+"。" :
                StallSceneView.PrizeName(item)+"已进篮，回款 +"+item.PrizeValue+"。";
            if(keep) Command(session.Retain,msg,"retain"); else Command(session.Cash,msg,"cash");
        }
        static string Kind(SlotObject item) => item.Kind==ObjectKind.Fan ? "风扇" : "反弹板";
        void EndStall() { confirmEnd=false; paused=false; Command(session.EndStage,"收摊结账。","cash"); }
        void Replay()
        {
            if(Busy || Pending>=0 || session.LastFlight3D==null) { Say("投完并处理奖品后可回看。"); return; }
            paused=false; replay=session.CreateReplayLastThrow3D(); trail.Clear(); accumulated=0;
            Say("重看上一圈"); CancelGrip();
        }
        void Rotate(int index, int step)
        {
            var item=session.Slots[index];
            double angle=item.AngleDegrees;
            if(item.Kind==ObjectKind.Fan)
            {
                int i=Array.FindIndex(FanAngles,a=>Math.Abs((a-angle+360)%360)<.01);
                angle=FanAngles[(i+step+FanAngles.Length)%FanAngles.Length];
            }
            else angle=Math.Max(15,Math.Min(165,angle+step*5));
            if(angle!=item.AngleDegrees) Command(tx=>session.Rotate(index,angle,tx),Kind(item)+"转到 "+angle+"°。","ui_confirm");
        }
        bool IsMechanism(int slot) => slot>=0 && session.Slots[slot]?.Occupancy==Occupancy.Mechanism;
        static bool InWindow(Vector2 p) => p.x>=0 && p.y>=0 && p.x<Screen.width && p.y<Screen.height;
        bool ProjectAim(Vector2 p)
        {
            Ray ray=view.Camera.ScreenPointToRay(p);
            var plane=new Plane(Vector3.up, Vector3.up*(float)Rules3D.AcceptHeight);
            if(!plane.Raycast(ray,out float t)) return false;
            var point=ray.GetPoint(t);
            if(point.z<1 || point.z>10 || Mathf.Abs(point.x)>5) return false;
            aim=point; return true;
        }
        void BeginPointer(Vector2 p)
        {
            CancelGrip(); keyboardAim=false; pointer=press=p;
            if(!InWindow(p) || HudTop(p)) return;
            int slot=view.Pick(p);
            if(Pending>=0)
            {
                if(view.PointsAtSlot(Pending,p)) { held=Pending; grip=Grip.Prize; }
                else Say("拿住刚刚套中的奖品，再放到收购篮或原来的摊位。");
            }
            else if(view.IsBasket(p)) grip=Grip.Basket;
            else if(IsMechanism(slot) && !Input.GetKey(KeyCode.LeftShift))
            { held=slot; grip=Grip.Mechanism; }
            else if(session.RingsRemaining>0 && ProjectAim(p)) grip=Grip.Throw;
            else if(session.RingsRemaining==0) Say("圈用完了，到收购篮结账。");
        }
        void Track(Vector2 p)
        {
            pointer=p;
            if(grip==Grip.Throw)
                pull=Mathf.Clamp((press.y-p.y)/Screen.height,0,(float)ThrowGesture.FullPull);
            if((p-press).sqrMagnitude>Mathf.Pow(Screen.height*.014f,2)) moved=true;
        }
        void Release(Vector2 p)
        {
            Track(p);
            if(!InWindow(p)) { CancelGrip(); return; }
            int dest=view.Pick(p);
            bool basket=view.IsBasket(p);
            switch(grip)
            {
                case Grip.Throw: Throw(); break;
                case Grip.Prize:
                    if(moved && basket) Cash(false);
                    else if(view.PointsAtSlot(held,p)) Cash(true);
                    else Say("放进收购篮兑现，或放回原位改造。这件奖品仍在摊上。");
                    break;
                case Grip.Mechanism:
                    if(!moved)
                    {
                        keySlot=held;
                        if(!TouchDevice) Say("滚轮转向，右键开关，拖动可换位或回收。");
                        else if(Time.unscaledTime-fingerStarted>=.55f) Toggle(held);
                        else if(session.Slots[held].Kind==ObjectKind.Board && session.Slots[held].AngleDegrees>=165)
                            Command(tx=>session.Rotate(held,15,tx),"反弹板转到 15°。","ui_confirm");
                        else Rotate(held,1);
                        break;
                    }
                    int source=held;
                    if(basket) Command(tx=>session.Salvage(source,tx),"机关已按半价回收。","cash");
                    else if(dest>=0 && dest!=source)
                    {
                        if(session.Slots[dest]==null) Command(tx=>session.Move(source,dest,tx),"机关已移到空位。","retain");
                        else if(IsMechanism(dest)) Command(tx=>session.Swap(source,dest,tx),"两件机关已交换位置。","retain");
                        else Say("这件奖品还没人套中，不能占它的位置。");
                    }
                    else if(dest!=source) Say("放在空位、另一件机关或收购篮上。");
                    break;
                case Grip.Basket:
                    if(basket && !moved) { CancelGrip(); paused=true; }
                    break;
            }
            CancelGrip();
        }
        void Mouse()
        {
            Vector2 p=Input.mousePosition;
            if((p-lastMouse).sqrMagnitude>.1f || Input.GetMouseButtonDown(0)) keyboardAim=false;
            lastMouse=p; pointer=p;
            hover=InWindow(p) && !HudTop(p) ? view.Pick(p) : -1;
            if(grip==Grip.None && !keyboardAim && Pending<0) ProjectAim(p);
            if(Input.GetMouseButtonDown(1))
            {
                if(grip!=Grip.None) CancelGrip();
                else if(Pending<0 && IsMechanism(hover)) Toggle(hover);
                return;
            }
            int wheel=Math.Sign(Input.mouseScrollDelta.y);
            if(wheel!=0 && Pending<0)
            {
                if(grip==Grip.None && IsMechanism(hover)) Rotate(hover,wheel);
                else elevation=Math.Max(20,Math.Min(75,elevation+wheel*5));
            }
            if(Input.GetMouseButton(0)) Track(p);
            if(Input.GetMouseButtonUp(0) && !InWindow(p)) CancelGrip();
        }
        // A fast drag can cross an entire prize between two Update samples.
        // Use each native event's original position for picking and releasing.
        void MouseEdge(Event ev)
        {
            if(TouchDevice || Modal || Busy || ev.button!=0) return;
            bool down=ev.type==EventType.MouseDown, up=ev.type==EventType.MouseUp;
            if(!down && !up) return;
            var pos=new Vector2(ev.mousePosition.x,Screen.height-ev.mousePosition.y);
            if(down)
            {
                if(HudTop(pos)) return;
                BeginPointer(pos);
                if(Pending>=0) Debug.Log("RING_PICK slot="+Pending+" grabbed="+(grip==Grip.Prize)+" at="+pos);
            }
            else
            {
                if(grip==Grip.None || grip==Grip.Keys) return;
                Release(pos);
            }
            ev.Use();
        }
        void TouchInput()
        {
            if(Input.touchCount==0) { finger=-1; touchBlocked=false; return; }
            if(Input.touchCount>1) { CancelGrip(); touchBlocked=true; }
            if(touchBlocked) return;
            Touch t=Input.GetTouch(0);
            if(t.phase==TouchPhase.Began)
            {
                finger=t.fingerId; fingerStarted=Time.unscaledTime; touchArc=elevation; BeginPointer(t.position);
            }
            if(t.fingerId!=finger) return;
            hover=view.Pick(t.position);
            if(grip==Grip.Throw)
            {
                double sideways=(t.position.x-press.x)/Screen.width;
                elevation=Math.Max(20,Math.Min(75,touchArc+5*Math.Truncate(sideways/.06)));
            }
            if(t.phase==TouchPhase.Ended) { Release(t.position); finger=-1; }
            else if(t.phase==TouchPhase.Canceled) { CancelGrip(); finger=-1; }
            else Track(t.position);
        }
        void Toggle(int slot) => Command(tx=>session.Toggle(slot,tx),session.Slots[slot].Enabled?"机关已关闭。":"机关已开启。","ui_confirm");

        void Keys()
        {
            if(Pending>=0)
            {
                if(Input.GetKeyDown(KeyCode.C)) Cash(false);
                else if(Input.GetKeyDown(KeyCode.R)) Cash(true);
                return;
            }
            if(grip!=Grip.None && grip!=Grip.Keys) return;
            for(int i=0;i<6;i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))
                {
                    if(Input.GetKey(KeyCode.LeftShift) && IsMechanism(keySlot) && keySlot!=i)
                    {
                        int dest=i;
                        if(session.Slots[i]==null) Command(tx=>session.Move(keySlot,dest,tx),"机关已移位。","retain");
                        else Command(tx=>session.Swap(keySlot,dest,tx),"机关已换位。","retain");
                    }
                    keyboardAim=true; keySlot=i; aim=AtSlot(i);
                }
            float dx=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);
            float dz=(Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0);
            if(dx!=0 || dz!=0)
            {
                keyboardAim=true; aim.x=Mathf.Clamp(aim.x+dx*Time.unscaledDeltaTime*2.5f,-3,3);
                aim.z=Mathf.Clamp(aim.z+dz*Time.unscaledDeltaTime*2.5f,1.4f,8);
            }
            if(Input.GetKeyDown(KeyCode.Space) && session.RingsRemaining>0)
            { keyboardAim=true; grip=Grip.Keys; keyStarted=Time.unscaledTime; }
            if(grip==Grip.Keys)
            {
                pull=Mathf.Min((float)ThrowGesture.FullPull,(Time.unscaledTime-keyStarted)*.19f);
                if(Input.GetKeyUp(KeyCode.Space)) { Throw(); CancelGrip(); }
                return;
            }
            int slot=keyboardAim ? keySlot : hover;
            if(IsMechanism(slot))
            {
                if(Input.GetKeyDown(KeyCode.T)) Rotate(slot,Input.GetKey(KeyCode.LeftShift)?-1:1);
                else if(Input.GetKeyDown(KeyCode.G)) Toggle(slot);
                else if(Input.GetKeyDown(KeyCode.X)) Command(tx=>session.Salvage(slot,tx),"机关已按半价回收。","cash");
            }
            if(Input.GetKeyDown(KeyCode.B)) Buy();
            else if(Input.GetKeyDown(KeyCode.Return)) confirmEnd=true;
            else if(Input.GetKeyDown(KeyCode.V)) Replay();
        }
        void Buy() => Command(session.BuyRescue,"补了两只圈，花去 "+Rules.RescuePrice+" 元。","cash");
        void Update()
        {
            if(Input.GetKeyDown(KeyCode.F5)) Capture();
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if(grip!=Grip.None) CancelGrip();
                else if(confirmEnd || confirmRestart) confirmEnd=confirmRestart=false;
                else if(help) help=false;
                else if(session.Phase!=StagePhase.Ended) paused=!paused;
            }
            else if(Input.GetKeyDown(KeyCode.F1)) { CancelGrip(); help=!help; }
            else if(Modal)
            {
                if(Input.GetKeyDown(KeyCode.Return))
                {
                    if(confirmEnd) EndStall();
                    else if(confirmRestart || session.Phase==StagePhase.Ended) NewStall();
                    else { help=false; paused=false; }
                }
            }
            else if(!Busy)
            {
                if(UnityEngine.Application.isMobilePlatform) TouchInput(); else Mouse();
                if(!Modal && !Busy && !UnityEngine.Application.isMobilePlatform) Keys();
            }
            if(!Modal) AdvanceFlight();
            var flight=replay ?? session.ActiveFlight3D ?? session.LastFlight3D;
            var shot=InputForGrip();
            view.Render(replay!=null ? replay.Slots : session.Slots,flight==null?World(Rules3D.LaunchPoint):World(flight.Position),
                trail,Selected,Busy,shot.AzimuthDegrees,shot.ElevationDegrees,shot.Speed);
            view.SetInteraction(held,pointer,moved && (grip==Grip.Prize || grip==Grip.Mechanism),Pending>=0,(float)(pull/ThrowGesture.FullPull));
            view.SetAimGuide(World(ThrowGesture.FreeLanding(shot)),!Modal && (grip==Grip.Keys || grip==Grip.Throw) && pull>=ThrowGesture.MinimumPull);
            if(captureOnce && ++captureFrames==30) CaptureSceneOnly();
            if(captureOnce && captureFrames==90) UnityEngine.Application.Quit();
        }
        void AdvanceFlight()
        {
            var f=replay ?? session.ActiveFlight3D;
            if(f==null) return;
            accumulated+=Time.unscaledDeltaTime*(slow ? .5 : 1);
            while(accumulated>=Rules.Dt && f.State==FlightState.Flying)
            {
                if(replay!=null) f.Step(); else session.Step();
                accumulated-=Rules.Dt; trail.Add(World(f.Position));
                if(replay!=null) continue;
                while(observedEvents<f.Events.Count)
                {
                    var ev=f.Events[observedEvents++];
                    Debug.Log("RING_CONTACT "+ev.Kind+" slot="+f.HitSlotIndex+" at="+World(ev.Position));
                    switch(ev.Kind)
                    {
                        case PhysicsEventKind.PrizeHit: Play("hit"); Say("套中了"+StallSceneView.PrizeName(session.Slots[f.HitSlotIndex])+"。"); break;
                        case PhysicsEventKind.Miss: Play("miss"); Say(f.MissReason==MissReason.PrizeSide ? "碰到了奖品侧面。试着抛高一点。" : "圈落空了。照着上一投的轨迹调一调。"); break;
                        case PhysicsEventKind.BoardBounce: Play("bounce"); Say("反弹板把圈弹了出去。"); break;
                        default: Play("bounce"); Say("圈借到了风。"); break;
                    }
                }
            }
            if(replay!=null && f.State!=FlightState.Flying) { replay=null; Say("回放结束。"); }
        }
    }
}
