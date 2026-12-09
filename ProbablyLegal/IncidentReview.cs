using System;
using System.Collections.Generic;
namespace ProbablyLegal {
    // A customer clip is a capacity unit; each act remains a separate evidence unit.
    public static class IncidentReview {
        public static int Confirm(RecordingEvidence clip, IEnumerable<LegalIncident> incidents, IEnumerable<string> laws) {
            if(clip==null || clip.submitted || incidents==null || laws==null)return 0;
            var selection=new List<string>(laws);
            int count=0;
            foreach(var incident in incidents) {
                if(incident==null || incident.dossier!=clip.dossier || incident.sealedCase)continue;
                if(!clip.tradeIds.Contains(incident.id))continue;
                int tier=incident.Decide(selection);
                if(tier<=0)continue;
                clip.customerConfirmed=true;
                clip.level=Math.Max(clip.level,tier);
                clip.officer|=incident.officer;
                clip.reliefConfirmed|=incident.accepted.Contains("L04");
                count++;
            }
            return count;
        }
        public static Verdict Evaluate(string dossier,string law,IEnumerable<LegalIncident> incidents,Verdict fallback) {
            if(incidents==null)return fallback;
            bool unknown=false,negative=false;
            foreach(var incident in incidents) {
                if(incident==null || incident.dossier!=dossier)continue;
                var v=LegalEngine.Evaluate(law,incident.EvaluateFacts());
                if(v==Verdict.Established || v==Verdict.ReliefEstablished)return v;
                unknown|=v==Verdict.Unknown;
                negative|=v==Verdict.NotEstablished;
            }
            return unknown?Verdict.Unknown:negative?Verdict.NotEstablished:fallback;
        }
    }
}
