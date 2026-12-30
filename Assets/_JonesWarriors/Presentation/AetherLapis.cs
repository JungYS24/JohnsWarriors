using UnityEngine;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        [SerializeField] bool animatePass = true;
        AetherLapis canyon;

        void UpdateCanyon()
        {
            bool active = staging && animatePass && BattleArt == pass;
            if (active && !canyon)
                canyon = new GameObject("Aether Lapis").AddComponent<AetherLapis>();
            scenery.enabled = !active || !canyon.Ready;
            if (!canyon) return;
            canyon.gameObject.SetActive(active && canyon.Ready);
            if (active && canyon.Ready) canyon.Frame(view);
        }
    }

    // All positions are relative to the battle camera. The UI and actors stay in world space.
    sealed class AetherLapis : MonoBehaviour
    {
        const string Folder = "AetherLapis/";
        readonly SpriteRenderer[] layers = new SpriteRenderer[6];
        readonly Sprite[] sprites = new Sprite[4];
        readonly string[] names = { "Sky", "Islands", "Terrace", "Vignette" };
        float elapsed, nextFlash = 5, strike = -5, offset;
        readonly System.Random weather = new System.Random(487);
        public bool Ready { get; private set; }

        void Awake()
        {
            var shader = Resources.Load<Shader>(Folder+"Atmosphere");
            if (!shader || !shader.isSupported) return;
            for (int i=0; i<4; i++) {
                var tex = Resources.Load<Texture2D>(Folder+names[i]);
                if (!tex) return;
                sprites[i] = Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),
                    Vector2.one*.5f,tex.height,0,SpriteMeshType.FullRect);
            }
            for (int i=0; i<layers.Length; i++) {
                int type=i==0?0:i<=3?1:i-2;
                var layer=new GameObject(names[type]+i).AddComponent<SpriteRenderer>();
                layers[i]=layer;
                layer.transform.SetParent(transform,false);
                layer.sprite=sprites[type];
                layer.sortingOrder=i==5?1900:-1900+i;
                var mat=new Material(shader);
                mat.SetFloat("_Layer",type);
                layer.sharedMaterial=mat;
            }
            Ready=true;
        }

        static readonly Vector3[] islands = {
            new Vector3(-.188f,.171f,.145f), new Vector3(.235f,.153f,.096f),
            new Vector3(-.081f,.264f,.058f)
        };

        public void Frame(Camera cam)
        {
            elapsed+=Time.captureFramerate>0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            if(elapsed>=nextFlash) {
                strike=elapsed;
                nextFlash+=8+17*(float)weather.NextDouble();
                offset=(float)weather.NextDouble()*.18f-.09f;
            }
            float age=elapsed-strike;
            float flash=Mathf.Exp(-age*6)*Mathf.Min(1,age*36);
            float h=cam.orthographicSize*2, w=h*cam.aspect;
            var center=cam.transform.position;
            transform.position=new Vector3(center.x,center.y,1);
            for(int i=0;i<layers.Length;i++){
                var layer=layers[i];
                var tr=layer.transform;
                var mat=layer.sharedMaterial;
                mat.SetFloat("_Seconds",elapsed);
                mat.SetFloat("_Flash",flash);
                mat.SetFloat("_Strike",offset);
                if(i>=1 && i<=3){
                    var a=islands[i-1];
                    float t=elapsed*(.31f+.15f*i)+i*2;
                    float size=h*a.z;
                    tr.localScale=new Vector3(size/layer.sprite.bounds.size.x,size,1);
                    tr.localPosition=new Vector3(w*a.x+h*.012f*Mathf.Sin(t*.61f),
                        h*(a.y+.016f*Mathf.Sin(t)),0);
                    tr.localRotation=Quaternion.Euler(0,0,2*Mathf.Sin(t*.78f));
                    mat.SetFloat("_Cell",i-1);
                } else {
                    float height=h;
                    tr.localScale=new Vector3(w/layer.sprite.bounds.size.x,height,1);
                    tr.localPosition=Vector3.zero;
                }
            }
        }

        void OnDestroy()
        {
            foreach(var layer in layers) if(layer) Destroy(layer.sharedMaterial);
            foreach(var sprite in sprites) if(sprite) Destroy(sprite);
        }
    }
}
