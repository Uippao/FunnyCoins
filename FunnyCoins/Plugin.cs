using System;
using System.Collections.Generic;
using System.Globalization;
using FunnyCoins.Effects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features;
using LabApi.Loader.Features.Plugins;
using LabApi.Features.Wrappers;
using LabApi.Loader.Features.Plugins.Enums;
using MEC;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;
using Random = System.Random;
using RueI.API;
using RueI.API.Elements;

namespace FunnyCoins
{
    public class FunnyCoins: Plugin<Config>
    {
        public override string Name { get; } = "FunnyCoins";
        public override string Description { get; } = "A LabAPI plugin that brings random effects to flipping coins.";
        public override string Author { get; } = "Uippao";
        public override Version Version { get; } = new Version(1, 2, 0, 0);
        public override Version RequiredApiVersion { get; } = new Version(LabApiProperties.CompiledVersion);
        public override LoadPriority Priority { get; } = LoadPriority.High;

        public static FunnyCoins Instance { get; private set; }
        
        public static readonly Random Rng = new Random();
        private readonly Dictionary<string, float> _cooldowns = new Dictionary<string, float>();
        private static readonly Tag CooldownTag = new Tag("funnycoins_cooldown");
        private static readonly Tag EffectTag = new Tag("funnycoins_effect");
        
        private readonly Dictionary<ushort, SpecialCoinData> _specialCoins =
            new Dictionary<ushort, SpecialCoinData>();
        
        private static readonly Tag CustomItemsTag = new Tag("customitems_hint");
    
        public override void Enable()
        {  
            Instance = this;
            LoadConfigs();
            if (Config.CustomText == null)
                Config.CustomText = new Config.CustomStrings();
            
            Config.GoodEffectChance = Math.Max(0.0, Math.Min(1.0, Config.GoodEffectChance));
            Config.CoinCooldown = Math.Max(0f, Config.CoinCooldown);
            
            EffectRegistry.Load();

            Config.PopulateMissingWeights(EffectRegistry.GoodEffects);
            Config.PopulateMissingWeights(EffectRegistry.BadEffects);
            Config.PopulateMissingEffectMessages(EffectRegistry.GoodEffects);
            Config.PopulateMissingEffectMessages(EffectRegistry.BadEffects);
            
            SaveConfig();
            
            PlayerEvents.FlippingCoin += OnFlippingCoin;
            PlayerEvents.FlippedCoin += OnFlippedCoin;
            ServerEvents.RoundRestarted += OnRoundRestarted;
        }  

        public override void Disable()
        {
            PlayerEvents.FlippingCoin -= OnFlippingCoin;
            PlayerEvents.FlippedCoin -= OnFlippedCoin;
            ServerEvents.RoundRestarted -= OnRoundRestarted;
            
            _cooldowns.Clear();
            _specialCoins.Clear();
            
            foreach (var player in Player.List)
            {
                RueDisplay.Get(player).Remove(CooldownTag);
            }
            
            Instance = null;
        }
        
        private void OnFlippingCoin(PlayerFlippingCoinEventArgs ev)
        {
            var player = ev.Player;

            if (player == null || !player.IsAlive)
                return;

            if (_cooldowns.TryGetValue(player.UserId, out float endTime))
            {
                float remaining = endTime - Time.time;

                if (remaining > 0f)
                {
                    ev.IsAllowed = false;

                    string text = string.Format(Config.CustomText.CooldownText, $"{remaining:F1}");

                    var display = RueDisplay.Get(player);
                    display.Remove(CustomItemsTag);
                    display.Remove(EffectTag);
                    display.Show(
                        CooldownTag,
                        new BasicElement(
                            250,
                            $"<align=left>{text}</align>"
                        ),
                        2f
                    );

                    LogDebug($"{player.Nickname} tried flipping a coin but is on cooldown ({remaining:F1}s left).");
                    return;
                }

                _cooldowns.Remove(player.UserId);
            }

            Item coin = player.CurrentItem;

            if (coin == null)
                return;

            ushort serial = coin.Serial;

            ICoinEffect effect = null;
            SpecialCoinData specialCoin = null;

            bool isSpecial = _specialCoins.TryGetValue(serial, out specialCoin);

            string resultLabel;

            if (isSpecial)
            {
                switch (specialCoin.Kind)
                {
                    case SpecialCoinKind.Effect:
                        effect = EffectRegistry.GetEffectById(specialCoin.EffectId);
                        resultLabel = $"SPECIAL ({specialCoin.EffectId})";
                        break;

                    case SpecialCoinKind.GoodOnly:
                        effect = EffectRegistry.PickRandom(EffectRegistry.GoodEffects);
                        resultLabel = "GOOD ONLY";
                        break;

                    case SpecialCoinKind.BadOnly:
                        effect = EffectRegistry.PickRandom(EffectRegistry.BadEffects);
                        resultLabel = "BAD ONLY";
                        break;

                    default:
                        resultLabel = "UNKNOWN";
                        break;
                }
            }
            else
            {
                bool good = Rng.NextDouble() < Config.GoodEffectChance;

                var pool = good
                    ? EffectRegistry.GoodEffects
                    : EffectRegistry.BadEffects;

                effect = EffectRegistry.PickRandom(pool);

                resultLabel = good ? "GOOD" : "BAD";
            }

            if (effect == null)
            {
                ev.IsAllowed = false;

                LogDebug($"{player.Nickname} tried flipping a coin, but no effect was available.");
                return;
            }

            if (isSpecial)
                _specialCoins.Remove(serial);

            effect.Execute(player);

            if (!effect.HandlesOwnMessage)
                ShowEffectMessage(player, effect);

            LogDebug($"{player.Nickname} flipped a coin. Result: {resultLabel}");

            Timing.CallDelayed(2f, () =>
            {
                if (Item.TryGet(serial, out Item item))
                {
                    item.CurrentOwner?.RemoveItem(item);
                }
                else if (Pickup.Get(serial) is Pickup pickup)
                {
                    pickup.Destroy();
                }

                _specialCoins.Remove(serial);
            });
        }

