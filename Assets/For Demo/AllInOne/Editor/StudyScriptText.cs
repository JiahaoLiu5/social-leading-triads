using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SocialLeading.AllInOne.Editor
{
    /// <summary>
    /// The steps of the full session as a table: timing rules, hints, and the narration with the start time of every
    /// sentence. AllInOneContentBuilder turns it into the StudyScript asset.
    /// </summary>
    internal static class StudyScriptText
    {
        /// <summary>One row of the table.</summary>
        internal sealed class Row
        {
            public string clipGuid, title, hint, ready = "", narration, countdown = "";
            public BoardId boards;
            public float window, minHold, partnerDelay = -1f;
            public bool windowIncludesClip, mirrors;
            public AdvanceRule rule;
            public DoneAction done;
            public int earlyTarget, group;
        }

        private const int MaxCaption = 100;

        public static readonly Row[] Rows =
        {
            new Row
            {
                clipGuid = "7369045586039834e9d6d7fe2612470b", title = "Say hi", hint = "Wave and say hi to your partners.", window = 8f,
                narration = "0.0 Welcome to the social chatting room. | 2.6 In front of you, you can see your two partners. | 5.8 Please wave and say hi to your partners.",
            },
            new Row
            {
                clipGuid = "df28bf205e999bd4eaf607380d9985d1", title = "Shake hands", hint = "Step to the centre and shake hands with both partners.", window = 15f,
                narration = "0.0 Great! | 1.4 Please come closer to the center and shake hands with your partners.",
            },
            new Row
            {
                clipGuid = "9f4114ae3ccb8954da5c29bfbf59f171", title = "High five", hint = "High-five your partners.", window = 10f,
                narration = "0.0 Excellent! | 1.7 Today, you will be completing several interaction tasks with your partners. | 6.7 Please high-five with your partners to mark the beginning of today's journey.",
            },
            new Row
            {
                clipGuid = "bfcfddf3300f99240b03166350d2d69c", title = "Introductions", hint = "Introduce yourselves.", ready = "Press Ready when everybody has spoken.", window = 60f, rule = AdvanceRule.TimeOrAllDone, minHold = 10f, partnerDelay = 45f,
                narration = "0.0 Great! | 1.4 Now, please do a brief self-introduction to your partners and try to remember each other's name. | 8.2 Whoever of you can start first.",
            },
            new Row
            {
                clipGuid = "046cc325724204343ab742c8ed715b22", title = "Warm-up", hint = "Follow the voice in front of your mirror.", window = 4f, mirrors = true,
                narration = "0.0 Fantastic! | 1.9 Now, let's begin with some warm-up activities. | 5.5 As you can see, each of you are facing a mirror in front of you. | 9.8 Please perform the following movements. | 12.7 Tilt and nod your head. | 17.0 Raise your left hand above your head, and then lower it down. | 23.7 Raise your right hand above your head, and then lower it down. | 30.5 Raise your two hands above your head, and then lower them down. | 37.5 Put your two hands in front of you. | 40.0 Close your hands into fists and then open them up.",
            },
            new Row
            {
                clipGuid = "c10b8f4e689a03d4584ace6d71470477", title = "Free movement", hint = "Move as you like.", window = 15f, mirrors = true, countdown = "Move",
                narration = "0.0 Excellent! | 1.6 Now for the next 15 seconds. | 4.5 Please relax and you can perform any movements you want to familiarize with yourself, your partner, and the environment.",
            },
            new Row
            {
                clipGuid = "a0d11e7b2ca770f4c95764f84db6f395", title = "Brainstorm topic", hint = "The board comes next.", window = 2f,
                narration = "0.0 Great! | 1.4 Next, you will be doing a collaborative brainstorming to generate ideas given the topic. | 7.2 In what ways has social media transformed modern life? | 11.8 Specifically, based on your personal understandings and experiences, you are encouraged to propose and contribute as many ideas as possible, given the major benefits and drawbacks of social media.",
            },
            new Row
            {
                clipGuid = "24f8f5c6fdbc98a4d8e15f0ac29d3af6", title = "Read and think", hint = "Read the board.", ready = "Press Ready when you are done.", boards = BoardId.Task1, window = 60f, rule = AdvanceRule.TimeOrAllDone, minHold = 10f, partnerDelay = 8f, countdown = "Think",
                narration = "0.0 Now, you can see the instruction board in front of you providing some cues and prompts. | 5.5 You now have one minute to think about your ideas and points before we start.",
            },
            new Row
            {
                clipGuid = "ca80f4ae7a0574e4495e3c1d7c6fc6ee", title = "Brainstorm", hint = "Share your ideas.", ready = "Press Ready to finish early.", window = 360f, rule = AdvanceRule.TimeOrAllDone, minHold = 30f, countdown = "Discuss",
                narration = "0.0 Great! | 1.4 For the next 6 minutes, feel free to contribute your ideas and points to the topic. | 7.7 You can start now.",
            },
            new Row
            {
                clipGuid = "cda55d557eb50b9499b5307d48a0c468", title = "Debate topic", hint = "The board comes next.", window = 2f,
                narration = "0.0 Fantastic! | 1.7 Thanks for your great performance, and please give yourself a round of applause for completing the collaborative brainstorming task. | 9.9 Next, we will expand on the topic, and you will have a triadic debate with your partners. | 15.6 The topic is about the impact of heavy social media use on teenagers' mental health, and each of you will be assigned to represent one of three distinct perspectives, arguing for who holds the primary responsibility for this crisis.",
            },
            new Row
            {
                clipGuid = "06b9ee92f7fc2c04ab9d3a234ab70791", title = "Prepare debate", hint = "Your view is in bold.", ready = "Press Ready when you are done.", boards = BoardId.Task2, window = 60f, rule = AdvanceRule.TimeOrAllDone, minHold = 10f, partnerDelay = 8f, countdown = "Think",
                narration = "0.0 Now, you can see the background information and all the three distinct perspectives on the instruction boards. | 7.1 The perspective that you will be debating for is shown to you in bold. | 11.1 You will now have one minute to think of your argument and supporting evidence before we come to the debate. | 18.4 Remember, your goal is to convince your partners that your party holds the most important responsibility for the crisis.",
            },
            new Row
            {
                clipGuid = "d35d0aa9db3470a4ab0bb25c31ed89fc", title = "Debate", hint = "Argue for your view.", ready = "Press Ready to finish early.", window = 360f, rule = AdvanceRule.TimeOrAllDone, minHold = 30f, countdown = "Debate",
                narration = "0.0 Great! | 1.3 For the next six minutes, please propose your point of view as well as addressing your partners' opinions. | 7.8 You can start the debate now.",
            },
            new Row
            {
                clipGuid = "6a93102cf44355a41913054fa4bd5ce9", title = "Survey: yourself", hint = "Touch an answer in every line, then Confirm. Unsent answers are dropped.", boards = BoardId.SurveySelf, window = 180f, rule = AdvanceRule.AllDone, done = DoneAction.SurveySubmitted, partnerDelay = 8f,
                narration = "0.0 Great! | 1.3 Thanks for the exciting debate! | 3.9 Now, please come to the front of your instruction board and complete the survey. | 9.0 Please click confirm and then raise your left hand once you finish.",
            },
            new Row
            {
                clipGuid = "0b4d51c172099b84ab99d52f9bb0c4bc", title = "Survey: partners", hint = "Answer both panels and press Confirm on each. Unsent answers are dropped.", boards = BoardId.SurveyLeft | BoardId.SurveyRight, window = 240f, rule = AdvanceRule.AllDone, done = DoneAction.SurveySubmitted, partnerDelay = 10f,
                narration = "0.0 Excellent! | 1.6 Please continue to complete the second part of the survey. | 5.4 Please raise your left hand once you finish.",
            },
            new Row
            {
                clipGuid = "9cb7e78f3f20b3147a95cf9326cbb663", title = "Survey: relations", hint = "Touch an answer in every line, then Confirm. Unsent answers are dropped.", boards = BoardId.SurveyPart3, window = 120f, rule = AdvanceRule.AllDone, done = DoneAction.SurveySubmitted, partnerDelay = 8f,
                narration = "0.0 Great! | 1.3 Here is the last part of the survey. | 4.1 Please raise your left hand once you finish.",
            },
            new Row
            {
                clipGuid = "f97f870a8faa56d4184cf38baddb7ff1", title = "Break", hint = "Relax, move around, and stretch.", window = 10f, countdown = "Break",
                narration = "0.0 Awesome! | 1.5 Now, feel free to take a 10-second break before we come to our final task. | 7.4 Simply relax, move around, and stretch your body.",
            },
            new Row
            {
                clipGuid = "c14b9ce886d1f5241bc309b25e70f901", title = "Negotiation rules", hint = "Listen to the rules.", ready = "Press Ready when you are ready.", window = 10f, rule = AdvanceRule.TimeOrAllDone, partnerDelay = 1f,
                narration = "0.0 Now we come to our final task, which is a role-playing negotiation task. | 5.9 Imagine you are going through an acquisition negotiation of the social media platform, Twitter. | 11.8 Each of you will be assigned to one of the three roles among the seller, the buyer, and the mediator. | 18.2 The seller aims to sell Twitter at a high price, while the buyer attempts to purchase it at a low price. | 24.7 The mediator facilitates communication and assists the seller and buyer in reaching a consensus or mutual agreement. | 32.1 You will know your role from the instruction board soon, and you will be given one minute to understand your goals and plan your strategy. | 40.3 Then, you will have five minutes for negotiation to see if you can reach a consensus on the price. | 46.4 Are you ready now?",
            },
            new Row
            {
                clipGuid = "032821d81ae2a1b4cbc6670f9baafacf", title = "Read your role", hint = "Your role and price are on the board.", ready = "Press Ready when you are done.", boards = BoardId.Task3, window = 60f, rule = AdvanceRule.TimeOrAllDone, minHold = 10f, partnerDelay = 8f, countdown = "Think",
                narration = "0.0 Excellent! | 1.6 Please check your instruction board for your role. | 4.8 Now, you will have one minute for preparation.",
            },
            new Row
            {
                clipGuid = "8d92b53e6db7c0e458642e3ee0cd4134", title = "Negotiation", hint = "Find a price.", ready = "Press Ready to finish early.", window = 240f, rule = AdvanceRule.TimeOrAllDone, minHold = 30f, earlyTarget = 21, countdown = "Negotiate", group = 1,
                narration = "0.0 Great! | 1.3 You can start the five-minute negotiation now. | 4.8 We will remind you when there is one minute left. | 8.0 And we will ask whether you reach a consensus at the end.",
            },
            new Row
            {
                clipGuid = "b5ecb461a97ada04484ae9825ad0eaf0", title = "Last minute", hint = "Find a price.", ready = "Press Ready to finish early.", window = 60f, windowIncludesClip = true, rule = AdvanceRule.TimeOrAllDone, earlyTarget = 21, countdown = "Negotiate", group = 1,
                narration = "0.0 One minute left.",
            },
            new Row
            {
                clipGuid = "14a22b6a2239c23498090cbb4c9b2029", title = "Vote", hint = "Left hand: agreement. Right hand: no agreement.", window = 10f, rule = AdvanceRule.TimeOrAllDone, done = DoneAction.HandRaised, partnerDelay = 2f,
                narration = "0.0 Time's up. | 1.3 Please wrap up the negotiation and decide whether you have reached a consensus on the price. | 7.0 If you have, please raise your left hand. | 10.2 If you haven't, please raise your right hand.",
            },
            new Row
            {
                clipGuid = "a66001ffb76301447a002c507a5517d8", title = "Goodbye", hint = "Thank you.", window = 5f,
                narration = "0.0 Congratulations and that's the end of the VR session. | 3.7 We have a short survey for you, and please follow the guide of our experimenter. | 8.7 Thank you.",
            },
        };

        /// <summary>
        /// Reads "0.0 First sentence. | 2.6 Second sentence." Sentences that are too long for two lines are split; the
        /// pieces share the time of the sentence by their length.
        /// </summary>
        public static StudyCaption[] Captions(string narration, float clipLength)
        {
            string[] parts = narration.Split('|');
            var starts = new float[parts.Length + 1];
            var texts = new string[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                int space = part.IndexOf(' ');
                starts[i] = float.Parse(part.Substring(0, space), CultureInfo.InvariantCulture);
                texts[i] = part.Substring(space + 1);
            }
            starts[parts.Length] = clipLength;

            var captions = new List<StudyCaption>();
            for (int i = 0; i < parts.Length; i++)
            {
                int done = 0;
                foreach (string piece in Pieces(texts[i]))
                {
                    captions.Add(new StudyCaption { start = Mathf.Lerp(starts[i], starts[i + 1], done / (float)texts[i].Length), text = piece });
                    done += piece.Length + 1;
                }
            }
            return captions.ToArray();
        }

        private static IEnumerable<string> Pieces(string text)
        {
            int count = Mathf.CeilToInt(text.Length / (float)MaxCaption);
            for (int left = count; left > 1; left--)
            {
                // The cut nearest to an equal share, after a comma when there is one close by.
                int share = text.Length / left, cut = text.LastIndexOf(' ', share);
                int comma = text.IndexOf(", ", Mathf.Max(0, share - 24), System.StringComparison.Ordinal);
                if (comma > 0 && comma < Mathf.Min(share + 16, MaxCaption)) cut = comma + 1;
                yield return text.Substring(0, cut);
                text = text.Substring(cut + 1);
            }
            yield return text;
        }
    }
}
