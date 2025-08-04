using Exiled.API.Features;
using Exiled.API.Features.Attributes;
using Exiled.API.Features.Items;
using Exiled.API.Features.Pickups;
using Exiled.API.Features.Spawn;
using Exiled.API.Features.Toys;
using Exiled.CustomItems.API.EventArgs;
using Exiled.CustomItems.API.Features;
using Exiled.Events.EventArgs.Map;
using Exiled.Events.EventArgs.Player;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using VoiceChat.Networking;
using SpeakerToy = Exiled.API.Features.Toys.Speaker;

namespace RadioSystem.Items
{
    [CustomItem(ItemType.KeycardChaosInsurgency)]
    public class FmRadio : CustomItem
    {
        public override uint Id { get; set; } = 1120;
        public override string Name { get; set; } = "FM Radio";
        public override string Description { get; set; } = "Press T to change station";
        public override float Weight { get; set; } = -1;
        public override SpawnProperties? SpawnProperties { get; set; } = new SpawnProperties();

        public static FmRadio instance;
        protected override void SubscribeEvents()
        {
            instance = this;
            base.SubscribeEvents();
            Exiled.Events.Handlers.Player.ChangingItem += OnChangingItem;
            Exiled.Events.Handlers.Server.RoundStarted += OnRoundStarted;
            Exiled.Events.Handlers.Map.PickupAdded += OnPickupSpawned;
            Exiled.Events.Handlers.Map.PickupDestroyed += OnPickupRemoved;
        }

        protected override void UnsubscribeEvents()
        {
            base.UnsubscribeEvents();
            Exiled.Events.Handlers.Player.ChangingItem -= OnChangingItem;
            Exiled.Events.Handlers.Server.RoundStarted -= OnRoundStarted;
            Exiled.Events.Handlers.Map.PickupAdded -= OnPickupSpawned;
            Exiled.Events.Handlers.Map.PickupDestroyed -= OnPickupRemoved;
        }

        private void OnRoundStarted()
        {
            PlayerToSpeaker = new Dictionary<Player, SpeakerToy>();
            PickupToSpeaker = new Dictionary<Pickup, SpeakerToy>();
            ItemToStation = new Dictionary<ushort, byte>();
        }

        Dictionary<Player, SpeakerToy> PlayerToSpeaker = new Dictionary<Player, SpeakerToy>();

        Dictionary<Pickup, SpeakerToy> PickupToSpeaker = new Dictionary<Pickup, SpeakerToy>();

        public Dictionary<ushort, byte> ItemToStation = new Dictionary<ushort, byte>();

        protected override void OnChanging(ChangingItemEventArgs e)
        {
            base.OnChanging(e);
            AddRadio(e.Player, out SpeakerToy speaker);
            if (ItemToStation.TryGetValue(e.Item.Serial, out byte station))
            {
                Plugin.Singleton.ChangeStation(speaker, station);
            }
            else
            {
                ItemToStation.Add(e.Item.Serial, speaker.ControllerId);
            }
        }

        private void OnChangingItem(ChangingItemEventArgs e)
        {
            if (!Check(e.Item))
            {
                RemoveRadio(e.Player);
            }
        }

        protected override void OnOwnerChangingRole(OwnerChangingRoleEventArgs e)
        {
            base.OnOwnerChangingRole(e);
            RemoveRadio(e.Player);
        }

        private void AddRadio(Player player) => AddRadio(player, out _);

        private void AddRadio(Player player, out SpeakerToy speaker)
        {
            if (player is null)
            {
                speaker = null;
                return;
            }

            if (PlayerToSpeaker.TryGetValue(player, out speaker))
            {
                return;
            }
            var radio = Plugin.Singleton.CreateRadio(player.Transform, Plugin.NoneStation, Vector3.one * 0.01f);
            PlayerToSpeaker.Add(player, radio);
            speaker = radio;
        }

        private void RemoveRadio(Player player)
        {
            if (player is null || !PlayerToSpeaker.TryGetValue(player, out SpeakerToy speaker))
            {
                return;
            }

            if (Plugin.Singleton.SpeakerToys.TryGetValue(speaker.ControllerId, out var list))
            {
                list.Remove(speaker);
            }
            speaker.Destroy();
            PlayerToSpeaker.Remove(player);
        }

        private void AddRadio(Pickup pickup) => AddRadio(pickup, out _);

        private void AddRadio(Pickup pickup, out SpeakerToy speaker)
        {
            if (pickup is null || PickupToSpeaker.TryGetValue(pickup, out _))
            {
                speaker = null;
                return;
            }

            if (PickupToSpeaker.TryGetValue(pickup, out speaker))
            {
                return;
            }
            speaker = Plugin.Singleton.CreateRadio(pickup.Transform, Plugin.NoneStation, Vector3.one * 0.01f);
            PickupToSpeaker.Add(pickup, speaker);
        }

        private void RemoveRadio(Pickup pickup)
        {
            if (pickup is null || !PickupToSpeaker.TryGetValue(pickup, out SpeakerToy speaker))
            {
                return;
            }

            if (Plugin.Singleton.SpeakerToys.TryGetValue(speaker.ControllerId, out var list))
            {
                list.Remove(speaker);
            }

            speaker.Destroy();
            PickupToSpeaker.Remove(pickup);
        }

        private void OnPickupSpawned(PickupAddedEventArgs e)
        {
            if (Check(e.Pickup))
            {
                AddRadio(e.Pickup, out SpeakerToy speaker);
                if (ItemToStation.TryGetValue(e.Pickup.Serial, out byte station))
                {
                    Plugin.Singleton.ChangeStation(speaker, station);
                }
            }
        }

        private void OnPickupRemoved(PickupDestroyedEventArgs e)
        {
            if (Check(e.Pickup))
            {
                RemoveRadio(e.Pickup);
            }
        }

        protected override void OnPickingUp(PickingUpItemEventArgs e)
        {
            base.OnPickingUp(e);
            if (PickupToSpeaker.TryGetValue(e.Pickup, out _))
            {
                RemoveRadio(e.Pickup);
            }
        }

        private void ChangeItemStation(ushort serial, SpeakerToy speaker)
        {
            if (!ItemToStation.TryGetValue(serial, out _))
            {
                ItemToStation.Add(serial, speaker.ControllerId);
            }
            else
            {
                ItemToStation[serial] = speaker.ControllerId;
            }
        }

        protected override void OnDroppingItem(DroppingItemEventArgs e)
        {
            base.OnDroppingItem(e);

            if (!PlayerToSpeaker.TryGetValue(e.Player, out SpeakerToy speaker))
            {
                AddRadio(e.Player, out speaker);
            }

            if (e.IsThrown)
            {
                e.IsAllowed = false;
                e.Player.ShowHint(Plugin.Singleton.ChangeStation(speaker));
                ChangeItemStation(e.Item.Serial, speaker);
                return;
            }

            RemoveRadio(e.Player);
        }
    }
}
