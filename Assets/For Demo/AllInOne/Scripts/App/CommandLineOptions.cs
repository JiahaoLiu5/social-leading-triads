using System;
using System.Collections.Generic;
using System.Globalization;

namespace SocialLeading.AllInOne
{
    /// <summary>Command line of a desktop build, for tests with several clients. All options but -desktop start with "-slt-".</summary>
    public sealed class CommandLineOptions
    {
        public const string DesktopFlag = "-desktop";

        public bool Join;
        public JoinMode Mode = JoinMode.Online;
        public int Room = RoomConnection.RoomCount;
        public string Role = "random";
        public int Avatar = 19;
        public Experience Experience = Experience.FreePlay;
        public Director Director = Director.Automatic;
        public Pace Pace = Pace.QuickPreview;
        public int Seed = -1;
        public bool AutoReady;
        public bool Fill;
        public bool Mute;
        public string Report;
        public float QuitAfter;
        public string Picture;
        public float PictureAt = 20f;

        /// <summary>Widgets to press, in the order of their times: "25:bar/ready,40:menu/leave".</summary>
        public readonly Queue<(float time, string id)> Clicks = new Queue<(float time, string id)>();

        /// <summary>Room time before which no seat is taken, so that two clients can ask for one in the same moment.</summary>
        public double EnterAt;

        /// <summary>Time at which the client leaves and joins again a moment later (0 = never).</summary>
        public float RejoinAt;

        /// <summary>Time at which the client drops the connection without leaving and joins again (0 = never).</summary>
        public float DropAt;

        /// <summary>True when this run must not use a headset.</summary>
        public static bool ForcesDesktop => Array.IndexOf(Environment.GetCommandLineArgs(), DesktopFlag) >= 0;

        public static CommandLineOptions Parse(string[] args)
        {
            var o = new CommandLineOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string value = i + 1 < args.Length ? args[i + 1] : string.Empty;
                switch (args[i])
                {
                    case "-slt-room":
                        o.Join = true;
                        o.Room = Whole(value);
                        break;
                    case "-slt-solo":
                        o.Join = true;
                        o.Mode = JoinMode.Solo;
                        break;
                    case "-slt-role":
                        o.Role = value;
                        if (value == "operator") o.Mode = JoinMode.Operator;
                        break;
                    case "-slt-avatar": o.Avatar = Whole(value); break;
                    case "-slt-experience": o.Experience = value == "full" ? Experience.FullSession : Experience.FreePlay; break;
                    case "-slt-director": o.Director = value == "operator" ? Director.Operator : Director.Automatic; break;
                    case "-slt-pace": o.Pace = value == "study" ? Pace.StudyTiming : Pace.QuickPreview; break;
                    case "-slt-seed": o.Seed = Whole(value); break;
                    case "-slt-autoready": o.AutoReady = true; break;
                    case "-slt-fill": o.Fill = true; break;
                    case "-slt-mute": o.Mute = true; break;
                    case "-slt-report": o.Report = value; break;
                    case "-slt-quit-after": o.QuitAfter = (float)Seconds(value); break;
                    case "-slt-picture": o.Picture = value; break;
                    case "-slt-picture-at": o.PictureAt = (float)Seconds(value); break;
                    case "-slt-click": AddClicks(o.Clicks, value); break;
                    case "-slt-enter-at": o.EnterAt = Seconds(value); break;
                    case "-slt-rejoin-at": o.RejoinAt = (float)Seconds(value); break;
                    case "-slt-drop-at": o.DropAt = (float)Seconds(value); break;
                }
            }
            return o;
        }

        public static CommandLineOptions FromProcess() => Parse(Environment.GetCommandLineArgs());

        private static void AddClicks(Queue<(float time, string id)> clicks, string list)
        {
            foreach (string entry in list.Split(','))
            {
                int colon = entry.IndexOf(':');
                if (colon > 0) clicks.Enqueue(((float)Seconds(entry.Substring(0, colon)), entry.Substring(colon + 1)));
            }
        }

        private static int Whole(string value) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0;

        private static double Seconds(string value) => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double s) ? s : 0.0;
    }
}
