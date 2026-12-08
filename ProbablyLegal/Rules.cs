using System;
using System.Collections.Generic;

namespace ProbablyLegal
{
    // A self-contained case. Balances are scenario balances, in credits.
    public sealed class PumpCase
    {
        private readonly int variant;
        private readonly bool officer;
        private bool inspected, asked, confessed, verified, held, purchased, resold;
        public bool PlayerOffense { get; private set; }
        public bool CustomerCharged { get { return variant == 1 || variant == 2; } }
        public bool DefenseMode { get { return Investigated || CustomerCharged; } }
        private readonly CameraLedger camera;
        public int CameraCapacity { get { return camera.Capacity; } }
        public int Components { get { return camera.Components; } }
        private readonly Random aidRandom = new Random(); private int aidMask;
        private bool knewAtPurchase, sessionUseful, settled, defenseSettled, recordedPaper;
        public bool Recording { get; private set; }
        public bool Closed { get; private set; }
        public bool Uploaded { get; private set; }
        public bool Investigated { get; private set; }
        public bool Seized { get; private set; }
        public bool Purchased { get { return purchased; } }
        public bool Held { get { return held; } }
        public int Credits { get; private set; }
        public int Reputation { get; private set; }
        public float Battery { get { return camera.Battery; } }
        public List<string> Journal { get; private set; }

        public PumpCase(int variant, bool officer = false) : this(variant, officer, new CameraLedger()) {}
        public PumpCase(int variant, bool officer, CameraLedger camera)
        {
            if (variant < 0 || variant > 2) throw new ArgumentOutOfRangeException("variant");
            this.variant = variant;
            this.officer = officer;
            Credits = 200;
            this.camera = camera ?? throw new ArgumentNullException("camera");
            Journal = new List<string>();
            Log(officer ? "警员把旧泵放上柜台：「仓库清出来的，给个价吧。」" :
                "冰矿工把旧泵放上柜台：「换班时拆下来的，按废料算。」");
        }

        private string Log(string message)
        {
            if (Journal.Count == 80) Journal.RemoveAt(0);
            Journal.Add(message);
            return message;
        }

        public void Tick(float seconds)
        {
            // Power is charged at activation, never per second.
        }

        private string StopCamera(string reason)
        {
            Recording = false;
            if (sessionUseful) return Log(reason + "。有效片段已上传，待按法条审理。");
            Credits -= 30;
            Reputation -= 2;
            return Log(reason + "。空录罚款30，司法部声望−2。");
        }

        private void Leave()
        {
            held = false;
            Closed = true;
            if (Recording) StopCamera("来访结束，自动关机");
        }

        public string Act(string action)
        {
            if (action == "upload") { int n = camera.SubmitBatch(); return Log("已提交 " + n + " 名顾客的录像。"); }
            if (action == "upgrade") { if (Components < 1 || Recording) return Log("升级需要元件且摄像头必须关闭。"); camera.Upgrade(); return Log("录像提交容量提升至 " + CameraCapacity); }
            if (action == "audit" && PlayerOffense && !defenseSettled) { Investigated = true; return Log("交易记录引发事后调查。"); }
            if (action == "verdict") return ResolveLiability();
            if (action == "advance" && held)
            {
                held = false;
                verified = true;
                return Log(variant == 2 ? "次日，登记方书面确认该泵仍在册，从未批准出售。" :
                    "次日，登记方补发可出售许可，编号与泵身相符。顾客回来办理交易。");
            }
            if (held) return Log("已开具暂存收据。次日顾客回店后继续。");
            if (action == "sell")
            {
                if (Investigated || Seized) return Log("涉案旧泵已冻结，不能转售。");
                if (!purchased || resold) return Log("没有可转售的旧泵。");
                resold = true;
                if (variant == 2 && (confessed || verified)) PlayerOffense = true;
                int price = variant == 2 ? 105 : (verified || (inspected && variant == 0) ? 155 : 80);
                Credits += price;
                return Log("旧泵已转售，收入 " + price + "。");
            }
            if (Closed) return Log("本次来访已结束。可查阅证据和提交法条。");
            switch (action)
            {
                case "camera":
                    if (Recording) return StopCamera("手动关机");
                    if (Battery < 20) return Log("摄像头电量耗尽。");
                    camera.Start();
                    sessionUseful = false;
                    Recording = true;
                    return Log("摄像头开启，实时上传。");
                case "inspect":
                    inspected = true;
                    if (variant == 2 && Recording && !recordedPaper)
                    {
                        if (!camera.Capture(this)) return Log("录像容量已满，请先提交或升级。");
                        recordedPaper = true;
                        sessionUseful = true;
                        Log("录像记录了顾客用71号处置单为17号旧泵报价。可向登记方核验。");
                    }
                    return Log(variant == 0 ? "泵身17号；许可单17号，准予出售。" :
                        variant == 1 ? "泵身17号；顾客只有交接条，未附出售许可。" :
                        "泵身17号，处置单却写着71号。");
                case "aid":
                    if (!CustomerCharged) return Log("该顾客未寻求法律援助。");
                    string[] prompts = { "你还有什么隐瞒的吗？", "还有什么要补充的吗？", "请从实招来，否则我无法准确给予援助。" };
                    if (aidMask == 7) aidMask = 0; int pick; do { pick = aidRandom.Next(3); } while ((aidMask & (1 << pick)) != 0); aidMask |= 1 << pick; return Log(prompts[pick] + (variant == 1 ? "——许可证需要次日核验。" : "——我还没有提供完整的来源信息。"));
                case "ask":
                    asked = true;
                    return Log(variant == 1 ? "「处置单留在更衣柜了，交接条还在。」" : "「上头知道，这泵还能值几个钱。」");
                case "press":
                    if (!asked && !inspected) return Log("先问来源，或核对编号，再就具体疑点追问。");
                    if (variant != 2) return Log("「你直接对编号吧，拿去问登记处也行。」");
                    confessed = true;
                    if (Recording && !Uploaded)
                    {
                        if (!camera.Capture(this)) return Log("录像容量已满，供词未进入录像缓存。");
                        Uploaded = true;
                        sessionUseful = true;
                        return Log("「17号是我偷拿的。我借了71号的单子充数。」首次供述已上传。");
                    }
                    return Log("「17号是我偷拿的，我借了别的泵的单子。」你已知情。");
                case "verify":
                    if (variant == 1 && !verified) return Log("登记处正在调档，可暂存至次日取得副本。");
                    verified = true;
                    return Log(variant == 2 ? "登记方书面回函：17号失窃，未批准本次出售。" :
                        "登记方书面确认：17号准予出售。");
                case "hold":
                    if (Recording) StopCamera("顾客离店，自动关机");
                    held = true;
                    return Log("签发暂存收据，旧泵占用货位，次日可核验。");
                case "buy":
                    if (Credits < 60) return Log("信用点不足60，交易取消。");
                    knewAtPurchase = variant == 2 && (confessed || verified);
                    purchased = true;
                    Credits -= 60;
                    PlayerOffense = knewAtPurchase;
                    if (Recording && knewAtPurchase)
                    {
                        sessionUseful = true;
                        Investigated = true;
                        Log("知情收赃交易已上传，玩家进入调查。");
                    }
                    Leave();
                    return Log("支付60，旧泵已入库。");
                case "refuse":
                    Leave();
                    return Log("已拒绝交易，顾客离开。");
                default: return Log("未知操作。");
            }
        }

