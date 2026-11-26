namespace FunnyCoins
{
    internal enum SpecialCoinKind
    {
        Effect,
        GoodOnly,
        BadOnly
    }

    internal class SpecialCoinData
    {
        public SpecialCoinKind Kind { get; }
        public string EffectId { get; }

        public SpecialCoinData(SpecialCoinKind kind, string effectId = null)
        {
            Kind = kind;
            EffectId = effectId;
        }
    }
}