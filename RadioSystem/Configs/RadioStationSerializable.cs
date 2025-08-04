using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RadioSystem.Configs
{
    public class RadioStationSerializable
    {
        public string Name { get; set; } = "radio";

        public string File { get; set; } = "radio.ogg";

        public byte ControllerId { get; set; } = 67;

        public float MaxDistance { get; set; } = 16f;

        public float MinDistance { get; set; } = 2f;

        public float Volume { get; set; } = 0.8f;

        public bool IsSpatial { get; set; } = true;

        public List<string> RadioObjects { get; set; } = new();
    }
}
