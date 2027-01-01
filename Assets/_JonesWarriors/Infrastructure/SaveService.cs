using System;
using System.IO;
using UnityEngine;
using JohnsWarriors.Domain;

namespace JohnsWarriors.Infrastructure
{
    public static class SaveService
    {
        [Serializable] class Envelope { public int version; public string json, digest; }
        static SimulationRunner Read(string path)
        {
            var file=JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
            if(file==null || file.version<=0) throw new InvalidDataException();
            if(file.version<3 || file.version>SimulationRunner.CurrentVersion) throw new NotSupportedException("지원하지 않는 저장 버전");
            if(string.IsNullOrEmpty(file.json) || Hash128.Compute(file.json).ToString()!=file.digest)
                throw new InvalidDataException();
            var s=Upgrade(file.json,file.version);
            return s;
        }

        public static SimulationRunner Upgrade(string json,int version)
        {
            var s=new SimulationRunner(0);
            if(version==0) JsonUtility.FromJsonOverwrite(json,s.clock);
            else {
                if(version<1 || version>SimulationRunner.CurrentVersion || !json.Contains("\"team\"")) throw new InvalidDataException();
                JsonUtility.FromJsonOverwrite(json,s);
                if(s.version!=version) throw new InvalidDataException();
            }
            if(version<4){
                s.standing[0]=s.relations.reputation;
                if(version<3){
                    s.interactive=true;
                    s.party=new[]{true,true,true,false,false};
                    if(s.escortDone || s.escortDue>0 && s.escortDue-s.clock.completed<=6)
                        s.result=Outcome.Won;
                    if(version<=1) s.Plan();
                }
            }
            int n=s.team?.Length??0;
            if(n<1 || n>10 || s.arrears?.Length!=n || s.nextReview?.Length!=n ||
               s.restOrder?.Length!=n || s.nextHelp?.Length!=n*n || s.lastConflict?.Length!=n*n ||
               s.followUp?.Length!=n*n || s.posted?.Length!=3) throw new InvalidDataException();
            if(!json.Contains("\"profile\""))
                for(int i=0;i<n;i++){ s.team[i].profile=i; s.team[i].joined=1; }
            s.version=SimulationRunner.CurrentVersion;
            foreach(var m in s.team){
                if(m==null || (uint)m.job>4 || m.stats?.Length!=5 || m.profile<0 ||
                   (!m.Legacy && !Recruitment.Valid(m))) throw new InvalidDataException();
                if(version<7) Recruitment.AssignColors(m);
                if(m.hairRgb<=0 || m.hairRgb>0xffffff || m.irisRgb<=0 || m.irisRgb>0xffffff)
                    throw new InvalidDataException("Invalid mercenary colors");
            }
            if(s.left?.Length!=n || s.region<0 || s.region>2 || s.enemy?.Length!=2 || s.party?.Length!=n || s.clock==null ||
                s.clock.completed<0 || s.clock.speed<0 || s.clock.speed>3 ||
                s.economy==null || s.economy.cash<0 || s.economy.rations<0 ||
                s.relations?.affinity?.Length!=n*n || s.relations.trust?.Length!=n ||
                s.escortDue>0 && (s.escortDue<=s.clock.completed || s.Squad.Length<2 || s.Squad.Length>3))
                throw new InvalidDataException();
            for(int i=0;i<n;i++){
                var m=s.team[i];
                if((uint)m.infection>2 || (uint)m.merits>255 || m.successes<0 || m.failures<0 ||
                    m.fights<0 || m.kills<0 || m.closeCalls<0 || m.cleansed<0 ||
                    (!string.IsNullOrEmpty(m.friendId) && s.Friend(i)<0)) throw new InvalidDataException();
            }
            return s;
        }

        public static SimulationRunner Load(string path,out bool recovered)
        {
            recovered=false;
            try { return Read(path); }
            catch(Exception ex) when(ex is IOException || ex is ArgumentException || ex is InvalidDataException){
                recovered=true;
                return Read(path+".bak");
            }
        }

        public static void Save(string path, SimulationRunner state)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+".tmp";
            string json=JsonUtility.ToJson(state);
            string data=JsonUtility.ToJson(new Envelope{version=SimulationRunner.CurrentVersion,json=json,digest=Hash128.Compute(json).ToString()});
            using(var stream=new FileStream(tmp,FileMode.Create,FileAccess.Write)){
                byte[] bytes=System.Text.Encoding.UTF8.GetBytes(data);
                stream.Write(bytes,0,bytes.Length);
                stream.Flush(true);
            }
            Read(tmp);
            if(!File.Exists(path)){
                File.Move(tmp,path);
                if(!File.Exists(path+".bak")) File.Copy(path,path+".bak");
                return;
            }
            bool valid=true;
            try { Read(path); }
            catch(Exception ex) when(ex is ArgumentException || ex is InvalidDataException){ valid=false; }
            if(valid && File.Exists(path+".bak")){
                try { Read(path+".bak"); }
                catch(Exception ex) when(ex is ArgumentException || ex is InvalidDataException){}
            }
            File.Replace(tmp,path,valid?path+".bak":null);
        }
    }
}
