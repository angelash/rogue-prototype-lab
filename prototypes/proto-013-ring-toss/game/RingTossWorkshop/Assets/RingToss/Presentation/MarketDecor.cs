using UnityEngine;
using UnityEngine.Rendering;

namespace RingToss.Presentation
{
    public sealed partial class StallSceneView
    {
        void BuildMarket()
        {
            Material paving=Paint("Slate",Color.white);
            paving.mainTexture=SurfacePattern(false);paving.mainTextureScale=new Vector2(14,18);
            Box("Quay pavers",new Vector3(0,-.103f,5),new Vector3(26,.19f,34),paving);
            Material fabric=Paint("Woven madder",Color.white);
            fabric.mainTexture=SurfacePattern(true); fabric.mainTextureScale=new Vector2(4,4);
            Box("Woven prize carpet",MatCenter,new Vector3(MatSize.x,.034f,MatSize.y),fabric);
            for(int side=-1;side<=1;side+=2)
            {
                Box("Warp edge",MatCenter+new Vector3(side*2.49f,.025f,0),new Vector3(.079f,.012f,4.90f),ivory);
                Box("Woven edge",MatCenter+new Vector3(side*2.39f,.026f,0),new Vector3(.035f,.012f,4.90f),ink);
                Box("Weft edge",MatCenter+new Vector3(0,.026f,side*2.38f),new Vector3(5.08f,.013f,.063f),ivory);
                for(int n=0;n<42;n++)
                    Box("Cotton tassel",MatCenter+new Vector3(-2.48f+n*.12f,.013f,side*2.49f),
                        new Vector3(.062f,.018f,.16f),n%4==0?jade:ivory);
            }
            // A genuine open basket. The drop plane, the rim highlight and the sign share its anchor.
            var basket=New("Buyback",null,new Vector3(BasketPosition.x,.04f,BasketPosition.z));
            Prop("buyback_basket",basket,Vector3.zero,1);
            basketGlow=New("Lit basket lip",basket,Vector3.up*.50f);
            Material lit=Glow("Trade lip",new Color(.99f,.78f,.30f));
            for(int side=-1;side<=1;side+=2)
            {
                Box("Lit lip",new Vector3(0,0,side*.43f),new Vector3(1.23f,.025f,.042f),lit,basketGlow);
                Box("Lit lip",new Vector3(side*.59f,0,0),new Vector3(.042f,.025f,.88f),lit,basketGlow);
            }
            basketGlow.gameObject.SetActive(false);
            basketSign=New("Price board",basket,new Vector3(0,.32f,-.47f));
            basketSign.rotation=Camera.transform.rotation;
            Box("Brass edge",Vector3.zero,new Vector3(.92f,.34f,.043f),brass,basketSign);
            Box("Painted plank",new Vector3(0,0,-.024f),new Vector3(.86f,.28f,.012f),ink,basketSign);
            Letter("收 购",basketSign,new Vector3(0,.008f,-.034f),.045f,ivory.color);
            var line=Paint("Throw rope",new Color(.76f,.67f,.50f));
            Beam("Throwing rope",new Vector3(-2.51f,.065f,.92f),new Vector3(2.51f,.065f,.92f),.049f,line);
            for(int k=-1;k<=1;k+=2)
                Shape("Rope anchor",PrimitiveType.Cylinder,new Vector3(k*2.51f,.10f,.92f),new Vector3(.105f,.11f,.105f),darkWood);
            for(int n=0;n<3;n++)
            {
                var t=MeshObject("Reserve rattan hoop",loop,n==1?jade:brass,new Vector3(1.00f,.09f+.059f*n,1.12f));
                t.rotation=Quaternion.Euler(0,n*12,n*2);
            }
            CounterAndCanopy();
            Neighborhood();
        }

