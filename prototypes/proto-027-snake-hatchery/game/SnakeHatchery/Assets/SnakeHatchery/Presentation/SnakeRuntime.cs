using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using PrototypeKit;
namespace SnakeHatchery {
public sealed class SnakeRuntime:MonoBehaviour {
    Session session;SnakeSceneView scene;Camera camera;SoundBank sounds;CheckpointStore<RoundSnapshot> saves;
    int cut=Rules.MinMainSegments,cloneId,lastFrame=-1;bool help,history,showMoves,quit,splitPrompt,reclaimPrompt;CloneBehavior behavior;GridPoint[] draft=new GridPoint[0];
    readonly List<GridPoint> stroke = new List<GridPoint>();
    bool drawing, routeBroken;
    string aimText="点蛇头旁的地格前进。";
    string notice="先看身体与地面模块；移动会成长，撞墙或身体会结束本轮。";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Bootstrap(){if(FindObjectOfType<SnakeRuntime>()==null)new GameObject("Snake Hatchery Runtime").AddComponent<SnakeRuntime>();}
    void Start(){session=Session.CreatePrototype();saves=new CheckpointStore<RoundSnapshot>(Path.Combine(Application.persistentDataPath, Array.IndexOf(Environment.GetCommandLineArgs(),"-directPractice") >= 0 ? "direct-practice" : "checkpoints"));
        camera=new GameObject("Hatchery Camera").AddComponent<Camera>();camera.rect=new Rect(.225f,.14f,.775f,.66f);camera.gameObject.AddComponent<AudioListener>();
        scene=gameObject.AddComponent<SnakeSceneView>();scene.Build(camera);sounds=gameObject.AddComponent<SoundBank>();sounds.Initialize();
        gameObject.AddComponent<DiagnosticCapture>().Initialize(camera,"SnakeHatchery");Debug.Log("PLAYER_READY project=027 rules="+Rules.Version+" font="+(Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular")!=null));}
    bool Claim(){if(lastFrame==Time.frameCount)return false;lastFrame=Time.frameCount;return true;}
    void CancelGesture()
    {
        drawing=false; routeBroken=false;stroke.Clear(); CancelSplit();reclaimPrompt=false;
    }
    void OnApplicationFocus(bool focused){if(!focused)CancelGesture();}
    void Update(){
        if(Input.GetKeyDown(KeyCode.F5))ScreenCapture.CaptureScreenshot(Path.Combine(Application.persistentDataPath,"player-window.png"));
        if(Input.GetKeyDown(KeyCode.Escape)){if(drawing || splitPrompt)CancelGesture();else if(reclaimPrompt)reclaimPrompt=false;else if(quit)quit=false;else if(help)help=false;else if(history)history=false;else quit=true;return;}
        if(quit){if(Input.GetKeyDown(KeyCode.Return)&&Save())Application.Quit();return;}
        if(splitPrompt || reclaimPrompt)
        {
            bool enter=Input.GetKeyDown(KeyCode.Return);
            if(enter) {if(splitPrompt)ConfirmSplit();else ConfirmReclaim();return;}
            return;
        }
        if(Input.GetKeyDown(KeyCode.Tab)){CancelGesture();help=!help;history=false;return;}if(Input.GetKeyDown(KeyCode.H)){CancelGesture();history=!history;help=false;return;}
        if(history&&Input.GetKeyDown(KeyCode.Y))showMoves=!showMoves;if(help||history)return;
        if(Input.GetKeyDown(KeyCode.F6)){Save();return;}if(Input.GetKeyDown(KeyCode.F9)){CancelGesture();Load();return;}if(Input.GetKeyDown(KeyCode.R)){CancelGesture();Reset(session.State.Preset);return;}
        if(Input.GetKeyDown(KeyCode.M))sounds.SetMusic(!sounds.MusicEnabled);
        if(session.State.Phase==Phase.Finished)return;
        if(drawing) return;
        ReadTray(Input.mousePosition,false,false,false,false,Application.isFocused);
        if(Input.GetKeyDown(KeyCode.Z))cut=Math.Max(Rules.MinMainSegments,cut-1);if(Input.GetKeyDown(KeyCode.X))cut=Math.Min(Math.Max(Rules.MinMainSegments,session.State.Main.Length-1),cut+1);
        if(Input.GetKeyDown(KeyCode.Alpha1))SelectClone(0);if(Input.GetKeyDown(KeyCode.Alpha2))SelectClone(1);
        if(Input.GetKeyDown(KeyCode.C)){PrepareSplit(CloneBehavior.PatrolCollect);return;}if(Input.GetKeyDown(KeyCode.V)){PrepareSplit(CloneBehavior.Shuttle);return;}
        if(Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.UpArrow))Execute(()=>session.Move(Direction.Up));else if(Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))Execute(()=>session.Move(Direction.Right));else if(Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.DownArrow))Execute(()=>session.Move(Direction.Down));else if(Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))Execute(()=>session.Move(Direction.Left));
        if(Input.GetKeyDown(KeyCode.Space))Execute(()=>session.Wait());if(Input.GetKeyDown(KeyCode.E))Execute(()=>session.Collect());if(Input.GetKeyDown(KeyCode.Return))Execute(()=>session.Deliver());
        if(Input.GetKeyDown(KeyCode.Q)){reclaimPrompt=true;return;}if(Input.GetKeyDown(KeyCode.G))PickModule();if(Input.GetKeyDown(KeyCode.B))DropModule();
    }
    bool HandlePointerEvent(Event e, bool focused)
    {
        if(!focused || help || history || quit || e.type==EventType.Used) return false;
        EventType raw=e.rawType;
        if(raw==EventType.MouseLeaveWindow)
        {
            if(drawing) CancelGesture();
            return false;
        }
        bool first = raw==EventType.MouseDown;
        bool release = raw==EventType.MouseUp;
        bool drag = raw==EventType.MouseDrag;
        if(!(first || release || drag) || (e.button!=0 && !(first && e.button==1))) return false;
        if(session.State.Phase==Phase.Finished) return false;
        Vector2 point = new Vector2(e.mousePosition.x, Screen.height-e.mousePosition.y);
        if(splitPrompt || reclaimPrompt)
        {
            if(first && e.button==1) CancelGesture();
            else if(first && e.button==0) ConfirmAt(point);
            return true;
        }
        // Route points and click targets are sampled from ordered GUI events, never a later frame position.
        return ReadTray(point,first && e.button==0,release,first && e.button==1,e.shift,true);
    }
    void ConfirmAt(Vector2 point)
    {
        if(!scene.TryPick(point,out int x,out int y)) return;
        var state=session.State;
        if(splitPrompt && cut<state.Main.Length && state.Main.Segments[cut].X==x && state.Main.Segments[cut].Y==y)
            ConfirmSplit();
        else if(reclaimPrompt && state.Clones.Any(c=>c.Id==cloneId && c.HeadX==x && c.HeadY==y))
            ConfirmReclaim();
    }
    bool ReadTray(Vector2 point, bool downNow, bool released, bool secondary, bool shift, bool focused)
    {
        if(!focused) { CancelGesture();return true; }
        bool hit=scene.TryPick(point,out int x,out int y);
        var state=session.State;
        if(drawing)
        {
            if(secondary) {CancelGesture();return true;}
            if(!hit) routeBroken=true;
            if(hit && !routeBroken)
            {
                var last=stroke[stroke.Count-1];
                int distance=Math.Abs(last.X-x)+Math.Abs(last.Y-y);
                if(distance==1 && stroke.Count<Rules.MaximumRouteLength)
                {
                    stroke.Add(new GridPoint(x,y));draft=stroke.ToArray();
                }
                else if(distance>0) routeBroken=true;
            }
            if(released)
            {
                drawing=false;
                if(routeBroken || !hit || stroke.Count<2)
                {notice=stroke.Count<2 ? "从尾节按住左键，沿相邻地格画一条路线。" : "路线断开了，从尾节重新画。";CancelGesture();}
                else {splitPrompt=true;notice="路线已画好。回车或点起点放出分身，右键取消。";}
            }
            return true;
        }
        if(!hit){aimText="点蛇头旁的地格走一步。";return false;}
        int dx=x-state.Main.HeadX,dy=y-state.Main.HeadY;
        var clone=state.Clones.FirstOrDefault(c=>c.HeadX==x && c.HeadY==y);
        var segment=Array.FindIndex(state.Main.Segments,v=>v.X==x && v.Y==y);
        bool head=dx==0&&dy==0;
        bool onDock=x==Rules.DockX&&y==Rules.DockY;
        var cell=state.Cells[Rules.CellId(x,y)];
        aimText=clone!=null ? "右键点分身预览回收" : segment>=Rules.MinMainSegments ? "从这节拖出分身路线" :
            head ? (onDock && state.Main.Cargo>0 ? "点蛇头交货" : cell.Cargo>0 ? "点蛇头采货" : "点蛇头等待一步") :
            Math.Abs(dx)+Math.Abs(dy)==1 ? "点相邻格走一步" : "用 WASD 接近这格";
        if(secondary)
        {
            if(clone!=null) {cloneId=clone.Id;reclaimPrompt=true;return true;}
            var module=state.Modules.Where(m=>m.Location==ModuleLocation.Ground && m.X==x && m.Y==y).OrderBy(m=>m.Id).FirstOrDefault();
            if(module!=null) {Execute(()=>session.CollectModule(module.Id));return true;}
            return false;
        }
        if(!downNow)return false;
        if(clone!=null){cloneId=clone.Id;notice="已选中分身。右键查看回收。";return true;}
        if(segment>=Rules.MinMainSegments)
        {
            cut=segment;drawing=true;routeBroken=false;stroke.Clear();stroke.Add(new GridPoint(x,y));draft=stroke.ToArray();
            behavior=shift ? CloneBehavior.Shuttle : CloneBehavior.PatrolCollect;
            return true;
        }
        if(head)
        {
            if(onDock && state.Main.Cargo>0) Execute(()=>session.Deliver());
            else if(cell.Cargo>0) Execute(()=>session.Collect());
            else Execute(()=>session.Wait());
        }
        else if(Math.Abs(dx)+Math.Abs(dy)==1)
        {
            var direction=dx>0 ? Direction.Right : dx<0 ? Direction.Left : dy>0 ? Direction.Up : Direction.Down;
            var preview=session.PreviewMove(direction);
            if(preview.Legal) Execute(()=>session.Move(direction)); else notice=preview.Reason;
        }
        else notice="每次只能走到蛇头旁的一格。";
        return true;
    }
    void LateUpdate(){if(session==null)return;cut=Math.Min(Math.Max(Rules.MinMainSegments,session.State.Main.Length-1),cut);scene.SetDraftRoute(drawing || splitPrompt ? draft:null);scene.Render(session,cut,cloneId);}
    static string Kind(SegmentKind k){return k==SegmentKind.Basic?"基":k==SegmentKind.Collector?"采":"仓";}
    static string Behavior(CloneBehavior b){return Rules.BehaviorName(b);}
    void SelectClone(int index){var c=session.State.Clones.OrderBy(v=>v.Id).ToArray();cloneId=index<c.Length?c[index].Id:0;}
    void PrepareSplit(CloneBehavior choice){var s=session.State;behavior=choice;draft=cut<s.Main.Length?Rules.SuggestedRoute(s.Main.Segments[cut].X,s.Main.Segments[cut].Y,choice):new GridPoint[0];splitPrompt=true;}
    void CancelSplit(){splitPrompt=false;draft=new GridPoint[0];}
    void ConfirmSplit(){if(!session.PreviewSplit(cut,behavior,draft).Legal){notice=session.PreviewSplit(cut,behavior,draft).Reason;return;}Execute(()=>session.Split(cut,behavior,draft));CancelSplit();}
    void ConfirmReclaim(){var preview=session.PreviewReclaim(cloneId);if(!preview.Legal){notice=preview.Reason;return;}Execute(()=>session.Reclaim(cloneId));reclaimPrompt=false;}
    void PickModule(){var s=session.State;var m=s.Modules.Where(v=>v.Location==ModuleLocation.Ground&&Math.Abs(v.X-s.Main.HeadX)+Math.Abs(v.Y-s.Main.HeadY)<=1).OrderBy(v=>Math.Abs(v.X-s.Main.HeadX)+Math.Abs(v.Y-s.Main.HeadY)).ThenBy(v=>v.Id).FirstOrDefault();if(m==null){notice="身边没有地面模块；G只收进库存，不免费装身。";return;}Execute(()=>session.CollectModule(m.Id));}
    void DropModule(){var ids=session.State.InventoryModuleIds;if(ids.Length==0){notice="没有库存模块。";return;}Execute(()=>session.DropModule(ids.Min()));}
    void Execute(Func<CommandResult> command){if(!Claim())return;var r=command();notice=r.Reason;if(r.Success&&!r.AlreadyApplied){var outcome=session.State.Outcome;sounds.Play(outcome==RoundOutcome.Completed?"cash":outcome==RoundOutcome.Failed?"miss":"ui_confirm");Save(false);}else if(!r.Success)sounds.Play("miss");var s=session.State;Debug.Log("GAME_COMMAND project=027 ok="+r.Success+" actions="+s.ActionsRemaining+" length="+s.Main.Length+" clones="+s.Clones.Length+" cargo="+s.Main.Cargo+" delivered="+s.Delivered+" reason="+r.Reason);}
    bool Save(bool show=true){bool ok=saves.Save(session.ExportSnapshot(),s=>Session.ValidateSnapshot(s,out _),out var message);if(show||!ok)notice=message;Debug.Log("SAVE_CHECKPOINT project=027 ok="+ok+" actions="+session.State.ActionsRemaining);return ok;}
    void Load(){if(!Claim())return;if(saves.TryLoad(s=>Session.ValidateSnapshot(s,out _),out var snapshot,out var message)&&Session.TryRestore(snapshot,out var restored,out _)){session=restored;cut=Rules.MinMainSegments;cloneId=0;}notice=message;Debug.Log("LOAD_CHECKPOINT project=027 actions="+session.State.ActionsRemaining+" message="+message);}
    void Reset(PresetKind preset){if(!Claim())return;session=Session.CreatePrototype(preset);cut=Rules.MinMainSegments;cloneId=0;notice="同图新一轮。第一次合法动作前可F9返回旧安全点；之后自动保存更新。";}
    void OnGUI(){if(session==null)return;
        if(HandlePointerEvent(Event.current,Application.isFocused)) Event.current.Use();
        Ui.Begin();var s=session.State;bool modal=help||history||quit||splitPrompt||reclaimPrompt;GUI.enabled=!modal;
        Ui.Box(new Rect(0,0,1280,84),Ui.Ink);GUI.Label(new Rect(24,12,635,42),"贪吃蛇孵化场 / 玻璃棚的接力",Ui.Title);GUI.Label(new Rect(672,20,590,36),"行动 "+s.ActionsRemaining+" · 交付 "+s.Delivered+" / "+s.DeliveryGoal,Ui.Title);
        Ui.Card(new Rect(16,98,256,174),"主蛇 · "+s.Main.Length+"节");Ui.Text(new Rect(24,132,240,127),"货物 "+s.Main.Cargo+" / "+s.Main.Capacity+"\n每次采集 "+s.Main.CollectionRate+" · 分身 "+s.Clones.Length+" / "+Rules.MaxClones+"\n身体："+string.Join(" ",s.Main.Segments.Select(v=>Kind(v.Kind)+v.ModuleId))+"\n库存："+(s.InventoryModuleIds.Length==0?"空":string.Join(",",s.InventoryModuleIds)));
        Ui.Card(new Rect(16,287,256,100),"断尾 · 保留前 "+cut+"节");Ui.Caption(new Rect(24,319,240,58),"Z/X选切点，C/V查看路线与能力损失\n确认才花行动；新分身下步出发");
        Ui.Card(new Rect(16,402,256,142),"孵化盘");
        Ui.Text(new Rect(24,438,240,96),aimText+"\n按住尾节沿格划线，松手预览；Shift 拖画往返路线。");
        var selected=s.Clones.FirstOrDefault(v=>v.Id==cloneId);
        Ui.Box(new Rect(16,554,256,144),Ui.Cream);
        Ui.Caption(new Rect(24,570,240,108),selected==null?"点蛇头采货、交货或等待。右键点地面模块收入库存。\nTab 操作与开局":"分身 "+selected.Id+" · "+Behavior(selected.Behavior)+"\n货物 "+selected.Cargo+" / "+selected.Capacity+"\n"+selected.WaitingReason);
        Ui.Box(new Rect(288,90,692,40),Ui.Cream);
        var directions=new[]{Direction.Up,Direction.Right,Direction.Down,Direction.Left};for(int i=0;i<directions.Length;i++){var p=session.PreviewMove(directions[i]);Ui.Caption(new Rect(300+i*168,95,165,33),Rules.DirectionName(directions[i])+"："+(s.Phase==Phase.Finished?"本轮结束":p.Legal?(p.WillGrow?"成长 / 尾留":"可走"):"碰撞会失败"));}
        Ui.Box(new Rect(288,639,976,65),Ui.Cream);Ui.Text(new Rect(300,643,950,31),notice);Ui.Caption(new Rect(300,675,950,25),"F6保存 · F9恢复 · R重试 · H事件 · Tab规则 · M音乐 · F5截图 · Esc退出");
        if(s.Phase==Phase.Finished){Ui.Card(new Rect(465,300,650,175),s.Outcome==RoundOutcome.Completed?"接力交付完成":"本轮结束 · H看原因");Ui.Text(new Rect(483,345,615,87),"交付 "+s.Delivered+" / "+s.DeliveryGoal+"，余行动 "+s.ActionsRemaining+"。\n地面、库存与每条蛇的实际模块均保留在安全点。R重试不同路线。");}
        GUI.enabled=true;
        if(splitPrompt)
        {
            var p=session.PreviewSplit(cut,behavior,draft);
            Ui.Card(new Rect(16,280,256,405),"断尾预览 · "+Behavior(behavior));
            Ui.Text(new Rect(26,319,230,320),p.Legal
                ? "主蛇留下 "+p.MainLengthAfter+" 节，分身带走 "+p.CloneLength+" 节。\n采集减 "+p.LostCollectionRate+"，主蛇容量变为 "+p.MainCapacityAfter+"。\n转给分身 "+p.TransferredCargo+" 货，掉落 "+p.DroppedCargo+"。\n消耗 "+p.Cost+" 行动。"+(draft.Any(v=>s.Cells[Rules.CellId(v.X,v.Y)].Blocked) ? "\n路线经过墙格，分身会在墙前等待。" : "")+"\n回车或点路线起点确认。右键或 Esc 收回路线。"
                : p.Reason+"\n右键或 Esc 收回路线。");
        }
        if(reclaimPrompt)
        {
            var p=session.PreviewReclaim(cloneId);
            Ui.Card(new Rect(16,280,256,405),"回收分身 "+cloneId);
            Ui.Text(new Rect(26,319,230,320),p.Legal
                ? "回收耗 "+p.Cost+" 行动，"+p.ModulesToInventory+" 节入库，"+p.DroppedModules+" 节留在原地。\n转给主蛇 "+p.TransferredCargo+" 货，掉落 "+p.DroppedCargo+"。\n\n回车或点该分身确认，右键或 Esc 取消。"
                : p.Reason+"\n右键或 Esc 返回。");
        }
        if(history){Ui.Card(new Rect(340,155,875,470),"最近事件 · H关闭");if(Ui.Action(new Rect(966,163,231,29),showMoves?"含路线 Y":"仅关键 Y"))showMoves=!showMoves;var es=s.Events.Where(e=>showMoves||(e.Kind!=EventKind.Moved&&e.Kind!=EventKind.CloneMoved&&e.Kind!=EventKind.Waited)).ToArray();int start=Math.Max(0,es.Length-10);for(int i=start;i<es.Length;i++)Ui.Caption(new Rect(355,199+(i-start)*36,845,34),"行动"+es[i].ActionIndex+" · 实体"+es[i].EntityId+" · ("+(es[i].X+1)+","+(es[i].Y+1)+") · 量"+es[i].Amount+" · "+es[i].Reason);}
        if(help)
        {
            Ui.Card(new Rect(330,150,890,440),"孵化手册 · Tab 返回");
            Ui.Text(new Rect(350,193,841,285),"WASD / 箭头单步转向；鼠标点相邻空格移动。撞到墙或身体会结束本轮。\n站上货物点，点蛇头或按 E 装货；到交付点再点蛇头或回车交货。空格等待。\n从可分离的尾节按住左键沿格拖画巡线路线；Shift 拖画会往返，路线要经过货和交付点再回起点。松手查看损益，点起点或回车确认，右键取消。\n键盘 Z / X 选切点，C / V 预览预设路线。右键点分身预告回收，再点分身确认；1 / 2 和 Q 也可预览。\n右键点身边模块收入库存，G 拾最近的模块，B 放下库存模块。");
            if(Ui.Action(new Rect(365,513,346,43),"重开 · 短蛇")){Reset(PresetKind.Short);help=false;}
            if(Ui.Action(new Rect(735,513,346,43),"重开 · 长蛇")){Reset(PresetKind.Long);help=false;}
        }
        if(quit){Ui.Card(new Rect(435,260,540,218),"保存并退出？");Ui.Text(new Rect(451,305,505,85),"保存失败会保留窗口，可返回重试。Esc取消。\n"+notice);if(Ui.Action(new Rect(455,408,230,42),"保存并退出")){if(Save())Application.Quit();}if(Ui.Action(new Rect(705,408,240,42),"返回"))quit=false;}
    }
}}
