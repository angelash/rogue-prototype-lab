using System;
using System.Collections.Generic;
using RingToss.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RingToss.Presentation
{
    // Only the domain flight can award a prize. These proxies are for handling stock on the mat.
    public sealed partial class StallSceneView
    {
        public Camera Camera { get; private set; }
        public Vector3 BasketPosition { get { return new Vector3(-2.98f, .49f, 2.62f); } }
        static readonly string[] Models = {"tin_pinwheel","lucky_cat","enamel_kettle","alarm_clock","fan","radio"};
        static readonly string[] Names = {"铁皮风车","招财猫","搪瓷壶","双铃闹钟","老台扇","收音机"};
        static readonly Vector2 MatSize = new Vector2(5.10f,4.90f);
        static readonly Vector3 MatCenter = new Vector3(0,.035f,4.50f);
        readonly Transform[] slots = new Transform[6], goods = new Transform[6], highlights = new Transform[6];
        readonly SlotObject[] displayed = new SlotObject[6];
        readonly Transform[] fanStreamers = new Transform[6];
        readonly Dictionary<string,Material> paints = new Dictionary<string,Material>();
        readonly Dictionary<string,GameObject> models = new Dictionary<string,GameObject>();
        readonly Font font;
        Transform ring, handRig, landingGuide, basketGlow, basketSign;
        Transform dragCopy;
        int dragIndex = -1;
        bool guideVisible, choosing;
        float draw;
        Vector3 guide;
        LineRenderer trail;
        Mesh loop, stationHoop, catchRing;
        Material jade, brass, lacquer, darkWood, ivory, ink;

        public StallSceneView(Font uiFont)
        {
            font=uiFont;
            QualitySettings.antiAliasing=4;
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowResolution=ShadowResolution.High;
            QualitySettings.shadowDistance=30;
            QualitySettings.pixelLightCount=6;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.42f,.51f,.66f);
            RenderSettings.ambientEquatorColor=new Color(.27f,.34f,.43f);
            RenderSettings.ambientGroundColor=new Color(.24f,.23f,.26f);
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.13f,.21f,.29f);
            RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.022f;
            var cam=new GameObject("Player at the throwing line");
            Camera=cam.AddComponent<Camera>();
            Camera.transform.position=new Vector3(.70f,3.98f,-2.94f);
            Camera.transform.LookAt(new Vector3(-.10f,.18f,3.90f));
            Camera.fieldOfView=45; Camera.nearClipPlane=.1f; Camera.farClipPlane=75;
            Camera.clearFlags=CameraClearFlags.SolidColor; Camera.backgroundColor=RenderSettings.fogColor;
            cam.AddComponent<AudioListener>();
            var key=new GameObject("Early evening softbox").AddComponent<Light>();
            key.type=LightType.Directional; key.intensity=.79f; key.color=new Color(.82f,.87f,1);
            key.transform.rotation=Quaternion.Euler(48,-32,0); key.shadows=LightShadows.Soft; key.shadowStrength=.64f;
            key.shadowBias=.035f;
            jade=Paint("Celadon",new Color(.19f,.73f,.66f),.13f);
            brass=Paint("Honey brass",new Color(.99f,.72f,.29f),.20f);
            lacquer=Paint("Oxide lacquer",new Color(.68f,.23f,.18f));
            darkWood=Paint("Oiled wood",new Color(.26f,.15f,.10f));
            ivory=Paint("Butter paper",new Color(.97f,.87f,.66f));
            ink=Paint("Midnight enamel",new Color(.07f,.19f,.22f),.08f);
            foreach(string id in Models) models[id]=Resources.Load<GameObject>("Models/"+id);
            models["buyback_basket"]=Resources.Load<GameObject>("Models/buyback_basket");
            loop=MakeRing((float)Rules.InnerRadius,.028f);
            stationHoop=MakeRing(.46f,.012f);
            catchRing=MakeRing((float)Rules3D.AcceptRadius,.008f);
            BuildMarket();
            var paintedRing=Paint("Worn rattan",new Color(.95f,.62f,.24f),.07f);
            ring=MeshObject("Playing hoop",loop,paintedRing,Vector3.zero);
            for (int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f, radius=(float)Rules.InnerRadius+.028f;
                var wrap=Shape("Dyed binding",PrimitiveType.Sphere,new Vector3(radius*Mathf.Cos(a),0,radius*Mathf.Sin(a)),
                    new Vector3(.074f,.065f,.112f),i%2==0 ? jade : lacquer,ring);
                wrap.localRotation=Quaternion.Euler(0,-i*90,0);
            }
            handRig=New("Worker holding hoop",null,Vector3.zero);
            BuildHand(handRig);
            trail=New("Flight trace",null,Vector3.zero).gameObject.AddComponent<LineRenderer>();
            trail.material=new Material(Shader.Find("Sprites/Default")); trail.useWorldSpace=true;
            trail.startColor=new Color(.87f,.89f,.72f,.30f); trail.endColor=new Color(1,.83f,.38f,.8f);
            trail.startWidth=.014f; trail.endWidth=.022f;
            trail.shadowCastingMode=ShadowCastingMode.Off; trail.receiveShadows=false;
            landingGuide=MeshObject("Ring crossing estimate",loop,Glow("Aim teal",new Color(.18f,.98f,.81f)),Vector3.zero);
            for(int i=0;i<slots.Length;i++)
            {
                var center=Rules3D.SlotPosition(i);
                slots[i]=New("Market slot "+(i+1),null,new Vector3((float)center.X,0,(float)center.Z));
                Shape("Bamboo display mat",PrimitiveType.Cylinder,new Vector3(0,.063f,0),new Vector3(.91f,.026f,.91f),ivory,slots[i]);
                Shape("Indigo printed pad",PrimitiveType.Cylinder,new Vector3(0,.084f,0),new Vector3(.82f,.009f,.82f),ink,slots[i]);
                highlights[i]=MeshObject("Focused display rim",stationHoop,brass,new Vector3(0,.096f,0),slots[i]);
            }
        }

        static int Style(SlotObject item)
        {
            int suffix=item.Id.LastIndexOf("/S",StringComparison.Ordinal);
            if(suffix>=0 && suffix+2<item.Id.Length)
            {
                int n=item.Id[suffix+2]-'1';
                if(n>=0 && n<Models.Length) return n;
            }
            return item.Kind==ObjectKind.Fan ? 4 : 5;
        }
        public static string PrizeName(SlotObject item) { return item==null ? "空位" : Names[Style(item)]; }

        static Transform New(string name,Transform parent,Vector3 local)
        {
            var t=new GameObject(name).transform; t.SetParent(parent,false); t.localPosition=local; return t;
        }
        Material Paint(string name,Color color,float metallic=0)
        {
            if(paints.TryGetValue(name,out var mat)) return mat;
            mat=new Material(Shader.Find("Standard")){name=name,color=color};
            mat.SetFloat("_Metallic",metallic); mat.SetFloat("_Glossiness",metallic>0?.40f:.20f);
            paints.Add(name,mat); return mat;
        }
        Material Glow(string name,Color color)
        {
            var m=Paint(name,color);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",color*.52f); return m;
        }
        static Transform Shape(string name,PrimitiveType type,Vector3 local,Vector3 size,Material m,Transform parent=null)
        {
            var o=GameObject.CreatePrimitive(type); o.name=name;
            var c=o.GetComponent<Collider>(); c.enabled=false; Object.Destroy(c);
            o.transform.SetParent(parent,false); o.transform.localPosition=local; o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=m; return o.transform;
        }
        static Transform Box(string name,Vector3 p,Vector3 size,Material m,Transform parent=null)
        { return Shape(name,PrimitiveType.Cube,p,size,m,parent); }
        static Transform MeshObject(string name,Mesh mesh,Material m,Vector3 p,Transform parent=null)
        {
            var o=New(name,parent,p);
            o.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            o.gameObject.AddComponent<MeshRenderer>().sharedMaterial=m; return o;
        }
        static Transform Beam(string name,Vector3 a,Vector3 b,float diameter,Material m,Transform parent=null)
        {
            var t=Shape(name,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(diameter,(b-a).magnitude*.5f,diameter),m,parent);
            t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a); return t;
        }
        void Letter(string words,Transform parent,Vector3 p,float characterSize,Color color)
        {
            var t=New(words,parent,p);
            var tm=t.gameObject.AddComponent<TextMesh>();
            tm.font=font; tm.fontSize=56; tm.characterSize=characterSize; tm.text=words;
            tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center; tm.color=color;
            var renderer=t.GetComponent<Renderer>(); renderer.sharedMaterial=font.material;
            renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
        }
        Transform Prop(string key,Transform parent,Vector3 p,float scale)
        {
            if(!models.TryGetValue(key,out var model) || model==null) throw new InvalidOperationException("Missing stall model "+key);
            var t=Object.Instantiate(model,parent).transform;
            t.name=key; t.localPosition=p;
            t.localRotation=Quaternion.Euler(0,180,0)*t.localRotation; t.localScale*=scale;
            return t;
        }

        public int Pick(Vector2 screen)
        {
            var ray=Camera.ScreenPointToRay(screen);
            int picked=-1; float nearest=float.PositiveInfinity;
            for(int i=0;i<slots.Length;i++)
            {
                if(SlotBounds(i).IntersectRay(ray,out float distance)&&distance<nearest) {nearest=distance;picked=i;}
            }
            return picked;
        }
        Bounds SlotBounds(int slot)
        {
            var item=displayed[slot];
            bool fan=item!=null && item.Occupancy!=Occupancy.Prize && item.Kind==ObjectKind.Fan;
            float height=fan?1.90f:.82f;
            return new Bounds(slots[slot].position+Vector3.up*(height*.5f),new Vector3(1.02f,height,1.04f));
        }
        public bool PointsAtSlot(int slot,Vector2 screen) => SlotBounds(slot).IntersectRay(Camera.ScreenPointToRay(screen));
        public bool IsBasket(Vector2 screen)
        {
            return new Bounds(BasketPosition-Vector3.up*.21f,new Vector3(1.32f,.72f,1.03f)).IntersectRay(Camera.ScreenPointToRay(screen));
        }
        public bool TryMatPoint(Vector2 screen,out Vector3 point)
        {
            var ray=Camera.ScreenPointToRay(screen);
            var plane=new Plane(Vector3.up,MatCenter);
            if(!plane.Raycast(ray,out float distance)) {point=Vector3.zero;return false;}
            point=ray.GetPoint(distance);
            var d=point-MatCenter;
            return Mathf.Abs(d.x)<=MatSize.x*.5f && Mathf.Abs(d.z)<=MatSize.y*.5f;
        }
        public bool IsMat(Vector2 screen) { return TryMatPoint(screen,out _); }
        public void SetAimGuide(Vector3 world,bool visible) {guide=world;guideVisible=visible;}
        public void SetInteraction(int dragSlot,Vector2 screen,bool dragging,bool showDisposition,float draw01)
        {
            draw=Mathf.Clamp01(draw01); choosing=showDisposition;
            basketGlow.gameObject.SetActive(showDisposition || dragging);
            basketSign.localScale=Vector3.one*(dragging && IsBasket(screen)?1.16f:1f);
            int target=dragging && dragSlot>=0 && dragSlot<goods.Length && goods[dragSlot]!=null ? dragSlot : -1;
            if(dragIndex!=target)
            {
                if(dragCopy!=null) {dragCopy.gameObject.SetActive(false);Object.Destroy(dragCopy.gameObject);dragCopy=null;}
                if(dragIndex>=0 && goods[dragIndex]!=null) goods[dragIndex].gameObject.SetActive(true);
                dragIndex=target;
                if(target>=0)
                {
                    dragCopy=Object.Instantiate(goods[target].gameObject).transform;
                    goods[target].gameObject.SetActive(false);
                }
            }
            if(dragCopy==null) return;
            var cameraRay=Camera.ScreenPointToRay(screen);
            var plane=new Plane(Vector3.up,Vector3.up*.7f);
            if(plane.Raycast(cameraRay,out float dist)) dragCopy.position=cameraRay.GetPoint(dist);
        }

        public void Render(IReadOnlyList<SlotObject> objects,Vector3 ringPosition,IList<Vector3> points,int selected,
            bool flying,double azimuth,double elevation,double power)
        {
            Camera.fieldOfView=Camera.aspect<1.45f ? Mathf.Rad2Deg*2*Mathf.Atan(Mathf.Tan(22.5f*Mathf.Deg2Rad)*1.45f/Camera.aspect) : 45;
            for(int i=0;i<slots.Length;i++)
            {
                highlights[i].gameObject.SetActive(i==selected);
                var item=objects[i];
                if(!ReferenceEquals(displayed[i],item))
                {
                    if(goods[i]!=null) {goods[i].gameObject.SetActive(false);Object.Destroy(goods[i].gameObject);}
                    goods[i]=null; fanStreamers[i]=null; displayed[i]=item;
                    if(item!=null) BuildGoods(i,item);
                }
                if(fanStreamers[i]!=null && item.Enabled)
                    fanStreamers[i].localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*7+i)*9);
            }
            ring.gameObject.SetActive(!choosing || flying);
            var launch=Rules3D.LaunchPoint;
            var handAt=new Vector3((float)launch.X,(float)launch.Y,(float)launch.Z);
            ring.position=flying?ringPosition:handAt+Vector3.Lerp(new Vector3(.42f,.47f,.10f),new Vector3(.18f,.35f,-.02f),draw);
            ring.rotation=flying ? Quaternion.Euler(6,Time.time*210,5) : Quaternion.Euler(-6-draw*13,(float)azimuth,0);
            handRig.gameObject.SetActive(!flying && !choosing);
            handRig.SetPositionAndRotation(ring.position,ring.rotation);
            trail.positionCount=points.Count;
            for(int i=0;i<points.Count;i++) trail.SetPosition(i,points[i]);
            landingGuide.gameObject.SetActive(guideVisible && !flying && !choosing);
            landingGuide.position=guide;
        }
        void BuildGoods(int i,SlotObject item)
        {
            var root=New("Slot goods",slots[i],Vector3.zero); goods[i]=root;
            if(item.Occupancy==Occupancy.Prize)
            {
                int style=Style(item);
                float[] scales={.85f,.95f,1.15f,1.19f,.96f,1.36f};
                Prop(Models[style],root,new Vector3(0,.097f,0),scales[style]);
                // A small, flush top guide shows the catching plane and leaves the model readable.
                float h=(float)Rules3D.AcceptHeight;
                MeshObject("Catch opening",catchRing,brass,new Vector3(0,h,0),root);
                var tag=New("Price ticket",root,new Vector3(0,.13f,-.47f));
                tag.rotation=Camera.transform.rotation;
                Box("Ticket",Vector3.zero,new Vector3(.37f,.14f,.018f),ivory,tag);
                Letter(item.PrizeValue+"元",tag,new Vector3(0,.003f,-.012f),.023f,ink.color);
            }
            else if(item.Kind==ObjectKind.Fan)
            {
                bool on=item.Enabled && item.Durability>0;
                var edge=on?jade:darkWood;
                Beam("Telescoping foot",new Vector3(0,.09f,0),new Vector3(0,1.49f,0),.085f,edge,root);
                Shape("Stand joint",PrimitiveType.Sphere,new Vector3(0,.9f,0),Vector3.one*.2f,brass,root);
                float center=(float)(Rules3D.FanTop+Rules3D.FanBottom)*.5f;
                var aim=New("Fan jet axis",root,new Vector3(0,center,0));
                var v=Rules3D.MechanismDirection(item.AngleDegrees);
                aim.localRotation=Quaternion.LookRotation(new Vector3((float)v.X,(float)v.Y,(float)v.Z),Vector3.up);
                var body=Prop("fan",aim,new Vector3(0,-.375f,0),1);
                body.localRotation=Quaternion.Euler(0,180,0)*body.localRotation;
                if(on)
                {
                    var ribbons=New("Airflow ribbons",aim,Vector3.zero);fanStreamers[i]=ribbons;
                    for(int k=-1;k<=1;k++)
                    {
                        float x=k*.075f;
                        Beam("Wind silk",new Vector3(x,.02f,.09f),new Vector3(x,.035f,.43f),.025f,jade,ribbons);
                        Beam("Ribbon tip",new Vector3(x,.035f,.43f),new Vector3(x+.025f,.05f,.59f),.017f,ivory,ribbons);
                    }
                }
            }
            else
            {
                float h=(float)Rules3D.AcceptHeight, w=(float)Rules3D.BoardHalfWidth*2, span=(float)Rules3D.BoardHalfSpan*2;
                Beam("Hinge stand",new Vector3(0,.09f,0),new Vector3(0,h,0),.11f,darkWood,root);
                var slope=New("Rebound surface",root,Vector3.up*h);
                slope.localRotation=Quaternion.Euler(-(float)item.AngleDegrees,0,0);
                var top=item.Enabled && item.Durability>0?jade:darkWood;
                Box("Sprung timber",new Vector3(0,-.035f,0),new Vector3(w,.07f,span),darkWood,slope);
                for(int k=0;k<5;k++)
                    Box("Slat",new Vector3((k-2)*w/5,-.012f,0),new Vector3(w/5-.012f,.024f,span),top,slope);
                for(int k=-1;k<=1;k++)
                    Beam("Brass arrowhead",new Vector3(k*.17f,.007f,.08f),new Vector3(0,.007f,.30f),.025f,brass,slope);
            }
        }
        static Mesh MakeRing(float radius,float tube)
        {
            const int major=64,minor=8;
            var vs=new Vector3[major*minor]; var ns=new Vector3[vs.Length]; var tris=new int[vs.Length*6];
            for(int i=0;i<major;i++) for(int j=0;j<minor;j++)
            {
                float a=i*Mathf.PI*2/major,b=j*Mathf.PI*2/minor;
                int n=i*minor+j, next=(i+1)%major*minor+j, up=i*minor+(j+1)%minor, cross=(i+1)%major*minor+(j+1)%minor;
                ns[n]=new Vector3(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b),Mathf.Sin(a)*Mathf.Cos(b));
                vs[n]=new Vector3(Mathf.Cos(a)*(radius+tube),0,Mathf.Sin(a)*(radius+tube))+ns[n]*tube;
                int t=n*6; tris[t]=n;tris[t+1]=up;tris[t+2]=next;tris[t+3]=up;tris[t+4]=cross;tris[t+5]=next;
            }
            var mesh=new Mesh {name="Bound hoop",vertices=vs,normals=ns,triangles=tris}; mesh.RecalculateBounds();return mesh;
        }
    }
}
