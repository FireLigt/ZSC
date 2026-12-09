using System;
using System.Collections.Generic;
namespace ProbablyLegal {
    // Isolated legal exercises. No fabricated facts enter a live customer dossier.
    public static class LawPractice {
        public static FactSet Evidence(string id,int variant){
            var rule=LegalEngine.Find(id); var facts=new FactSet(); facts.AddScope(rule.Scope);
            foreach(var f in rule.Required)facts.Set(f,true);
            foreach(var f in rule.Exceptions)facts.Set(f,false);
            if(variant==1)facts.Set(rule.Required[0],false);
            if(variant==2){facts=new FactSet();facts.AddScope(rule.Scope);foreach(var f in rule.Required)if(f!=rule.Required[0])facts.Set(f,true);foreach(var f in rule.Exceptions)facts.Set(f,false);}
            if(variant==3 && rule.Exceptions.Length>0)facts.Set(rule.Exceptions[0],true);
            return facts;
        }
        public static string Explain(string id,int variant){
            var r=LegalEngine.Find(id);
            return LawPolicy.Find(id).Use+"；"+(variant==0?"所有构成要件均经独立核实，排除例外。":variant==1?"首项构成要件经核实不成立。":variant==2?"首项构成要件尚未取得证据。":"存在已核实的法定例外。");
        }
    }
}
