using System;
using System.IO;
using System.Linq;
using UnityEngine;
using PrototypeKit;
namespace SushiWorkshop {
public sealed class SushiRuntime:MonoBehaviour {
    Session session;SushiSceneView scene;SoundBank sounds;CheckpointStore<RoundSnapshot> saves;
    int selected, pressed=-1, carried=-1, lastCommandFrame=-1;
    bool pressedStation;
    int keyboardSource=-1;
    Vector2 down;
    int hover=-1;
    bool hoverStation;
    bool continuous,help,quit;float clock;string notice="先读订单，选择工位。整份：把5号切分搬到1号；小份：把4号加热搬到1号。";
    OrderKind order=OrderKind.WholeHeated;bool history;
    static string OrderStatusName(OrderStatus status){switch(status){case OrderStatus.Waiting:return "等待中";case OrderStatus.Fulfilled:return "已完成";case OrderStatus.Expired:return "已离席";default:return "已弃单";}}
    static string OutcomeName(RoundOutcome value){switch(value){case RoundOutcome.OrderCompleted:return "订单完成";case RoundOutcome.BaseTradeCompleted:return "基础营业达标";default:return "未达成目标";}}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Bootstrap(){if(FindObjectOfType<SushiRuntime>()==null)new GameObject("Sushi Workshop Runtime").AddComponent<SushiRuntime>();}
    void Start(){session=Session.CreatePrototype(order);saves=new CheckpointStore<RoundSnapshot>(Path.Combine(Application.persistentDataPath, Array.IndexOf(Environment.GetCommandLineArgs(),"-directPractice") >= 0 ? "direct-practice" : "checkpoints"));
        var camera=new GameObject("Workshop Camera").AddComponent<Camera>();camera.rect=new Rect(.21f,.14f,.79f,.72f);camera.gameObject.AddComponent<AudioListener>();
        scene=gameObject.AddComponent<SushiSceneView>();scene.Build(camera);sounds=gameObject.AddComponent<SoundBank>();sounds.Initialize();
        var diagnostic=gameObject.AddComponent<DiagnosticCapture>();diagnostic.Initialize(camera,"SushiWorkshop");Debug.Log("PLAYER_READY project=032 rules="+Rules.Version+" font="+(Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular")!=null));}
    void CancelGesture()
    {
        if(scene != null) scene.ReturnTool(carried);
        carried = -1; pressed = -1; keyboardSource=-1;
    }
    void OnApplicationFocus(bool focused)
    {
        if(!focused) { CancelGesture(); continuous=false; }
    }
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.F5)) ScreenCapture.CaptureScreenshot(Path.Combine(Application.persistentDataPath,"player-window.png"));
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            bool holding = pressed != -1 || keyboardSource>=0;
            CancelGesture(); continuous=false;
            if(holding) return;
            if(help) help=false; else if(history) history=false; else quit=!quit;
            return;
        }
        if(quit) { if(Input.GetKeyDown(KeyCode.Return) && Save()) Application.Quit(); return; }
        if(Input.GetKeyDown(KeyCode.Tab)) { CancelGesture(); help=!help; history=false; continuous=false; return; }
        if(help) return;
        if(Input.GetKeyDown(KeyCode.H)) { CancelGesture(); history=!history; continuous=false; return; }
        if(history) return;
        if(Input.GetKeyDown(KeyCode.L)) { CancelGesture(); Load(); return; }
        if(Input.GetKeyDown(KeyCode.R)) { CancelGesture(); Reset(order); return; }
        if(Input.GetKeyDown(KeyCode.S)) { Save(); return; }
        if(Input.GetKeyDown(KeyCode.M)) sounds.SetMusic(!sounds.MusicEnabled);
        if(session.State.Phase==Phase.Finished) return;
        hover=scene.Pick(Input.mousePosition,out hoverStation);
        if(pressed!=-1) return;
        for(int i=0;i<6;i++) if(Input.GetKeyDown(KeyCode.Alpha1+i)) selected=i;
        if(Input.GetKeyDown(KeyCode.P)) { continuous=!continuous;clock=0; if(continuous && session.CanPrepare) Execute(()=>session.StartOrResume()); return; }
        if(Input.GetKeyDown(KeyCode.Return)) {Execute(()=>session.StartOrResume());return;}
        if(Input.GetKeyDown(KeyCode.Space)) {Execute(()=>session.Step());return;}
        if(Input.GetKeyDown(KeyCode.I)) {Execute(()=>session.LoadIngredient());return;}
        if(Input.GetKeyDown(KeyCode.C)) {Execute(()=>session.WashOne());return;}
        if(Input.GetKeyDown(KeyCode.U))
        {
            if(keyboardSource<0) { keyboardSource=selected;notice="已拿起工具，按 1–6 选目标，再按 U 放下。"; }
            else { int source=keyboardSource;keyboardSource=-1;Execute(()=>session.MoveStation(source,selected)); }
            return;
        }
        if(Input.GetKeyDown(KeyCode.Delete)) {Execute(()=>session.SellStation(selected));return;}
        if(Input.GetKeyDown(KeyCode.B)) {TogglePlate(selected,true);return;}
        if(Input.GetKeyDown(KeyCode.F)) {TogglePlate(selected,false);return;}
        if(Input.GetKeyDown(KeyCode.Backspace)) {Execute(()=>session.AbandonOrder());return;}
        for(int i=0;i<4;i++) if(Input.GetKeyDown(KeyCode.F1+i))
        {
            StationKind kind=(StationKind)(i+1); Execute(()=>session.BuyStation(selected,kind)); return;
        }
        if(continuous && session.State.Phase==Phase.Running)
        {
            clock+=Time.deltaTime;
            if(clock>=.8f) {clock=0;Execute(()=>session.Step());}
        }
        else continuous=false;
    }
    void TogglePlate(int slot,bool baseSale)
    {
        var plate=session.State.Plates.FirstOrDefault(p=>p.Location==PlateLocation.Ring && p.Slot==slot);
        if(plate==null) {notice="这个盘位是空的。";return;}
        if(baseSale) Execute(()=>session.QueueBaseSale(plate.Id,!plate.BaseSaleRequested));
        else Execute(()=>session.SetDeliverable(plate.Id,!plate.Deliverable));
    }
    bool HandlePointerEvent(Event e, bool focused)
    {
        if(!focused || help || history || quit || e.type==EventType.Used) return false;
        EventType raw=e.rawType;
        if(raw==EventType.MouseLeaveWindow)
        {
            if(pressed!=-1) CancelGesture();
            return false;
        }
        bool first = raw==EventType.MouseDown;
        bool release = raw==EventType.MouseUp;
        bool drag = raw==EventType.MouseDrag;
        if(!(first || release || drag) || (e.button!=0 && !(first && e.button==1))) return false;
        if(session.State.Phase==Phase.Finished) return false;
        // OnGUI supplies the original coordinates of each edge, even for a whole flick in one frame.
        Vector2 point = new Vector2(e.mousePosition.x, Screen.height-e.mousePosition.y);
        return ReadPointer(point,first && e.button==0,drag,release,first && e.button==1,true);
    }
    bool ReadPointer(Vector2 point, bool downNow, bool held, bool released, bool secondary, bool focused)
    {
        hover=scene.Pick(point,out hoverStation);
        if(secondary && pressed!=-1) {CancelGesture();return true;}
        if(secondary && hover>=0 && !hoverStation) {CancelGesture(); selected=hover; TogglePlate(hover,true); return true;}
        if(downNow)
        {
            keyboardSource=-1; pressed=hover; pressedStation=hoverStation; down=point;
            if(hover>=0) selected=hover;
        }
        if(pressed==-1) return false;
        if(!focused){CancelGesture();return true;}
        bool moved=(point-down).sqrMagnitude > Mathf.Pow(Mathf.Max(5,Screen.height*.012f),2);
        if((held || released) && pressed>=0 && pressedStation && moved && session.CanPrepare &&
           session.State.Stations[pressed]!=StationKind.None)
        {
            carried=pressed;scene.CarryTool(carried,point);
        }
        if(!released) return true;
        int source=pressed; bool drag=carried>=0;
        CancelGesture();
        if(drag)
        {
            if(hover>=0 && hover!=source) {selected=hover;Execute(()=>session.MoveStation(source,hover));}
            else notice="工位留在原处。";
        }
        else if(!moved && hover==source && pressedStation==hoverStation)
        {
            if(source==SushiSceneView.RiceStack) Execute(()=>session.LoadIngredient());
            else if(source==SushiSceneView.WashBasin) Execute(()=>session.WashOne());
            else if(source>=0 && !pressedStation) TogglePlate(source,false);
        }
        return true;
    }
    void LateUpdate(){scene.Render(session,carried>=0 && hover>=0 ? hover : selected);}
    void Execute(Func<CommandResult> command){if(lastCommandFrame==Time.frameCount)return;lastCommandFrame=Time.frameCount;var r=command();notice=r.Reason;
        if(r.Success){sounds.Play(r.Events.Any(x=>x.Kind==EventKind.OrderDelivered||x.Kind==EventKind.BaseSold)?"cash":"ui_confirm");bool saved=Save(false);if(saved&&r.Events.Length>0)notice=r.Events[r.Events.Length-1].Reason;}
        else sounds.Play("miss");var s=session.State;Debug.Log("GAME_COMMAND project=032 ok="+r.Success+" frame="+Time.frameCount+" step="+s.Step+" cash="+s.Wallet+" order="+s.Order.DeliveredQuantity+" phase="+s.Phase+" reason="+r.Reason);}
    void Reset(OrderKind choice){session=Session.CreatePrototype(choice);order=choice;selected=0;CancelGesture();continuous=false;notice="新一轮："+Rules.OrderName(choice)+"。保存旧局前可使用S；新局第一次合法操作将更新安全点。";}
    bool Save(bool show=true){bool ok=saves.Save(session.ExportSnapshot(),x=>Session.ValidateSnapshot(x,out _),out var result);if(show||!ok)notice=result;Debug.Log("SAVE_CHECKPOINT project=032 ok="+ok+" step="+session.State.Step);return ok;}
    void Load(){if(saves.TryLoad(x=>Session.ValidateSnapshot(x,out _),out var snapshot,out var message)&&Session.TryRestore(snapshot,out var restored,out _)){session=restored;order=snapshot.Order.Kind;continuous=false;CancelGesture();}notice=message;Debug.Log("LOAD_CHECKPOINT project=032 message="+message+" step="+session.State.Step+" cash="+session.State.Wallet);}
    void OnGUI(){if(session==null)return;
        if(HandlePointerEvent(Event.current,Application.isFocused)) Event.current.Use();
        Ui.Begin();var s=session.State;
        GUI.enabled=!help&&!quit&&!history;
        Ui.Box(new Rect(0,0,1280,84),Ui.Ink);GUI.Label(new Rect(24,12,660,40),"回转寿司工坊  /  一盘的下一站",Ui.Title);
        GUI.Label(new Rect(710,20,550,34),"资金 "+s.Wallet+"  ·  步数 "+s.Step+" / "+s.StepLimit+"  ·  改站 "+s.AdjustmentsLeft,Ui.Title);
        Ui.Card(new Rect(16,98,256,151),"当前订单 · "+Rules.OrderName(order));
        Ui.Text(new Rect(24,130,240,63),Rules.FoodName(s.Order.RequiredFood)+"  "+s.Order.DeliveredQuantity+" / "+s.Order.RequiredQuantity+"份\n剩余等待 "+s.Order.RemainingWait+"步  ·  单价 "+s.Order.UnitPrice);
        Ui.Caption(new Rect(24,196,240,44),"订单："+OrderStatusName(s.Order.Status)+"  基础营业 "+s.BaseReceipts+" / "+Rules.BaseTradeTarget+"\n净订单回款 "+s.OrderReceipts);
        Ui.Card(new Rect(16,263,256,289),"工位 "+(selected+1)+" · "+Rules.StationName(s.Stations[selected]));
        Ui.Caption(new Rect(24,295,240,42),"干净盘 "+s.CleanPlateCount+"  ·  脏盘 "+s.DirtyPlateCount+"\n环上 "+s.RingPlateCount+"  ·  暂存 "+s.StagedPlateCount);
        string tool=carried>=0 ? "松手放到目标工位" : hoverStation && hover>=0 ? "拖动"+Rules.StationName(s.Stations[hover])+"到空工位" :
            hover==SushiSceneView.RiceStack ? "点净盘投米料" : hover==SushiSceneView.WashBasin ? "点水槽洗一盘" : "拖动内圈工具到目标工位";
        Ui.Text(new Rect(24,350,239,142),"台面操作\n"+tool+"\n点轨道上的盘切换交付，右键标记基础出售。");
        Ui.Caption(new Rect(24,471,240,76),"空工位按 F1–F4 采购；选中的工位按 Delete 转卖。");
        Ui.Card(new Rect(16,564,256,135),"传送带");
        Ui.Text(new Rect(24,597,240,94),"Enter 开轮 · 空格走一格\nP 连续传送 / 暂停\nTab 订单与操作");
        Ui.Box(new Rect(288,639,976,65),Ui.Cream);Ui.Text(new Rect(300,643,950,31),notice);
        Ui.Caption(new Rect(300,675,950,26),"I 投料 · C 洗盘 · 1–6 选槽 · S 存档 · L 读档 · H 复盘 · Esc 退出");
        if(s.Phase==Phase.Finished){Ui.Card(new Rect(486,290,570,165),"本轮结束 · "+OutcomeName(s.Outcome));Ui.Text(new Rect(504,337,530,76),"订单回款 "+s.OrderReceipts+"，基础营业 "+s.BaseReceipts+"，资金 "+s.Wallet+"。\n对照两类订单；观察同样工位为什么需要搬动。H查看事件原因，可重试或读取安全点。");}
        GUI.enabled=true;
        if(history){Ui.Card(new Rect(340,155,880,465),"最近关键事件 · H关闭（运行已暂停）");var events=s.Events.Where(x=>x.Kind==EventKind.FoodProcessed||x.Kind==EventKind.FoodSplit||x.Kind==EventKind.SplitBlocked||x.Kind==EventKind.OrderRejected||x.Kind==EventKind.OrderDeparted||x.Kind==EventKind.OrderDelivered).ToArray();int start=Math.Max(0,events.Length-10);for(int i=start;i<events.Length;i++){var e=events[i];Ui.Caption(new Rect(358,197+(i-start)*36,845,34),"第"+e.Step+"步 · 盘"+(e.PlateId>=0?(e.PlateId+1).ToString():"—")+" / 槽"+(e.Slot>=0?(e.Slot+1).ToString():"—")+" · "+e.Reason);}if(events.Length==0)Ui.Text(new Rect(358,210,830,44),"尚无加工、切分、拒收或交付事件。");}
        if(help)
        {
            Ui.Card(new Rect(340,150,860,426),"工坊手册 · Tab 返回");
            Ui.Text(new Rect(360,194,815,255),"整份熟卷：把 5 号切分台拖到 1 号空位。小份卷：把 4 号加热台拖到 1 号。\n点净盘投米料，点水槽洗脏盘。每轮输送前可点盘切换保留 / 交付，右键标记基础出售。\nEnter 开轮，空格单步，P 连续 / 暂停。一圈结束后再次开轮。\n1–6 选工位，U 拿起 / 放下，F1 加料、F2 卷制、F3 加热、F4 切分；Delete 转卖工位。\nF 切换交付，B 基础出售，退格键弃单。H 查看事件，R 重开当前订单。");
            if(Ui.Action(new Rect(362,490,330,42),"重新接整份订单")) {Reset(OrderKind.WholeHeated);help=false;}
            if(Ui.Action(new Rect(715,490,330,42),"重新接小份订单")) {Reset(OrderKind.QuickSmall);help=false;}
        }
        if(quit){Ui.Card(new Rect(440,260,530,218),"退出工坊？");Ui.Text(new Rect(455,305,500,90),"合法操作已有安全点；保存失败将保留当前窗口。Esc取消。\n"+notice);if(Ui.Action(new Rect(465,410,230,40),"保存并退出")){if(Save())Application.Quit();}if(Ui.Action(new Rect(710,410,230,40),"返回"))quit=false;}
    }
}
}
