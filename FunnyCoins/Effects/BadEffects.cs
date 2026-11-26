using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cassie;
using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles;
using UnityEngine;

namespace FunnyCoins.Effects
{
    public class GrenadeEffect : SimpleCoinEffect
    {
        public override string Id => "Grenade";
        public override bool IsGood => false;
        public override int DefaultWeight => 15;

        public override string DefaultMessage => "You like grenades?";

        public override void Execute(Player player)
        {
            Vector3 pos = player.Position + Vector3.up * 0.1f;

            TimedGrenadeProjectile.SpawnActive(
                pos,
                ItemType.GrenadeHE,
                player,
                2.0
            );
        }
    }
    
    public class BoomEffect : SimpleCoinEffect
    {
        public override string Id => "Boom";
        public override bool IsGood => false;
        public override int DefaultWeight => 9;

        public override string DefaultMessage => "Boom.";

        public override void Execute(Player player)
        {
            Vector3 pos = player.Position;

            TimedGrenadeProjectile.SpawnActive(
                pos,
                ItemType.GrenadeHE,
                player,
                0.0
            );
        }
    }
    
    public class HeartAttackEffect : SimpleCoinEffect
    {
        public override string Id => "HeartAttack";
        public override bool IsGood => false;
        public override int DefaultWeight => 11;

        public override string DefaultMessage => "You're having a heart attack!";

        public override void Execute(Player player)
        {
            player.EnableEffect<CardiacArrest>(1, 20);
        }
    }
    
    public class ToeStub : SimpleCoinEffect
    {
        public override string Id => "ToeStub";
        public override bool IsGood => false;
        public override int DefaultWeight => 20;

        public override string DefaultMessage => "You stubbed your toe";

        public override void Execute(Player player)
        {
            player.Health = player.Health * 0.3f;
        }
    }
    
    public class ConcussedEffect : SimpleCoinEffect
    {
        public override string Id => "Concussed";
        public override bool IsGood => false;
        public override int DefaultWeight => 18;

        public override string DefaultMessage => "Your head is spinning";

        public override void Execute(Player player)
        {
            player.EnableEffect<Concussed>(30, 10f);
        }
    }

    public class ExhaustedEffect : SimpleCoinEffect
    {
        public override string Id => "Exhausted";
        public override bool IsGood => false;
        public override int DefaultWeight => 17;

        public override string DefaultMessage => "You suddenly feel extremely tired";

        public override void Execute(Player player)
        {
            player.EnableEffect<Exhausted>(20, 35f);
            player.EnableEffect<Disabled>(1, 35f);
        }
    }
    
    public class CrippledEffect : SimpleCoinEffect
    {
        public override string Id => "Crippled";
        public override bool IsGood => false;
        public override int DefaultWeight => 13;

        public override string DefaultMessage => "Your legs give out from under you";

        public override void Execute(Player player)
        {
            player.EnableEffect<Ensnared>(1, 10f);
            player.EnableEffect<HeavyFooted>(255, 10f);
        }
    }
    
    public class DropItemsEffect : SimpleCoinEffect
    {
        public override string Id => "DropItems";
        public override bool IsGood => false;
        public override int DefaultWeight => 16;

        public override string DefaultMessage => "You fumble and drop your items";

        public override void Execute(Player player)
        {
            player.DropEverything();
        }
    }
    
    public class AllCoinsEffect : SimpleCoinEffect
    {
        public override string Id => "AllCoins";
        public override bool IsGood => false;
        public override int DefaultWeight => 6;

        public override string DefaultMessage => "All your items have turned into coins";
        public override float DefaultMessageDuration => 5f;

        public override void Execute(Player player)
        {
            var itemsCopy = new List<Item>(player.Items);

            foreach (var item in itemsCopy)
            {
                player.RemoveItem(item);
                player.AddItem(ItemType.Coin);
            }
        }

    }

    public class ClearInventoryEffect : SimpleCoinEffect
    {
        public override string Id => "ClearInventory";
        public override bool IsGood => false;
        public override int DefaultWeight => 10;

        public override string DefaultMessage => "All your items have disappeared";

        public override void Execute(Player player)
        {
            player.ClearInventory();
        }
    }
    
    public class RandomBadEffect : SimpleCoinEffect
    {
        public override string Id => "RandomBadEffect";
        public override bool IsGood => false;
        public override int DefaultWeight => 15;

