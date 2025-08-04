using Exiled.API.Features.Attributes;
using Exiled.API.Features.Spawn;
using Exiled.CustomItems.API.Features;
using Exiled.Events.EventArgs.Player;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Utils.Networking;
using VoiceChat.Networking;

namespace RadioSystem.Items
{
    [CustomItem(ItemType.Radio)]
    public class PoliceScanner : CustomItem
    {
        public override uint Id { get; set; } = 1119;
        public override string Name { get; set; } = "Police Scanner";
        public override string Description { get; set; } = "You cannot transmit on this channel.";
        public override float Weight { get; set; } = -1;
        public override SpawnProperties? SpawnProperties { get; set; } = new SpawnProperties();

        protected override void SubscribeEvents()
        {
            base.SubscribeEvents();
            Exiled.Events.Handlers.Player.VoiceChatting += OnVoiceChatting;
        }

        protected override void UnsubscribeEvents()
        {
            base.UnsubscribeEvents();
            Exiled.Events.Handlers.Player.VoiceChatting -= OnVoiceChatting;
        }

        private void OnVoiceChatting(VoiceChattingEventArgs e)
        {
            if (Check(e.Player.Items.FirstOrDefault(i => i.Type == ItemType.Radio)))
            {
                if (e.VoiceMessage.Channel == VoiceChat.VoiceChatChannel.Radio)
                {
                    e.IsAllowed = false;
                    VoiceMessage msg2 = e.VoiceMessage;
                    msg2.Channel = VoiceChat.VoiceChatChannel.Proximity;
                    msg2.SendToAuthenticated();
                }
            }
        }
    }
}
