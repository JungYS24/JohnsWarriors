using JohnsWarriors.Domain;
using Spine;
using UnityEngine;

namespace JohnsWarriors.Presentation
{
    // Existing art has paired eyes on a head rotated 90 degrees. Cache poses once,
    // never mutate shared skeleton attachments or consume simulation randomness.
    sealed class MercenaryFace
    {
        readonly Slot eyes,iris,brows,mouth;
        readonly RegionAttachment[] lids=new RegionAttachment[11], pupils=new RegionAttachment[11],
            looks=new RegionAttachment[9], eyebrows=new RegionAttachment[9], lips=new RegionAttachment[6];
        readonly Attachment closed,open;
        System.Random random;
        float blinkIn,lookIn,look,goal,surpriseLeft,speech;
        bool hit;
        public float Sleep { get; private set; }
        public float Surprise { get; private set; }
        public bool Closed => iris.Pose.Attachment==null;
        public bool Talking => mouth.Pose.Attachment!=lips[0];
        public bool Looking => iris.Pose.Attachment==looks[4+Mathf.RoundToInt(look)] && Mathf.Abs(look)>.5f;

        public MercenaryFace(Skeleton skeleton)
        {
            eyes=skeleton.FindSlot("Eyes_1");
            iris=skeleton.FindSlot("Eyes_1_Iris");
            brows=skeleton.FindSlot("Eyebrow_1");
            mouth=skeleton.FindSlot("Mouth_1");
            var eye=(RegionAttachment)skeleton.GetAttachment("Eyes_1","Eyes_1");
            var pupil=(RegionAttachment)skeleton.GetAttachment("Eyes_1_Iris","Eyes_1_Iris");
            var brow=(RegionAttachment)skeleton.GetAttachment("Eyebrow_1","Eyebrow_1");
            var lip=(RegionAttachment)skeleton.GetAttachment("Mouth_1","Mouth_1");
            float unit=eye.Width/402;
            RegionAttachment Variation(RegionAttachment source,float height,float dx=0,float dy=0,float width=1){
                if(height==1 && width==1 && dx==0 && dy==0) return source;
                var part=(RegionAttachment)source.Copy();
                part.ScaleY*=height;
                part.ScaleX*=width;
                part.X+=dy*unit;
                part.Y-=dx*unit;
                part.UpdateSequence();
                return part;
            }
            for(int k=0;k<=10;k++){
                float factor=Mathf.Max(.055f,k*.1f);
                lids[k]=Variation(eye,factor,0,-12*(1-factor));
                pupils[k]=Variation(pupil,factor,0,-7*(1-factor));
            }
            for(int k=-4;k<=4;k++){
                looks[k+4]=Variation(pupil,1,k*3);
                eyebrows[k+4]=Variation(brow,1,0,k*6);
            }
            for(int k=0;k<6;k++) lips[k]=Variation(lip,1+k*.58f,0,k*1.25f,1-k*.085f);

            // Optional default-skin attachment keys, under the existing slots.
            closed=skeleton.GetAttachment("Eyes_1","Eyes_Close");
            open=skeleton.GetAttachment("Mouth_1","Mouth_Open");
        }

        float Range(float low,float high)=>Mathf.Lerp(low,high,(float)random.NextDouble());

        public void Reset(MercenaryState member)
        {
            random=new System.Random(unchecked(member.profile*7919+member.hairRgb+member.irisRgb));
            hit=false;
            Sleep=Surprise=surpriseLeft=look=goal=speech=0;
            blinkIn=Range(.7f,4.4f);
            lookIn=Range(.3f,1.8f);
            Apply(0);
        }

        public void Startle()
        {
            surpriseLeft=.5f;
            blinkIn=Mathf.Max(blinkIn,.85f);
        }

        public void Tick(float dt,bool tired,bool speaking,bool struck)
        {
            if(dt<=0 || random==null) return;
            if(struck && !hit) Startle();
            hit=struck;
            Sleep=Mathf.MoveTowards(Sleep,tired?1:0,dt*3);
            Surprise=Mathf.MoveTowards(Surprise,surpriseLeft>0?1:0,dt*(surpriseLeft>0?12:5));
            surpriseLeft=Mathf.Max(0,surpriseLeft-dt);
            speech=speaking?Mathf.Repeat(speech+dt,Mathf.PI/14):0;
            if((lookIn-=dt)<=0){
                goal=random.Next(-4,5);
                lookIn=Range(.8f,2.7f);
            }
            look=Mathf.MoveTowards(look,goal,dt*38);
            if((blinkIn-=dt)<-.19f) blinkIn=Range(2,5);
            float blink=blinkIn>=0?0:Mathf.Clamp01(Mathf.Min(-blinkIn,.19f+blinkIn)/.07f);
            Apply(blink);
        }

        void Apply(float blink)
        {
            float sleepy=Sleep*(1-Surprise);
            int aperture=Mathf.RoundToInt(10*(1-.47f*sleepy)*(1-blink));
            eyes.Pose.Attachment=aperture<=1 && closed!=null ? closed : lids[aperture];
            iris.Pose.Attachment=aperture<=1 ? null : aperture==10 && Surprise<.1f ?
                looks[4+Mathf.RoundToInt(look)] : pupils[Mathf.RoundToInt(aperture*(1-.29f*Surprise))];
            brows.Pose.Attachment=eyebrows[4+Mathf.RoundToInt(4*Surprise-2*sleepy)];
            float syllable=speech>0?Mathf.Abs(Mathf.Sin(speech*14))*3:0;
            int gap=Mathf.RoundToInt(Mathf.Max(syllable,5*Surprise));
            mouth.Pose.Attachment=gap>=2 && open!=null ? open : lips[gap];
        }
    }

    public partial class Outpost
    {
        bool Seated(int id)=>id>=0 && id<game.team.Length && crew[id].gameObject.activeSelf &&
            routes[id]!=null && routes[id].flight<0 && crew[id].position==routes[id].seat;

        int Opener(int a,int b)
        {
            if(clock.Slot==4){
                if(game.team[a].personality is "호전" or "유쾌") return a;
                if(game.team[b].personality is "호전" or "유쾌") return b;
            }
            return Mathf.Min(a,b);
        }

        bool Speaker(int i)
        {
            var member=game.team[i];
            int j=member.partner;
            if(!Seated(i) || !Seated(j) ||
                game.team[j].partner!=i || game.team[j].activity!=member.activity) return false;
            float turn=Mathf.Repeat((float)clock.elapsed+Mathf.Min(i,j)*.47f,5.6f);
            return i==Opener(Mathf.Min(i,j),Mathf.Max(i,j)) ? turn<2.5f : turn>=2.8f && turn<5.3f;
        }

        void UpdateFaces(bool battle)
        {
            if(smoke || (game.pauses & ~Pause.Combat)!=Pause.None || clock.speed==0) return;
            for(int i=0;i<game.team.Length;i++){
                var face=actors[i].Rig?.Face;
                if(face==null || !crew[i].gameObject.activeSelf) continue;
                var m=game.team[i];
                bool tired=!battle && (m.fatigue>=70 || (m.activity==Activity.Rest && Seated(i)));
                bool hit=battle && Playing && actions[beatIndex].target==i &&
                    actions[beatIndex].damage>0 && phase>=CurrentAttack.strike;
                face.Tick(Time.deltaTime*clock.speed,tired,!battle && (speaking[i] || Speaker(i)),hit);
            }
        }
    }
}
