using System;
using RingToss.Application;
using RingToss.Core;
using UnityEngine;

namespace RingToss.Presentation
{
    public sealed partial class PrototypeRuntime
    {
        static readonly Color Slate=new Color(.065f,.11f,.13f,.94f), Cream=new Color(1,.94f,.78f),
            Gold=new Color(1,.79f,.43f), Jade=new Color(.55f,.92f,.79f);
        GUIStyle bodyStyle, headingStyle, smallStyle;
        static Rect MenuRect => new Rect(1178,14,86,42);
        static float UiScale => Math.Min(Screen.width/Width,Screen.height/Height);
        static Vector2 PaperPoint(Vector2 p)
        {
            float k=UiScale;
            return new Vector2((p.x-(Screen.width-Width*k)/2)/k,(Screen.height-p.y-(Screen.height-Height*k)/2)/k);
        }
        static bool HudTop(Vector2 p) => MenuRect.Contains(PaperPoint(p));
        GUIStyle TextStyle(int size)
        {
            var style=new GUIStyle{font=font,fontSize=size,wordWrap=true,alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
            return style;
        }
        static void Box(Rect r,Color tint)
        {
            var c=GUI.color; GUI.color=tint; GUI.DrawTexture(r,Texture2D.whiteTexture); GUI.color=c;
        }
        void Text(Rect r,string s,Color tint,GUIStyle style)
        { style.normal.textColor=tint; GUI.Label(r,s,style); }
        bool Button(Rect r,string caption)
        {
            Box(r,r.Contains(Event.current.mousePosition)?new Color(.27f,.37f,.37f):new Color(.17f,.25f,.26f));
            Text(new Rect(r.x+12,r.y,r.width-20,r.height),caption,Cream,bodyStyle);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void OnGUI()
        {
            if(session==null) return;
            MouseEdge(Event.current);
            if(bodyStyle==null){bodyStyle=TextStyle(19);headingStyle=TextStyle(29);smallStyle=TextStyle(16);}
            if(Event.current.type==EventType.KeyDown || Event.current.type==EventType.KeyUp) Event.current.Use();
            float s=UiScale;
            var saved=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-Width*s)/2,(Screen.height-Height*s)/2,0),Quaternion.identity,new Vector3(s,s,1));
            Box(new Rect(16,14,226,54),Slate);Box(new Rect(16,14,5,54),Gold);
            Text(new Rect(32,18,203,47),"桥头 · 套圈摊",Cream,headingStyle);
            Box(new Rect(700,14,470,42),Slate);
            Text(new Rect(716,14,208,42),"回款  "+session.StageReceipts+" / "+session.Target,Gold,bodyStyle);
            Text(new Rect(917,14,134,42),"钱包  "+session.Wallet,Cream,bodyStyle);
            Text(new Rect(1055,14,110,42),"余圈  "+session.RingsRemaining,Jade,bodyStyle);
            if(!Modal && Button(MenuRect,"账本")) { CancelGrip(); paused=true; }
            DrawCaption();
            if(Modal) DrawModal();
            GUI.matrix=saved;
        }
        void DrawCaption()
        {
            string main,sub;
            int pending=Pending;
            if(replay!=null){main="回看上一圈";sub="这段轨迹来自上一次出手。";}
            else if(pending>=0)
            {
                var o=session.Slots[pending];
                main="套中"+StallSceneView.PrizeName(o)+"   ·   拖进收购篮  +"+o.PrizeValue+" 元";
                sub="也可以轻点奖品，在原位改成"+Kind(o)+"。";
                if(session.AssistedHits==1 && LastWasTrick()) sub+="   花活头彩已返一圈。";
            }
            else if(Busy){main="圈已出手";sub="看它从哪里落下。";}
            else if(grip==Grip.Throw || grip==Grip.Keys)
            {
                main="拉远一点，圈就抛远一点   ·   松手出圈";
                sub=TouchDevice?"影圈是无机关时的落点。横移手指调抛角，两指触屏取消。":"绿色影圈是无机关时的落点。右键或 Esc 可松开重来。";
            }
            else if(session.RingsRemaining==0)
            {
                main="圈用完了   ·   点收购篮结账";sub=session.CanBuyRescue?"账本里可花 "+Rules.RescuePrice+" 元补两圈。":"在账本里选「收摊结账」。";
            }
            else if(IsMechanism(Selected))
            {
                var o=session.Slots[Selected];
                main=Kind(o)+(o.Enabled?" · 已开启":" · 已关闭")+"   耐久 "+o.Durability+"    调整剩 "+session.AdjustmentsRemaining+" 次";
                sub=(TouchDevice?"轻点转向，长按开关。":"滚轮转向，右键开关。")+"拖到空位换位，拖进篮子回收 "+(o.PrizeValue/2)+" 元。";
            }
            else
            {
                main="指向奖品，按住左键往下拉，松手抛圈";
                sub="滚轮调抛角   "+elevation+"°       首次借风或反弹套中，返一只圈。";
                if(TouchDevice) { main="指向奖品，按住往下拉，抬指抛圈"; sub="横移手指调抛角   "+elevation+"°       首次借风或反弹套中，返一只圈。"; }
            }
            if(pending<0 && grip==Grip.None && !Busy && Time.unscaledTime<noticeUntil) sub=notice;
            Box(new Rect(16,638,810,67),Slate);Box(new Rect(16,638,4,67),Jade);
            Text(new Rect(31,641,785,32),main,Cream,bodyStyle);
            Text(new Rect(31,675,785,23),sub,Jade,smallStyle);
        }
        bool LastWasTrick()
        {
            if(session.LastFlight3D==null)return false;
            foreach(var e in session.LastFlight3D.Events)
                if(e.Kind==PhysicsEventKind.BoardBounce || e.Kind==PhysicsEventKind.FanImpulse)return true;
            return false;
        }
        void DrawModal()
        {
            Box(new Rect(0,0,Width,Height),new Color(.02f,.04f,.05f,.65f));
            Box(new Rect(310,154,660,408),Slate);Box(new Rect(310,154,660,5),Gold);
            Rect head=new Rect(341,179,590,56), info=new Rect(341,249,592,133);
            Rect left=new Rect(342,477,262,49),right=new Rect(619,477,318,49);
            if(confirmRestart || confirmEnd)
            {
                Text(head,confirmRestart?"重新摆这一摊？":"现在收摊？",Gold,headingStyle);
                Text(info,confirmRestart?"本摊圈数、回款和机关将重新开始。":
                    "回款 "+session.StageReceipts+" / "+session.Target+" 元，手上还有 "+session.RingsRemaining+" 只圈。",Cream,bodyStyle);
                if(Button(left,"返回摊位")) { paused=confirmEnd=confirmRestart=false; }
                if(Button(right,confirmRestart?"重新摆摊  Enter":"收摊结账  Enter"))
                { if(confirmRestart) NewStall(); else EndStall(); }
            }
            else if(session.Phase==StagePhase.Ended)
            {
                Text(head,session.IsSuccess?"达标收摊":"收摊 · 回款未达标",Gold,headingStyle);
                Text(info,"本摊回款   "+session.StageReceipts+" / "+session.Target+" 元\n投了 "+session.LastThrowNumber+" 圈，最好连续套中 "+session.LongestStreak+" 次。\n借机关套中 "+session.AssistedHits+" 次。",Cream,bodyStyle);
                if(Button(left,"退出游戏")) UnityEngine.Application.Quit();
                if(Button(right,"再摆一摊   Enter")) NewStall();
            }
            else if(help)
            {
                Text(head,"摊主的手记",Gold,headingStyle);
                Text(new Rect(341,246,598,212),
                    TouchDevice ? "按住圈口向下拖，抬指抛圈。影圈估算未借力的落点。横移手指调角度，两指触屏取消。\n套中后把奖品拖进收购篮，或轻点原物改成机关。轻点机关转向，长按开关，拖到空位换位。每摊可调整两次。\n点收购篮或右上角的账本补圈、回看或结账。" :
                    "瞄准奖品的圈口。按住左键往下拉，影圈对准圈口时松手。影圈显示未借力的落点。\n套中后把奖品拖进收购篮，或轻点改成机关。滚轮转向，右键开关，拖动换位。按住 Shift 可越过机关瞄准。\n1–6 定向，方向键微调，按住空格再松开。C 兑现，R 改造，V 回看，B 补圈，回车结账。",Cream,bodyStyle);
                if(Button(right,"回到摊前   Enter")) { help=false; paused=false; }
            }
            else
            {
                Text(head,"摊主账本",Gold,headingStyle);
                Text(new Rect(341,236,602,42),"本摊回款 "+session.StageReceipts+" / "+session.Target+" 元    ·    余圈 "+session.RingsRemaining,Cream,bodyStyle);
                if(Button(new Rect(342,290,183,42),"玩法与键位")) help=true;
                if(Button(new Rect(535,290,190,42),muted?"打开声音":"静音")) muted=!muted;
                if(Button(new Rect(735,290,201,42),slow?"恢复常速":"放慢飞行")) slow=!slow;
                if(!Busy && Pending<0)
                {
                    if(Button(new Rect(342,347,183,42),"收摊结账")) { confirmEnd=true; paused=false; }
                    if(session.CanBuyRescue && Button(new Rect(535,347,190,42),"18 元补两圈")) Buy();
                    if(session.LastFlight3D!=null && Button(new Rect(735,347,201,42),"回看上一圈")) Replay();
                }
                if(Button(new Rect(342,408,183,42),"重新摆摊")) { confirmRestart=true; paused=false; }
                if(Button(left,"退出游戏")) UnityEngine.Application.Quit();
                if(Button(right,"回到摊前   Enter")) paused=false;
            }
        }
    }
}
