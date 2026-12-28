using JohnsWarriors.Domain;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace JohnsWarriors.Presentation
{
    // One per mercenary. Only the atlas material and the original sword are shared.
    sealed class ClassWeapon
    {
        readonly Slot slot;
        readonly Bone grip,arm,shoulder,offArm,offShoulder;
        readonly RegionAttachment sword;
        readonly Transform origin;
        readonly float unit;
        public Job Role { get; private set; }
        public string Equipped => slot.Pose.Attachment?.Name;
        public bool CorrectRegion {
            get {
                if(Role==Job.Dealer) return slot.Pose.Attachment==sword;
                var r=((RegionAttachment)slot.Pose.Attachment).Sequence.Regions[0];
                // The weapon cells occupy the top half in Unity UV space.
                return r.v==1 && r.v2==.5f && r.u2-r.u==.25f;
            }
        }
        float progress=-1;
        bool support;

        public ClassWeapon(Skeleton skeleton,SkeletonAnimation animation)
        {
            origin=animation.transform;
            slot=skeleton.FindSlot("Weapon_1");
            sword=(RegionAttachment)skeleton.GetAttachment("Weapon_1","Weapon_1");
            unit=sword.Height/1052;
            grip=slot.Bone;
            arm=grip.Parent;
            shoulder=arm.Parent;
            offShoulder=skeleton.FindBone("LShoulder_1");
            offArm=skeleton.FindBone("LArm_1");
            animation.UpdateLocal+=_=>Pose();
        }

        public void Equip(Job job)
        {
            Role=job;
            progress=-1;
            if(job==Job.Dealer){ slot.Pose.Attachment=sword; return; }
            // Sheet columns, drawn height, and grip in top-left cell pixels.
            var (name,column,height,x,y)=job switch {
                Job.Tank=>("Shield",0,1040,166,256),
                Job.Archer=>("Bow",1,900,72,256),
                Job.Bard=>("Lyre",2,870,145,318),
                Job.Mage=>("Staff",3,1150,128,307),
                _=>throw new System.ArgumentOutOfRangeException(nameof(job))
            };
            var material=Resources.Load<Material>("JWWeaponSheet");
            var sequence=new Sequence(1,false);
            sequence.Regions[0]=new AtlasRegion{
                name=name,page=new AtlasPage{rendererObject=material,width=1024,height=1024},
                width=256,height=512,originalWidth=256,originalHeight=512,
                u=column*.25f,u2=(column+1)*.25f,v=1,v2=.5f
            };
            float px=height*unit/512;
            var piece=new RegionAttachment(name,sequence){
                Width=256*px,Height=512*px,X=(128-x)*px,Y=(y-256)*px
            };
            piece.UpdateSequence();
            slot.Pose.Attachment=piece;
        }

        // Spine applies the artist's body and leg keys before this local-space pass.
        // This rig inherits rotations without shear. Keep hand-held parts upright on both facings.
        static void Aim(Bone bone,float angle)
        {
            for(var p=bone.Parent;p!=null;p=p.Parent) angle-=p.Pose.Rotation;
            bone.Pose.Rotation=angle;
        }

        void Pose()
        {
            if(Role==Job.Dealer) return;
            float tilt=Role switch { Job.Mage=>14,Job.Bard=>9,Job.Archer=>-9,_=>4 };
            if(progress>=0){
                float t=progress;
                float draw=Mathf.SmoothStep(0,1,t/.21f)*(1-Mathf.SmoothStep(0,1,(t-.21f)/.16f));
                float reach=Mathf.SmoothStep(0,1,t/.35f)*(1-Mathf.SmoothStep(0,1,(t-.46f)/.54f));
                float lift=Mathf.SmoothStep(0,1,t/.2f)*(1-Mathf.SmoothStep(0,1,(t-.48f)/.52f));
                float back=240,fore=238,other=-61,elbow=-64;
                switch(Role){
                    case Job.Tank:
                        back-=support?40*lift:52*reach;
                        fore+=24*draw-(support?82:61)*reach;
                        tilt+=support?-4*lift:15*reach-20*draw;
                        break;
                    case Job.Archer:
                        back-=54*lift; fore-=62*lift;
                        other-=100*lift; elbow-=108*lift-72*draw;
                        tilt+=9*lift;
                        break;
                    case Job.Bard:
                        back-=12*lift; fore-=85*lift;
                        other-=105*lift; elbow-=106*lift+32*Mathf.Sin(4*Mathf.PI*t)*lift;
                        tilt+=13*Mathf.Sin(4*Mathf.PI*t)*lift;
                        break;
                    case Job.Mage:
                        back-=42*lift; fore-=83*draw+50*reach;
                        tilt+=42*reach-35*draw;
                        break;
                }
                Aim(shoulder,back); Aim(arm,fore);
                Aim(offShoulder,other); Aim(offArm,elbow);
            }
            Aim(grip,tilt);
        }

        public Vector3 LaunchPoint {
            get {
                var pose=grip.AppliedPose;
                float y=Role switch { Job.Mage=>230, Job.Bard=>83, _=>0 };
                pose.LocalToWorld(0,y*unit,out float x,out float wy);
                return origin.TransformPoint(new Vector3(x,wy,0));
            }
        }

        public void Rest() => progress=-1;
        public string Play(int sequence,float t,bool assist,out float sample)
        {
            progress=t;
            support=assist;
            bool slash=Role==Job.Dealer ? sequence%2==0 : Role==Job.Archer || (Role==Job.Tank && !assist);
            // Keyed strike peaks at 25/40 and 30/60 respectively.
            float impact=slash?.625f:.5f;
            sample=t<.36f ? impact*t/.36f : Mathf.Lerp(impact,1,(t-.36f)/.64f);
            return slash?"Atteck_1":"Atteck_2";
        }
    }
}
