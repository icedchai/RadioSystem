using Exiled.API.Interfaces;
using RadioSystem.Configs;
using RadioSystem.Items;
using System.ComponentModel;
using System.Reflection;

namespace RadioSystem
{
    public class Config : IConfig
    {
        public bool IsEnabled { get; set; } = true;

        public bool Debug { get; set; } = false;

        public byte AmbienceControllerId { get; set; } = 101;

        public Dictionary<byte, string> AmbienceAudios { get; set; } = new Dictionary<byte, string>();

        public int SampleBuffer { get; set; } = 5;

        public bool DeltaTimeSampling { get; set; } = true;

        public string AudioDirectory { get; set; } = "/home/container/.config/radios";

        public List<RadioStationSerializable> Stations { get; set; } = new List<RadioStationSerializable>() { new() };

        public SoundBoardItem SoundBoard { get; set; } = new();

        public FmRadio FmRadio { get; set; } = new();

        public PoliceScanner PoliceScanner { get; set; } = new PoliceScanner();


        public Dictionary<string, List<string>> SoundBoardSounds { get; set; } = new Dictionary<string, List<string>>
        {
            { "hallway", new List<string> { "{defaultpath}_icedchqi_vsounds/hallway.ogg" } },
        };

        public Dictionary<string, float> SoundBoardVolumes { get; set; } = new Dictionary<string, float>();
    }
}
