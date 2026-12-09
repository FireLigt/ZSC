using System;
using System.Collections.Generic;
namespace ProbablyLegal {
    [Serializable] public sealed class AidCase {
        public string id, dossier, subject, kind, status="open", outcome;
        public int openedDay, hearingDay, askedMask, bluffAttempts;
        public bool nativeArrestObserved, wanted, knowledgeLow;
        public List<string> testimony=new List<string>();
        public List<string> cited=new List<string>();
    }
    public static class AidRules {
        public static string Kind(string subject,bool wanted) {
            subject=subject??"";
            if(subject.StartsWith("eleanor",StringComparison.OrdinalIgnoreCase))return "eleanor";
            if(subject.StartsWith("serpico",StringComparison.OrdinalIgnoreCase))return "serpico";
            if(subject=="wanted4" || subject=="wanted4Normal")return "identity";
            return wanted?"wanted":"consultation";
        }
        public static AidCase Open(string dossier,string subject,bool wanted,int day) {
            return new AidCase{id=dossier+":aid",dossier=dossier,subject=subject,kind=Kind(subject,wanted),wanted=wanted,openedDay=day,hearingDay=day+2};
        }
        public static int Prompt(AidCase c,int random) {
            if(c==null || c.status!="open")return -1;
            if(c.askedMask==7)c.askedMask=0;
            int start=(random%3+3)%3;
            for(int i=0;i<3;i++){int p=(start+i)%3;if((c.askedMask&(1<<p))==0){c.askedMask|=1<<p;return p;}}
            return -1;
        }
        public static bool Cite(AidCase c,string law) {
            if(c==null || c.status!="open" || LegalEngine.Find(law)==null)return false;
            if(!c.cited.Contains(law))c.cited.Add(law);return true;
        }
        public static bool Expire(AidCase c,int day) { if(c==null || c.status!="open" || day<c.hearingDay)return false; c.status="expired"; c.outcome="未在期限内提交援助复核；不影响原版案件。"; return true; }
        public static string Review(AidCase c) {
            if(c==null || c.status!="open")return "该案已结或不存在。";
            if(!c.cited.Contains("G09"))return "应至少援引G09要求审查证据。";
            if(c.kind=="identity" && c.testimony.Contains("identity-dispute")) {
                c.status="reviewed";return c.outcome="身份争议已受理，须核对通缉身份；不等同原版释放。";
            }
            if(c.kind=="eleanor" || c.kind=="serpico") {
                c.status="reviewed";return c.outcome="特殊案卷已提交司法复核；原版剧情决定仍需保留。";
            }
            c.status="reviewed";return c.outcome="证据审查申请已受理；通缉身份本身不证明违法。";
        }
        public static bool Bluff(AidCase c,string law,int roll) {
            if(c==null || c.status!="open" || !c.knowledgeLow || LegalEngine.Find(law)==null || c.bluffAttempts>=1)return false;
            c.bluffAttempts++;
            if(roll>=35)return false;
            c.hearingDay++;return true;
        }
    }
}

