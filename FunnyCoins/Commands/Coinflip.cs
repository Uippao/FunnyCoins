
using System;
using System.Linq;
using System.Text;
using CommandSystem;
using LabApi.Features.Permissions;
using FunnyCoins.Effects;
using LabApi.Features.Wrappers;

namespace FunnyCoins.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class Coinflip : ICommand
    {
        public string Command { get; set; } = "coinflip";
        public string[] Aliases { get; set; } = { "cf" };

        public string Description =>
            "Simulates a coinflip, lists effects, or spawns special coins.";

        public bool Execute(
            ArraySegment<string> arguments,
            ICommandSender sender,
            out string response)
        {
            if (!sender.HasPermissions("funnycoins.admin"))
            {
                response = "You don't have permission to use this command.";
                return false;
            }

            string arg = arguments.Count > 0
                ? arguments.At(0).ToLowerInvariant()
                : null;

            // List all effects.
            if (arg == "list")
            {
                var sb = new StringBuilder();

                sb.AppendLine("Good Effects:");

                foreach (var e in EffectRegistry.GoodEffects)
                {
                    sb.AppendLine($"- {e.Id}" +
                        (Utils.IsExternal(e) ? " [EXT]" : ""));
                }

                sb.AppendLine("Bad Effects:");

                foreach (var e in EffectRegistry.BadEffects)
                {
                    sb.AppendLine($"- {e.Id}" +
                        (Utils.IsExternal(e) ? " [EXT]" : ""));
                }

                response = sb.ToString();
                return true;
            }

            Player senderPlayer = Player.Get(sender);

            // Spawn a special coin.
            if (arg == "spawn")
            {
                return ExecuteSpawn(arguments, senderPlayer, out response);
            }

            // Existing coinflip simulation requires an in-game sender.
            if (senderPlayer == null)
            {
                response = "The command can only be run by a player.";
                return false;
            }

            ICoinEffect effect;

            if (string.IsNullOrEmpty(arg))
            {
                bool good = FunnyCoins.Rng.NextDouble() <
                    FunnyCoins.Instance.Config.GoodEffectChance;

                var pool = good
                    ? EffectRegistry.GoodEffects
                    : EffectRegistry.BadEffects;

                effect = EffectRegistry.PickRandom(pool);
            }
            else
            {
                effect = EffectRegistry.GetEffectById(arg);

                if (effect == null)
                {
                    response = $"Effect with ID '{arg}' not found.";
                    return false;
                }
            }

            Player[] targets;

            if (arguments.Count < 2)
            {
                if (!senderPlayer.IsAlive)
                {
                    response = "You must be alive to simulate a coinflip.";
                    return false;
                }

                targets = new[] { senderPlayer };
            }
            else
            {
                string targetArg = arguments.At(1);

                if (targetArg == "*")
                {
                    targets = Player.List
                        .Where(p => p.IsAlive)
                        .ToArray();
                }
                else
                {
                    if (!int.TryParse(targetArg, out int playerId))
                    {
                        response = $"Invalid player ID: '{targetArg}'.";
                        return false;
                    }

                    Player target = Player.Get(playerId);

                    if (target == null)
                    {
                        response = $"Player with ID '{playerId}' not found.";
                        return false;
                    }

                    if (!target.IsAlive)
                    {
                        response = $"Player '{target.Nickname}' is not alive.";
                        return false;
                    }

                    targets = new[] { target };
                }
            }

            foreach (Player target in targets)
            {
                effect.Execute(target);

                if (!effect.HandlesOwnMessage)
                    FunnyCoins.Instance.ShowEffectMessage(target, effect);
            }

            string effectName = string.IsNullOrEmpty(arg)
                ? effect.Id
                : arg;

            if (arguments.Count < 2)
            {
                response = $"Coinflip executed: {effectName} on yourself.";
            }
            else
            {
                string targetArg = arguments.At(1);

                response = targetArg == "*"
                    ? $"Coinflip executed: {effectName} on {targets.Length} alive player(s)."
                    : $"Coinflip executed: {effectName} on {targets[0].Nickname}.";
            }

            return true;
        }

        private static bool ExecuteSpawn(
            ArraySegment<string> arguments,
            Player senderPlayer,
            out string response)
        {
            if (arguments.Count < 2)
            {
                response =
                    "Usage: coinflip spawn <effect <effectId>|good|bad> [playerId|*]";
                return false;
            }

            string mode = arguments.At(1).ToLowerInvariant();
            string effectId = null;

            int targetArgumentIndex;

            // Determine the special coin type.
            if (mode == "effect")
            {
                if (arguments.Count < 3)
                {
                    response =
                        "Usage: coinflip spawn effect <effectId> [playerId|*]";
                    return false;
                }

                effectId = arguments.At(2).ToLowerInvariant();

                if (EffectRegistry.GetEffectById(effectId) == null)
                {
                    response = $"Effect with ID '{effectId}' not found.";
                    return false;
                }

                targetArgumentIndex = 3;
            }
            else if (mode == "good" || mode == "bad")
            {
                targetArgumentIndex = 2;
            }
            else
            {
                response =
                    "Invalid coin type. Available types: effect, good, bad.";

                return false;
            }

            // Only one optional target argument is supported.
            if (arguments.Count > targetArgumentIndex + 1)
            {
                response =
                    "Too many arguments. Usage: coinflip spawn <effect <effectId>|good|bad> [playerId|*]";

                return false;
            }

            Player[] targets;

            // No target specified: give the coin to the command issuer.
            if (arguments.Count == targetArgumentIndex)
            {
                if (senderPlayer == null)
                {
                    response =
                        "You must specify a player ID or * when running this command from the server console.";

                    return false;
                }

                if (!senderPlayer.IsAlive)
                {
                    response =
                        "You must be alive to receive a coin. Specify another player's ID or * instead.";

                    return false;
                }

                targets = new[] { senderPlayer };
            }
            else
            {
                string targetArg = arguments.At(targetArgumentIndex);

                if (targetArg == "*")
                {
                    targets = Player.List
                        .Where(p => p.IsAlive)
                        .ToArray();

                    if (targets.Length == 0)
                    {
                        response = "There are no alive players to receive coins.";
                        return false;
                    }
                }
                else
                {
                    if (!int.TryParse(targetArg, out int playerId))
                    {
                        response = $"Invalid player ID: '{targetArg}'.";
                        return false;
                    }

                    Player target = Player.Get(playerId);

                    if (target == null)
                    {
                        response = $"Player with ID '{playerId}' not found.";
                        return false;
                    }

                    if (!target.IsAlive)
                    {
                        response = $"Player '{target.Nickname}' is not alive.";
                        return false;
                    }

                    targets = new[] { target };
                }
            }

            int spawnedCount = 0;
            var failures = new StringBuilder();

            // Give the special coin to each target.
            foreach (Player target in targets)
            {
                bool success;
                string error;

                switch (mode)
                {
                    case "effect":
                        success = FunnyCoins.Instance.TryGiveEffectCoin(
                            target,
                            effectId,
                            out error
                        );
                        break;

                    case "good":
                        success = FunnyCoins.Instance.TryGiveGoodOnlyCoin(
                            target,
                            out error
                        );
                        break;

                    case "bad":
                        success = FunnyCoins.Instance.TryGiveBadOnlyCoin(
                            target,
                            out error
                        );
                        break;

                    default:
                        success = false;
                        error = "Unknown coin type.";
                        break;
                }

                if (success)
                {
                    spawnedCount++;
                }
                else
                {
                    failures.AppendLine($"- {target.Nickname}: {error}");
                }
            }

            string coinDescription;

            switch (mode)
            {
                case "effect":
                    coinDescription = $"effect coin ({effectId})";
                    break;

                case "good":
                    coinDescription = "good-only coin";
                    break;

                default:
                    coinDescription = "bad-only coin";
                    break;
            }

            if (spawnedCount == 0)
            {
                response = $"No {coinDescription} coins were spawned.\n" +
                    failures.ToString();

                return false;
            }

            if (arguments.Count > targetArgumentIndex &&
                arguments.At(targetArgumentIndex) == "*")
            {
                response =
                    $"Spawned {spawnedCount} {coinDescription}(s) for alive player(s).";
            }
            else
            {
                response =
                    $"Spawned a {coinDescription} for {targets[0].Nickname}.";
            }

            if (failures.Length > 0)
            {
                response += "\nSome players did not receive a coin:\n" +
                    failures.ToString();
            }

            return true;
        }
    }
}
