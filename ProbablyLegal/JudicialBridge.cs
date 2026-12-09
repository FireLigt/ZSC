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
        public List<TradeEvidence> trades=new List<TradeEvidence>();
        public List<int> knownStolenItems=new List<int>();
        public List<RecordingEvidence> clips=new List<RecordingEvidence>();
        public JudicialCamera camera=new JudicialCamera();
    }
    public sealed class JudicialBridge : MonoBehaviour {
        private const string ModId="probably_legal";
        private JudicialState state=new JudicialState();
        private string run;
        private StoreClientInstance visit;
        private StoreClient client;
        private Dossier active;
        private readonly HashSet<int> inspectedStolen=new HashSet<int>();
        private void Detach() { if(client!=null){client.onItemSold-=PlayerBought;client.onItemBought-=PlayerSold;client.onCaptureAction-=NativeCaptured;} client=null; inspectedStolen.Clear(); }
        
        private void Start() { ModHook.OnGameLoadedLate += ResetRun; }
        private void OnDestroy() { ModHook.OnGameLoadedLate -= ResetRun; Detach(); }
        private void ResetRun() { Detach(); run=null; visit=null; active=null; }
        public JudicialState State { get { return state; } }
        public Dossier Current { get { return active; } }
        public string LastMessage { get; private set; } = "";
        private void Update() {
            if (!PlayerStore.HasInstance || PlayerStore.Instance == null) { Detach(); run=null; visit=null; active=null; return; }
            var store=PlayerStore.Instance;
            if(string.IsNullOrEmpty(store.runID))return;
            if(run!=store.runID) {
                Detach(); run=store.runID; visit=null; active=null;
                var json=ModHelper.GetModData(ModId,"judicial.v1","");
                state=new JudicialState();
                if(!string.IsNullOrEmpty(json)) {
                    try { var loaded=JsonUtility.FromJson<JudicialState>(json); if(loaded!=null && loaded.schema==1 && loaded.dossiers!=null)state=loaded; }
                    catch(ArgumentException) {LastMessage="司法档案无法读取；使用空档案。";}
                }
            }
            if(state.knownStolenItems==null)state.knownStolenItems=new List<int>(); if(state.camera==null)state.camera=new JudicialCamera(); if(state.trades==null)state.trades=new List<TradeEvidence>(); if(state.clips==null)state.clips=new List<RecordingEvidence>();
            var v=store.IsClientPresent()?store.currentClientInstance:null;
            if(v==visit && (client!=null || v==null))return;
            if(state.camera.recording) StopCamera(); Detach(); visit=v; active=null;
            if(v!=null && store.IsClientPresent()) {client=v.GetClientBlueprint(); if(client!=null){client.onItemSold+=PlayerBought;client.onItemBought+=PlayerSold;client.onCaptureAction+=NativeCaptured;}}
        }
                public string AuditTrades() { int established=0, unknown=0; foreach(var t in state.trades) { if(t.G02=="Established")established++; else if(t.G02=="Unknown")unknown++; } return LastMessage="自辩审查：G02构成事实 "+established+"；知情证据不足 "+unknown+"。不改变原版裁定。"; }
        public string InspectOffer() {
            if(client==null || EmporiumEntry.Instance==null)return LastMessage="没有可核查的货品。";
            int n=0; foreach(var item in EmporiumEntry.Instance.GetAllNonOwnedItem()) if(item!=null && StolenHelper.IsStolenItem(item)){inspectedStolen.Add(item.uniqueId); if(!state.knownStolenItems.Contains(item.uniqueId))state.knownStolenItems.Add(item.uniqueId);n++;}
            Save(); return LastMessage="已核查柜台赃物标记："+n+" 件；不代表卖方知情。";
        }
        private void PlayerBought(GameItem item,int price) { RecordTrade(item,price,"purchase"); }
        private void PlayerSold(GameItem item,int price) { RecordTrade(item,price,"sale"); }
        private void RecordTrade(GameItem item,int price,string direction) {
            if(item==null || client==null || string.IsNullOrEmpty(run))return;
            try {
                Observe(); bool stolen=StolenHelper.IsStolenItem(item);
                var trade=new TradeEvidence{id=run+":trade:"+(++state.sequence),dossier=active.id,item=item.identifier,itemId=item.uniqueId,credits=price,direction=direction,stolen=stolen,contrabandLevel=ContrabandHelper.GetContrabandLevelInInt(item),knownBefore=inspectedStolen.Contains(item.uniqueId) || state.knownStolenItems.Contains(item.uniqueId),recorded=state.camera.recording};
                state.trades.Add(trade);
                // Record only demonstrated player knowledge; seller intent and permits remain unknown.
                if(trade.recorded && stolen && trade.knownBefore)state.camera.Capture(active.id,trade.id,true);
                Save();
            } catch(Exception) { LastMessage="交易证据登记失败；原版交易不受影响。"; }
        }
                private void NativeCaptured() {
            try {
                if(client==null || !client.reported || client.isWanted || client.isAug || !state.camera.recording)return;
                // Native report callback confirms this branch; exclude wanted identity alone.
                if(!client.IsSellingStolen() && !client.IsSellingContraband())return;
                Observe();
                if(active.reported)return;
                int level=ContrabandHelper.GetHighestContrabandLevelInt(EmporiumEntry.Instance.GetAllNonOwnedItem());
                if(state.camera.CaptureConfirmedCustomer(active.id,level,client.clientFaction==StoreClient.FACTION_SECURITY)) {
                    active.reported=true; active.summary="原版确认赃物/违禁品举报；司法部录像待提交。"; Save();
                }
            } catch(Exception) { LastMessage="司法部举报证据未能登记；保留原版事件。"; }
        }
        public string ReportCurrent() {
            if(client==null || !state.camera.recording || client.isWanted || client.isAug || !client.CanReport())return LastMessage="当前不满足司法部交易举报条件；通缉身份不作为定罪证据。";
            if(!client.IsSellingStolen() && !client.IsSellingContraband())return LastMessage="缺少原版赃物或违禁品举报依据。";
            var store=PlayerStore.Instance;
            if(store.currentClientInstance!=visit || store.isClientBeingArrested)return LastMessage="来访已变化或正在执行逮捕。";
            Observe(); if(!state.camera.CanCapture(active.id))return LastMessage="录像容量已满，请先关闭并提交录像。"; store.OnCustomerReported(); return LastMessage="已交由原版治安流程核实；司法奖励将在录像归档时结算。";
        }
        private bool ConsumeOwned(string id) {
            if(EmporiumEntry.Instance==null)return false;
            foreach(var item in EmporiumEntry.Instance.GetAllOwnedItemsShallow(false)) {
                if(item==null || item.identifier!=id || item.unitCount<1)continue;
                if(item.unitCount==1)item.Destroy(); else item.SetUnitCount(item.unitCount-1);
                return true;
            } return false;
        }
        public string UpgradeCamera() {
            if(string.IsNullOrEmpty(run) || state.camera.recording || state.camera.capacity>=10)return LastMessage="当前不可升级。";
            if(!ConsumeOwned("electronic1"))return LastMessage="需要一件普通电子元件。";
            state.camera.Upgrade(); Save(); return LastMessage="摄像头容量增加1。";
        }
        public string RechargeCamera() {
            if(string.IsNullOrEmpty(run) || state.camera.recording || state.camera.battery>80)return LastMessage="摄像头须关闭且至少缺20点电量。";
            if(!ConsumeOwned("battery_dis100"))return LastMessage="需要一枚一次性电池。";
            state.camera.battery=100; Save(); return LastMessage="已消耗一次性电池，电量恢复至100。";
        }
        public string StartCamera() { if(client==null || string.IsNullOrEmpty(run))return LastMessage="需要当前顾客。"; if(!state.camera.Start())return LastMessage="电量不足或已开启。"; Save(); return LastMessage="真实交易监察已开启，消耗20电量。"; }
        public string StopCamera() { if(!state.camera.recording)return LastMessage="摄像头未开启。"; if(state.camera.Stop()){state.reputation-=2; ModHelper.AddCredit(-30,false);} Save(); return LastMessage="监察结束。"; }
        public string SubmitClips() { if(string.IsNullOrEmpty(run) || state.camera.recording)return LastMessage="请先结束录像。"; int n=state.camera.Submit(state.clips); int cash=0,rep=0; foreach(var clip in state.clips){int c,r;if(JudicialRewards.Claim(clip,out c,out r)){cash+=c;rep+=r;}} state.reputation+=rep; if(cash>0)ModHelper.AddCredit(cash,false); Save(); return LastMessage="已归档 "+n+" 段；司法奖金 "+cash+"，声望 +"+rep+"。"; }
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