        public override string DefaultMessage => "Something terrible has happened to you";

        public override void Execute(Player player)
        {
            var effectAction = Utils.BadStatusEffects[
                FunnyCoins.Rng.Next(Utils.BadStatusEffects.Count)
            ];

            effectAction(player);
        }
    }
    
    public class SeveredHandsEffect : SimpleCoinEffect
    {
        public override string Id => "SeveredHands";
        public override bool IsGood => false;
        public override int DefaultWeight => 5;

        public override string DefaultMessage => "Eh, you never needed those anyway";
        public override float DefaultMessageDuration => 5f;

        public override void Execute(Player player)
        {
            player.EnableEffect<SeveredHands>();
        }
    }
    
    public class SeveredEyesEffect : SimpleCoinEffect
    {
        public override string Id => "SeveredEyes";
        public override bool IsGood => false;
        public override int DefaultWeight => 4;

        public override string DefaultMessage => "Eyes are overrated";

        public override void Execute(Player player)
        {
            player.EnableEffect<SeveredEyes>();
            player.EnableEffect<Blindness>(100);
        }
    }
    
    public class DeadManEffect : ICoinEffect
    {
        public string Id => "DeadMan";
        public bool IsGood => false;
        public int DefaultWeight => 1;

        public bool HandlesOwnMessage => true;
        public string DefaultMessage => null;

        public IEnumerable<EffectMessageDefinition> DefaultMessages => new[]
        {
            new EffectMessageDefinition("detonated", "Hope you like balls", 5f),
            new EffectMessageDefinition("started", "I guess the O5s didn't approve of this...", 5f),
            new EffectMessageDefinition("stopped", "You might not die today after all", 5f)
        };

        public void Execute(Player player)
        {
            if (Warhead.IsDetonated)
            {
                FunnyCoins.Instance.ShowEffectMessage(player, this, "detonated");
                
                Vector3 pos = player.Position + Vector3.up * 1.7f;

                TimedGrenadeProjectile.SpawnActive(
                    pos,
                    ItemType.SCP018,
                    player
                );

                TimedGrenadeProjectile.SpawnActive(
                    pos,
                    ItemType.SCP018,
                    player
                );

                TimedGrenadeProjectile.SpawnActive(
                    pos,
                    ItemType.SCP018,
                    player
                );
                return;
            }

            if (DeadmanSwitch.IsSequenceActive)
            {
                DeadmanSwitch.Reset();
                Warhead.IsLocked = false;
                Warhead.Stop();
                FunnyCoins.Instance.ShowEffectMessage(player, this, "stopped");
            }
            else
            {
                DeadmanSwitch.InitiateProtocol();
                FunnyCoins.Instance.ShowEffectMessage(player, this, "started");
            }
        }
    }
    
    public class NukeEffect : ICoinEffect
    {
        public string Id => "Nuke";
        public bool IsGood => false;
        public int DefaultWeight => 2;

        public bool HandlesOwnMessage => true;
        public string DefaultMessage => null;

        public IEnumerable<EffectMessageDefinition> DefaultMessages => new[]
        {
            new EffectMessageDefinition("detonated", "Hope you like balls", 4f),
            new EffectMessageDefinition("started", "Time to go", 4f),
            new EffectMessageDefinition("stopped", "The mighty coin has saved the facility", 6f)
        };

        public void Execute(Player player)
        {
            if (Warhead.IsDetonated)
            {
                FunnyCoins.Instance.ShowEffectMessage(player, this, "detonated");
                
                Vector3 pos = player.Position + Vector3.up * 1.7f;

                TimedGrenadeProjectile.SpawnActive(
                    pos,
                    ItemType.SCP018,
                    player
                );

                TimedGrenadeProjectile.SpawnActive(
                    pos,
                    ItemType.SCP018,
                    player
                );

                TimedGrenadeProjectile.SpawnActive(
                    pos,
                    ItemType.SCP018,
                    player
                );
                return;
            }

            if (Warhead.IsDetonationInProgress)
            {
                Warhead.Stop();
                FunnyCoins.Instance.ShowEffectMessage(player, this, "stopped");
            }
            else
            {
                Warhead.Start();
                FunnyCoins.Instance.ShowEffectMessage(player, this, "started");
            }
        }
    }
    
    public class RoleSwapEffect : SimpleCoinEffect
    {
        public override string Id => "RoleSwap";
        public override bool IsGood => false;
        public override int DefaultWeight => 22;