        private void OnFlippedCoin(PlayerFlippedCoinEventArgs ev)
        {
            var player = ev.Player;

            if (player == null)
                return;

            _cooldowns[player.UserId] = Time.time + Config.CoinCooldown;

            LogDebug($"{player.Nickname} entered coin cooldown ({Config.CoinCooldown}s).");
        }
        
        private void OnRoundRestarted()
        {
            _cooldowns.Clear();
            _specialCoins.Clear();
            
            foreach (var player in Player.List)
            {
                RueDisplay.Get(player).Remove(CooldownTag);
            }
        }
        
        internal void LogDebug(string text)
        {
           if (Config.Debug)
               Logger.Debug(text);
        }
        
        public (string text, float duration)? GetEffectMessageTemplate(string effectId, string key = "default")
        {
            if (Config.CustomText.EffectMessages.TryGetValue(effectId, out var dict))
            {
                if (dict.TryGetValue(key, out var msg))
                    return (msg.Text, msg.Duration);
            }
            return null;
        }

        public void ShowEffectMessage(Player player, ICoinEffect effect, string key = "default", params object[] args)
        {
            var tpl = GetEffectMessageTemplate(effect.Id, key);
            if (tpl == null)
                return;

            string text = tpl.Value.text;
            float duration = tpl.Value.duration;

            if (args != null && args.Length > 0)
            {
                try
                {
                    text = string.Format(CultureInfo.InvariantCulture, text, args);
                }
                catch (FormatException)
                {
                }
            }

            var display = RueDisplay.Get(player);
            display.Remove(CustomItemsTag);
            display.Remove(CooldownTag);
            display.Show(
                EffectTag,
                new BasicElement(250, $"<align=left>{text}</align>"),
                duration
            );
        }
        
        internal bool TryGiveEffectCoin(Player target, string effectId, out string error)
        {
            if (EffectRegistry.GetEffectById(effectId) == null)
            {
                error = $"Effect '{effectId}' does not exist.";
                return false;
            }

            return TryGiveSpecialCoin(
                target,
                new SpecialCoinData(SpecialCoinKind.Effect, effectId),
                out error
            );
        }

        internal bool TryGiveGoodOnlyCoin(Player target, out string error)
        {
            return TryGiveSpecialCoin(
                target,
                new SpecialCoinData(SpecialCoinKind.GoodOnly),
                out error
            );
        }

        internal bool TryGiveBadOnlyCoin(Player target, out string error)
        {
            return TryGiveSpecialCoin(
                target,
                new SpecialCoinData(SpecialCoinKind.BadOnly),
                out error
            );
        }

        private bool TryGiveSpecialCoin(
            Player target,
            SpecialCoinData specialCoin,
            out string error)
        {
            if (target == null || !target.IsAlive)
            {
                error = "The target player must be alive.";
                return false;
            }

            Item coin = target.AddItem(ItemType.Coin);

            if (coin == null)
            {
                error = $"Could not give a coin to {target.Nickname}. Their inventory might be full.";
                return false;
            }

            _specialCoins[coin.Serial] = specialCoin;

            error = null;
            return true;
        }
    }
}
