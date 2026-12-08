using System;
using System.Collections.Generic;
namespace ProbablyLegal {
    [Serializable] public sealed class TradeEvidence {
        public string id, dossier, item, direction;
        public int itemId, credits, contrabandLevel;
        public bool stolen, knownBefore, recorded;
        public string G02 { get { return !stolen ? "NotEstablished" : knownBefore ? "Established" : "Unknown"; } }
    }
    [Serializable] public sealed class RecordingEvidence {
        public string dossier;
        public List<string> tradeIds=new List<string>();
        public bool playerOffense, submitted;
    }
    [Serializable] public sealed class JudicialCamera {
        public int battery=100, capacity=1;
        public bool recording, useful;
        public List<RecordingEvidence> pending=new List<RecordingEvidence>();
        public bool Start() { if(recording || battery<20)return false; battery-=20; recording=true; useful=false; return true; }
        // Player's own recorded offenses never disappear when customer footage is full.
        public bool Capture(string dossier,string trade,bool playerOffense) {
            if(!recording || string.IsNullOrEmpty(dossier))return false;
            if(playerOffense)useful=true;
            RecordingEvidence clip=pending.Find(x=>x.dossier==dossier);
            if(clip==null) {
                if(pending.Count>=capacity)return false;
                clip=new RecordingEvidence{dossier=dossier}; pending.Add(clip);
            }
            if(!clip.tradeIds.Contains(trade))clip.tradeIds.Add(trade);
            clip.playerOffense|=playerOffense;
            useful=true; return true;
        }
        public bool Stop() { if(!recording)return false; recording=false; bool waste=!useful; useful=false; return waste; }
        public int Submit(List<RecordingEvidence> archive) {
            if(recording)return 0;
            int n=pending.Count; foreach(var clip in pending){clip.submitted=true;archive.Add(clip);}pending.Clear();return n;
        }
        public bool Upgrade() { if(recording || capacity>=10)return false; capacity++;return true; }
    }
}