        Texture2D SurfacePattern(bool rug)
        {
            const int n=128;
            var tex=new Texture2D(n,n,TextureFormat.RGB24,true){name=rug?"Indigo and madder weave":"Offset slate surface"};
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++)
            {
                Color32 tone;
                if(rug)
                {
                    int diamond=Mathf.Abs(x%64-32)+Mathf.Abs(y%64-32);
                    tone=new Color32(154,71,54,255);
                    if(diamond<7) tone=new Color32(188,121,76,255);
                    else if(diamond==12 || diamond==13) tone=new Color32(173,91,65,255);
                    if(x<3 || y<3) tone=new Color32(136,63,49,255);
                }
                else
                {
                    int row=y/64, col=(x+row*64)%128;
                    int grit=((x*17+y*23)^(y*5))%7;
                    tone=col<3 || y%64<3 ? new Color32(33,49,62,255) :
                        new Color32((byte)(57+grit+row*4),(byte)(74+grit+row*3),(byte)(88+grit+row*2),255);
                }
                int variation=rug?((x%4==0?4:0)-(y%4==0?5:0)):0;
                tone.r=(byte)(tone.r+variation);tone.g=(byte)(tone.g+variation);tone.b=(byte)(tone.b+variation);
                pixels[y*n+x]=tone;
            }
            tex.SetPixels32(pixels);tex.wrapMode=TextureWrapMode.Repeat;tex.anisoLevel=4;tex.Apply(true,true);
            return tex;
        }
        void CounterAndCanopy()
        {
            var cedar=Paint("Cedar",new Color(.49f,.27f,.15f));
            var spruce=Paint("Shopfront teal",new Color(.12f,.31f,.32f));
            var shadow=Paint("Deep teal",new Color(.08f,.21f,.23f));
            Box("Back bench frame",new Vector3(0,.52f,8),new Vector3(6.78f,.98f,.82f),darkWood);
            for(int n=0;n<18;n++)
                Box("Tongue and groove board",new Vector3(-3.17f+n*.372f,.53f,7.57f),new Vector3(.356f,.93f,.045f),n%4==0?shadow:spruce);
            Box("Bench bottom moulding",new Vector3(0,.115f,7.51f),new Vector3(6.79f,.12f,.12f),cedar);
            Box("Bench top",new Vector3(0,1.05f,8),new Vector3(6.93f,.12f,.95f),cedar);
            Box("Bench lip",new Vector3(0,1.01f,7.51f),new Vector3(6.92f,.043f,.033f),brass);
            var shop=New("Booth name",null,new Vector3(.02f,.68f,7.50f));
            Box("Enamel sign frame",Vector3.zero,new Vector3(3.25f,.54f,.072f),ivory,shop);
            Box("Enamel plaque",new Vector3(0,0,-.043f),new Vector3(3.15f,.45f,.035f),lacquer,shop);
            Letter("桥头旧货 · 套圈摊",shop,new Vector3(0,.012f,-.068f),.058f,ivory.color);
            for(int side=-1;side<=1;side+=2)
            {
                Beam("Canopy post",new Vector3(side*3.39f,.08f,7.9f),new Vector3(side*3.39f,2.81f,7.9f),.10f,darkWood);
                Beam("Canopy brace",new Vector3(side*3.39f,2.0f,7.9f),new Vector3(side*2.78f,2.67f,7.9f),.062f,cedar);
            }
            for(int n=0;n<14;n++)
            {
                float x=(n-6.5f)*.51f;
                var cloth=n%2==0?ivory:spruce;
                var roof=Box("Faded striped awning",new Vector3(x,2.82f,8.54f),new Vector3(.515f,.055f,1.77f),cloth);
                roof.localRotation=Quaternion.Euler(-9,0,0);
                Box("Fabric drop",new Vector3(x,2.59f,7.66f),new Vector3(.511f,.16f,.040f),cloth);
                Shape("Scalloped hem",PrimitiveType.Sphere,new Vector3(x,2.53f,7.66f),new Vector3(.505f,.17f,.042f),cloth);
            }
            var lamp=Glow("Lacquer lantern",new Color(.98f,.35f,.19f));
            var creamLamp=Glow("Parchment lantern",new Color(1,.83f,.54f));
            for(int k=0;k<7;k++)
            {
                float x=-3.05f+k*1.02f, y=2.02f+.19f*Mathf.Abs(k-3)/3;
                Beam("Braided lamp cord",new Vector3(x,2.61f,7.60f),new Vector3(x,y+.17f,7.60f),.017f,ink);
                Shape("Paper lantern",PrimitiveType.Sphere,new Vector3(x,y,7.60f),new Vector3(.32f,.39f,.31f),k%2==0?lamp:creamLamp);
                for(int side=-1;side<=1;side+=2)
                    Shape("Lantern cap",PrimitiveType.Cylinder,new Vector3(x,y+side*.165f,7.60f),new Vector3(.185f,.024f,.185f),darkWood);
                Beam("Gold tassel",new Vector3(x,y-.19f,7.60f),new Vector3(x,y-.30f,7.60f),.029f,brass);
            }
            foreach(float x in new[]{-2.4f,2.3f})
            {
                var light=New("Night market lamp",null,new Vector3(x,2.35f,5.2f)).gameObject.AddComponent<Light>();
                light.type=LightType.Point;light.color=new Color(1,.73f,.49f);light.intensity=1.64f;light.range=6;
            }
            var dishes=Paint("Pale porcelain",new Color(.75f,.80f,.68f));
            for(int i=0;i<5;i++)
                Shape("Shop bowls",PrimitiveType.Cylinder,new Vector3(-2.29f,1.125f+i*.04f,7.94f),new Vector3(.42f,.028f,.42f),i%2==0?dishes:spruce);
            Prop("radio",null,new Vector3(2.32f,1.12f,7.92f),1.29f);
            Prop("enamel_kettle",null,new Vector3(-1.53f,1.12f,8.03f),1.08f);
            var rack=New("Hoops for sale",null,new Vector3(1.38f,1.38f,8.0f));
            Beam("Rack peg",new Vector3(0,-.26f,.03f),new Vector3(0,.31f,.03f),.042f,cedar,rack);
            for(int i=0;i<3;i++)
            {
                var spare=MeshObject("Spare hoop",loop,i==1?jade:brass,new Vector3(.03f*i,0,-.03f*i),rack);
                spare.localScale=Vector3.one*.85f;spare.localRotation=Quaternion.Euler(72+i*4,0,i*7);
            }
        }
        void Neighborhood()
        {
            var farwall=Paint("Blue hour plaster",new Color(.21f,.32f,.36f));
            var farroof=Paint("Dusk tile",new Color(.11f,.19f,.24f));
            var panes=Glow("Late shop window",new Color(.66f,.52f,.31f));
            for(int i=0;i<8;i++)
            {
                float x=-13+i*3.8f,z=14.3f+(i%3)*.48f,h=2.70f+(i%4)*.30f;
                Box("Riverside shop",new Vector3(x,h/2,z),new Vector3(3.70f,h,2.5f),farwall);
                for(int side=-1;side<=1;side+=2)
                {
                    var roof=Box("Pitched tile",new Vector3(x,h+.31f,z+side*.79f),new Vector3(4.02f,.12f,1.70f),farroof);
                    roof.localRotation=Quaternion.Euler(side*20,0,0);
                }
                for(int j=0;j<3;j++)
                {
                    float wx=x+(j-1)*.90f;
                    Box("Window frame",new Vector3(wx,h*.61f,z-1.26f),new Vector3(.58f,.74f,.05f),darkWood);
                    Box("Amber glass",new Vector3(wx,h*.61f,z-1.29f),new Vector3(.50f,.63f,.016f),panes);
                    Box("Lattice stile",new Vector3(wx,h*.61f,z-1.315f),new Vector3(.035f,.66f,.025f),darkWood);
                }
            }
            var railing=Paint("Weathered jade",new Color(.16f,.30f,.31f));
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<6;i++)
                {
                    float x=side*5.1f,z=1.8f+i*1.7f;
                    Beam("River post",new Vector3(x,0,z),new Vector3(x,.85f,z),.10f,railing);
                    Beam("River rail",new Vector3(x,.66f,z),new Vector3(x,.66f,z+1.7f),.073f,railing);
                }
            }
        }
        void BuildHand(Transform rig)
        {
            // A single hand pinches the right edge of the hoop. Its children follow the wind-up.
            var sleeve=Paint("Quilted indigo",new Color(.13f,.28f,.35f));
            var cuff=Paint("Canvas cuff",new Color(.52f,.63f,.59f));
            var skin=Paint("Hand",new Color(.82f,.52f,.35f));
            var warm=Paint("Fingertips",new Color(.91f,.66f,.46f));
            Beam("Sleeve",new Vector3(.61f,-.29f,-.69f),new Vector3(.42f,-.085f,-.22f),.191f,sleeve,rig);
            Beam("Turned back cuff",new Vector3(.45f,-.109f,-.29f),new Vector3(.416f,-.075f,-.193f),.195f,cuff,rig);
            var palm=Shape("Palm",PrimitiveType.Sphere,new Vector3(.395f,-.047f,-.132f),new Vector3(.148f,.102f,.215f),skin,rig);
            palm.localRotation=Quaternion.Euler(4,15,-18);
            for(int i=0;i<3;i++)
            {
                var finger=Shape("Curled fingers",PrimitiveType.Capsule,new Vector3(.361f+i*.024f,-.023f,-.038f-i*.026f),
                    new Vector3(.041f,.045f,.043f),skin,rig);
                finger.localRotation=Quaternion.Euler(42,0,-31);
            }
            var thumb=Shape("Thumb over binding",PrimitiveType.Capsule,new Vector3(.347f,.016f,-.059f),new Vector3(.053f,.059f,.052f),warm,rig);
            thumb.localRotation=Quaternion.Euler(59,-25,-11);
        }
    }
}
