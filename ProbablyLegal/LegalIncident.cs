using System;
using System.Collections.Generic;
namespace ProbablyLegal {
    [Serializable] public sealed class IncidentFact {
        public string key, source;
        public bool value;
    }
    [Serializable] public sealed class LegalIncident {
        public string id, dossier;
        public bool officer, sealedCase;
        public List<string> scopes=new List<string>();
        public List<IncidentFact> facts=new List<IncidentFact>();
        public List<string> accepted=new List<string>();
        public bool Add(string key,bool value,string source){
            if(sealedCase || string.IsNullOrEmpty(key) || string.IsNullOrEmpty(source))return false;
            if(facts.Exists(x=>x.key==key && x.source==source))return false;
            facts.Add(new IncidentFact{key=key,value=value,source=source});return true;
        }
        public FactSet EvaluateFacts(){
            var result=new FactSet();foreach(var scope in scopes)result.AddScope(scope);
            var values=new Dictionary<string,bool>();var conflicts=new HashSet<string>();
            foreach(var fact in facts){bool previous;if(values.TryGetValue(fact.key,out previous) && previous!=fact.value)conflicts.Add(fact.key);else values[fact.key]=fact.value;}
            foreach(var kv in values)if(!conflicts.Contains(kv.Key))result.Set(kv.Key,kv.Value);
            return result;
        }
        public static LegalIncident RecordedRelief(string dossier){var i=new LegalIncident{id=dossier+":L04",dossier=dossier};i.scopes.Add("lower");i.Add("reliefProperty",true,"recorded-admission");i.Add("unauthorizedTradeOrTaking",true,"recorded-admission");return i;}
        public static LegalIncident RecordedTrade(string dossier,string tradeId,bool officer){var i=new LegalIncident{id=dossier+":G02:"+tradeId,dossier=dossier,officer=officer};i.Add("trade",true,tradeId);i.Add("stolen",true,tradeId);i.Add("knowledge",true,"recorded-seller-admission:"+tradeId);return i;}
        public static LegalIncident RecordedBribery(string dossier){var i=new LegalIncident{id=dossier+":G06",dossier=dossier,officer=true};i.Add("privateBenefit",true,"recorded-solicitation");i.Add("improperOfficialFavor",true,"recorded-solicitation");i.Add("lawfulFee",false,"recorded-solicitation");return i;}
        public int Decide(IEnumerable<string> cited){
            if(sealedCase || cited==null)return 0;
            var evidence=EvaluateFacts();int tier=0;
            foreach(var id in cited){if(LegalEngine.Evaluate(id,evidence)!=Verdict.Established || accepted.Contains(id))continue; var policy=LawPolicy.Find(id);if(policy==null || policy.Tier<=0)continue;accepted.Add(id);tier=Math.Max(tier,policy.Tier);}
            if(tier>0)sealedCase=true;
            return tier;
        }
    }
}