        public override string DefaultMessage => "Switcheroo!";

        public override void Execute(Player player)
        {
            var saved = player.ActiveEffects
                .Select(e => (e, e.Intensity, e.Duration))
                .ToList();
            
            float currentHealth = player.Health;
            float maxHealth = player.MaxHealth;
            
            if (Utils.OppositeRoles.TryGetValue(player.Role, out var opposite))
            {
                player.SetRole(opposite, flags: RoleSpawnFlags.None);
            }
            else
            {
                player.SetRole(RoleTypeId.Scp3114);
                player.Health = 10f;
                player.MaxHealth = 10f;
                player.MaxHumeShield = 20f;
            }
            
            player.DisableEffect<SpawnProtected>();
            foreach (var (effect, intensity, duration) in saved)
                player.EnableEffect(effect, intensity, duration);
            player.MaxHealth = maxHealth;
            player.Health = currentHealth;
        }
    }

    public class ZombifiedEffect : SimpleCoinEffect
    {
        public override string Id => "Zombified";
        public override bool IsGood => false;
        public override int DefaultWeight => 11;
        
        public override string DefaultMessage => "Get zombified loser";

        public override void Execute(Player player)
        {
            player.SetRole(RoleTypeId.Scp0492);
            player.DisableEffect<SpawnProtected>();
        }
    }
    
    public class TeleportToScpEffect : ICoinEffect
    {
        public string Id => "TeleportToScp";
        public bool IsGood => false;
        public int DefaultWeight => 16;

        public bool HandlesOwnMessage => true;

        public string DefaultMessage => null;

        public IEnumerable<EffectMessageDefinition> DefaultMessages => new[]
        {
            new EffectMessageDefinition("teleported", "Good luck!", 4f),
            new EffectMessageDefinition("noscp", "Oh you lucky bastard...", 4f)
        };

        public void Execute(Player player)
        {
            var scps = Player.List
                .Where(p => p.IsSCP && p.IsAlive && p.Role != RoleTypeId.Scp079)
                .ToArray();

            if (scps.Length == 0)
            {
                Pickup.Create(ItemType.Painkillers, player.Position).Spawn();

                FunnyCoins.Instance.ShowEffectMessage(player, this, "noscp");
                return;
            }

            var nearestScp = scps
                .OrderBy(scp => Vector3.Distance(player.Position, scp.Position))
                .First();

            player.Position = nearestScp.Position;
            
            if (player.Room is PocketDimension)
            {
                player.EnableEffect<PocketCorroding>();
            }

            FunnyCoins.Instance.ShowEffectMessage(player, this, "teleported");
        }
    }
    
    public class PocketEffect : SimpleCoinEffect
    {
        public override string Id => "Pocket";
        public override bool IsGood => false;
        public override int DefaultWeight => 14;

        public override string DefaultMessage => "Welcome to the shadow realm";
        public override float DefaultMessageDuration => 5f;

        public override void Execute(Player player)
        {
            PocketDimension.ForceInside(player);
        }
    }
    
    public class SwapPositionEffect : ICoinEffect
    {
        public string Id => "SwapPosition";
        public bool IsGood => false;
        public int DefaultWeight => 19;

        public bool HandlesOwnMessage => true;

        public string DefaultMessage => null;

        public IEnumerable<EffectMessageDefinition> DefaultMessages => new[]
        {
            new EffectMessageDefinition("swapped", "You swapped places with someone!", 5f),
            new EffectMessageDefinition("notarget", "Nobody to swap with... unlucky.", 5f)
        };

        public void Execute(Player player)
        {
            var targets = Player.List
                .Where(p => p != player && p.IsAlive && p.Role != RoleTypeId.Scp079)
                .ToList();

            if (targets.Count == 0)
            {
                FunnyCoins.Instance.ShowEffectMessage(player, this, "notarget");
                return;
            }

            var target = targets[FunnyCoins.Rng.Next(targets.Count)];

            Vector3 pos1 = player.Position;
            Vector3 pos2 = target.Position;

            player.Position = pos2;
            target.Position = pos1;

            if (player.Room is PocketDimension)
            {
                player.EnableEffect<PocketCorroding>();
            }
            
            if (target.Room is PocketDimension)
            {
                target.EnableEffect<PocketCorroding>();
            }
            
            FunnyCoins.Instance.ShowEffectMessage(player, this, "swapped");
            FunnyCoins.Instance.ShowEffectMessage(target, this, "swapped");
        }
    }
    
