using CommandSystem;
using Exiled.API.Features;
using RadioSystem.AudioPlayers;
using Utils;

namespace RadioSystem.Commands
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    [CommandHandler(typeof(GameConsoleCommandHandler))]
    public class ChangeAmbienceCommand : ICommand
    {
        /// <inheritdoc/>
        public string Command => "changeambience";

        /// <inheritdoc/>
        public string[] Aliases => new string[] { "ambience", "changeaudio" };

        /// <inheritdoc/>
        public string Description => "changes ambience";

        // ambience {p_i} set 0
        // ambience {p_i} reset 0
        // ambience {p_i} setdefault 0

        /// <inheritdoc/>
        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (arguments.Count < 2)
            {
                response = "not enough args";
                return false;
            }

            IEnumerable<ReferenceHub> players = RAUtils.ProcessPlayerIdOrNamesList(arguments, 0, out _);
            string action = arguments.At(1).ToLower();
            int ambienceId = 0;

            if (arguments.Count == 3)
            {
                ambienceId = int.Parse(arguments.At(2));
            }

            switch (action)
            {
                case "set":
                    foreach (ReferenceHub p in players)
                    {
                        if (!AmbienceManager.Singleton.ActiveAmbienceLookup.TryGetValue(p.PlayerId, out _))
                        {
                            AmbienceManager.Singleton.ActiveAmbienceLookup.Add(p.PlayerId, ambienceId);
                        }
                        else
                        {
                            AmbienceManager.Singleton.ActiveAmbienceLookup[p.PlayerId] = ambienceId;
                        }
                    }

                    break;
                case "reset":

                    foreach (ReferenceHub p in players)
                    {
                        if (!AmbienceManager.Singleton.DefaultAmbienceLookup.TryGetValue(p.PlayerId, out int defaultAmbience))
                        {
                            AmbienceManager.Singleton.DefaultAmbienceLookup.Add(p.PlayerId, 0);
                        }

                        if (!AmbienceManager.Singleton.ActiveAmbienceLookup.TryGetValue(p.PlayerId, out _))
                        {
                            AmbienceManager.Singleton.ActiveAmbienceLookup.Add(p.PlayerId, defaultAmbience);
                        }
                        else
                        {
                            AmbienceManager.Singleton.ActiveAmbienceLookup[p.PlayerId] = defaultAmbience;
                        }
                    }

                    break;
                case "setdefault":
                    foreach (ReferenceHub p in players)
                    {
                        if (!AmbienceManager.Singleton.DefaultAmbienceLookup.TryGetValue(p.PlayerId, out _))
                        {
                            AmbienceManager.Singleton.DefaultAmbienceLookup.Add(p.PlayerId, ambienceId);
                        }
                        else
                        {
                            AmbienceManager.Singleton.DefaultAmbienceLookup[p.PlayerId] = ambienceId;
                        }
                    }

                    break;
                default:
                    response = "Valid action was not specified";
                    return false;
            }

            response = "finished";
            return true;
        }
    }
}
