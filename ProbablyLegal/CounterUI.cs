using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProbablyLegal
{
    public sealed class CounterUI : MonoBehaviour
    {
        private PumpCase current; private CameraLedger camera = new CameraLedger();
        private bool visible;
        private string pendingArticle; private bool defenseMode;
        private int tab; private int mainTab; private Vector2 nativeScroll; private string nativePending; private string nativeContext; private bool nativeDefense; private int nativeBook; private readonly List<string> nativeSelected=new List<string>();
        private int book; private int practiceBook, practiceIndex, practiceVariant; private string practiceResult="";
        private int windowId;
        private int caseNumber;
        private Vector2 scroll;
        private Rect window;
        private string notice = "";
        private readonly List<string> selected = new List<string>();
        private static readonly string[] Tabs = { "柜台", "法典", "案卷" };

        private void Awake()
        {
            windowId = GetInstanceID();
        }

        private void Update()
        {
            if (SceneManager.GetActiveScene().name != "InventoryScene")
            {
                visible = false;
                current = null;
                caseNumber = 0; camera = new CameraLedger();
                return;
            }
            if (Input.GetKeyDown(KeyCode.F7)) ToggleWindow();
            if (current != null)
            {
                bool wasRecording = current.Recording;
                current.Tick(Time.deltaTime);
                if (wasRecording && !current.Recording) notice = "电量耗尽，监察会话已结束。";
            }
        }

        private void ToggleWindow()
        {
            visible = !visible;
            if (!visible) return;
            float width = Mathf.Min(610f, Screen.width - 16f);
            float height = Mathf.Min(690f, Screen.height - 16f);
            window = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
        }

        private void OnGUI()
        {
            if (SceneManager.GetActiveScene().name != "InventoryScene") return;
            if (!visible)
            {
                var real = GetComponent<JudicialBridge>(); string text = (real != null && real.State.camera.recording) || (current != null && current.Recording) ? "● 上传中 · F7" : "司法部 · F7";
                if (GUI.Button(new Rect(8, Screen.height - 44, 112, 36), text)) ToggleWindow();
                if(real!=null && !string.IsNullOrEmpty(real.DisputeDialogue)) GUI.Box(new Rect(8,Screen.height-172,Mathf.Min(460,Screen.width-16),60),real.DisputeDialogue);
                if(real!=null && !string.IsNullOrEmpty(real.SuspiciousDialogue)) GUI.Box(new Rect(8,Screen.height-108,Mathf.Min(460,Screen.width-16),60),real.SuspiciousDialogue);
                return;
            }
            window.width = Mathf.Min(610f, Screen.width - 16f);
            window.height = Mathf.Min(690f, Screen.height - 16f);
            window.x = Mathf.Clamp(window.x, 0, Screen.width - window.width);
            window.y = Mathf.Clamp(window.y, 0, Screen.height - window.height);
            window = GUILayout.Window(windowId, window, DrawWindow, "深空当铺 · 可能是法律");
        }

        private void DrawWindow(int id)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("司法部 · 原版案卷与独立演练");
            if (GUILayout.Button("收起  F7", GUILayout.Width(90))) ToggleWindow();
            GUILayout.EndHorizontal();
            var bridge = GetComponent<JudicialBridge>();
            mainTab=GUILayout.Toolbar(mainTab,new[]{"原版柜台","原版法典","原版案卷","独立演练","法条训练"});
            nativeScroll=GUILayout.BeginScrollView(nativeScroll);
            if(mainTab==1 && bridge!=null) DrawNativeCodex(bridge); else if(mainTab==2 && bridge!=null) DrawNativeDossiers(bridge);
            else if (mainTab==0 && bridge != null) {
                if(!string.IsNullOrEmpty(bridge.SuspiciousDialogue)){GUILayout.Label(bridge.SuspiciousDialogue); if(bridge.OwnsBook("通用法") && GUILayout.Button("G06 · 询问是否要求私下利益"))notice=bridge.ChallengeCovert();}
                if(!string.IsNullOrEmpty(bridge.DisputeDialogue))GUILayout.Label(bridge.DisputeDialogue);
                if(bridge.HasGoodsDispute && bridge.OwnsBook("通用法") && GUILayout.Button("G02 · 即时狡辩"))notice=bridge.BluffGoods();
                GUILayout.Label("原版案卷：" + bridge.State.dossiers.Count + " · " + bridge.ProtectionStatus());
                if (GUILayout.Button("登记当前原版顾客")) notice = bridge.Observe();
                if(!bridge.State.cameraOwned && GUILayout.Button("购买司法监察摄像头 · 400信用点"))notice=bridge.BuyCamera();
                GUILayout.Label("原版监察：电量 "+bridge.State.camera.battery+" | 档案 "+bridge.State.camera.pending.Count+"/"+bridge.State.camera.capacity+" | 交易 "+bridge.State.trades.Count);
                if (GUILayout.Button("核查原版柜台赃物")) notice=bridge.InspectOffer();
                if (GUILayout.Button("司法交易自辩审查")) notice=bridge.AuditTrades();
                if (bridge.State.reputation>=40 && GUILayout.Button("申请司法部盗窃损失援助"))notice=bridge.ClaimProtection();
                if(bridge.State.reputation>=40 && !bridge.State.vandalismAid && GUILayout.Button("申请紧急修缮拨款"))notice=bridge.ClaimVandalismAid();
                if(bridge.CanClaimEleanorBailAid && GUILayout.Button("申请埃莉诺保释援助"))notice=bridge.ClaimEleanorBailAid();
                if(bridge.PendingSelfCase!=null) {
                    GUILayout.Label("待处理自辩案件 · 截止第 "+bridge.PendingSelfCase.dueDay+" 日");
                    if(GUILayout.Button("打开法典进行自辩")){bridge.SelectSelf();mainTab=1;nativeDefense=true;nativeSelected.Clear();nativePending=null;}
                    GUILayout.BeginHorizontal();
                    if(bridge.OwnsBook("通用法") && GUILayout.Button("G02 指出知情证据不足"))notice=bridge.SelfDefense("G02");
                    if(bridge.OwnsBook("通用法") && GUILayout.Button("G09 要求审查证据"))notice=bridge.SelfDefense("G09");
                    if(GUILayout.Button("接受裁定"))notice=bridge.SelfDefense(null,true);
                    GUILayout.EndHorizontal();
                }
                if (GUILayout.Button(bridge.State.camera.recording?"关闭原版监察":"开启原版监察")) notice=bridge.State.camera.recording?bridge.StopCamera():bridge.StartCamera();
                if (bridge.State.camera.recording && GUILayout.Button("转交原版治安举报（非司法定罪）")) notice=bridge.ReportCurrent();
                if (!bridge.State.camera.recording && GUILayout.Button("归档监察录像（未确认供述无奖励）")) notice=bridge.SubmitClips();
                if (!bridge.State.camera.recording && bridge.Current!=null && bridge.State.camera.pending.Exists(x=>x.dossier==bridge.Current.id && x.reliefRecorded && !x.reliefConfirmed) && GUILayout.Button("呼叫司法部 · 确认L04"))notice=bridge.ConfirmRelief();
                if (!bridge.State.camera.recording) {
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("电子元件升级"))notice=bridge.UpgradeCamera();
                    if(GUILayout.Button("一次性电池充电"))notice=bridge.RechargeCamera();
                    GUILayout.EndHorizontal();
                }
                if(bridge.HasClient && bridge.OwnsBook("通用法")) { GUILayout.Label("G02 · 来源质询（每种话术每次来访限一次）"); if(GUILayout.Button("这东西从哪里来的？"))notice=bridge.QuestionOrigin(0); if(GUILayout.Button("原来的主人同意你出售吗？"))notice=bridge.QuestionOrigin(1); if(GUILayout.Button("如果查到原主，你能解释吗？"))notice=bridge.QuestionOrigin(2); }
                if(bridge.CanAskRelief && GUILayout.Button("L04 · 你以前偷过救济物资吗？"))notice=bridge.AskRelief();
                if (GUILayout.Button("登记法律援助申请")) notice = bridge.RequestAid();
                if(bridge.CurrentAid!=null && GUILayout.Button("法律援助：补充询问"))notice=bridge.AidQuestion();
                if (bridge.Current != null) GUILayout.Label("当前案卷：" + bridge.Current.subject + " · " + bridge.Current.summary);
                if (current == null && !string.IsNullOrEmpty(notice)) GUILayout.Label(notice);
            }
            if (mainTab==3 && current == null)
            {
                GUILayout.Label("接待一位出手旧泵的顾客，核对来历，再决定买下、举报或替他辩护。");
                if (GUILayout.Button("接待冰矿工")) NewCase(false);
                if (GUILayout.Button("接待治安部人员")) NewCase(true);
            }
            else if(mainTab==3 && current!=null) {
                GUILayout.Label(string.Format("第 {0} 案   信用点 {1}   司法部声望 {2}   电量 {3:0.0}",
                    caseNumber, current.Credits, current.Reputation, current.Battery));
                GUILayout.Label("录像容量 " + camera.Pending + "/" + current.CameraCapacity + " · 电子元件 " + current.Components); if (!current.Recording && camera.Pending > 0 && GUILayout.Button("提交录像批次")) notice = current.Act("upload");
                if (!current.Recording && GUILayout.Button("消耗普通电子元件升级摄像头")) notice = current.Act("upgrade");
                GUILayout.Label(current.Recording ? "● 正在上传至司法部" : "○ 摄像头关闭");
                int nextTab = GUILayout.Toolbar(tab, Tabs);
                if (tab != nextTab)
                {
                    tab = nextTab;
                    scroll = Vector2.zero;
                }
                scroll = GUILayout.BeginScrollView(scroll);
                if (tab == 0) DrawCounter();
                else if (tab == 1) DrawCodex();
                else DrawJournal();
                GUILayout.EndScrollView();
                GUILayout.Box(notice, GUILayout.ExpandWidth(true));
            }
            if(mainTab==4)DrawLawPractice();
            GUILayout.EndScrollView(); if(mainTab!=3)GUILayout.Box(notice,GUILayout.ExpandWidth(true));
            GUI.DragWindow(new Rect(0, 0, window.width, 22));
        }

        private void DrawLawPractice(){
            GUILayout.Label("独立训练：不影响实际存档、金钱或声望。"); practiceBook=GUILayout.SelectionGrid(practiceBook,Codex.Books,3); var list=new List<Article>(); foreach(var a in Codex.Articles)if(a.Book==Codex.Books[practiceBook])list.Add(a); practiceIndex=Mathf.Clamp(practiceIndex,0,list.Count-1); var names=new string[list.Count];for(int i=0;i<list.Count;i++)names[i]=list[i].Id+" "+list[i].Title; practiceIndex=GUILayout.SelectionGrid(practiceIndex,names,2); var article=list[practiceIndex]; var rule=LegalEngine.Find(article.Id); GUILayout.Label(article.Text); practiceVariant=GUILayout.SelectionGrid(practiceVariant,rule.Exceptions.Length>0?new[]{"完整证据","要件不成立","证据不足","存在例外"}:new[]{"完整证据","要件不成立","证据不足"},2); if(practiceVariant==3 && rule.Exceptions.Length==0)practiceVariant=0; GUILayout.Label(LawPractice.Explain(article.Id,practiceVariant)); if(GUILayout.Button("提交法条裁定")){var result=LegalEngine.Evaluate(article.Id,LawPractice.Evidence(article.Id,practiceVariant)); practiceResult=article.Id+"："+(result==Verdict.Established?"违法成立 · 基准奖金 "+LawPolicy.Find(article.Id).Bounty:result==Verdict.ReliefEstablished?"权利／程序／赔偿依据成立":result==Verdict.Unknown?"证据不足":"指控或主张不成立");} GUILayout.Label(practiceResult);
        }
        private void DrawNativeCodex(JudicialBridge bridge) {
            bool next=GUILayout.Toggle(nativeDefense,"辩护 / 自辩");
            if(next!=nativeDefense){nativeDefense=next;nativeSelected.Clear();nativePending=null;bridge.ClearDefenseSelection();}
            if(nativeDefense){GUILayout.Label("辩护对象："+bridge.DefenseTarget); if(GUILayout.Button("返回当前案件")){bridge.ClearDefenseSelection();nativeSelected.Clear();nativePending=null;}}
            var context=bridge.ContextKey(nativeDefense); if(context!=nativeContext){nativeContext=context;nativeSelected.Clear();nativePending=null;}
            nativeBook=GUILayout.SelectionGrid(nativeBook,Codex.Books,3);
            if(!bridge.OwnsBook(Codex.Books[nativeBook])) { GUILayout.Label("未拥有该法典 · 可购买后引用。"); if(GUILayout.Button("购买法典 · "+(nativeBook==0?100:150)+"信用点"))notice=bridge.BuyBook(Codex.Books[nativeBook]); return; }
            foreach(var article in Codex.Articles) {
                if(article.Book!=Codex.Books[nativeBook])continue;
                if(GUILayout.Button((nativeSelected.Contains(article.Id)?"✓ ":"")+article.Id+" "+article.Title)){
                    if(nativeSelected.Contains(article.Id))nativeSelected.Remove(article.Id);else nativePending=article.Id;
                }
                GUILayout.Label(LawPolicy.Label(article.Id)+" · "+article.Text); GUILayout.Label("适用："+LawPolicy.Find(article.Id).Use);
                if(nativePending==article.Id) {
                    GUILayout.BeginHorizontal();
                    if(!nativeDefense && article.Id=="G02" && bridge.HasGoodsDispute && GUILayout.Button("狡辩")){notice=bridge.BluffGoods();nativePending=null;}
                    if(GUILayout.Button(nativeDefense?"指出":"询问")) {
                        if(nativeDefense)nativeSelected.Add(article.Id);else notice=bridge.NativeInquiry(article.Id);
                        nativePending=null;
                    }
                    if(nativePending==article.Id && GUILayout.Button(nativeDefense?"狡辩":"确认")){
                        if(nativeDefense)notice=bridge.NativeBluff(article.Id);else if(!nativeSelected.Contains(article.Id))nativeSelected.Add(article.Id);
                        nativePending=null;
                    }
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.Label("引用："+string.Join("、",nativeSelected.ToArray()));
            if(GUILayout.Button(nativeDefense?"提交辩护":"提交指控")){notice=bridge.NativeSubmit(nativeDefense,nativeSelected.ToArray());nativeSelected.Clear();}
        }
        private void DrawNativeDossiers(JudicialBridge bridge) {
            GUILayout.Label("原版司法声望："+bridge.State.reputation+" | 案卷 "+bridge.State.dossiers.Count);
            foreach(var w in bridge.State.wantedCases) { GUILayout.Label(w.subject+" · 司法部独立事件 · "+w.status+" · "+w.result); if(w.status=="detained" && GUILayout.Button("接受拘留辩护："+w.subject)){notice=bridge.SelectWanted(w.id);mainTab=1;nativeDefense=true;nativeSelected.Clear();nativePending=null;} }
            foreach(var c in bridge.State.aidCases) {
                GUILayout.Label(c.subject+" · "+c.status+""+" · "+c.outcome);
                if(c.status=="open" && GUILayout.Button("选择案件："+c.subject)){bridge.SelectAid(c.id);mainTab=1;nativeDefense=true;nativePending=null;nativeSelected.Clear();}
            }
            foreach(var d in bridge.State.dossiers)GUILayout.Label("第"+d.day+"日 "+d.subject+" · "+d.summary);
        }
        private void NewCase(bool officer)
        {
            current = new PumpCase(Random.Range(0, 3), officer, camera);
            caseNumber++;
            selected.Clear(); pendingArticle = null; defenseMode = false;
            tab = 0;
            book = 0;
            scroll = Vector2.zero;
            notice = officer ? "一名治安部人员把旧泵放到柜台上，请你出价。" :
                "冰矿工：“换班时拆下来的。老板，你按废料价收就行。”";
        }

        private void DrawCounter()
        {
            if (!current.Closed && !current.Held && GUILayout.Button(current.Recording ? "关闭摄像头并结算" : "开启摄像头"))
                notice = current.Act("camera");
            if (current.Held)
            {
                ActionButton("等待次日 · 核验暂存物", "advance");
            }
            else if (!current.Closed)
            {
                ActionButton("核对处置单与泵身编号", "inspect");
                ActionButton("询问来源", "ask");
                if (current.CustomerCharged) ActionButton("法律援助：补充询问", "aid");
                ActionButton("追问处置权限", "press");
                ActionButton("查询矿场记录", "verify");
                GUILayout.BeginHorizontal();
                ActionButton("暂存待核", "hold");
                ActionButton("付款收购", "buy");
                ActionButton("拒绝交易", "refuse");
                GUILayout.EndHorizontal();
            }
            else
            {
                if (current.Investigated)
                {
                    GUILayout.Label("你已因知情收购受到调查。可翻开法典提交自辩，或接受裁定。");
                    ActionButton("接受裁定", "verdict");
                }
                else if (current.Purchased && !current.Seized) { ActionButton("转售旧泵", "sell"); if (current.PlayerOffense) ActionButton("模拟事后审计", "audit"); }
                GUILayout.Label("翻开法典可继续处理本案。开新演练会重置训练账本。");
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && !current.Recording && !current.Investigated;
                if (GUILayout.Button("新演练 · 冰矿工")) NewCase(false);
                if (GUILayout.Button("新演练 · 治安部人员")) NewCase(true);
                GUI.enabled = enabled;
            }
        }

        private void ActionButton(string label, string action)
        {
            if (GUILayout.Button(label)) notice = current.Act(action);
        }

        private void DrawCodex()
        {
            bool nextMode = GUILayout.Toggle(defenseMode, "辩护 / 自辩模式"); if (nextMode != defenseMode) { selected.Clear(); pendingArticle = null; defenseMode = nextMode; }
            GUILayout.Label("点选法条可跨书引用，再点一次取消。每次开启摄像头消耗20点电量，与时长无关。");
            book = GUILayout.SelectionGrid(book, Codex.Books, 3);
            foreach (Article article in Codex.Articles)
            {
                if (article.Book != Codex.Books[book]) continue;
                bool active = selected.Contains(article.Id);
                bool next = GUILayout.Toggle(active, article.Id + "　" + article.Title);
                if (next && !active) pendingArticle = article.Id;
                else if (!next && active) selected.Remove(article.Id);
                GUILayout.Label(LawPolicy.Label(article.Id)+" · "+article.Text); GUILayout.Label("适用："+LawPolicy.Find(article.Id).Use);
                var bridge = GetComponent<JudicialBridge>(); if (bridge != null && bridge.Current != null) GUILayout.Label("原版案卷判定：" + bridge.EvaluateCurrent(article.Id));
            }
            if (!string.IsNullOrEmpty(pendingArticle)) { GUILayout.Label("选择 " + pendingArticle + " 的操作"); GUILayout.BeginHorizontal(); if (GUILayout.Button(defenseMode ? "指出" : "询问")) { if (defenseMode) { if (!selected.Contains(pendingArticle)) selected.Add(pendingArticle); } else notice = current.Inquiry(pendingArticle); pendingArticle = null; } if (pendingArticle != null && GUILayout.Button(defenseMode ? "狡辩" : "确认")) { if (defenseMode) notice = current.Bluff(pendingArticle); else if (!selected.Contains(pendingArticle)) selected.Add(pendingArticle); pendingArticle = null; } GUILayout.EndHorizontal(); }
            GUILayout.Label("已引用　" + string.Join("、", selected.ToArray()));
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && selected.Count > 0;
            GUILayout.BeginHorizontal();
            if (!defenseMode && GUILayout.Button("提交指控")) notice = current.Submit(false, selected.ToArray());
            if (defenseMode && GUILayout.Button("提交辩护")) notice = current.Submit(true, selected.ToArray());
            if (GUILayout.Button("清空")) { selected.Clear(); pendingArticle = null; }
            GUILayout.EndHorizontal();
            GUI.enabled = enabled;
        }

        private void DrawJournal()
        {
            GUILayout.Label("本次来访记录");
            for (int index = current.Journal.Count - 1; index >= 0; index--)
                GUILayout.Label(current.Journal[index]);
        }
    }
}






















