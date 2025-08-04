using Exiled.API.Features.Items;
using LabApi.Features.Wrappers;
using MEC;
using PlayerRoles.Spectating;
using RadioSystem.Configs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RadioSystem.AudioPlayers
{
    public class AmbienceManager
    {
        /// <summary>
        /// Gets the ambience controller ID.
        /// </summary>
        public static byte ControllerId => Plugin.Singleton.Config.AmbienceControllerId;

        public void Subscribe()
        {
            LabApi.Events.Handlers.ServerEvents.RoundStarted += ResetValues;
        }

        public void Unsubscribe()
        {
            LabApi.Events.Handlers.ServerEvents.RoundStarted -= ResetValues;
        }

        private void ResetValues()
        {
            ActiveAmbienceLookup = new ();
            DefaultAmbienceLookup = new ();
            SetupAmbience();
        }

        /// <summary>
        /// Gets the singleton for ambience manager.
        /// </summary>
        public static AmbienceManager Singleton { get; set; } = new AmbienceManager();

        public Dictionary<int, int> ActiveAmbienceLookup { get; set; } = new Dictionary<int, int>();

        public Dictionary<int, int> DefaultAmbienceLookup { get; set; } = new Dictionary<int, int>();

        /// <summary>
        /// Gets the speaker toy.
        /// </summary>
        public SpeakerToy SpeakerToy { get; private set; }

        /// <summary>
        /// Sets up the ambience.
        /// </summary>
        public void SetupAmbience()
        {
            SpeakerToy = SpeakerToy.Create();

            SpeakerToy.IsSpatial = false;
            SpeakerToy.MaxDistance = 50000;
            SpeakerToy.MinDistance = 50000;
            SpeakerToy.Volume = 1;
            SpeakerToy.ControllerId = ControllerId;

            foreach (var kvp in Plugin.Singleton.Config.AmbienceAudios)
            {
                RadioStationSerializable radioStationSerializable = new();
                radioStationSerializable.File = kvp.Value;
                radioStationSerializable.ControllerId = ControllerId;
                RadioAudioPlayer radioAudioPlayer = RadioAudioPlayer.Create(radioStationSerializable);
                if (radioAudioPlayer == null)
                {
                    continue;
                }

                radioAudioPlayer.AudioTransmitter.ValidPlayers = p =>
                {
                    int id = p.PlayerId;
                    if (p.RoleBase is SpectatorRole specRole)
                    {
                        if (Player.TryGet(specRole.SyncedSpectatedNetId, out Player? specedPlayer))
                        {
                            id = specedPlayer.PlayerId;
                        }
                    }

                    if (ActiveAmbienceLookup.TryGetValue(id, out int ambienceId))
                    {
                        return ambienceId == kvp.Key;
                    }
                    else
                    {
                        ActiveAmbienceLookup.Add(id, 0);
                    }

                    return false;
                };
                Timing.RunCoroutine(radioAudioPlayer.ReadAudioFile());
                Timing.RunCoroutine(radioAudioPlayer.PlayAudioFile());
            }
        }
    }
}
