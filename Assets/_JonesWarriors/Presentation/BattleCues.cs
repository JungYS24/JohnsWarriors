using JohnsWarriors.Domain;
using UnityEngine;

namespace JohnsWarriors.Presentation
{
    public partial class Outpost
    {
        readonly Vector3[] formation=new Vector3[12];
        readonly Sprite[] cues=new Sprite[6];
        SpriteRenderer cue;
        const float Contact=.36f;

        Vector3 Approach(int id,Vector3 start,float t,float facing)
        {
            var a=actions[beatIndex];
            if(id>=10 || actors[id].Rig==null) return start+Vector3.right*(facing*.6f*Mathf.Sin(t*Mathf.PI));
            var job=game.team[id].job;
            if(a.damage<=0 || (job!=Job.Tank && job!=Job.Dealer)) return start;
            Vector3 target=formation[a.target];
            float distance=job==Job.Tank?2.02f:2.36f;
            target.y-=.085f;
            target.x+=Mathf.Sign(start.x-target.x)*distance*actors[id].Root.localScale.x/1.34f;
            float advance=Mathf.SmoothStep(0,1,t/Contact)*(1-Mathf.SmoothStep(0,1,(t-.47f)/.53f));
            return Vector3.Lerp(start,target,advance);
        }

        void ShowCue()
        {
            if(cue) cue.enabled=false;
            if(!Playing) return;
            var a=actions[beatIndex];
            if(a.actor>=10 || actors[a.actor].Rig==null) return;
            var w=actors[a.actor].Rig.Weapon;
            float t=CueProgress;
            bool support=a.damage<=0;
            int icon=support ? (a.damage<0?5:4) : w.Role switch {
                Job.Archer=>1,Job.Bard=>2,Job.Mage=>3,_=>0
            };
            bool shot=icon>=1 && icon<=3;
            if(t<(shot?.15f:Contact) || t>(support?.9f:shot?.46f:.58f)) return;
            if(!cue){
                cue=new GameObject("Class action").AddComponent<SpriteRenderer>();
                cue.transform.SetParent(transform,false);
                cue.sortingOrder=1800;
            }
            if(!cues[icon]){
                var atlas=Resources.Load<Texture2D>("JWWeaponSheet");
                cues[icon]=Sprite.Create(atlas,new Rect(icon%4*256,256-icon/4*256,256,256),
                    Vector2.one*.5f,256,0,SpriteMeshType.FullRect);
            }
            var target=actors[a.target].Root;
            var end=target.position+Vector3.up*target.localScale.y*(support?1.94f:.67f);
            var start=w.LaunchPoint;
            float u=Mathf.InverseLerp(.15f,Contact,t);
            var pos=shot?Vector3.Lerp(start,end,u):end;
            if(shot && icon!=1) pos.y+=Mathf.Sin(u*Mathf.PI)*.28f;
            if(support) pos.y+=.45f*(t-Contact);
            if(!shot && !support) pos.x+=Mathf.Sign(start.x-end.x)*.46f;
            float angle=icon==1?Mathf.Atan2(end.y-start.y,end.x-start.x)*Mathf.Rad2Deg:
                icon==0?(start.x>end.x?180:0):icon==3?360*t:0;
            float fade=1-Mathf.InverseLerp(Contact,support?.9f:shot?.46f:.58f,t);
            cue.sprite=cues[icon];
            cue.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,0,angle));
            cue.transform.localScale=Vector3.one*(icon==1?1.06f:icon==0?.94f:.66f)*Mathf.Min(1,view.aspect/1.68f);
            cue.color=new Color(1,1,1,fade);
            cue.enabled=true;
        }

        void OnDestroy()
        {
            ReleaseVillage();
            if(canyon) Destroy(canyon.gameObject);
            foreach(var icon in cues) if(icon) Destroy(icon);
        }
    }
}