    public class GoodbyeEffect : SimpleCoinEffect
    {
        public override string Id => "Goodbye";
        public override bool IsGood => false;
        public override int DefaultWeight => 4;

        public override string DefaultMessage => "Farewell.";

        public override void Execute(Player player)
        {
            player.EnableEffect<Ensnared>(1, 10f);
            player.EnableEffect<HeavyFooted>(255, 10f);
            
            Vector3 pos = player.Position + Vector3.up * 0.1f;
            TimedGrenadeProjectile.SpawnActive(
                pos,
                ItemType.GrenadeHE,
                player,
                10.0
            );
        }
    }
    
    public class FakeGoodbyeEffect : ICoinEffect
    {
        public string Id => "FakeGoodbye";
        public bool IsGood => false;
        public int DefaultWeight => 4;

        public bool HandlesOwnMessage => true;
        public string DefaultMessage => null;
        
        public IEnumerable<EffectMessageDefinition> DefaultMessages => new[]
        {
            new EffectMessageDefinition("grenade", "Farewell.", 5f),
            new EffectMessageDefinition("troll", "You really thought this'd kill you, didn't you?", 5f)
        };

        public void Execute(Player player)
        {
            FunnyCoins.Instance.ShowEffectMessage(player, this, "grenade");
            player.EnableEffect<Ensnared>(1, 11f);
            player.EnableEffect<HeavyFooted>(255, 11f);

            Vector3 pos = player.Position + Vector3.up * 0.1f;

            var grenade = TimedGrenadeProjectile.SpawnActive(
                pos,
                ItemType.GrenadeHE,
                player,
                10.1
            );

            Timing.CallDelayed(10f, () =>
            {
                grenade?.Destroy();
                FunnyCoins.Instance.ShowEffectMessage(player, this, "troll");
            });
        }
    }
    
    public class OtherGoodbyeEffect : ICoinEffect
    {
        public string Id => "OtherGoodbye";
        public bool IsGood => false;
        public int DefaultWeight => 3;

        public bool HandlesOwnMessage => true;
        public string DefaultMessage => null;

        public IEnumerable<EffectMessageDefinition> DefaultMessages => new[]
        {
            new EffectMessageDefinition("sender", "You just sentenced someone to death.", 5f),
            new EffectMessageDefinition("recipient", "Farewell. Regards, {0}.", 5f),
            new EffectMessageDefinition("noalive", "There was no one left to blow up but yourself.", 5f),
        };

        public void Execute(Player player)
        {
            Player target = GetClosestOtherPlayer(player);

            bool isSelf = target == null;

            if (isSelf)
            {
                target = player;

                FunnyCoins.Instance.ShowEffectMessage(
                    player,
                    this,
                    "noalive"
                );
            }
            else
            {
                FunnyCoins.Instance.ShowEffectMessage(
                    player,
                    this,
                    "sender"
                );

                FunnyCoins.Instance.ShowEffectMessage(
                    target,
                    this,
                    "recipient",
                    player.Nickname
                );
            }

            target.EnableEffect<Ensnared>(1, 10f);
            target.EnableEffect<HeavyFooted>(255, 10f);

            Vector3 pos = target.Position + Vector3.up * 0.1f;

            TimedGrenadeProjectile.SpawnActive(
                pos,
                ItemType.GrenadeHE,
                target,
                10
            );
        }

        private static Player GetClosestOtherPlayer(Player player)
        {
            Player closest = null;
            float closestDistanceSquared = float.MaxValue;

            foreach (Player candidate in Player.List)
            {
                if (candidate == null ||
                    !candidate.IsAlive ||
                    candidate == player)
                    continue;

                float distanceSquared =
                    (candidate.Position - player.Position).sqrMagnitude;

                if (distanceSquared < closestDistanceSquared)
                {
                    closestDistanceSquared = distanceSquared;
                    closest = candidate;
                }
            }

            return closest;
        }
    }
    
    public class UnfitEffect : SimpleCoinEffect
    {
        public override string Id => "Unfit";
        public override bool IsGood => false;
        public override int DefaultWeight => 12;

        public override string DefaultMessage => "You became less fit than before.";

        public override void Execute(Player player)
        {
            player.EnableEffect<Slowness>(15);
        }
    }
}