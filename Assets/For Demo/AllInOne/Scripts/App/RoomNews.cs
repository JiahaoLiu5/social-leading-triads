using System.Collections.Generic;
using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>Tells the local user what others change in the room: who comes and goes, and what the room does.</summary>
    public sealed class RoomNews : MonoBehaviour
    {
        private const float QuietSeconds = 3f;
        private const float CheckSeconds = 0.25f;

        [SerializeField] private SharedSession session;

        private readonly HashSet<TriadRole> present = new HashSet<TriadRole>();
        private readonly HashSet<TriadRole> seen = new HashSet<TriadRole>();
        private string activity = string.Empty;
        private bool active, recording;
        private float nextCheck, quietUntil;

        /// <summary>What the room does, as a part of a sentence.</summary>
        public static string Describe(SharedSession s)
        {
            if (s.Experience != Experience.FullSession) return "free play";
            string text = "a full session, " + (s.Director == Director.Automatic ? "automatic" : "with an operator")
                + (s.Pace == Pace.StudyTiming ? ", study timing" : ", quick preview");
            return s.IsWaiting ? text : s.IsFinished ? text + ", finished" : text + $", step {s.Step} of {s.Script.Count}";
        }

        public void Begin()
        {
            active = true;
            quietUntil = Time.time + QuietSeconds;
            Remember();
        }

        public void End() => active = false;

        private void Update()
        {
            if (!active || Time.time < nextCheck) return;
            nextCheck = Time.time + CheckSeconds;
            if (Time.time < quietUntil)
            {
                Remember();
                return;
            }
            TellWhoIsHere();
            string now = Activity();
            if (now != activity)
            {
                activity = now;
                DemoUi.Toast("The room runs " + now + " now.", DemoTone.Neutral, 4f);
            }
            if (session.Recording != recording)
            {
                recording = session.Recording;
                DemoUi.Toast(recording ? "The operator records movement on their own device." : "The recording has ended.", DemoTone.Warning, 5f);
            }
        }

        /// <summary>Who has come or gone. Somebody who only changes the seat is not news.</summary>
        private void TellWhoIsHere()
        {
            Look(seen);
            if (seen.Count != present.Count)
                foreach (TriadRole seat in TriadRoles.Seats)
                {
                    if (seen.Contains(seat) && !present.Contains(seat)) DemoUi.Toast($"The {seat} is here.", DemoTone.Neutral, 3.5f);
                    if (!seen.Contains(seat) && present.Contains(seat)) DemoUi.Toast($"The {seat} left the room.", DemoTone.Neutral, 3.5f);
                }
            Look(present);
        }

        private static void Look(HashSet<TriadRole> result)
        {
            result.Clear();
            foreach (TriadRole seat in TriadRoles.Seats) if (Roster.IsTaken(seat, Roster.Local)) result.Add(seat);
        }

        private void Remember()
        {
            Look(present);
            activity = Activity();
            recording = session.Recording;
        }

        /// <summary>The choices of the room without the progress of a session.</summary>
        private string Activity() => session.Experience != Experience.FullSession ? "free play"
            : session.Director == Director.Automatic ? "a full session, automatic"
            : "a full session, with an operator";
    }
}
