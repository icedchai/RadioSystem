using Exiled.API.Features;
using LabApi.Features.Audio;
using MEC;
using NVorbis;
using PlayerRoles.Spectating;
using RadioSystem.Configs;
using RadioSystem.Extensions;
using UnityEngine;

namespace RadioSystem.AudioPlayers;

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
/// <summary>
/// Represents an audio player that can manage and play multiple audio clips.
/// </summary>
public class RadioAudioPlayer : MonoBehaviour
{
    private VorbisReader vorbisReader;

    /// <summary>
    /// Gets the controller ID this radio station transmits to.
    /// </summary>
    public byte ControllerID { get; private set; }

    /// <summary>
    /// Gets or sets the file from which this radio station is playing audio.
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// Gets the <see cref="LabApi.Features.Audio.AudioTransmitter"/> this radio station transmit through.
    /// </summary>
    public AudioTransmitter AudioTransmitter { get; private set; }

    private Queue<float[]> Queue { get; set; } = new Queue<float[]>();

    /// <summary>
    /// Creates a new instance of <see cref="RadioAudioPlayer"/>.
    /// </summary>
    /// <param name="radioStationSerializable">The serializable to use.</param>
    /// <returns>The <see cref="RadioAudioPlayer"/> that was created.</returns>
    public static RadioAudioPlayer? Create(RadioStationSerializable radioStationSerializable)
    {
        GameObject go = new GameObject(radioStationSerializable.Name);
        RadioAudioPlayer ap = go.AddComponent<RadioAudioPlayer>();
        if (!File.Exists(Plugin.Singleton.Config.AudioDirectory + radioStationSerializable.File))
        {
            Log.Error("[RadioAudioPlayer] Tried to create a player on a file that does not exist!");
            return null;
        }

        ap.FileName = radioStationSerializable.File;
        ap.vorbisReader = new VorbisReader(Plugin.Singleton.Config.AudioDirectory + radioStationSerializable.File);
        ap.ControllerID = radioStationSerializable.ControllerId;
        ap.AudioTransmitter = new AudioTransmitter(ap.ControllerID);
        ap.AudioTransmitter.ValidPlayers = p =>
        {
            /*if (p.CurrentItem is not null && FmRadio.instance.Check(Item.Get(p.CurrentItem.Serial)))
            {
                if (FmRadio.instance.ItemToStation.TryGetValue(ControllerID, out byte key) && key == ControllerID)
                {
                    return true;
                }
            }*/
            ReferenceHub player = p.ReferenceHub;
            if (p.RoleBase is SpectatorRole spectator)
            {
                if (ReferenceHub.TryGetHubNetID(spectator.SyncedSpectatedNetId, out var hub))
                {
                    player = hub;
                }
            }

            if (Plugin.Singleton.SpeakerToys.TryGetValue(ap.ControllerID, out var list))
            {
                if (Plugin.Singleton.ControllerIdToRadioSerializables.TryGetValue(ap.ControllerID, out var stationSerializable))
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        var toy = list[i];
                        if (toy.AdminToyBase == null)
                        {
                            list.Remove(toy);
                            i--;
                            continue;
                        }

                        if (Vector3.Distance(toy.Position, player.transform.position) <= stationSerializable.MaxDistance)
                        {
                            return true;
                        }
                    }
                }
                else
                {
                    return true;
                }
            }
            else
            {
                Plugin.Singleton.SpeakerToys.Add(ap.ControllerID, new List<Exiled.API.Features.Toys.Speaker>());
            }

            return false;
        };
        return ap;
    }

#pragma warning disable SA1615 // Element return value should be documented
    /// <summary>
    /// Reads the audio file.
    /// </summary>
    /// <param name="samplePos">The position from which to begin reading the file.</param>
    public IEnumerator<float> ReadAudioFile(long samplePos = 0)
    {
        bool shouldRun = true;
        vorbisReader.SamplePosition = samplePos;

        while (shouldRun && !Round.IsLobby)
        {
            while (Queue.Count < (Plugin.Singleton.Config.DeltaTimeSampling ? 1 : Plugin.Singleton.Config.SampleBuffer))
            {
                int samplesToTake = Plugin.Singleton.Config.DeltaTimeSampling ? (int)(Time.deltaTime * 48000) : 800;
                float[] pcm = new float[samplesToTake];
                vorbisReader.ReadSamples(pcm, 0, samplesToTake);
                Queue.Enqueue(pcm);
                if (vorbisReader.TimePosition >= vorbisReader.TotalTime)
                {
                    vorbisReader.SamplePosition = 0;
                }
            }

            yield return Timing.WaitForOneFrame;
        }

        vorbisReader.Dispose();
    }

    /// <summary>
    /// Plays the audio samples read by <see cref="ReadAudioFile"/>.
    /// </summary>
    public IEnumerator<float> PlayAudioFile()
#pragma warning restore SA1615 // Element return value should be documented
    {
        bool shouldRun = true;
        while (shouldRun && !Round.IsLobby)
        {
            float[] samples = Queue.Dequeue();
            if (samples is not null && samples.Count() != 0)
            {
                AudioTransmitter.Play(samples, true, false);
            }

            yield return Timing.WaitForOneFrame;
        }

        AudioTransmitter.Stop();
        AudioTransmitter = null;
    }
}