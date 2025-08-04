using System;
using AdminToys;
using ColdWaterLibrary.Audio.Features.Helpers;
using Exiled.API.Features;
using Exiled.CustomItems.API.Features;
using LabApi.Features.Wrappers;
using MEC;
using ProjectMER.Events.Arguments;
using RadioSystem.AudioPlayers;
using RadioSystem.Configs;
using UnityEngine;
using SpeakerToy = Exiled.API.Features.Toys.Speaker;

namespace RadioSystem
{
    public class Plugin : Plugin<Config>
    {
        /// <inheritdoc/>
        public override string Name => "Radio Sys";

        /// <inheritdoc/>
        public override string Author => "icedchqi";

        /// <inheritdoc/>
        public override string Prefix => "radiosys";

        /// <inheritdoc/>
        public override Version Version => new Version(0, 0, 1);

        public static Plugin Singleton { get; private set; }

        public Dictionary<byte, List<SpeakerToy>> SpeakerToys { get; private set; } = new Dictionary<byte, List<SpeakerToy>>();

        public Dictionary<byte, string> ControllerIdToName { get; private set; } = new Dictionary<byte, string>();

        public Dictionary<string, byte> ObjectNameToControllerId { get; private set; } = new Dictionary<string, byte>();

        public Dictionary<string, string> NameToFile { get; private set; } = new Dictionary<string, string>();

        public Dictionary<byte, RadioStationSerializable> ControllerIdToRadioSerializables { get; private set; } = new Dictionary<byte, RadioStationSerializable>();

        public List<byte> StationControllerIds { get; private set; } = new List<byte>();

        public const byte NoneStation = 67;

        public override void OnEnabled()
        {
            base.OnEnabled();
            Singleton = this;
            CustomItem.RegisterItems();
            SoundHelper.RegisterSoundGroup(Config.SoundBoardSounds);

            Task.Run(() =>
            {
                DirectoryInfo directoryInfo = new DirectoryInfo(Config.AudioDirectory);
                foreach (FileInfo file in directoryInfo.GetFiles("*.ogg"))
                {
                    Log.Info(file.Name);
                    Log.Info(file.FullName);
                    NameToFile.Add(file.Name, file.FullName);
                }
            });
            AmbienceManager.Singleton ??= new ();
            AmbienceManager.Singleton.Subscribe();
            ProjectMER.Events.Handlers.Schematic.SchematicSpawned += SpawnedSchematic;
            LabApi.Events.Handlers.ServerEvents.RoundStarted += OnRoundStarted;
        }

        public override void OnDisabled()
        {
            base.OnDisabled();
            CustomItem.UnregisterItems();

            AmbienceManager.Singleton.Unsubscribe();
            ProjectMER.Events.Handlers.Schematic.SchematicSpawned -= SpawnedSchematic;
            LabApi.Events.Handlers.ServerEvents.RoundStarted -= OnRoundStarted;
        }

        /// <summary>
        /// Sets the ControllerID on the speaker to the next one in the list <see cref="StationControllerIds"/>.
        /// </summary>
        /// <param name="speaker">The speaker on which to increment the station.</param>
        /// <returns>The hint to send to the player.</returns>
        public string ChangeStation(SpeakerToy speaker, byte station)
        {
            byte oldStation = speaker.ControllerId;
            speaker.ControllerId = station;
            if (SpeakerToys.TryGetValue(oldStation, out var list))
            {
                list.Remove(speaker);
            }

            if (SpeakerToys.TryGetValue(speaker.ControllerId, out var list1))
            {
                list1.Add(speaker);
            }
            else
            {
                SpeakerToys.Add(speaker.ControllerId, new List<SpeakerToy>() { speaker });
            }

            if (ControllerIdToRadioSerializables.TryGetValue(station, out var radStation))
            {
                ApplyRadioProperties(speaker, radStation);
            }

            return $"Changed station to {ControllerIdToName[speaker.ControllerId]}";
        }

