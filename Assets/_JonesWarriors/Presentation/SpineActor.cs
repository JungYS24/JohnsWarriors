using Spine.Unity;
using JohnsWarriors.Domain;
using UnityEngine;

namespace JohnsWarriors.Presentation
{
    // Adapter for the artist's 4.3.26 export. Existing hand-authored rigs never enter this path.
    sealed class SpineActor
    {
        readonly SkeletonAnimation animation;
        readonly Spine.Skeleton skeleton;
        readonly MeshRenderer mesh;
        readonly bool slime;
        public readonly ClassWeapon Weapon;
        public readonly MercenaryFace Face;
        readonly float scale;
        public Color Tint { get; private set; }=Color.white;
        public string Clip => animation.AnimationState.GetTrack(0)?.Animation.Name;
        public float Time => animation.AnimationState.GetTrack(0)?.TrackTime ?? 0;
        public bool Visible => mesh && mesh.enabled && mesh.isVisible && mesh.bounds.size.y>.4f;

        public SpineActor(Transform anchor,SkeletonDataAsset asset,bool enemy)
        {
            slime=enemy;
            var child=new GameObject(enemy?"Slime":"Mercenary");
            // Initialize before parenting to inactive reserve slots.
            SkeletonAnimation.AddToGameObject(child,asset);
            animation=child.GetComponent<SkeletonAnimation>();
            skeleton=child.GetComponent<SkeletonRenderer>().Skeleton;
            mesh=child.GetComponent<MeshRenderer>();
            // The JSON bounds are in pixels. Spine already scaled the attachment vertices.
            scale=(enemy?1.22f:1.82f)/(skeleton.Data.Height*asset.scale);
            child.transform.SetParent(anchor,false);
            child.transform.localPosition=Vector3.up*(-skeleton.Data.Y*asset.scale*scale);
            FaceLeft(enemy);
            if(!enemy){
                Weapon=new ClassWeapon(skeleton,animation);
                Face=new MercenaryFace(skeleton);
            }

            Loop("Idle");
        }

        static Color Rgb(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static Color Brow(Color hair) => Color.Lerp(hair,Color.black,.38f);

        public bool Matches(MercenaryState member)
        {
            Color hair=Rgb(member.hairRgb);
            return skeleton.FindSlot("Hair_F_1").GetColor()==hair &&
                skeleton.FindSlot("Hear_B_1").GetColor()==hair &&
                skeleton.FindSlot("Eyebrow_1").GetColor()==Brow(hair) &&
                skeleton.FindSlot("Eyes_1_Iris").GetColor()==Rgb(member.irisRgb);
        }

        public void Dress(MercenaryState member)
        {
            if(slime || member.name==Recruitment.Protagonist) return;
            Face.Reset(member);
            Weapon.Equip(member.job);
            string race=member.race;
            Color hair=Rgb(member.hairRgb);
            skeleton.FindSlot("Hair_F_1").SetColor(hair);
            skeleton.FindSlot("Hear_B_1").SetColor(hair);
            skeleton.FindSlot("Eyebrow_1").SetColor(Brow(hair));
            skeleton.FindSlot("Eyes_1_Iris").SetColor(Rgb(member.irisRgb));
            const string human="HumanHead_1";
            string key=race switch { "마족"=>"DemonHead_1","엘프"=>"ElfHead_1","수인"=>"FurryHead_1",_=>human };
            foreach(string name in new[]{"DemonHead_1","ElfHead_1","FurryHead_1"})
                skeleton.SetAttachment(name,null);
            skeleton.SetAttachment("Tail_1",race=="수인"?"Tail_1":null);
            var head=(Spine.RegionAttachment)skeleton.GetAttachment(human,human);
            if(key!=human){
                // Alternate heads were exported under root. Convert their setup coordinates
                // to the animated head bone (90 degrees), without editing the shared atlas.
                var replacement=(Spine.RegionAttachment)skeleton.GetAttachment(key,key).Copy();
                float units=head.Width/512f;
                float x=replacement.X;
                replacement.X=head.X+replacement.Y-1225.744f*units;
                replacement.Y=head.Y-x+42f*units;
                replacement.Rotation=head.Rotation;
                replacement.UpdateSequence();
                head=replacement;
            }
            skeleton.FindSlot(human).Pose.Attachment=head;
        }

        public void FaceLeft(bool left)
        {
            // Both exports face left in setup pose.
            animation.transform.localScale=new Vector3(left?scale:-scale,scale,scale);
        }
        public void Colorize(Color c)
        {
            Tint=c;
            skeleton.SetColor(c.r,c.g,c.b,c.a);
        }
        public void Sort(int order) => mesh.sortingOrder=order;
        public void Speed(float speed) => animation.timeScale=speed;

        public void Loop(string clip)
        {
            Weapon?.Rest();
            if(Clip==clip) return;
            var entry=animation.AnimationState.SetAnimation(0,clip,true);
            entry.MixDuration=.06f;
        }

        public string AttackClip(int sequence,bool support) =>
            slime?"Attack_1":Weapon.AttackClip(sequence,support);

        public float Duration(string clip) => skeleton.Data.FindAnimation(clip).Duration;

        // Spine exports key times in seconds. Only the game clock scales playback.
        public void Attack(string name,float seconds,float cueProgress,bool support)
        {
            Weapon?.Play(cueProgress,support);
            var state=animation.AnimationState;
            var entry=Clip==name?state.GetTrack(0):state.SetAnimation(0,name,false);
            entry.MixDuration=0;
            entry.TimeScale=0;
            entry.TrackTime=Mathf.Clamp(seconds,0,entry.Animation.Duration);
            animation.Update(0);
        }
    }
}
