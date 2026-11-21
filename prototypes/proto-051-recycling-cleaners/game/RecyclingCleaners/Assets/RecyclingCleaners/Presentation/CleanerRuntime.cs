using System;
using System.IO;
using System.Linq;
using UnityEngine;
using PrototypeKit;
namespace RecyclingCleaners {
public sealed class CleanerRuntime:MonoBehaviour {
    Session session;CleanerSceneView scene;SoundBank sounds;CheckpointStore<RoundSnapshot> saves;Camera camera;
    int targetX,targetY,lastCommandFrame=-1;bool help,history,historyMoves,quit;string notice="先清洁近处；碎屑装桶，水渍擦洗，顽渍可慢擦或用清洁剂。";
    bool sweeping;
    float nextStroke;
    Vector2 previousPointer;
    string pointerHint="指向地面开始清洁";
    LayoutKind layout=LayoutKind.Compact;int capacity=Rules.SmallBucketCapacity;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Bootstrap(){if(FindObjectOfType<CleanerRuntime>()==null)new GameObject("Recycling Cleaners Runtime").AddComponent<CleanerRuntime>();}
    void Start(){session=Session.CreatePrototype(layout,capacity,false);saves=new CheckpointStore<RoundSnapshot>(Path.Combine(Application.persistentDataPath, Array.IndexOf(Environment.GetCommandLineArgs(),"-directPractice") >= 0 ? "direct-practice" : "checkpoints"));
        camera=new GameObject("Room Camera").AddComponent<Camera>();camera.rect=new Rect(.225f,.14f,.775f,.66f);camera.gameObject.AddComponent<AudioListener>();
        scene=gameObject.AddComponent<CleanerSceneView>();scene.Build(camera);sounds=gameObject.AddComponent<SoundBank>();sounds.Initialize();
        var capture=gameObject.AddComponent<DiagnosticCapture>();capture.Initialize(camera,"RecyclingCleaners");Debug.Log("PLAYER_READY project=051 rules="+Rules.Version+" font="+(Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular")!=null));}
    void OnApplicationFocus(bool focused) { if(!focused) sweeping=false; }
    void Update(){
        if(Input.GetKeyDown(KeyCode.F5))ScreenCapture.CaptureScreenshot(Path.Combine(Application.persistentDataPath,"player-window.png"));
        if(Input.GetKeyDown(KeyCode.Escape)){sweeping=false;if(quit)quit=false;else if(help)help=false;else if(history)history=false;else quit=true;return;}
        if(quit){if(Input.GetKeyDown(KeyCode.Return) && Save())Application.Quit();return;}
        if(Input.GetKeyDown(KeyCode.Tab)){sweeping=false;help=!help;history=false;return;}
        if(Input.GetKeyDown(KeyCode.H)){sweeping=false;history=!history;help=false;return;}
        if(history&&Input.GetKeyDown(KeyCode.Y))historyMoves=!historyMoves;
        if(help||history)return;
        if(Input.GetKeyDown(KeyCode.F6)){Save();return;}if(Input.GetKeyDown(KeyCode.F9)){sweeping=false;Load();return;}if(Input.GetKeyDown(KeyCode.R)){sweeping=false;Retry();return;}
        if(Input.GetKeyDown(KeyCode.M))sounds.SetMusic(!sounds.MusicEnabled);
        if(session.State.Phase==Phase.Finished)return;
        if(ReadFloor(Input.mousePosition, Input.GetMouseButtonDown(0), Input.GetMouseButton(0), Input.GetMouseButtonDown(1), Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift), Application.isFocused))return;
        if(Input.GetKeyDown(KeyCode.W))Move(0,1);else if(Input.GetKeyDown(KeyCode.S))Move(0,-1);else if(Input.GetKeyDown(KeyCode.A))Move(-1,0);else if(Input.GetKeyDown(KeyCode.D))Move(1,0);
        if(Input.GetKeyDown(KeyCode.UpArrow))targetY=Math.Min(Rules.Size-1,targetY+1);if(Input.GetKeyDown(KeyCode.DownArrow))targetY=Math.Max(0,targetY-1);
        if(Input.GetKeyDown(KeyCode.LeftArrow))targetX=Math.Max(0,targetX-1);if(Input.GetKeyDown(KeyCode.RightArrow))targetX=Math.Min(Rules.Size-1,targetX+1);
        if(Input.GetKeyDown(KeyCode.Space))Execute(()=>session.Vacuum(targetX,targetY));
        if(Input.GetKeyDown(KeyCode.F))Execute(()=>session.Scrub(targetX,targetY));if(Input.GetKeyDown(KeyCode.G))Execute(()=>session.UseDetergent(targetX,targetY));
        if(Input.GetKeyDown(KeyCode.Alpha1))Execute(()=>session.SetBrush(BrushKind.Narrow));if(Input.GetKeyDown(KeyCode.Alpha2))Execute(()=>session.SetBrush(BrushKind.Wide));
        if(Input.GetKeyDown(KeyCode.T))Execute(()=>session.SetFilter(!session.State.FilterEnabled));if(Input.GetKeyDown(KeyCode.V))Execute(()=>session.Convert());
        if(Input.GetKeyDown(KeyCode.E))Execute(()=>session.Sell());if(Input.GetKeyDown(KeyCode.X))Execute(()=>session.Discard(MaterialKind.Ordinary,session.State.Ordinary));
        if(Input.GetKeyDown(KeyCode.Z))Execute(()=>session.Discard(MaterialKind.Convertible,session.State.Convertible));if(Input.GetKeyDown(KeyCode.Q))Execute(()=>session.Restock());
    }
    bool ReadFloor(Vector2 point, bool down, bool held, bool spray, bool shift, bool focused)
    {
        bool moved=(point-previousPointer).sqrMagnitude>.2f;
        previousPointer=point;
        if(!focused || !scene.TryPick(point,out int x,out int y))
        {
            sweeping=false;pointerHint="WASD 走动，指向地砖。";return false;
        }
        if(moved || down || spray || sweeping) {targetX=x;targetY=y;}
        var state=session.State;
        var cell=state.Cells[Rules.CellId(x,y)];
        int dx=x-state.PlayerX,dy=y-state.PlayerY,distance=Math.Abs(dx)+Math.Abs(dy);
        bool atDepot=dx==0 && dy==0 && x==Rules.SupplyX && y==Rules.SupplyY;
        pointerHint=distance>1 ? "走到污物旁，再按住左键清洁" :
            cell.Remaining>0 ? (cell.Dirt==DirtKind.Debris ? "按住吸入碎屑" : "按住擦洗"+Rules.DirtName(cell.Dirt)) :
            atDepot ? "点补给地砖卖出桶内材料" : distance==1 ? "点地砖移动" : "WASD 走动";
        if(spray) {sweeping=false;Execute(()=>session.UseDetergent(x,y));return true;}
        if(down)
        {
            sweeping=false;
            if(cell.Remaining>0 && !shift)
            {
                sweeping=Stroke(x,y,cell.Dirt);nextStroke=Time.unscaledTime+.42f;
            }
            else if(atDepot) Execute(()=>session.Sell());
            else if(distance==1) Move(dx,dy);
            else notice="只能走到相邻地砖，用 WASD 也可以移动。";
            return true;
        }
        if(!held) sweeping=false;
        if(!sweeping) return false;
        if(cell.Remaining<=0 || distance>1) return true;
        if(Time.unscaledTime>=nextStroke)
        {
            sweeping=Stroke(x,y,cell.Dirt);nextStroke=Time.unscaledTime+.42f;
        }
        return true;
    }
    bool Stroke(int x,int y,DirtKind dirt)
    {
        return dirt==DirtKind.Debris ? Execute(()=>session.Vacuum(x,y)) : Execute(()=>session.Scrub(x,y));
    }
    void LateUpdate(){if(session!=null)scene.Render(session,targetX,targetY);}
    void Move(int dx,int dy){Execute(()=>session.Move(dx,dy));var s=session.State;targetX=s.PlayerX;targetY=s.PlayerY;}
    bool Execute(Func<CommandResult> command){if(lastCommandFrame==Time.frameCount)return false;lastCommandFrame=Time.frameCount;var r=command();notice=r.Reason;
        if(r.Success&&!r.AlreadyApplied){sounds.Play(r.Events.Any(e=>e.Kind==EventKind.MaterialSold)?"cash":"ui_confirm");bool saved=Save(false);if(saved&&r.Events.Length>0)notice=r.Events[r.Events.Length-1].Reason;}else if(!r.Success)sounds.Play("miss");
        var s=session.State;Debug.Log("GAME_COMMAND project=051 ok="+r.Success+" frame="+Time.frameCount+" actions="+s.ActionsRemaining+" dirt="+s.RemainingDirt+" ordinary="+s.Ordinary+" convertible="+s.Convertible+" detergent="+s.Detergent+" cash="+s.Wallet+" reason="+r.Reason);return r.Success;}
    bool Save(bool show=true){bool ok=saves.Save(session.ExportSnapshot(),s=>Session.ValidateSnapshot(s,out _),out var message);if(show||!ok)notice=message;Debug.Log("SAVE_CHECKPOINT project=051 ok="+ok+" actions="+session.State.ActionsRemaining);return ok;}
    bool BeginControl(){if(lastCommandFrame==Time.frameCount)return false;lastCommandFrame=Time.frameCount;return true;}
    void Load(){if(!BeginControl())return;if(saves.TryLoad(s=>Session.ValidateSnapshot(s,out _),out var snapshot,out var message)&&Session.TryRestore(snapshot,out var restored,out _)){session=restored;layout=snapshot.Layout;capacity=snapshot.BucketCapacity;targetX=snapshot.PlayerX;targetY=snapshot.PlayerY;}notice=message;Debug.Log("LOAD_CHECKPOINT project=051 actions="+session.State.ActionsRemaining+" dirt="+session.State.RemainingDirt+" message="+message);}
    void Reset(LayoutKind choice,int bucket){if(!BeginControl())return;layout=choice;capacity=bucket;session=Session.CreatePrototype(choice,bucket,false);targetX=targetY=0;notice="新配置：滤芯初始关闭。第一次合法动作前可F9回旧局；之后自动保存更新检查点。";}
    void Retry(){if(!BeginControl())return;session=session.Retry();targetX=targetY=0;notice="同一初始配置的新一轮。第一次合法动作前可F9回旧检查点。";}
    void OnGUI(){if(session==null)return;Ui.Begin();var s=session.State;GUI.enabled=!help&&!history&&!quit;
        Ui.Box(new Rect(0,0,1280,84),Ui.Ink);GUI.Label(new Rect(24,12,610,42),"回收保洁队 / 清晨的下一次清洁",Ui.Title);
        GUI.Label(new Rect(650,20,615,36),"行动 "+s.ActionsRemaining+"  ·  耐久 "+s.Durability+"  ·  现金 "+s.Wallet,Ui.Title);
        Ui.Card(new Rect(16,98,256,139),"房间清洁 · "+s.CleanedUnits+" / "+(s.CleanedUnits+s.RemainingDirt));
        Ui.Text(new Rect(24,131,240,78),"桶 "+s.BucketUsed+" / "+s.BucketCapacity+"\n普通料 "+s.Ordinary+"  ·  可转料 "+s.Convertible+"\n清洁剂 "+s.Detergent+" / "+Rules.DetergentCapacity);
        Ui.Card(new Rect(16,251,256,105),"目标 ("+(targetX+1)+","+(targetY+1)+")");var cell=s.Cells[targetY*Rules.Size+targetX];
        Ui.Text(new Rect(24,283,240,63),Rules.DirtName(cell.Remaining==0?DirtKind.None:cell.Dirt)+" · 余量 "+cell.Remaining+"\n刷头 "+(s.Brush==BrushKind.Narrow?"窄刷":"广刷")+"  滤芯 "+(s.FilterEnabled?"开":"关")+" / "+s.FilterChargesRemaining+"次");
        Ui.Card(new Rect(16,371,256,174),"手上的刷头");
        Ui.Text(new Rect(24,407,238,125),pointerHint+"\n污物按住左键，顽渍可点右键喷剂。Shift 点邻格移过去。");
        Ui.Card(new Rect(16,558,256,140),"补给与回收");
        Ui.Caption(new Rect(24,594,237,92),"回到左前角换头或卖料。\n1 / 2 换刷头，T 开关滤芯，V 制剂。\nTab 查看配置和其余操作。");
        Ui.Box(new Rect(288,639,976,65),Ui.Cream);Ui.Text(new Rect(300,643,950,31),notice);Ui.Caption(new Rect(300,675,950,25),"F6保存 · F9恢复 · R重试 · H事件复盘 · M音乐 · F5截图 · Esc退出");
        if(s.Phase==Phase.Finished){Ui.Card(new Rect(465,300,650,175),s.Outcome==RoundOutcome.Completed?"房间清洁完成":"本轮结束 · 查看未完成原因");Ui.Text(new Rect(483,345,615,87),"清洁 "+s.CleanedUnits+"单位，剩余 "+s.RemainingDirt+"；普通/可转料出售 "+s.SoldOrdinary+" / "+s.SoldConvertible+"。\n转换 "+s.Conversions+"次，用剂 "+s.DetergentUsed+"，剩余现金 "+s.Wallet+"。H复盘，R重试。");}
        GUI.enabled=true;
        if(history){Ui.Card(new Rect(340,155,875,470),"最近事件 · H或Esc关闭");if(Ui.Action(new Rect(966,163,231,29),historyMoves?"含路线 Y":"仅关键 Y"))historyMoves=!historyMoves;var events=s.Events.Where(e=>historyMoves||e.Kind!=EventKind.Moved).ToArray();int start=Math.Max(0,events.Length-10);for(int i=start;i<events.Length;i++){var e=events[i];Ui.Caption(new Rect(355,199+(i-start)*36,845,34),"行动"+e.ActionIndex+" · ("+(e.X+1)+","+(e.Y+1)+") · "+e.Reason);}if(events.Length==0)Ui.Text(new Rect(355,204,830,45),"尚无清洁/转换/工具事件。");}
        if(help)
        {
            Ui.Card(new Rect(312,148,922,478),"清洁手册   /   Tab 返回");
            Ui.Text(new Rect(332,195,880,295),"WASD 移动。点相邻净地砖走过去，Shift 点相邻污砖也能移动。\n指向身旁一格的污物，按住左键吸碎屑或擦水渍、顽渍。松手停刷；右键喷清洁剂。\n箭头选格，空格吸料、F 擦洗、G 喷剂。窄刷精取，广刷覆盖十字。\n左前补给点：E 出售，X / Z 丢弃普通料 / 可转料，Q 付费补耐久，1 / 2 换头。\nT 开关滤芯，V 将 "+Rules.RecipeInput+" 份可转料制成一剂，剩余额度和槽位决定能否制剂。\nF6 存、F9 读、R 重开；H 查看行动记录。下方选择会重新布置房间。");
            if(Ui.Action(new Rect(336,530,202,40),"重开 · 小桶")){Reset(layout,Rules.SmallBucketCapacity);help=false;}
            if(Ui.Action(new Rect(550,530,202,40),"重开 · 大桶")){Reset(layout,Rules.LargeBucketCapacity);help=false;}
            if(Ui.Action(new Rect(764,530,202,40),"重开 · 近区")){Reset(LayoutKind.Compact,capacity);help=false;}
            if(Ui.Action(new Rect(978,530,202,40),"重开 · 远区")){Reset(LayoutKind.Separated,capacity);help=false;}
        }
        if(quit){Ui.Card(new Rect(435,260,540,218),"保存并退出？");Ui.Text(new Rect(451,305,505,85),"保存失败会保留窗口，可返回重试。Esc取消。\n"+notice);if(Ui.Action(new Rect(455,408,230,42),"保存并退出")){if(Save())Application.Quit();}if(Ui.Action(new Rect(705,408,240,42),"返回"))quit=false;}
    }
}
}
