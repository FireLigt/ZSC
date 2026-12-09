using System;
using System.Collections.Generic;
namespace ProbablyLegal {
    [Serializable] public sealed class WantedProceeding {
        public string subject, id, status="at-large", result;
        public int observedDay, arrestDay, deadline, releaseDay;
        public bool identityDispute, aidRetained, paid;
        public List<string> citations=new List<string>();
    }
    public static class WantedJustice {
        public static WantedProceeding Register(string subject,string id,int day,int roll) {
            if(string.IsNullOrEmpty(subject) || !subject.StartsWith("wanted",StringComparison.Ordinal))return null;
            // Keep named branching story variants out of autonomous custody.
            if(subject!="wanted1" && subject!="wanted2" && subject!="wanted3" && subject!="wanted4" && subject!="wanted7" && subject!="wanted9")return null;
            return new WantedProceeding{subject=subject,id=id,observedDay=day,arrestDay=day+2+Math.Abs(roll%4),identityDispute=subject=="wanted4"};
        }
        public static bool Advance(WantedProceeding c,int day,bool visiting) {
            if(c==null)return false;
            if(c.status=="at-large" && day>=c.arrestDay && !visiting){c.status="detained";c.deadline=day+3;c.result="司法部外部拘留通知（模组事件，非原版状态）。";return true;}
            if(c.status=="detained" && visiting){c.status="released";c.releaseDay=day;c.result="当事人重新来访，拘留已结束。";return true;}
            if(c.status=="detained" && day>=c.deadline){c.status="closed";c.result="复核期限届满；司法部结束本次委托，未认定具体罪名。";return true;}
            return false;
        }
        public static bool Retain(WantedProceeding c){if(c==null || c.status!="detained" || c.aidRetained)return false;c.aidRetained=true;return true;}
        public static int Defend(WantedProceeding c,string[] laws,int day) {
            if(c==null || c.status!="detained" || !c.aidRetained || day>=c.deadline || laws==null)return -1;
            foreach(var law in laws)if(LegalEngine.Find(law)!=null && !c.citations.Contains(law))c.citations.Add(law);
            if(!c.citations.Contains("G09"))return -1;
            c.status="released"; c.releaseDay=day; c.result=c.identityDispute?"身份存在争议且未提供独立证明，司法部撤销本次模组拘留。":"本次拘留缺少独立犯罪证据，司法部释放候审；不撤销原版通缉。";
            if(c.paid)return 0;c.paid=true;return 200;
        }
    }
}
