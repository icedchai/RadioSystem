using ColdWaterLibrary.Audio.Features.Helpers;
using Exiled.API.Features;
using Exiled.API.Features.Attributes;
using Exiled.API.Features.Spawn;
using Exiled.CustomItems.API.Features;
using Exiled.Events.EventArgs.Player;
using YamlDotNet.Serialization;

namespace RadioSystem.Items
{
    /// <summary>
    /// Soundboard item manager.
    /// </summary>
    [CustomItem(ItemType.Painkillers)]
    public class SoundBoardItem : CustomItem
    {
        /// <inheritdoc/>
        public override uint Id { get; set; } = 1121;

        /// <inheritdoc/>
        public override string Name { get; set; } = "Soundboard";

        /// <inheritdoc/>
        public override string Description { get; set; } = "Press T to cycle sounds, left click to play a sound.";

        /// <inheritdoc/>
        public override float Weight { get; set; } = 1f;

        /// <inheritdoc/>
        public override SpawnProperties? SpawnProperties { get; set; }

        [YamlIgnore]
        public Dictionary<ushort, int> SerialToSoundGroupIndex { get; set; } = new Dictionary<ushort, int>();

        [YamlIgnore]
        public List<string> SoundGroupNames { get; set; } = new List<string>();

        [YamlIgnore]
        public List<string> SoundGroupVolumes { get; set; } = new List<string>();

        Dictionary<Player, AudioPlayer> players = new();

        /// <inheritdoc/>
        protected override void SubscribeEvents()
        {
            base.SubscribeEvents();

            Exiled.Events.Handlers.Player.UsingItem += OnUsing;
            Exiled.Events.Handlers.Server.RoundStarted += OnRoundStarted;
        }

        /// <inheritdoc/>
        protected override void UnsubscribeEvents()
        {
            base.UnsubscribeEvents();

            Exiled.Events.Handlers.Player.UsingItem -= OnUsing;
            Exiled.Events.Handlers.Server.RoundStarted -= OnRoundStarted;
        }

        protected void OnRoundStarted()
        {
            SerialToSoundGroupIndex = new Dictionary<ushort, int>();
            SoundGroupNames = new();
            players = new Dictionary<Player, AudioPlayer>();
            foreach (var kvp in Plugin.Singleton.Config.SoundBoardSounds)
            {
                SoundGroupNames.Add(kvp.Key);
            }
        }

        /// <inheritdoc/>
        protected override void OnChanging(ChangingItemEventArgs e)
        {
            base.OnChanging(e);
            /*foreach (Exiled.API.Features.Player player in Exiled.API.Features.Player.List)
            {
                Timing.CallDelayed(0.5f, delegate
                {
                    player.SendFakeSyncVar<ItemBase>(e.Player.ReferenceHub.networkIdentity, typeof(Inventory), "CurInstance", null);
                });
            }*/
        }

        /// <inheritdoc/>
        protected override void OnDroppingItem(DroppingItemEventArgs e)
        {
            base.OnDroppingItem(e);

            if (e.IsThrown)
            {
                e.IsAllowed = false;

                if (!SerialToSoundGroupIndex.TryGetValue(e.Item.Serial, out int index))
                {
                    SerialToSoundGroupIndex.Add(e.Item.Serial, 0);
                    index = 0;
                }

                if (SoundGroupNames.TryGet(index + 1, out string groupName))
                {
                    SerialToSoundGroupIndex[e.Item.Serial] = index + 1;
                }
                else
                {
                    SerialToSoundGroupIndex[e.Item.Serial] = 0;
                    groupName = SoundGroupNames.FirstOrDefault();
                }

                e.Player.ShowHint($"Set soundboard {e.Item.Serial} to play: {groupName}");
            }
        }

        protected void OnUsing(UsingItemEventArgs e)
        {
            if (Check(e.Item))
            {
                e.IsAllowed = false;

                if (!SerialToSoundGroupIndex.TryGetValue(e.Item.Serial, out int index))
                {
                    SerialToSoundGroupIndex.Add(e.Item.Serial, 0);
                }

                if (SoundGroupNames.TryGet(index, out string groupName))
                {
                    if (players.TryGetValue(e.Player, out var oldAudioPlayer))
                    {
                        oldAudioPlayer.RemoveAllClips();
                        players.Remove(e.Player);
                    }

                    if (!Plugin.Singleton.Config.SoundBoardVolumes.TryGetValue(groupName, out float volume))
                    {
                        volume = 1;
                    }

                    SoundHelper.PlaySound(e.Player.Position, groupName, out AudioPlayer audioPlayer, out Speaker speaker);
                    speaker.transform.parent = e.Player.Transform;
                    speaker.Volume = volume;
                    players.Add(e.Player, audioPlayer);
                }
            }
        }
    }
}
