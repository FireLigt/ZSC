using System;
using System.Collections.Generic;
using UnityEngine;
namespace ProbablyLegal {
    [Serializable] public sealed class Dossier {
        public string id, subject, faction, summary;
        public int day; public int covertKind; public bool covertAsked; public string disputeItem; public int disputeId; public bool disputeAttempted, disputeAccepted; public CustomerKnowledge knowledge; public QuestionRecord questions=new QuestionRecord(); public List<int> admittedItemIds=new List<int>();
        public bool reliefAsked; public bool wanted, reported, resolved, knowledgeChecked, knowledgeLow;
    }
    [Serializable] public sealed class JudicialState {
        public int schema=1, reputation, battery=100, capacity=1, components=2, sequence;
        public List<Dossier> dossiers=new List<Dossier>();
        public List<TradeEvidence> trades=new List<TradeEvidence>();
        public List<SelfCase> selfCases=new List<SelfCase>();
        public List<AidCase> aidCases=new List<AidCase>();
        public List<WantedProceeding> wantedCases=new List<WantedProceeding>();
        public List<string> ownedBooks=new List<string>();
        public bool eleanorBailAid, cameraOwned, vandalismAid;
        public int lastProtectionClaimDay=-1;
        public List<int> knownStolenItems=new List<int>();
        public List<RecordingEvidence> clips=new List<RecordingEvidence>(); public List<LegalIncident> incidents=new List<LegalIncident>();
        public JudicialCamera camera=new JudicialCamera();
    }
    public sealed class JudicialBridge : MonoBehaviour {
        private const string ModId="probably_legal";
        private JudicialState state=new JudicialState();
        private string run;
        private StoreClientInstance visit;
        private StoreClient client;
        private Dossier active; private string selectedAid; private string selectedWanted; private string selectedSelf;
        private Func<ItemFeature,StoreClient,bool> originalExposure, knowledgeExposure;
        private string temporaryRefusal; private readonly HashSet<int> seenDisputes=new HashSet<int>(); 
        private void ReleaseDispute() { if(client!=null && temporaryRefusal!=null && client.clientBlackIdList!=null)client.clientBlackIdList.Remove(temporaryRefusal); temporaryRefusal=null; }
        private readonly HashSet<int> inspectedStolen=new HashSet<int>();
        private void Detach() { if(client!=null){ReleaseDispute();client.onItemAddedToCounters-=DisputeOffer;if(knowledgeExposure!=null && client.canClientExposeFeature==knowledgeExposure)client.canClientExposeFeature=originalExposure;client.onItemSold-=PlayerBought;client.onItemBought-=PlayerSold;client.onCaptureAction-=NativeCaptured;} client=null; originalExposure=null;knowledgeExposure=null; inspectedStolen.Clear(); seenDisputes.Clear(); }
        
