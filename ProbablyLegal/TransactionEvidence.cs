using System;
using System.Collections.Generic;
namespace ProbablyLegal {
    [Serializable] public sealed class TradeEvidence {
        public string id, dossier, item, direction;
        public int itemId, credits, contrabandLevel;
        public bool stolen, knownBefore, recorded, covertRecorded;
        public string G02 { get { return !stolen ? "NotEstablished" : knownBefore ? "Established" : "Unknown"; } }
    }
    [Serializable] public sealed class RecordingEvidence {
        public string dossier;
        public List<string> tradeIds=new List<string>();
        public bool playerOffense, submitted, customerConfirmed, officer, rewarded;
        public int level; public bool reliefRecorded, reliefConfirmed;
    }
    public static class JudicialRewards {
        public static int Bounty(int level,bool officer) { int[] tiers={0,150,400,1000,2500}; return tiers[Math.Max(0,Math.Min(4,level))]*(officer?2:1); }
        public static int Reputation(int level,bool officer) { return level<=0?0:(4+Math.Min(4,level)*2)*(officer?2:1); }
        public static bool Claim(RecordingEvidence clip,out int credits,out int reputation) {
            credits=0; reputation=0;
            if(clip==null || !clip.submitted || !clip.customerConfirmed || clip.level<=0 || clip.playerOffense || clip.rewarded)return false;
            clip.rewarded=true; credits=Bounty(clip.level,clip.officer); reputation=Reputation(clip.level,clip.officer);return true;
        }
    }
    [Serializable] public sealed class JudicialCamera {
        public int battery=100, capacity=1;
        public bool recording, useful;
        public List<RecordingEvidence> pending=new List<RecordingEvidence>(); public List<string> selfDossiers=new List<string>();
        public bool CanCapture(string dossier) { return pending.Count<capacity || pending.Exists(x=>x.dossier==dossier); }
        public bool Start() { if(recording || battery<20)return false; battery-=20; recording=true; useful=false; return true; }
        // Player's own recorded offenses never disappear when customer footage is full.
        public void RecordSelfOffense(string dossier,string trade) { if(!recording || string.IsNullOrEmpty(dossier))return; useful=true; if(!selfDossiers.Contains(dossier))selfDossiers.Add(dossier); var clip=pending.Find(x=>x.dossier==dossier); if(clip!=null){clip.playerOffense=true;if(!clip.tradeIds.Contains(trade))clip.tradeIds.Add(trade);} }
        public bool Capture(string dossier,string trade,bool playerOffense) {
            if(!recording || string.IsNullOrEmpty(dossier))return false;
            if(playerOffense)useful=true;
            RecordingEvidence clip=pending.Find(x=>x.dossier==dossier);
            if(clip==null) {
                if(pending.Count>=capacity)return false;
                clip=new RecordingEvidence{dossier=dossier,playerOffense=selfDossiers.Contains(dossier)}; pending.Add(clip);
            }
            if(!clip.tradeIds.Contains(trade))clip.tradeIds.Add(trade);
            clip.playerOffense|=playerOffense;
            useful=true; return true;
        }
                public bool CaptureConfirmedCustomer(string dossier,int level,bool officer) {
            if(level<=0 || !Capture(dossier,"confirmed-evidence:"+dossier,false))return false;
            var clip=pending.Find(x=>x.dossier==dossier);
            clip.customerConfirmed=true; clip.officer=officer; clip.level=Math.Max(clip.level,level);
            return true;
        }
        public bool CaptureRelief(string dossier) { if(!Capture(dossier,"L04:relief-admission",false))return false; pending.Find(x=>x.dossier==dossier).reliefRecorded=true; return true; }
        public bool ConfirmRelief(string dossier) { if(recording)return false; var clip=pending.Find(x=>x.dossier==dossier); if(clip==null || !clip.reliefRecorded || clip.reliefConfirmed)return false; clip.reliefConfirmed=true; clip.customerConfirmed=true; clip.level=System.Math.Max(clip.level,2); return true; }
        public bool Stop() { if(!recording)return false; recording=false; bool waste=!useful; useful=false; return waste; }
        public int Submit(List<RecordingEvidence> archive) { return Submit(archive,null); }
        public int Submit(List<RecordingEvidence> archive, string dossier) {
            if(recording)return 0;
            int n=0; for(int i=pending.Count-1;i>=0;i--){var clip=pending[i]; if(dossier!=null && clip.dossier!=dossier)continue; clip.submitted=true;archive.Add(clip);pending.RemoveAt(i);n++;}return n;
        }
        public bool Upgrade() { if(recording || capacity>=10)return false; capacity++;return true; }
    }
}








