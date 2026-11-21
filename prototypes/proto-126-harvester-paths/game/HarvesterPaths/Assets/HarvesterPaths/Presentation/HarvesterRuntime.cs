using System;
using System.IO;
using System.Linq;
using UnityEngine;
using PrototypeKit;
namespace HarvesterPaths {
public sealed class HarvesterRuntime:MonoBehaviour {
    Session session;HarvesterSceneView scene;Camera camera;SoundBank sounds;CheckpointStore<RoundSnapshot> saves;
    int selectedX=3,selectedY=1,amount=1,lastFrame=-1;ModuleKind draftModule;bool help,history,showMoves,quit;
    string actionHint;
    int pressedButton=-1;
    HarvesterCellPick pressedTarget;
    Vector2 pressPoint, lastPointer;
    string notice="车头朝右。点割台前的金色麦子，割完就能沿着麦茬往前开。";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Bootstrap(){if(FindObjectOfType<HarvesterRuntime>()==null)new GameObject("Harvester Paths Runtime").AddComponent<HarvesterRuntime>();}
    void Start(){session=Session.CreatePrototype();bool practice=Environment.GetCommandLineArgs().Contains("-harvestPractice");saves=new CheckpointStore<RoundSnapshot>(Path.Combine(Application.persistentDataPath,practice?"field-practice":"checkpoints"));camera=new GameObject("Field Camera").AddComponent<Camera>();camera.rect=new Rect(.225f,.14f,.775f,.66f);camera.gameObject.AddComponent<AudioListener>();scene=gameObject.AddComponent<HarvesterSceneView>();scene.Build(camera);sounds=gameObject.AddComponent<SoundBank>();sounds.Initialize();gameObject.AddComponent<DiagnosticCapture>().Initialize(camera,"HarvesterPaths");Debug.Log("PLAYER_READY project=126 rules="+Rules.Version+" font="+(Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular")!=null));}
    bool Claim(){if(lastFrame==Time.frameCount)return false;lastFrame=Time.frameCount;return true;}
    void Update(){
        if(Input.GetKeyDown(KeyCode.F5))ScreenCapture.CaptureScreenshot(Path.Combine(Application.persistentDataPath,"player-window.png"));
        if(Input.GetKeyDown(KeyCode.Escape)){CancelPointer();if(quit)quit=false;else if(help)help=false;else if(history)history=false;else quit=true;return;}
        if(quit)return;if(Input.GetKeyDown(KeyCode.Tab)){CancelPointer();help=!help;history=false;}if(Input.GetKeyDown(KeyCode.H)){CancelPointer();history=!history;help=false;}if(history&&Input.GetKeyDown(KeyCode.Y))showMoves=!showMoves;if(help||history)return;
        if(Input.GetKeyDown(KeyCode.F6)){Save();return;}if(Input.GetKeyDown(KeyCode.F9)){Load();return;}if(Input.GetKeyDown(KeyCode.R)){Retry();return;}if(Input.GetKeyDown(KeyCode.M))sounds.SetMusic(!sounds.MusicEnabled);
        for(int i=0;i<4;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))draftModule=(ModuleKind)i;
        if(Input.GetKeyDown(KeyCode.I))selectedY=Math.Min(Rules.Height-1,selectedY+1);if(Input.GetKeyDown(KeyCode.K))selectedY=Math.Max(0,selectedY-1);if(Input.GetKeyDown(KeyCode.J))selectedX=Math.Max(0,selectedX-1);if(Input.GetKeyDown(KeyCode.L))selectedX=Math.Min(Rules.Width-1,selectedX+1);
        if(Input.GetKeyDown(KeyCode.Z))amount=Math.Max(1,amount-1);if(Input.GetKeyDown(KeyCode.X))amount=Math.Min(Rules.BoxCapacity,amount+1);
        if(Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.UpArrow))Execute(()=>session.MoveForward());if(Input.GetKeyDown(KeyCode.Q)||Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow))Execute(()=>session.Turn(-1));if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow))Execute(()=>session.Turn(1));
        if(Input.GetKeyDown(KeyCode.Space))Execute(()=>session.Harvest());if(Input.GetKeyDown(KeyCode.C))Execute(()=>session.ConvertStraw());if(Input.GetKeyDown(KeyCode.P))Execute(()=>session.Pave(selectedX,selectedY));if(Input.GetKeyDown(KeyCode.Return))Execute(()=>session.Deliver(amount));if(Input.GetKeyDown(KeyCode.U))Execute(()=>session.UnloadStraw(amount));if(Input.GetKeyDown(KeyCode.F))Execute(()=>session.Refuel());if(Input.GetKeyDown(KeyCode.N))Continue();
        HandleFieldPointer();
    }
    void CancelPointer(){pressedTarget=null;pressedButton=-1;actionHint=null;}
    void OnApplicationFocus(bool focus){if(!focus)CancelPointer();}
    void HandleFieldPointer(){
        int down=Input.GetMouseButtonDown(1)?1:Input.GetMouseButtonDown(0)?0:-1;
        int up=Input.GetMouseButtonUp(1)?1:Input.GetMouseButtonUp(0)?0:-1;
        ProcessFieldPointer(Input.mousePosition,down,up,Input.mouseScrollDelta.y);
    }
    public void ProcessFieldPointer(Vector2 position,int down,int up,float scroll){
        var pick=scene.Pick(position);
        if(pick!=null && pick.Fixture==FieldFixture.Cell && position!=lastPointer){
            selectedX=pick.X;selectedY=pick.Y;
        }
        lastPointer=position;
        if(pick!=null && (pick.Fixture==FieldFixture.StrawRack || pick.Fixture==FieldFixture.GrainBarn)){
            int delta=Math.Sign(scroll);
            amount=Mathf.Clamp(amount+delta,1,Rules.BoxCapacity);
        }
        actionHint=Describe(pick);
        if(down==0 || down==1){
            pressedButton=down;pressPoint=position;pressedTarget=pick;
        }
        if(pressedButton<0 || up!=pressedButton)return;
        bool secondary=pressedButton==1;
        bool click=pick!=null && pick==pressedTarget && Vector2.Distance(position,pressPoint)<=Mathf.Max(10,Screen.height*.017f);
        CancelPointer();
        if(click)Activate(pick,secondary);
    }
    string Describe(HarvesterCellPick pick){
        if(pick==null)return null;
        switch(pick.Fixture){
            case FieldFixture.GrainBarn:return "粮仓  ·  左键交 "+amount+" 粮，滚轮调数量";
            case FieldFixture.StrawRack:return "秸秆垛  ·  左键卸 "+amount+" 秸秆，滚轮调数量";
            case FieldFixture.FuelPump:return "油泵  ·  左键花 "+Rules.RefuelPrice+" 元加满油";
            case FieldFixture.Module:return Rules.ModuleName(pick.Module)+"  ·  点击预选，再点一次换回基础机";
            case FieldFixture.Vehicle:return "收割机  ·  右键把 "+Rules.ConvertStrawAmount+" 车载秸秆转为燃油";
            default:
                string primary;
                switch(session.FieldAction(pick.X,pick.Y,false)){
                    case FieldIntent.Drive:primary="左键向前开一格";break;
                    case FieldIntent.Harvest:primary="左键收割";break;
                    case FieldIntent.TurnLeft:primary="左键车头左转";break;
                    case FieldIntent.TurnRight:primary="左键车头右转";break;
                    default:primary="点车头前方作业，点车旁转向";break;
                }
                if(session.FieldAction(pick.X,pick.Y,true)==FieldIntent.Pave)primary+="  ·  右键铺路";
                return "田块 ("+(pick.X+1)+", "+(pick.Y+1)+")  ·  "+primary;
        }
    }
    void Activate(HarvesterCellPick pick,bool secondary){
        if(!secondary){
            switch(pick.Fixture){
                case FieldFixture.GrainBarn:Execute(()=>session.Deliver(amount));return;
                case FieldFixture.StrawRack:Execute(()=>session.UnloadStraw(amount));return;
                case FieldFixture.FuelPump:Execute(()=>session.Refuel());return;
                case FieldFixture.Module:
                    draftModule=draftModule==pick.Module?ModuleKind.None:pick.Module;
                    notice="预选"+Rules.ModuleName(draftModule)+"，开局或换轮时装车。";return;
            }
        }
        if(pick.Fixture!=FieldFixture.Cell && pick.Fixture!=FieldFixture.Vehicle)return;
        switch(session.FieldAction(pick.X,pick.Y,secondary)){
            case FieldIntent.Drive:Execute(()=>session.MoveForward());break;
            case FieldIntent.Harvest:Execute(()=>session.Harvest());break;
            case FieldIntent.TurnLeft:Execute(()=>session.Turn(-1));break;
            case FieldIntent.TurnRight:Execute(()=>session.Turn(1));break;
            case FieldIntent.Pave:Execute(()=>session.Pave(pick.X,pick.Y));break;
            case FieldIntent.Convert:Execute(()=>session.ConvertStraw());break;
        }
    }
    void LateUpdate(){if(session!=null)scene.Render(session,selectedX,selectedY);}
    void Execute(Func<CommandResult> command){if(!Claim())return;int oldWallet=session.State.Wallet;var r=command();notice=r.Reason;if(r.Success&&!r.AlreadyApplied){sounds.Play(session.State.Outcome==RoundOutcome.Failed?"miss":session.State.Wallet>oldWallet||session.State.Outcome==RoundOutcome.Completed?"cash":"ui_confirm");Save(false);}else if(!r.Success)sounds.Play("miss");var s=session.State;Debug.Log("GAME_COMMAND project=126 ok="+r.Success+" round="+s.RoundIndex+" actions="+s.ActionsRemaining+" fuel="+s.Vehicle.Fuel+" grain="+s.Vehicle.Grain+" straw="+s.Vehicle.Straw+" delivered="+s.DeliveredTotal+" reason="+r.Reason);}
    void Continue(){Execute(()=>session.ContinueRound(draftModule));}
    bool Save(bool show=true){bool ok=saves.Save(session.ExportSnapshot(),s=>Session.ValidateSnapshot(s,out _),out var message);if(show||!ok)notice=message;Debug.Log("SAVE_CHECKPOINT project=126 ok="+ok+" round="+session.State.RoundIndex);return ok;}
    void Load(){if(!Claim())return;if(saves.TryLoad(s=>Session.ValidateSnapshot(s,out _),out var snapshot,out var message)&&Session.TryRestore(snapshot,out var restored,out _))session=restored;notice=message;Debug.Log("LOAD_CHECKPOINT project=126 round="+session.State.RoundIndex+" message="+message);}
    void Retry(){if(!Claim())return;session=session.Retry();ResetSelection();notice="按原始首轮模块重试三轮。首个合法动作前可F9回旧安全点，之后自动保存更新。";}
    void NewCampaign(){if(!Claim())return;session=Session.CreatePrototype(draftModule);ResetSelection();notice="新试验田已选首轮模块，余下两轮仍在轮界选择。首个合法动作前可F9恢复旧安全点。";}
    void ResetSelection(){CancelPointer();selectedX=3;selectedY=1;amount=1;}
    static string Cost(ActionPreview p){return p.ActionCost+"行动 / "+p.FuelCost+"油";}
    void OnGUI(){if(session==null)return;Ui.Begin();var s=session.State;var v=s.Vehicle;GUI.enabled=!(help||history||quit);
        Ui.Box(new Rect(0,0,1280,84),Ui.Ink);GUI.Label(new Rect(24,12,620,42),"收割机路径规划 / 清晨试验田",Ui.Title);GUI.Label(new Rect(654,18,610,38),"第"+s.RoundIndex+"轮 · 行动 "+s.ActionsRemaining+" · 油 "+v.Fuel,Ui.Title);
        Ui.Card(new Rect(16,98,256,153),"订单与共享货箱");Ui.Text(new Rect(24,132,240,114),"本轮粮 "+s.DeliveredThisRound+" / "+s.Goal+" · 总交 "+s.DeliveredTotal+"\n粮 "+v.Grain+" + 秸秆 "+v.Straw+" / "+v.Capacity+"\n仓存秸秆 "+s.StoredStraw+" · 现金 "+s.Wallet+"\n"+Rules.ModuleName(v.Module)+" · 朝"+Rules.DirectionName(v.Facing));
        var harvest=session.PreviewHarvest();Ui.Card(new Rect(16,265,256,119),"割台预告");Ui.Caption(new Rect(24,300,240,80),"Space收割：产粮 "+harvest.GrainProduced+" / 秸秆 "+harvest.StrawProduced+"\n需箱格 "+harvest.SpaceRequired+" · "+Cost(harvest)+"\n"+harvest.Reason);
        bool between=s.Phase==Phase.RoundComplete;
        Ui.Card(new Rect(16,397,256,243),between?"本轮交足了":"下田作业");
        Ui.Text(new Rect(26,435,233,201),between?"余下 "+s.ActionsRemaining+" 行动可留在粮仓卸秆、补油。\n\n点田外的机具预选模块，再按 N 领取下轮订单。":"点车头前的麦子收割，再点麦茬前进。\n点车身左、右邻格转向。\n\n右键车身转油，右键相邻泥地铺路。\n回到仓位后点粮仓、秸秆垛或油泵。");
        if(Ui.Action(new Rect(24,656,232,34),"操作与规则  Tab")){CancelPointer();help=true;}
        Ui.Box(new Rect(288,93,615,43),Ui.Cream);
        Ui.Caption(new Rect(300,97,590,31),"预选机具  "+Rules.ModuleName(draftModule)+"  ·  点田外样机或按 1–4，开局或换轮时装车");
        if(Ui.Action(new Rect(924,94,161,33),"新三轮 · 当前模块"))NewCampaign();if(Ui.Action(new Rect(1094,94,167,33),"下一轮 N",session.PreviewContinueRound(draftModule).Legal))Continue();
        Ui.Box(new Rect(288,639,976,65),Ui.Cream);Ui.Text(new Rect(300,643,950,31),notice);Ui.Caption(new Rect(300,675,950,25),actionHint??"W 前进 · A/D 转向 · 空格收割 · H 事件 · Tab 规则 · Esc 菜单");
        if(s.Phase==Phase.Finished){Ui.Card(new Rect(506,292,659,184),s.Outcome==RoundOutcome.Completed?"三轮订单完成":"行动截止 · 本次结束");Ui.Text(new Rect(522,337,625,116),"总交粮 "+s.DeliveredTotal+"，现金 "+s.Wallet+"，余油 "+v.Fuel+"。\n剩余作物 "+s.RemainingCrops+"，转油耗秆 "+s.ConvertedStraw+"，铺路耗秆 "+s.PavedStraw+"。\nH查看三轮真实变化，R原模块重试。");}
        GUI.enabled=true;
        if(history){Ui.Card(new Rect(340,155,875,470),"最近事件 · H关闭");if(Ui.Action(new Rect(966,163,231,29),showMoves?"含移动 Y":"仅关键 Y"))showMoves=!showMoves;var es=s.Events.Where(e=>showMoves||(e.Kind!=EventKind.Moved&&e.Kind!=EventKind.Turned)).ToArray();int start=Math.Max(0,es.Length-10);for(int i=start;i<es.Length;i++)Ui.Caption(new Rect(355,199+(i-start)*36,845,34),"轮"+es[i].RoundIndex+" 动作"+es[i].ActionIndex+" · 量"+es[i].Amount+" · 行动−"+es[i].ActionCost+" 油−"+es[i].FuelCost+" · "+es[i].Reason);}
        if(help){Ui.Card(new Rect(340,155,875,470),"清晨作业规则");Ui.Text(new Rect(358,199,835,397),"W/上箭头前进，Q/E转向；先Space收割前格，收过的地永久变普通地。\n普通地"+Rules.MoveActionCost+"行动/"+Rules.MoveFuelCost+"油，泥地"+Rules.MudActionCost+"行动/"+Rules.MudFuelCost+"油；大箱每步另加1油。\n作物每格一次产1粮+1秸秆，共用货箱。整次收割装不下则拒绝，不丢产物。\n"+Rules.ModuleName(ModuleKind.None)+"箱"+Rules.BaseCapacity+"；滚轮箱"+Rules.RollerCapacity+"降低泥耗；大箱"+Rules.BoxCapacity+"，每步多1油。\n宽切头覆盖前方三格，收割"+Rules.WideHarvestActionCost+"行动/"+Rules.WideHarvestFuelCost+"油，转向"+Rules.WideTurnActionCost+"行动/"+Rules.WideTurnFuelCost+"油。\nC用"+Rules.ConvertStrawAmount+"车内秸秆转至多"+Rules.ConvertFuelAmount+"油；P用"+Rules.PaveStrawAmount+"车内秸秆铺相邻泥。\n鼠标/IJKL选格，Z/X改交粮/卸秆数量；Enter交粮每份"+Rules.GrainPrice+"元，U卸秆入仓。\n仓存秸秆在本切片不取回，不能当车上燃料；F在仓库用"+Rules.RefuelPrice+"元补满油。\n上述操作各按预告扣行动；补油/转油绝不加行动预算，油为0也不直接判输。\n三轮交粮目标3/3/4；达标后先用旧余量维护，再N换轮，1–4只在轮界选模块。\n最后一笔交粮先判成功再判行动截止；非法命令不扣资源。\nF6/F9保存恢复完整三轮；Tab/H只读，R原配置重试，Esc保存退出。");}
        if((help||history)&&Ui.Action(new Rect(1040,574,153,36),"回到农田")){help=false;history=false;CancelPointer();}
        if(quit){Ui.Card(new Rect(435,260,540,218),"保存并退出？");Ui.Text(new Rect(451,305,505,85),"保存失败保留窗口，Esc取消。\n"+notice);if(Ui.Action(new Rect(455,408,230,42),"保存并退出")){if(Save())Application.Quit();}if(Ui.Action(new Rect(705,408,240,42),"返回"))quit=false;}
    }
}}
