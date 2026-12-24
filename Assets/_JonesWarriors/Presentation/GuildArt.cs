using JohnsWarriors.Domain;
using UnityEngine;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        public Texture2D sheet, campArt, passArt, ruinsArt;
        public SpriteRenderer scenery;
        public Texture2D[] poses;
        readonly Sprite[,] frames=new Sprite[12,6];
        readonly float[] stride=new float[10];

        void Walk(int i,float distance)
        {
            if(game.pauses!=Pause.None) return;
            if(distance<=.0001f){
                actors[i].sprite=frames[i,0];
                return;
            }
            stride[i]=(stride[i]+distance)%1.6f;
            int step=(int)(stride[i]/.4f);
            actors[i].sprite=frames[i,step==0?1:step==2?2:0];
        }
        readonly SpriteRenderer[] actors=new SpriteRenderer[12];
        readonly SpriteRenderer[] shadows=new SpriteRenderer[12];
        Sprite camp, pass, ruins;
        Sprite BattleArt => game.region==1 ? ruins : pass;

        static Sprite SheetCell(Texture2D atlas,int cell)
        {
            int w=atlas.width/3, h=atlas.height/2;
            return Sprite.Create(atlas,new Rect(cell%3*w,(1-cell/3)*h,w,h),
                new Vector2(.5f,.06f),h/2f,0,SpriteMeshType.FullRect);
        }

        static Sprite Backdrop(Texture2D art,float height=12) =>
            Sprite.Create(art,new Rect(0,0,art.width,art.height),Vector2.one*.5f,art.height/height,0,SpriteMeshType.FullRect);

        readonly Sprite[,] cells=new Sprite[6,6];
        readonly MercenaryState[] bound=new MercenaryState[10];

        void Bind(int i)
        {
            var m=game.team[i];
            if(bound[i]==m) return;
            bound[i]=m;
            int cell=m.job switch {
                Job.Tank=>m.Legacy && i%5==3?3:0,
                Job.Archer=>1,
                Job.Dealer=>3,
                _=>2
            };
            for(int f=0;f<6;f++) frames[i,f]=cells[cell,f];
            actors[i].sprite=frames[i,0];
        }

        void SetupSprites()
        {
            korean=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},15);
            camp=Backdrop(campArt,MapTall);
            ruins=Backdrop(ruinsArt);
            pass=Backdrop(passArt);
            scenery.sprite=camp;
            scenery.sortingOrder=-2000;

            for(int i=0;i<6;i++)
                for(int f=0;f<6;f++) cells[i,f]=SheetCell(f==0?sheet:poses[f-1],i);
            var mask=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++) for(int x=0;x<64;x++){
                float edge=Mathf.Clamp01(1-new Vector2(x-31.5f,y-31.5f).magnitude/32);
                mask.SetPixel(x,y,new Color(1,1,1,Mathf.Sqrt(edge)));
            }
            mask.Apply();
            var ellipse=Sprite.Create(mask,new Rect(0,0,64,64),Vector2.one*.5f,64);
            for(int i=0;i<12;i++){
                var root=i<10?crew[i]:new GameObject("Enemy "+(i-9)).transform;
                if(i>=10) beasts[i-10]=root;
                var actor=root.GetComponent<SpriteRenderer>() ?? root.gameObject.AddComponent<SpriteRenderer>();
                actors[i]=actor;
                if(i<game.team.Length) Bind(i);
                else {
                    int cell=i>=10?i-6:0;
                    for(int f=0;f<6;f++) frames[i,f]=cells[cell,f];
                    actor.sprite=frames[i,0];
                }
                var shadow=new GameObject("Footprint").AddComponent<SpriteRenderer>();
                shadow.transform.SetParent(root,false);
                if(i==10) shadow.transform.localPosition=Vector3.up*.12f;
                shadow.transform.localScale=new Vector3(1.55f,.34f,1);
                shadow.sprite=ellipse;
                shadows[i]=shadow;
                if(i>=10) root.gameObject.SetActive(false);
            }
        }

        GUISkin parchment;
        static Texture2D Panel(Color fill,Color trim)
        {
            var tex=new Texture2D(12,12,TextureFormat.RGBA32,false);
            for(int x=0;x<12;x++) for(int y=0;y<12;y++){
                int edge=Mathf.Min(Mathf.Min(x,11-x),Mathf.Min(y,11-y));
                tex.SetPixel(x,y,edge==0?new Color(.08f,.045f,.065f):edge==1?trim:fill);
            }
            tex.filterMode=FilterMode.Point;
            tex.Apply();
            return tex;
        }

        void ApplyTheme()
        {
            if(!parchment){
                parchment=Instantiate(GUI.skin);
                parchment.font=korean;
                var brass=new Color(.74f,.54f,.29f);
                var paper=new Color(1,.92f,.77f);
                var dusk=Panel(new Color(.105f,.076f,.105f,.94f),brass);
                var oak=Panel(new Color(.26f,.17f,.16f),new Color(.46f,.31f,.21f));
                var seal=Panel(new Color(.55f,.19f,.13f),brass);
                var btn=parchment.button;
                btn.border=new RectOffset(3,3,3,3);
                btn.padding=new RectOffset(6,6,5,5);
                btn.normal.background=oak;
                btn.normal.textColor=paper;
                foreach(var state in new[]{btn.hover,btn.active,btn.onNormal,btn.onHover,btn.onActive}){
                    state.background=seal;
                    state.textColor=Color.white;
                }
                parchment.box.border=btn.border;
                parchment.box.normal.background=dusk;
                parchment.box.normal.textColor=paper;
                parchment.label.normal.textColor=paper;
                parchment.toggle.normal.textColor=paper;
                parchment.toggle.onNormal.textColor=paper;
            }
            GUI.skin=parchment;
        }

        readonly SpriteRenderer[] flames=new SpriteRenderer[10];
        Sprite flameSprite;
        Sprite Ember()
        {
            if(flameSprite) return flameSprite;
            var tex=new Texture2D(96,80,TextureFormat.RGBA32,false);
            for(int x=0;x<96;x++) for(int y=0;y<80;y++){
                float u=(x-48)/48f,v=y/80f;
                float edge=Mathf.Abs(u+.045f*Mathf.Sin(v*10+u*5));
                float height=(.78f+.2f*Mathf.Cos(u*37))*(.35f+.65f*edge);
                float t=Mathf.Clamp01(1-v/height);
                float glow=Mathf.Clamp01((1-edge)*6)*t*Mathf.Clamp01(v*15);
                var c=Color.Lerp(new Color(.45f,.04f,.98f),new Color(1,.6f,1),t*t);
                c.a=glow;
                tex.SetPixel(x,y,c);
            }
            tex.Apply(false,true);
            return flameSprite=Sprite.Create(tex,new Rect(0,0,96,80),new Vector2(.5f,.05f),42);
        }

        void Tint(int i,int order)
        {
            var infection=game.team[i].infection;
            var a=actors[i];
            if(!staging) a.color=Color.white;
            if(infection==Blight.타락한존재) a.color*=new Color(.39f,.34f,.43f);
            if(infection==Blight.마염존속){
                a.color*=new Color(.95f,.68f,1);
                if(!flames[i]){
                    var f=flames[i]=new GameObject("Mana flame").AddComponent<SpriteRenderer>();
                    f.transform.SetParent(crew[i],false);
                    f.sprite=Ember();
                }
                flames[i].sortingOrder=order-1;
                if(game.pauses==Pause.None || game.pauses==Pause.Combat)
                    flames[i].transform.localScale=new Vector3(1,1+.16f*Mathf.Sin(Time.time*9+i),1);
            }
            if(flames[i]) flames[i].enabled=infection==Blight.마염존속;
        }

        void LateUpdate()
        {
            scenery.sprite=staging?BattleArt:camp;
            float size=view.orthographicSize;
            float scale=staging?Mathf.Max(size/6,2*size*view.aspect/scenery.sprite.bounds.size.x):1;
            scenery.transform.localScale=Vector3.one*scale;
            // Anchor the arena floor when a wide screen crops the sky.
            scenery.transform.position=Vector3.forward+Vector3.up*(staging?(6*scale-size)*.5f:0);
            for(int i=0;i<actors.Length;i++){
                var a=actors[i];
                if(!a.gameObject.activeSelf) continue;
                int order=500-Mathf.RoundToInt(a.transform.position.y*80);
                a.sortingOrder=order;
                if(i<game.team.Length) Tint(i,order);
                shadows[i].sortingOrder=-1000;
                shadows[i].color=selected==i && !staging?new Color(1,.76f,.19f,.95f):new Color(.08f,.025f,.09f,.75f);
            }
        }
    }
}