        private void OnRoundStarted()
        {
            ObjectNameToControllerId = new Dictionary<string, byte>();
            ControllerIdToRadioSerializables = new Dictionary<byte, RadioStationSerializable>();
            StationControllerIds = new List<byte>();
            ControllerIdToName = new Dictionary<byte, string>();
            SpeakerToys = new Dictionary<byte, List<SpeakerToy>>();
            byte id = NoneStation;

            Log.Info(NameToFile.Count);
            try
            {
                ControllerIdToName.Add(id, "None");
                StationControllerIds.Add(id);

                foreach (var station in Config.Stations)
                {
                    id = station.ControllerId;
                    StationControllerIds.Add(id);
                    SpeakerToys.Add(id, new List<SpeakerToy>());
                    ControllerIdToRadioSerializables.Add(id, station);

                    foreach (string objectName in station.RadioObjects)
                    {
                        ObjectNameToControllerId.Add(objectName, id);
                    }

                    ControllerIdToName.Add(id, station.Name);
                    var radiop = RadioAudioPlayer.Create(station);

                    if (radiop == null)
                    {
                        continue;
                    }

                    Timing.RunCoroutine(radiop.ReadAudioFile());
                    Timing.RunCoroutine(radiop.PlayAudioFile());
                    Log.Info(station.Name);
                    Log.Info(station.File);
                    Log.Info($"{id}");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        /// <summary>
        /// Sets the ControllerID on the speaker to the next one in the list <see cref="StationControllerIds"/>.
        /// </summary>
        /// <param name="speaker">The speaker on which to increment the station.</param>
        /// <returns>The hint to send to the player.</returns>
        public string ChangeStation(SpeakerToy speaker)
        {
            byte oldStation = speaker.ControllerId;
            byte newStation;

            int oldIndex = StationControllerIds.Contains(oldStation) ? StationControllerIds.IndexOf(oldStation) : 0;

            if (oldIndex == StationControllerIds.Count - 1)
            {
                newStation = StationControllerIds.FirstOrDefault();
            }
            else
            {
                newStation = StationControllerIds[oldIndex + 1];
            }

            return ChangeStation(speaker, newStation);
        }

        private void SpawnedSchematic(SchematicSpawnedEventArgs e)
        {
            foreach (GameObject gameObject in e.Schematic.AttachedBlocks)
            {
                if (ObjectNameToControllerId.TryGetValue(gameObject.name, out byte id))
                {
                    CreateRadio(gameObject.transform, id);
                }
            }
        }

        public void ApplyRadioProperties(SpeakerToy speaker, RadioStationSerializable radioStation)
        {
            speaker.Volume = radioStation.Volume;
            speaker.MinDistance = radioStation.MinDistance;
            speaker.MaxDistance = radioStation.MaxDistance;
            speaker.IsSpatial = radioStation.IsSpatial;
        }

        public SpeakerToy CreateRadio(Transform parent, byte station, Vector3? scale = null)
        {
            if (scale == null)
            {
                scale = Vector3.one;
            }
            SpeakerToy toy = SpeakerToy.Create(parent.position, parent.rotation.eulerAngles, Vector3.one, false);
            toy.Scale = (Vector3)scale;
            toy.Transform.parent = parent;
            toy.ControllerId = station;
            if (ControllerIdToRadioSerializables.TryGetValue(station, out var radStation))
            {
                ApplyRadioProperties(toy, radStation);
            }
            toy.Spawn();
            InteractableToy interactableToy = InteractableToy.Create(toy.Transform);
            interactableToy.Shape = InvisibleInteractableToy.ColliderShape.Sphere;
            interactableToy.Scale = Vector3.one;
            interactableToy.InteractionDuration = 0.5f;
            interactableToy.OnSearched += p => { p.SendHint(ChangeStation(toy)); };
            if (SpeakerToys.TryGetValue(station, out var list))
            {
                list.Add(toy);
            }
            else
            {
                SpeakerToys.Add(station, new List<SpeakerToy>() { toy });
            }
            return toy;
        }
    }
}
