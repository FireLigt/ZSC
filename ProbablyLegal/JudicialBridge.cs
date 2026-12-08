using System;
using System.Collections.Generic;
using UnityEngine;
namespace ProbablyLegal {
    [Serializable] public sealed class Dossier {
        public string id, subject, faction, summary;
        public int day;
        public bool wanted, reported, resolved;
    }
    [Serializable] public sealed class JudicialState {
        public int schema=1, reputation, battery=100, capacity=1, components=2, sequence;
        public List<Dossier> dossiers=new List<Dossier>();
    }
    public sealed class JudicialBridge : MonoBehaviour {
        private const string ModId="probably_legal";
        private JudicialState state=new JudicialState();
        private string run;
        private StoreClientInstance visit;
        private StoreClient client;
        private Dossier active;
        
        private void Start() { ModHook.OnGameLoadedLate += ResetRun; }
        private void OnDestroy() { ModHook.OnGameLoadedLate -= ResetRun; }
        private void ResetRun() { run=null; visit=null; client=null; active=null; }
        public JudicialState State { get { return state; } }
        public Dossier Current { get { return active; } }
        public string LastMessage { get; private set; } = "";
        private void Update() {
            if (!PlayerStore.HasInstance || PlayerStore.Instance == null) { run=null; visit=null; client=null; active=null; return; }
            var store=PlayerStore.Instance;
            if(string.IsNullOrEmpty(store.runID))return;
            if(run!=store.runID) {
                run=store.runID; visit=null; client=null; active=null;
                var json=ModHelper.GetModData(ModId,"judicial.v1","");
                state=new JudicialState();
                if(!string.IsNullOrEmpty(json)) {
                    try { var loaded=JsonUtility.FromJson<JudicialState>(json); if(loaded!=null && loaded.schema==1 && loaded.dossiers!=null)state=loaded; }
                    catch(ArgumentException) {LastMessage="司法档案无法读取；使用空档案。";}
                }
            }
            var v=store.currentClientInstance;
            if(v==visit && (client!=null || v==null))return;
            visit=v; active=null; client=null;
            if(v!=null && store.IsClientPresent())client=v.GetClientBlueprint();
        }
        public string Observe() {
            if(client==null)return LastMessage="当前没有可登记的原版顾客。";
            if(active==null) {
                active=new Dossier { id=run+":"+(++state.sequence), subject=client.identifier, faction=client.clientFaction, wanted=client.isWanted, summary="柜台来访；尚未核实违法事实。" };
                state.dossiers.Add(active);
                Save();
            }
            return LastMessage="已登记来访案卷；通缉身份不等于定罪。";
        }
        public Verdict EvaluateCurrent(string law) { if(client==null)return Verdict.Unknown; var f=new FactSet(); if(client.clientFaction==StoreClient.FACTION_LOWER)f.AddScope("lower"); if(client.clientFaction==StoreClient.FACTION_UPPER)f.AddScope("upper"); if(client.clientFaction==StoreClient.FACTION_MIDDLE || client.clientFaction==StoreClient.FACTION_CRIME)f.AddScope("resident"); if(client.clientFaction==StoreClient.FACTION_TOURIST)f.AddScope("interstellar"); if(client.identifier!=null && client.identifier.IndexOf("iceMiner",StringComparison.OrdinalIgnoreCase)>=0)f.AddScope("labor"); f.Set("officer",client.clientFaction==StoreClient.FACTION_SECURITY); return LegalEngine.Evaluate(law,f); }
        public string RequestAid() {
            if(active==null)return LastMessage="请先登记来访案卷。";
            active.summary="已登记法律援助申请；等待证据与原版剧情授权。";
            Save(); return LastMessage="已登记法律援助申请。";
        }
        public string ProtectionStatus() {
            if(state.reputation>=100)return "司法协作资格：可申请重大事件审查（待剧情连接）。";
            if(state.reputation>=40)return "司法协作资格：可申请紧急保护（待事件连接）。";
            return "司法协作资格：基础法律咨询。";
        }
        private void Save() {
            if(!string.IsNullOrEmpty(run) && PlayerStore.HasInstance && PlayerStore.Instance.runID==run)
                ModHelper.SetModData(ModId,"judicial.v1",JsonUtility.ToJson(state));
        }
    }
}