        private void Start() { ModHook.OnGameLoadedLate += ResetRun; }
        private void OnDestroy() { ModHook.OnGameLoadedLate -= ResetRun; Detach(); }
        private void ResetRun() { selectedAid=null; selectedWanted=null; selectedSelf=null; Detach(); run=null; visit=null; active=null; }
        public JudicialState State { get { return state; } }
        public Dossier Current { get { return active; } }
        public bool HasClient { get { return client!=null; } }
        public AidCase CurrentAid { get { return active==null?null:state.aidCases.Find(x=>x.dossier==active.id); } }
        public void SelectAid(string id) { selectedAid=id; selectedWanted=null; selectedSelf=null; }
        public void ClearDefenseSelection() { selectedAid=null; selectedWanted=null; selectedSelf=null; }
        public void SelectSelf() { ClearDefenseSelection(); selectedSelf=PendingSelfCase?.tradeId; }
        public string ContextKey(bool defense) { if(!defense){if(client!=null && active==null)Observe();return run+":visit:"+active?.id;} if(selectedSelf!=null)return run+":self:"+selectedSelf; if(selectedWanted!=null)return run+":wanted:"+selectedWanted; var c=DefenseAid; return c!=null && c.status=="open"?run+":aid:"+c.id:run+":self:"+PendingSelfCase?.tradeId; }
        public string DefenseTarget { get { if(selectedSelf!=null)return "自辩："+selectedSelf; if(selectedWanted!=null)return "外部拘留："+selectedWanted; var c=DefenseAid; if(c!=null && c.status=="open")return "援助："+c.subject; return PendingSelfCase!=null?"自辩："+PendingSelfCase.tradeId:"无待处理案件"; } }
        private AidCase DefenseAid { get { if(selectedSelf!=null)return null; return selectedAid==null?CurrentAid:state.aidCases.Find(x=>x.id==selectedAid && x.status=="open"); } }
        public string LastMessage { get; private set; } = "";
        private void Update() {
            if (!PlayerStore.HasInstance || PlayerStore.Instance == null) { selectedAid=null; selectedWanted=null; selectedSelf=null; Detach(); run=null; visit=null; active=null; return; }
            var store=PlayerStore.Instance;
            if(string.IsNullOrEmpty(store.runID))return;
            if(run!=store.runID) {
                selectedAid=null; selectedWanted=null; selectedSelf=null; Detach(); run=store.runID; visit=null; active=null;
                var json=ModHelper.GetModData(ModId,"judicial.v1","");
                state=new JudicialState();
                if(!string.IsNullOrEmpty(json)) {
                    try { var loaded=JsonUtility.FromJson<JudicialState>(json); if(loaded!=null && loaded.schema==1 && loaded.dossiers!=null)state=loaded; }
                    catch(ArgumentException) {LastMessage="司法档案无法读取；使用空档案。";}
                }
            }
            if(!state.cameraOwned && state.camera!=null && (state.camera.battery<100 || state.camera.capacity>1 || state.camera.recording || (state.camera.pending!=null && state.camera.pending.Count>0) || (state.clips!=null && state.clips.Count>0))){state.cameraOwned=true;Save();} if(state.wantedCases==null)state.wantedCases=new List<WantedProceeding>(); if(state.ownedBooks==null)state.ownedBooks=new List<string>(); if(state.aidCases==null)state.aidCases=new List<AidCase>(); if(state.selfCases==null)state.selfCases=new List<SelfCase>(); if(state.knownStolenItems==null)state.knownStolenItems=new List<int>(); if(state.camera==null)state.camera=new JudicialCamera(); if(state.camera.pending==null)state.camera.pending=new List<RecordingEvidence>(); if(state.camera.selfDossiers==null)state.camera.selfDossiers=new List<string>(); if(state.trades==null)state.trades=new List<TradeEvidence>(); if(state.clips==null)state.clips=new List<RecordingEvidence>(); if(state.incidents==null)state.incidents=new List<LegalIncident>();
            SettleExpired(); bool aidChanged=false; foreach(var aid in state.aidCases)if(AidRules.Expire(aid,Today()))aidChanged=true; if(aidChanged)Save(); AdvanceWanted(store); if(selectedWanted!=null && !state.wantedCases.Exists(x=>x.id==selectedWanted && x.status=="detained"))selectedWanted=null; if(selectedAid!=null && !state.aidCases.Exists(x=>x.id==selectedAid && x.status=="open"))selectedAid=null; var v=store.IsClientPresent()?store.currentClientInstance:null;
            if(v==visit && (client!=null || v==null))return;
            // Recording is manually controlled across visits; capacity limits retained customer clips.
            Detach(); visit=v; active=null;
            if(v!=null && store.IsClientPresent()) {client=v.GetClientBlueprint(); if(client!=null){client.onItemSold+=PlayerBought;client.onItemBought+=PlayerSold;client.onCaptureAction+=NativeCaptured; if(client.isWanted)RegisterWanted(); Observe(); AttachKnowledgeExposure(); client.onItemAddedToCounters+=DisputeOffer;}}
        }
                public string AuditTrades() { int established=0, unknown=0; foreach(var t in state.trades) { if(t.G02=="Established")established++; else if(t.G02=="Unknown")unknown++; } return LastMessage="自辩审查：G02构成事实 "+established+"；知情证据不足 "+unknown+"。不改变原版裁定。"; }
        public string InspectOffer() {
            if(client==null || EmporiumEntry.Instance==null)return LastMessage="没有可核查的货品。";
            int n=0; foreach(var item in EmporiumEntry.Instance.GetAllNonOwnedItem()) if(item!=null && StolenHelper.IsStolenItem(item)){inspectedStolen.Add(item.uniqueId); if(!state.knownStolenItems.Contains(item.uniqueId))state.knownStolenItems.Add(item.uniqueId);n++;}
            Save(); return LastMessage="已核查柜台赃物标记："+n+" 件；不代表卖方知情。";
        }
        private void DisputeOffer(GameItem item) { try { EvaluateDisputeOffer(item); } catch(Exception) { ReleaseDispute(); } }
        private void EvaluateDisputeOffer(GameItem item) {
            if(client==null || active==null || item==null || active.disputeItem!=null || client.isWanted || client.isAug || !CustomerKnowledge.SupportsBuyer(client.identifier) || !GeneralHelper.IsItemOwned(item) || !StolenHelper.IsStolenItem(item) || client.clientBlackIdList==null || !seenDisputes.Add(item.uniqueId))return;
            if(!client.IsClientBuyingThisItem(item))return;
            EnsureKnowledge();
            var tag=item.GetTagReadonly(StolenHelper.STOLEN_VALUE_INT);
            int heat=tag==null?0:tag.GetInt();
            if(!GoodsDispute.Detect(active.knowledge.stolen,heat,UnityEngine.Random.Range(0,100)))return;
            if(client.clientBlackIdList.Contains(item.identifier))return;
            temporaryRefusal=item.identifier;client.clientBlackIdList.Add(temporaryRefusal);
            active.disputeItem=item.identifier;active.disputeId=item.uniqueId;
            if(!state.knownStolenItems.Contains(item.uniqueId))state.knownStolenItems.Add(item.uniqueId);
            StoreReputation.ModCurrentClientReputation(-2,false);
            Save();
        }
        public bool HasGoodsDispute { get { return client!=null && active!=null && temporaryRefusal!=null && !active.disputeAttempted; } }
        public string DisputeDialogue { get { if(client==null || active==null || active.disputeItem==null)return ""; return active.disputeAccepted?"顾客：也许你说得对，那我就收下吧。":active.disputeAttempted?"顾客：别拿法律糊弄我，我不买。":"顾客：这是赃物！我不想趟这浑水。"; } }
        public string BluffGoods() {
            if(!OwnsLaw("G02") || !HasGoodsDispute)return LastMessage="需要通用法及尚未辩解的赃物争议。";
            EnsureKnowledge();active.disputeAttempted=true;
            active.disputeAccepted=GoodsDispute.Bluff(active.knowledge.law,UnityEngine.Random.Range(0,100));
            if(active.disputeAccepted)ReleaseDispute();
            Save();return LastMessage="玩家：我不知道这是赃物，你也不知道，就不构成G02。 "+DisputeDialogue;
        }
        private void PlayerBought(GameItem item,int price) { RecordTrade(item,price,"purchase"); }
        private void PlayerSold(GameItem item,int price) { RecordTrade(item,price,"sale"); }
        private void RecordTrade(GameItem item,int price,string direction) {
            if(item==null || client==null || string.IsNullOrEmpty(run))return;
            try {
                Observe(); bool stolen=StolenHelper.IsStolenItem(item);
                var trade=new TradeEvidence{id=run+":trade:"+(++state.sequence),dossier=active.id,item=item.identifier,itemId=item.uniqueId,credits=price,direction=direction,stolen=stolen,contrabandLevel=ContrabandHelper.GetContrabandLevelInInt(item),knownBefore=inspectedStolen.Contains(item.uniqueId) || state.knownStolenItems.Contains(item.uniqueId),recorded=state.camera.recording};
                trade.covertRecorded=CovertEvidence.Records(active.covertKind,true,trade.stolen,trade.knownBefore); state.trades.Add(trade);
                var charge=JudicialServices.Open(trade,Today()); if(charge!=null)state.selfCases.Add(charge);
                // Record only demonstrated player knowledge; seller intent and permits remain unknown.
                if(trade.recorded && stolen && trade.knownBefore)state.camera.RecordSelfOffense(active.id,trade.id);
                if(direction=="purchase" && trade.recorded && stolen && active.questions!=null && active.questions.recordedAdmission && active.admittedItemIds!=null && active.admittedItemIds.Contains(item.uniqueId) && CaptureIncident(LegalIncident.RecordedTrade(active.id,trade.id,client.clientFaction==StoreClient.FACTION_SECURITY))){if(trade.knownBefore)state.camera.RecordSelfOffense(active.id,trade.id);active.summary="已录得知情证词及同一物品的完成交易；买卖双方责任分别审查。知情收购不能领取举报奖金。";}
                Save();
            } catch(Exception) { LastMessage="交易证据登记失败；原版交易不受影响。"; }
        }
        private void NativeCaptured() {
            try {
                if(client==null || !client.reported || client.isWanted || client.isAug || !state.camera.recording)return;
                if(!client.IsSellingStolen() && !client.IsSellingContraband())return;
                Observe();
                // Native acceptance is a referral, not proof of knowledge or absence of a permit.
                active.summary="原版治安举报已受理；尚未独立证实G02知情交易或G04无证交易，不另发司法奖金。";
                Save();
            } catch(Exception) { LastMessage="司法部举报登记失败；保留原版事件。"; }
        }
        public string ReportCurrent() {
            if(client==null || !state.camera.recording || client.isWanted || client.isAug || !client.CanReport())return LastMessage="当前不满足司法部交易举报条件；通缉身份不作为定罪证据。";
            if(!client.IsSellingStolen() && !client.IsSellingContraband())return LastMessage="缺少原版赃物或违禁品举报依据。";
            var store=PlayerStore.Instance;
            if(store.currentClientInstance!=visit || store.isClientBeingArrested)return LastMessage="来访已变化或正在执行逮捕。";
            Observe(); if(!state.camera.CanCapture(active.id))return LastMessage="录像容量已满，请先关闭并提交录像。"; store.OnCustomerReported(); return LastMessage="已交由原版治安流程；原版奖励照常，司法奖金须另有完整证据。";
        }
        private bool ConsumeOwned(string id) {
            if(EmporiumEntry.Instance==null)return false;
            foreach(var item in EmporiumEntry.Instance.GetAllOwnedItemsShallow(false)) {
                if(item==null || item.identifier!=id || item.unitCount<1)continue;
                if(item.unitCount==1)item.Destroy(); else item.SetUnitCount(item.unitCount-1);
                return true;
            } return false;
        }
        public string BuyCamera() { if(string.IsNullOrEmpty(run) || state.cameraOwned)return LastMessage="摄像头已拥有或店铺未加载。"; if(!PlayerStore.Instance.HasCredit(400))return LastMessage="需要400信用点。"; ModHelper.AddCredit(-400,false);state.cameraOwned=true;Save();return LastMessage="已购入司法监察摄像头。"; }
        public string UpgradeCamera() { if(!state.cameraOwned)return LastMessage="请先购买摄像头。";
            if(string.IsNullOrEmpty(run) || state.camera.recording || state.camera.capacity>=10)return LastMessage="当前不可升级。";
            if(!ConsumeOwned("electronic1"))return LastMessage="需要一件普通电子元件。";
            state.camera.Upgrade(); Save(); return LastMessage="摄像头容量增加1。";
        }
        public string RechargeCamera() { if(!state.cameraOwned)return LastMessage="请先购买摄像头。";
            if(string.IsNullOrEmpty(run) || state.camera.recording || state.camera.battery>80)return LastMessage="摄像头须关闭且至少缺20点电量。";
            if(!ConsumeOwned("battery_dis100"))return LastMessage="需要一枚一次性电池。";
            state.camera.battery=100; Save(); return LastMessage="已消耗一次性电池，电量恢复至100。";
        }
        public string StartCamera() { if(!state.cameraOwned)return LastMessage="请先购买摄像头。"; if(string.IsNullOrEmpty(run))return LastMessage="需要加载店铺。"; if(!state.camera.Start())return LastMessage="电量不足或已开启。"; Save(); return LastMessage="真实交易监察已开启，消耗20电量。"; }
        public string StopCamera() { if(!state.camera.recording)return LastMessage="摄像头未开启。"; if(state.camera.Stop()){state.reputation-=2; ModHelper.AddCredit(-30,false);} Save(); return LastMessage="监察结束。"; }
        public string SubmitClips() {return SubmitClips(null);}
        private string SubmitClips(string dossier) { if(string.IsNullOrEmpty(run) || state.camera.recording)return LastMessage="请先结束录像。"; int n=state.camera.Submit(state.clips,dossier); int cash=0,rep=0; foreach(var clip in state.clips){int c,r;if(JudicialRewards.Claim(clip,out c,out r)){cash+=c;rep+=r;}} state.reputation+=rep; Save(); if(cash>0)ModHelper.AddCredit(cash,false); return LastMessage="已归档 "+n+" 段；司法奖金 "+cash+"，声望 +"+rep+"。"; }
        public string Observe() {
            if(client==null)return LastMessage="当前没有可登记的原版顾客。";
            if(active==null) {
                active=new Dossier { id=run+":"+(++state.sequence), subject=client.identifier, faction=client.clientFaction, day=Today(), wanted=client.isWanted, summary="柜台来访；尚未核实违法事实。" };
                active.covertKind=CovertEvidence.Assign(CovertGroup(), !client.isWanted && !client.isAug && (CustomerKnowledge.SupportsBuyer(client.identifier) || client.clientFaction==StoreClient.FACTION_MIDDLE), UnityEngine.Random.Range(0,100)); state.dossiers.Add(active);
                Save();
            }
            return LastMessage="已登记来访案卷；通缉身份不等于定罪。";
        }
        private string CovertGroup() { string f=client.clientFaction; return f==StoreClient.FACTION_MIDDLE?"resident":f==StoreClient.FACTION_UPPER?"upper":f==StoreClient.FACTION_CRIME?"crime":client.identifier=="scavGeneral"?"scavenger":f==StoreClient.FACTION_LOWER?"lower":"other"; }
        public string SuspiciousDialogue { get { return client!=null && active!=null?CovertEvidence.Prompt(active.covertKind):""; } }
        public string ChallengeCovert() {
            if(client==null || active==null || !OwnsLaw("G06"))return LastMessage="需要当前顾客及通用法。";
            if(active.covertAsked)return LastMessage="对方不再回应此问题。";
            if(active.covertKind!=2)return LastMessage="顾客：我只是想确认商品来源。";
            bool captured=CovertEvidence.CounterEvidence(active.covertKind,active.covertAsked,state.camera.recording,state.camera.CanCapture(active.id));
            active.covertAsked=true;
            if(captured && RecordBribery()){active.summary="模组便衣索贿证词：以私人利益换取不正当公务待遇；G06，待归档。";}
            Save();
            return LastMessage="顾客（模组补充事件）：我是治安部的。给我50信用点，我就违规放过你的店。玩家拒绝。"+(captured?" 已取得G06索贿记录，关闭摄像头后引用G06确认。":" 未取得有效记录。");
        }
        private bool CaptureIncident(LegalIncident incident) {
            if(state.incidents.Exists(x=>x.id==incident.id))return false;
            if(!state.camera.Capture(incident.dossier,incident.id,false))return false;
            state.incidents.Add(incident);return true;
        }
        private bool RecordBribery(){return CaptureIncident(LegalIncident.RecordedBribery(active.id));}
        private int ReviewCurrent(string[] laws) {
            if(state.camera.recording || active==null || client==null)return 0;
            var clip=state.camera.pending.Find(x=>x.dossier==active.id);
            if(clip==null)return 0;
            // Recover only the explicitly recorded legacy relief admission.
            if(clip.reliefRecorded && !clip.reliefConfirmed && !state.incidents.Exists(x=>x.id==active.id+":L04"))
                state.incidents.Add(LegalIncident.RecordedRelief(active.id));
            if(clip.reliefRecorded && !clip.tradeIds.Contains(active.id+":L04"))clip.tradeIds.Add(active.id+":L04");
            return IncidentReview.Confirm(clip,state.incidents,laws);
        }
        public Verdict EvaluateCurrent(string law) { if(client==null)return Verdict.Unknown; var f=new FactSet(); if(client.clientFaction==StoreClient.FACTION_LOWER)f.AddScope("lower"); if(client.clientFaction==StoreClient.FACTION_UPPER)f.AddScope("upper"); if(client.clientFaction==StoreClient.FACTION_MIDDLE || client.clientFaction==StoreClient.FACTION_CRIME)f.AddScope("resident"); if(client.clientFaction==StoreClient.FACTION_TOURIST)f.AddScope("interstellar"); if(client.identifier!=null && client.identifier.IndexOf("iceMiner",StringComparison.OrdinalIgnoreCase)>=0)f.AddScope("labor"); f.Set("officer",client.clientFaction==StoreClient.FACTION_SECURITY); return IncidentReview.Evaluate(active?.id,law,state.incidents,LegalEngine.Evaluate(law,f)); }
        private void RegisterWanted() {
            if(client==null || !client.isWanted || state.wantedCases.Exists(x=>x.subject==client.identifier))return;
            var c=WantedJustice.Register(client.identifier,run+":wanted:"+client.identifier,Today(),UnityEngine.Random.Range(0,4));
            if(c!=null){state.wantedCases.Add(c);Save();}
        }
        private void AdvanceWanted(PlayerStore store) {
            // Native arrestedClients is populated on ANY wanted visit, not on arrest; never use it as custody proof.
            var live=store.IsClientPresent()?store.currentClientInstance:null;
            var id=live==null?"":live.GetClientBlueprint()?.identifier;
            bool change=false;
            foreach(var c in state.wantedCases)if(WantedJustice.Advance(c,Today(),id==c.subject))change=true;
            if(change)Save();
        }
        public string SelectWanted(string id) {
            var c=state.wantedCases.Find(x=>x.id==id); if(c==null || c.status!="detained")return LastMessage="该案当前不可受理。";
            WantedJustice.Retain(c);ClearDefenseSelection();selectedWanted=id;Save();return LastMessage="已接受司法部外部拘留辩护委托。请引用法典。";
        }
        public string RequestAid() {
            if(client==null)return LastMessage="当前没有顾客。";
            Observe(); if(CurrentAid!=null)return LastMessage="本次来访已有援助申请。";
            var c=AidRules.Open(active.id,client.identifier,client.isWanted,Today()); c.knowledgeLow=c.kind=="consultation" && UnityEngine.Random.Range(0,100)<35;
            // Only the specific original mistaken-identity visit has an explicit identity dispute.
            if(c.kind=="identity" && client.isWanted)c.testimony.Add("identity-dispute");
            state.aidCases.Add(c); active.summary="已登记法律援助申请。"; Save();
            return LastMessage="援助已登记；可补充询问并从法典引用适用条文。";
        }
        public string AidQuestion() {
            var c=CurrentAid; int p=AidRules.Prompt(c,UnityEngine.Random.Range(0,3));
            if(p<0)return LastMessage="暂无开放援助案件。";
            string[] prompts={"你还有什么隐瞒的吗？","还有什么要补充的吗？","请从实招来，否则我无法准确给予援助。"};
            string detail=c.kind=="identity"?"顾客声称通缉身份有误（尚未核实）。":c.kind=="eleanor"?"案卷需区分威胁、保释与证据来源。":c.kind=="serpico"?"案卷需区分贿赂、举报与执法权限。":"尚无更多已核实证词。";
            Save();return LastMessage=prompts[p]+" "+detail;
        }
        public bool OwnsBook(string book) {return state.ownedBooks.Contains(book); }
        public string BuyBook(string book) { if(string.IsNullOrEmpty(run) || Array.IndexOf(Codex.Books,book)<0 || OwnsBook(book))return LastMessage="法典不可重复购买。"; int price=book==Codex.Books[0]?100:150; if(!PlayerStore.Instance.HasCredit(price))return LastMessage="信用点不足。"; ModHelper.AddCredit(-price,false);state.ownedBooks.Add(book);Save();return LastMessage="已购买法典："+book; }
        private bool OwnsLaw(string law) { foreach(var a in Codex.Articles)if(a.Id==law)return OwnsBook(a.Book); return false; }
        private void AttachKnowledgeExposure() {
            if(client==null || client.isWanted || client.isAug || !CustomerKnowledge.SupportsBuyer(client.identifier))return;
            if(client.clientFaction!=StoreClient.FACTION_UPPER && client.clientFaction!=StoreClient.FACTION_LOWER)return;
            Observe();EnsureKnowledge();
            var profile=active.knowledge;var dossier=active.id;
            var native=client.canClientExposeFeature;
            originalExposure=native;
            knowledgeExposure=(feature,buyer)=>{
                if(feature==null || !CustomerKnowledge.CounterfeitCategory(feature.category))return native!=null && native(feature,buyer);
                return profile.DetectCounterfeit(dossier,feature.parentItemUniqueId,feature.category);
            };
            client.canClientExposeFeature=knowledgeExposure;
        }
        private void EnsureKnowledge() {
            if(active==null || client==null)return;
            if(active.knowledge==null){
                string f=client.clientFaction;
                string group=f==StoreClient.FACTION_UPPER?"upper":f==StoreClient.FACTION_LOWER?"lower":f==StoreClient.FACTION_SECURITY?"security":f==StoreClient.FACTION_CRIME?"crime":f==StoreClient.FACTION_MIDDLE?"resident":f==StoreClient.FACTION_TOURIST?"tourist":"other";
                active.knowledge=CustomerKnowledge.Create(group,UnityEngine.Random.Range(-20,21),UnityEngine.Random.Range(-20,21),UnityEngine.Random.Range(-20,21),UnityEngine.Random.Range(-20,21));
                if(active.covertKind==2)active.knowledge.law=95; active.knowledgeLow=!active.knowledge.KnowsLaw;active.knowledgeChecked=true;Save();
            }
        }
        public string QuestionOrigin(int approach) {
            if(client==null || !OwnsLaw("G02"))return LastMessage="需要当前顾客及通用法。";
            Observe(); if(active.questions==null)active.questions=new QuestionRecord();
            EnsureKnowledge();
            int result=QuestionRules.Ask(active.questions,approach,client.IsSellingStolen() && active.knowledge.stolen>=50,active.knowledgeLow,state.camera.recording,UnityEngine.Random.Range(0,100));
            if(result<0)return LastMessage="本次来访已问过这类问题。";
            if(result==1){InspectOffer(); if(active.admittedItemIds==null)active.admittedItemIds=new List<int>(); if(EmporiumEntry.Instance!=null)foreach(var item in EmporiumEntry.Instance.GetAllNonOwnedItem())if(item!=null && StolenHelper.IsStolenItem(item) && !active.admittedItemIds.Contains(item.uniqueId))active.admittedItemIds.Add(item.uniqueId); active.summary="模组补充证词：顾客承认知悉赃物来源；尚未证明完成交易。";}
            Save();
            if(result==1)return LastMessage="顾客：好吧，我知道那些东西不是合法得来的。（模组证词；"+(active.questions.recordedAdmission?"开启监察时取得":"未录像")+"）";
            if(result==2)return LastMessage="顾客：我刚才已经说过了。";
            return LastMessage="顾客：我没有更多可以说的。";
        }
        public bool CanAskRelief { get { return client!=null && active!=null && OwnsLaw("L04") && !active.reliefAsked && ReliefConfession.Eligible(CovertGroup(),active.covertKind,client.isWanted || client.isAug || !CustomerKnowledge.SupportsBuyer(client.identifier)); } }
        public string AskRelief() { if(!CanAskRelief)return LastMessage="当前顾客不适用或已询问。"; EnsureKnowledge(); active.reliefAsked=true; bool admits=ReliefConfession.Admits(active.knowledge.law,UnityEngine.Random.Range(0,100)); bool captured=admits && state.camera.CaptureRelief(active.id); if(captured)CaptureIncident(LegalIncident.RecordedRelief(active.id)); Save(); return LastMessage=admits?"顾客（模组事件）：我以前偷过下层区发放的救济物资，还私自拿去卖了。"+(captured?" 已记录L04供述；关闭摄像头后引用L04。":" 未取得录像。"):"顾客：我没什么可以告诉你的。"; }
        public string ConfirmRelief() { return NativeSubmit(false,new[]{"L04"}); }
        private string GoodsInquiry(string law) {
            if((law!="G02" && law!="G04") || EmporiumEntry.Instance==null)return "";
            int recognized=0, offered=0;
            foreach(var item in EmporiumEntry.Instance.GetAllNonOwnedItem()) {
                if(item==null)continue;
                offered++;
                bool flag=law=="G02"?StolenHelper.IsStolenItem(item):ContrabandHelper.IsContraband(item);
                if(active.knowledge.RecognizesOfferedGoods(active.id,item.uniqueId,law,flag))recognized++;
            }
            if(offered==0)return "";
            return recognized>0?" 顾客表示眼前货物中有可疑品（仅为模组线索，不构成供认或证据）。":" 顾客未指出可疑品（不代表货物合法）。";
        }
        public string NativeInquiry(string law) {
            if(client==null)return LastMessage="没有当前顾客。";
            var r=LegalEngine.Find(law); if(!OwnsLaw(law))return LastMessage="先购买相应法典。"; if(r==null)return LastMessage="无此法条。";
            Observe(); EnsureKnowledge(); if(law=="G06" && active.covertKind>0)return ChallengeCovert(); return LastMessage="询问 "+law+"，顾客（模组补充对话）："+(active.knowledgeLow?"我不太懂这条规定。":"我知道这条规定。")+"；法律知识不等于犯罪知情。"+(law=="G02" || law=="G03" || law=="G04" ? (" 商品鉴别经验："+(active.knowledge.Expertise(law)>=70?"丰富":active.knowledge.Expertise(law)>=40?"一般":"有限")+"（不是违法证据）。"):"")+GoodsInquiry(law);
        }
        public string NativeSubmit(bool defense,string[] laws) {
            if(laws==null || laws.Length==0)return LastMessage="请引用法条。"; foreach(var law in laws)if(!OwnsLaw(law))return LastMessage="先购买相应法典。";
            if(defense) {
                if(selectedSelf!=null) { var self=state.selfCases.Find(x=>x.tradeId==selectedSelf && !x.settled); if(self==null)return LastMessage="所选自辩案件已经结案，请重新选择。"; foreach(var law in laws)if(law=="G02" || law=="G09"){var selfResult=SettleCase(self,law,false,false);selectedSelf=null;return selfResult;} return LastMessage="没有适用于所选自辩的法条。"; }
                if(selectedWanted!=null) {
                    var w=state.wantedCases.Find(x=>x.id==selectedWanted);
                    int reward=WantedJustice.Defend(w,laws,Today());
                    if(reward<0)return LastMessage="外部拘留复核须在期限内援引G09。";
                    if(reward>0){ModHelper.AddCredit(reward,false);state.reputation+=3;}
                    selectedWanted=null;Save();return LastMessage=w.result+" 辩护报酬 "+reward;
                }
                if((DefenseAid==null || DefenseAid.status!="open") && PendingSelfCase!=null) {
                    foreach(var law in laws)if(law=="G02" || law=="G09")return SelfDefense(law);
                    return LastMessage="没有适用于当前自辩的法条。";
                }
                var c=DefenseAid; if(c==null)return LastMessage="请先登记援助。";
                foreach(var law in laws)AidRules.Cite(c,law);
                string result=AidRules.Review(c); if(c.status!="open")selectedAid=null; Save();return LastMessage=result;
            }
            if(ReviewCurrent(laws)>0){Save();return SubmitClips(active.id);}
            // The native report API is selected only for matching transaction articles.
            bool relevant=false;
            foreach(var law in laws)if((law=="G02" && client!=null && client.IsSellingStolen()) || (law=="G04" && client!=null && client.IsSellingContraband()))relevant=true;
            return relevant?ReportCurrent():LastMessage="当前证据不能支持所选指控。";
        }
        public string NativeBluff(string law) { if(selectedSelf!=null)return LastMessage="自辩证据审查不接受无依据的狡辩。"; if(selectedWanted!=null)return LastMessage="外部拘留复核要求证据，不接受狡辩。"; if(!OwnsLaw(law))return LastMessage="先购买相应法典。";
            var c=DefenseAid;
            bool ok=AidRules.Bluff(c,law,UnityEngine.Random.Range(0,100));
            Save();return LastMessage=ok?"对方接受延期一天；事实不变。":"复核方不接受该论证，狡辩无效。";
        }
        private int Today() { var station=StoreStation.Instance; return station==null?0:station.dayCounter; }
        public SelfCase PendingSelfCase { get { return state.selfCases.Find(x=>!x.settled && x.filedDay<=Today()); } }
        private void SettleExpired() {
            int day=Today(); foreach(var charge in state.selfCases)if(!charge.settled && day>=charge.dueDay)SettleCase(charge,null,true,true);
        }
        private string SettleCase(SelfCase charge,string article,bool accept,bool deadline) {
            var trade=state.trades.Find(x=>x.id==charge.tradeId);
            int fine=JudicialServices.Resolve(charge,trade,article,accept,deadline);
            if(fine<0)return LastMessage="法条不适用或案件已结。";
            if(fine>0){ModHelper.AddCredit(-fine,false);state.reputation-=4;}
            Save(); return LastMessage=charge.outcome;
        }
        public string SelfDefense(string article,bool accept=false) {
            var charge=PendingSelfCase; if(charge==null)return LastMessage="暂无待处理自辩案件。";
            return SettleCase(charge,article,accept,false);
        }
        public string ClaimProtection() {
            if(string.IsNullOrEmpty(run) || !PlayerStore.HasInstance)return LastMessage="未加载店铺。";
            var store=PlayerStore.Instance;
            int cash=JudicialServices.ProtectionGrant(state.reputation,store.lastTheftDay,store.lastTheftValue,Today(),state.lastProtectionClaimDay);
            if(cash<=0)return LastMessage="没有符合条件的近期盗窃损失，或已申领。";
            state.lastProtectionClaimDay=store.lastTheftDay; ModHelper.AddCredit(cash,false); Save();
            return LastMessage="司法部损失援助："+cash+" 信用点。";
        }
        public bool CanClaimEleanorBailAid { get { return client!=null && client.identifier=="eleanorBailOfficer" && state.reputation>=40 && !state.eleanorBailAid; } }
        public string ClaimEleanorBailAid() { if(client==null || client.identifier!="eleanorBailOfficer" || state.reputation<40 || state.eleanorBailAid)return LastMessage="当前不符合保释援助条件。"; state.eleanorBailAid=true; ModHelper.AddCredit(500,false);Save();return LastMessage="司法部拨付500信用点保释援助；请在原版对话中选择支付保释金。"; }
        public string ClaimVandalismAid() { if(string.IsNullOrEmpty(run) || !PlayerStore.HasInstance)return LastMessage="未加载店铺。"; int grant=JudicialServices.VandalismGrant(state.reputation,PlayerStore.Instance.isVandalized,state.vandalismAid); if(grant<=0)return LastMessage="尚无符合条件的店铺破坏援助，或已领取。"; state.vandalismAid=true;ModHelper.AddCredit(grant,false);Save();return LastMessage="司法部紧急修缮拨款："+grant+" 信用点（每局限一次）。"; }
        public string ProtectionStatus() {
            if(state.reputation>=100)return "司法保护：盗窃损失75%，上限2500；破坏修缮援助600。";
            if(state.reputation>=40)return "司法保护：盗窃损失50%，上限1000。";
            return "司法协作资格：基础法律咨询。";
        }
        private void Save() {
            if(!string.IsNullOrEmpty(run) && PlayerStore.HasInstance && PlayerStore.Instance.runID==run)
                ModHelper.SetModData(ModId,"judicial.v1",JsonUtility.ToJson(state));
        }
    }
}




























