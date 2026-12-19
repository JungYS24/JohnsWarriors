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
            if(file.version!=3) throw new NotSupportedException("Unsupported save version");
            if(string.IsNullOrEmpty(file.json) || Hash128.Compute(file.json).ToString()!=file.digest)
                throw new InvalidDataException();
            var s=JsonUtility.FromJson<SimulationRunner>(file.json);
            if(s.version!=3 || s.team?.Length!=5 || s.party?.Length!=5 || s.clock==null ||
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
            string data=JsonUtility.ToJson(new Envelope{version=3,json=json,digest=Hash128.Compute(json).ToString()});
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
