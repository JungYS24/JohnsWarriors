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
            if(file.version!=3 && file.version!=4) throw new NotSupportedException("지원하지 않는 저장 버전");
            if(string.IsNullOrEmpty(file.json) || Hash128.Compute(file.json).ToString()!=file.digest)
                throw new InvalidDataException();
            var s=Upgrade(file.json,file.version);
            return s;
        }

        public static SimulationRunner Upgrade(string json,int version)
        {
            var s=new SimulationRunner();
            if(version==0) JsonUtility.FromJsonOverwrite(json,s.clock);
            else {
                if(version<1 || version>4 || !json.Contains("\"team\"")) throw new InvalidDataException();
                JsonUtility.FromJsonOverwrite(json,s);
                if(s.version!=version) throw new InvalidDataException();
            }
            if(version<4){
                s.version=4;
                s.standing[0]=s.relations.reputation;
                if(version<3){
                    s.interactive=true;
                    s.party=new[]{true,true,true,false,false};
                    if(s.escortDone || s.escortDue>0 && s.escortDue-s.clock.completed<=6)
                        s.result=Outcome.Won;
                    if(version<=1) s.Plan();
                }
            }
            if(s.version!=4 || s.left?.Length!=5 || s.region<0 || s.region>2 || s.enemy?.Length!=2 || s.team?.Length!=5 || s.party?.Length!=5 || s.clock==null ||
                s.clock.completed<0 || s.clock.speed<0 || s.clock.speed>3 ||
                s.economy==null || s.economy.cash<0 || s.economy.rations<0 ||
                s.relations?.affinity?.Length!=25 || s.relations.trust?.Length!=5 ||
                s.escortDue>0 && (s.escortDue<=s.clock.completed || s.Squad.Length<2 || s.Squad.Length>3))
                throw new InvalidDataException();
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
            string data=JsonUtility.ToJson(new Envelope{version=4,json=json,digest=Hash128.Compute(json).ToString()});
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
