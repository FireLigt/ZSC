using System;
using System.Collections.Generic;
namespace ProbablyLegal {
    public sealed class ArticlePolicy {
        public readonly int Tier; public readonly string Family, Use;
        public ArticlePolicy(int tier,string family,string use){Tier=tier;Family=family;Use=use;}
        public int Bounty { get { return Tier==0?0:JudicialRewards.Bounty(Tier,false); } }
    }
    public static class LawPolicy {
        private static readonly Dictionary<string,ArticlePolicy> Map=new Dictionary<string,ArticlePolicy>();
        static LawPolicy(){
            Add(0,"procedure","要求出示证据；程序审查","G09");
            Add(0,"multiplier","治安人员查实违法后双倍结算","G10");
            Add(0,"ownership","证明无主废弃物；财产返还或归属","L01,U03,W01,W02");
            Add(0,"mitigation","证明直接生存危机且行为相称；仅减罚","L03");
            Add(0,"knowledge","核验收购前知情时间","L05");
            Add(0,"freeTrade","证明交易合法且自愿","L06,C02,I07");
            Add(0,"permit","核验证件类别、用途及有效期","L08,C05,W04");
            Add(0,"identity","指出只有身份或组织关联的指控","C01,C07");
            Add(0,"compensation","核实实际损失，赔偿而非举报奖金","C09,U09");
            Add(0,"immunity","核验具体条约，不承认自动商业豁免","I08");
            Add(1,"registration","核验登记商品所有权证明及审查义务","U01,U02");
            Add(1,"entry","核验入境证件或应申报货品","I01,I02");
            Add(1,"order","核实恶意干扰商业及实际影响","U08");
            Add(2,"taking","核实有主物品被未经授权取得","G01,L02,W03");
            Add(2,"stolenTrade","核实交易、赃物及事前知情；外域登记追索另计","G02,I09");
            Add(2,"fraud","比对商品、来源陈述及认证凭证","G03,C04,U04");
            Add(2,"privacy","核实未经授权披露私人数据","C03,U06");
            Add(2,"relief","确认救济物资及未经授权取得或倒卖","L04");
            Add(2,"intellectual","核实受保护技术及非法复制销售","U05");
            Add(2,"wages","查对工资账目和合法扣款","W07");
            Add(3,"regulated","核验管制品类别及许可","G04,C08,U07,I05,W06");
            Add(3,"coercion","核实强迫或非法财产索取","G05,C06");
            Add(3,"bribery","核实私利与不正当公务待遇交换","G06");
            Add(3,"obstruction","核实故意毁证、伪证或诬告","G07");
            Add(3,"authority","核实公务行为及权限滥用","G08");
            Add(3,"smuggling","核实故意隐瞒应申报货物","I03");
            Add(3,"heritage","证明遗产身份及未经授权交易","I06");
            Add(4,"criticalSafety","核实正在运作的公共或工业安全设备被拆取","L09,W05");
            Add(4,"disaster","确认灾难、救命物资及勒索囤积","L07");
            Add(4,"biohazard","确认危险外星生物和许可状态","I04");
            Add(4,"forcedLabor","核实强迫劳动及胁迫","W08");
        }
        private static void Add(int tier,string family,string use,string ids){foreach(string id in ids.Split(','))Map.Add(id,new ArticlePolicy(tier,family,use));}
        public static ArticlePolicy Find(string id){return Map[id];}
        public static Article[] Sort(Article[] source){var result=(Article[])source.Clone();Array.Sort(result,(a,b)=>{int c=Array.IndexOf(Codex.Books,a.Book).CompareTo(Array.IndexOf(Codex.Books,b.Book));if(c!=0)return c;c=Find(a.Id).Tier.CompareTo(Find(b.Id).Tier);return c!=0?c:string.CompareOrdinal(a.Id,b.Id);});return result;}
        // One incident pays its highest proven tier; separate incidents require separate evidence IDs.
        public static int IncidentTier(FactSet facts,IEnumerable<string> ids){int tier=0;foreach(var id in ids)if(LegalEngine.Evaluate(id,facts)==Verdict.Established)tier=Math.Max(tier,Find(id).Tier);return tier;}
        public static string Label(string id){var p=Find(id);return p.Tier==0?"权利／程序／赔偿":"等级 "+p.Tier+" · 基准 "+p.Bounty+" 信用点";}
    }
}