        private string ResolveLiability()
        {
            if (!Investigated) return Log("没有待裁定的玩家责任。");
            Investigated = false;
            Seized = true;
            defenseSettled = true;
            Credits -= 150;
            Reputation -= 4;
            return Log("购入前已知来源，L05不适用。裁定罚款150，声望−4，扣押涉案旧泵。");
        }

        public string Inquiry(string law) { if (Closed || Held) return Log("顾客当前不可质询。"); return Log("你询问顾客是否了解 " + law + "。" + (officer ? "对方声称熟悉执法规定。" : "对方的回答不能单独作为定罪证据。")); }
        public string Bluff(string law) { if (!DefenseMode) return Log("暂无辩护案件。"); if (officer || Investigated || variant == 2) return Log("对方要求出示证据，狡辩未成功。"); return Log("对方暂缓处理；仍须核验许可。"); }
        public string Submit(bool defense, params string[] laws)
        {
            var selected = new HashSet<string>(laws ?? new string[0], StringComparer.Ordinal);
            if (selected.Count == 0) return Log("请先点选法条。");
            if (defense)
            {
                if (defenseSettled) return Log("该项辩护已结案。");
                if (Investigated)
                {
                    if (!selected.Contains("G09") && !selected.Contains("G02") && !selected.Contains("L05"))
                        return Log("本次自辩未指出与知情收赃有关的依据。");
                    return ResolveLiability();
                }
                if (CustomerCharged && variant != 2 && (verified || (variant == 0 && inspected)) &&
                    selected.Contains(officer ? "G08" : "W04"))
                {
                    defenseSettled = true;
                    Leave();
                    return Log("编号与有效出售许可吻合，擅售指控撤销。");
                }
                return Log("现有法条和证据不足以撤销指控。");
            }
            if (settled) return Log("该案已经结算。");
            var supported = new List<string>();
            if (variant == 2)
            {
                if (Uploaded && selected.Contains("G01")) supported.Add("G01");
                if (inspected && (Uploaded || (recordedPaper && verified)) && selected.Contains("G03")) supported.Add("G03");
                string authority = officer ? "G08" : "W03";
                if ((verified || Uploaded) && selected.Contains(authority)) supported.Add(authority);
            }
            if (supported.Count == 0) return Log("未采纳。请核对适用身份、物品登记和已上传的供述。");
            settled = true;
            if (PlayerOffense && !defenseSettled) Investigated = true;
            int mult = officer ? 2 : 1;
            Credits += 150 * mult;
            Reputation += 4 * mult;
            Leave();
            return Log("采纳 " + string.Join("、", supported.ToArray()) + "。同一案件结算一次：+" +
                (150 * mult) + "信用点，+" + (4 * mult) + "司法部声望。");
        }
    }
}



