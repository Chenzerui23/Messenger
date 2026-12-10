namespace Messenger
{
    internal static class Localization
    {
        internal const string ButtonText = "派信使 Messenger";

        internal const string SendTitle = "派遣信使";
        internal const string SendText =
            "派信使去见 {0}（距离 {1}，大约 {2} 天）。\n费用 {3} 金{4}。\n\n" +
            "送达后会直接开启远程对话；若对方无法会面，将退还一半费用。";
        internal const string SendTextWar = "\n（对方处于交战状态，费用翻倍、时间 +1 天）";
        internal const string SendConfirm = "派遣";
        internal const string SendCancel = "取消";

        internal const string SentMessage = "信使已出发，{0} 天后抵达。";
        internal const string NotEnoughGold = "你的金币不够派遣信使。";
        internal const string NotMet = "你还没有见过这个人，无法派遣信使。";
        internal const string SeaWait = "你正在海上，信使无法在这里安排对话；靠岸后会自动继续。";
        internal const string AlreadyInParty = "对方就在你的队伍里，直接对话即可。";

        internal const string AlreadyInTransit = "已有一名信使在路上了，等他回来再派吧。";
        internal const string ArrivedTitle = "信使已抵达";
        internal const string ArrivedText = "信使已经找到 {0}。要现在开始对话吗？";
        internal const string TalkNow = "开始对话";
        internal const string TalkLater = "稍后";
        internal const string FailedTitle = "信使未能送达";
        internal const string FailedText = "{0} 暂时无法会面：{1}\n已退还 {2} 金。";

        internal const string ReasonDead = "对方已经去世。";
        internal const string ReasonPrisoner = "对方正在被囚禁。";
        internal const string ReasonBattle = "对方正在交战。";
        internal const string ReasonSiege = "对方所在的城镇被围困。";
        internal const string ReasonNoParty = "对方行踪不明，信使找不到人。";
        internal const string ReasonError = "远程会面失败。";

        internal const string Ok = "确定";
    }
}
