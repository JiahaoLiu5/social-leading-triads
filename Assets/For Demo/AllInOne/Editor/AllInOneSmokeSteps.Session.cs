using System;
using System.Collections;
using System.IO;
using System.Linq;
using DemoKit;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SocialLeading.AllInOne.Editor
{
    /// <summary>The full session: steps, boards, surveys, vote, early finish, pause.</summary>
    internal static partial class AllInOneSmokeSteps
    {
        private static IEnumerator FullSession()
        {
            yield return Join(TriadRole.Leader, Experience.FullSession, Pace.StudyTiming, 41);
            yield return Until(() => hud.Bar != null && hud.Bar.IsShown, 3f, "the session bar appears");
            yield return Seconds(3.5f);
            Check(session.IsWaiting && director.CanPressReady, "the waiting room asks for Ready");
            yield return Shot("session_00_waiting");
            Sound(hud.Bar);
            Has("bar", "ready", "fill", "auto", "agree", "disagree", "menu");
            yield return Seconds(1.5f);
            Check(session.IsWaiting, "nobody starts for the user");
            Click("bar/ready", "Ready");
            yield return Until(() => session.Step == 1, 3f, "the session starts");
            Check(session.VariantSeed >= 0 && session.VariantSeed < SharedSession.VariantCount, "a draw was made");

            double first = session.StepStartTime, negotiation = 0.0, vote = 0.0, saved = 0.0;
            for (int step = 1; step <= 22; step++)
            {
                yield return Until(() => session.Step == step, 4f, "step " + step);
                if (session.Step != step) yield break;
                StudyStep data = session.Script.Get(step);
                yield return Seconds(0.35f);
                Check(presenter.Caption.Length > 0, $"step {step} has a caption");
                Check(presenter.Narration.clip == data.clip, $"step {step} plays its clip");
                CheckBoards(step, data, TriadRole.Leader);
                if (step == 19) negotiation = session.StepStartTime + data.ClipLength;
                if (step == 20) Near((float)(session.StepStartTime - negotiation), 240f, 1f, "one minute left after four minutes");
                if (step == 21) vote = session.StepStartTime;
                if (step == 22) saved = session.Script.Duration(21, Pace.StudyTiming) - (session.StepStartTime - vote);
                if (step == 21) Near((float)(session.StepStartTime - negotiation), 300f, 1.5f, "time is up after five minutes");
                yield return Picture(step, data);
                Sound(hud.Bar);
                if (session.Step != step) continue;
                SessionClock.AdvanceForTest(session.Script.Duration(step, Pace.StudyTiming) - session.Elapsed - 0.05);
            }
            yield return Until(() => session.IsFinished, 4f, "the session ends");
            Near((float)(session.StepStartTime - first + saved), 2209.4f, 4f, "length of the session");
            yield return Seconds(0.8f);
            Check(hud.Finish.IsShown && !hud.Bar.IsShown && boards.Shown.Count == 0, "the last panel appears and the boards are gone");
            Check(ShowsText(hud.Finish, "3 people raised the left hand"), "the result of the vote is shown");
            yield return Shot("session_23_finish");
            Sound(hud.Finish);

            // A second run is not skipped by the marks of the first one.
            Click("finish/again", "again");
            yield return Until(() => session.IsWaiting && session.VariantSeed < 0, 2f, "the waiting room after a session");
            yield return Seconds(1.5f);
            Check(session.IsWaiting && !Roster.Local.Ready, "the second session waits for Ready");
            yield return StartSession();
            yield return GoTo(8);
            SessionClock.AdvanceForTest(Clip(8) + 15.0);
            yield return Seconds(1f);
            Check(session.Step == 8, "a step of the second run is not done already");
            yield return Leave();
        }

        private static void CheckBoards(int step, StudyStep data, TriadRole role)
        {
            Check(boards.Current == data.boards, $"step {step} shows {data.boards}");
            int expected = 0;
            for (int bit = 1; bit <= 64; bit <<= 1) if (((int)data.boards & bit) != 0) expected++;
            Check(boards.Shown.Count == expected, $"step {step} shows {expected} boards");
            foreach (GameObject board in boards.Shown)
            {
                var variant = board.GetComponent<VariantBoard>();
                if (variant == null) continue;
                char wanted = step == 11 ? VariantRoles.Perspective(session.VariantSeed, role) : VariantRoles.Negotiation(session.VariantSeed, role);
                Check(variant.Shown == wanted, $"step {step} shows the part of the {role}");
            }
        }

        /// <summary>Pictures of the interesting moments. Simulated partners are in the middle of their movement.</summary>
        private static IEnumerator Picture(int step, StudyStep data)
        {
            float at;
            switch (step)
            {
                case 1: at = 6.6f; break;
                case 2: at = 5f; break;
                case 3: at = 8.6f; break;
                case 5: at = 32.2f; break;
                case 8: at = 7f; break;
                case 9: at = data.ClipLength + 24f; break;
                case 10: at = 5.6f; break;
                case 11: at = 11.5f; break;
                case 13: at = data.ClipLength + 3f; break;
                case 14: at = data.ClipLength + 3f; break;
                case 15: at = data.ClipLength + 2f; break;
                case 18: at = 4.9f; break;
                case 19: at = data.ClipLength + 35f; break;
                case 21: at = data.ClipLength + 2.6f; break;
                default: yield break;
            }
            SessionClock.AdvanceForTest(at - session.Elapsed);
            if (step == 13)
                foreach (SurveyPanel s in boards.Surveys) for (int i = 0; i < 8; i++) s.Answer(i, 1 + (i * 2 + 1) % 5);
            if (step == 21)
            {
                yield return Seconds(1f);
                Motion(DemoDesktopRig.Motion.RaiseLeft);
            }
            yield return Seconds(step == 21 ? 0.6f : 2.6f);
            yield return Shot($"session_{step:00}_{data.title.ToLowerInvariant().Replace(": ", "_").Replace(' ', '_')}");
            if (step == 9 || step == 19) yield return ShotFrom($"session_{step:00}_room", new Vector3(2.9f, 2.0f, -2.2f), new Vector3(-0.2f, 1.0f, 0.2f), 55f);
            if (step != 21) yield break;
            yield return Until(() => session.Step == 22, 4f, "the vote ends when everybody has voted");
            Check(Roster.Local.Vote == HandVote.Left, "the raised left hand counts as a vote");
            Motion(DemoDesktopRig.Motion.Idle);
        }

        private static IEnumerator EarlyFinishAndRepeat()
        {
            yield return Join(TriadRole.Observer, Experience.FullSession, Pace.StudyTiming, 5);
            yield return StartSession();
            SessionClock.AdvanceForTest(Clip(1) + 1.0);
            yield return Seconds(0.3f);
            Check(!director.CanPressReady, "Ready does nothing in a timed step");

            yield return GoTo(8);
            Check(!session.Next(), "Next is refused while the narration is playing");
            SessionClock.AdvanceForTest(Clip(8) + 8.0 - session.Elapsed);
            yield return Seconds(0.4f);
            Click("bar/ready", "Ready after the narration");
            yield return Seconds(0.4f);
            Check(session.Step == 8, "a step has a shortest time");
            yield return Until(() => session.Step == 9, 4f, "everybody ready ends step 8");
            yield return GoTo(8);
            SessionClock.AdvanceForTest(Clip(8) + 20.0);
            yield return Seconds(1f);
            Check(session.Step == 8, "a step that was done before is not skipped");
            SessionClock.AdvanceForTest(0.1);
            director.PressReady();
            yield return Until(() => session.Step == 9, 4f, "and can be done again");

            yield return GoTo(19);
            SessionClock.AdvanceForTest(Clip(19) + 31.0);
            yield return Seconds(0.4f);
            director.PressReady();
            yield return Until(() => session.Step == 21, 3f, "an early agreement goes to the vote");
            SessionClock.AdvanceForTest(Clip(21) + 0.5 - session.Elapsed);
            yield return Seconds(0.3f);
            Click("bar/disagree", "the vote has buttons too");
            yield return Seconds(0.2f);
            Check(Roster.Local.Vote == HandVote.Right, "no agreement");

            // Pause.
            yield return GoTo(12);
            Check(session.SetPaused(true), "the session can be paused");
            yield return Seconds(0.2f);
            double stopped = session.Elapsed;
            SessionClock.AdvanceForTest(50.0);
            yield return Seconds(0.3f);
            Near((float)session.Elapsed, (float)stopped, 0.05f, "time stands still while paused");
            session.SetPaused(false);
            yield return Seconds(0.3f);
            Check(session.Elapsed < stopped + 1.5, "the session goes on from the same place");
            Check(session.Previous() && session.Step == 11, "Previous");
            yield return Seconds(0.3f);
            int run = session.StepRun;
            Check(session.Repeat() && session.Step == 11 && session.StepRun == run + 1, "Repeat");
            yield return Seconds(0.3f);

            // Somebody who arrives 100 s into step 9.
            yield return GoTo(9, 0f);
            SessionClock.AdvanceForTest(100.0);
            yield return Seconds(0.6f);
            Near(session.Script.Remaining(9, (float)session.Elapsed, Pace.StudyTiming), 360f - (100f - 8.76f), 2f, "countdown of a late joiner");
            Check(ShowsText(hud.Bar, "4:2"), "the bar shows it");
            Check(!presenter.Narration.isPlaying && presenter.Caption.Length == 0, "no narration for a late joiner after the clip");
            yield return Leave();
        }

        private static IEnumerator Surveys()
        {
            yield return Join(TriadRole.Observer, Experience.FullSession, Pace.StudyTiming, 5);
            yield return StartSession();
            LocalAnswerStore.DeleteAll();
            yield return GoTo(13, 1f);
            SurveyPanel self = boards.Surveys[0];
            Check(self.Notice == "Demo: your answers stay on this device. Nothing is uploaded.", "the notice is on the panel");
            CheckPaper(self);
            Check(!self.Submit() && self.Notice == "Please answer every line.", "an incomplete survey is refused");
            Check(LocalAnswerStore.Count == 0, "nothing is saved before Confirm");
            CheckTargets(self);
            yield return RayAnswer(self);
            yield return PokeAnswer(self);
            Click("survey-self/q1.2", "an answer box");
            for (int i = 0; i < 14; i++) self.Answer(i, i < 7 ? 2 : 4);
            Check(!self.Answer(0, 9), "values outside the scale are refused");
            Motion(DemoDesktopRig.Motion.RaiseLeft);
            yield return Seconds(1.5f);
            Check(director.Remark == "Press Confirm first.", "a raised hand before Confirm is answered");
            Click("survey-self/confirm", "Confirm");
            Check(self.IsSubmitted, "the survey is submitted");
            yield return Seconds(0.2f);
            Check(director.Remark.StartsWith("Hand seen", StringComparison.Ordinal), "a raised hand after Confirm is answered");
            Motion(DemoDesktopRig.Motion.Idle);
            Check(Roster.Local.DoneMark == session.StepRun, "the step is done");
            string[] file = Directory.GetFiles(LocalAnswerStore.Folder);
            Check(file.Length == 1, "one file was written");
            if (file.Length == 1)
            {
                string[] lines = File.ReadAllLines(file[0]);
                Check(lines.Length == 2 && lines[0].Split(',').Length == 17 && lines[1].Split(',').Length == 17, "the file has 17 columns");
                Check(lines[1].EndsWith("2.000000000,4.000000000,4.000000000", StringComparison.Ordinal), "means and composite are right");
                Check(Path.GetFileName(file[0]).Contains("observer_self"), "the file name holds role and panel only");
            }
            yield return GoTo(14, 0.8f);
            Check(boards.Surveys.Count == 2 && boards.HasOpenSurveys, "two panels about the partners");
            Has("survey-left", "q1.1", "q14.5", "confirm");
            Has("survey-right", "q1.1", "q14.5", "confirm");
            CheckTargets(boards.Surveys[0]);
            CheckTargets(boards.Surveys[1]);
            CheckPaper(boards.Surveys[0]);
            CheckPaper(boards.Surveys[1]);
            yield return GoTo(15, 0.8f);
            SurveyPanel relations = boards.Surveys[0];
            CheckTargets(relations);
            CheckPaper(relations);
            Click("survey-part3/q1.-2", "an answer box of the third part");
            for (int i = 0; i < relations.ItemCount; i++) relations.Answer(i, i < 3 ? -2 : 5);
            Check(relations.Submit(), "the third survey can be submitted");
            string part3 = Directory.GetFiles(LocalAnswerStore.Folder, "*part3*").FirstOrDefault();
            Check(part3 != null && File.ReadAllLines(part3)[0].Split(',').Length == 6, "the third file has 6 columns");
            menu.Toggle();
            yield return Seconds(0.5f);
            Sound(side.Panel);
            Click("menu/answers-delete", "delete the answers");
            Check(LocalAnswerStore.Count == 0, "the answers are gone");
            yield return Leave();
        }

        /// <summary>A ray through the middle of every answer box and of Confirm hits it.</summary>
        private static void CheckTargets(SurveyPanel panel)
        {
            int missed = 0, count = 0;
            foreach (DemoTarget target in panel.GetComponentsInChildren<DemoTarget>())
            {
                count++;
                var rect = (RectTransform)target.transform;
                Vector3 centre = rect.TransformPoint(rect.rect.center);
                var ray = new Ray(centre - rect.forward * 0.6f, rect.forward);
                if (!DemoInput.Raycast(ray, 2f, ~0, out DemoHit hit) || hit.element != target) missed++;
            }
            Check(missed == 0, $"{panel.PanelId}: all {count} targets can be hit" + (missed > 0 ? $", {missed} missed" : string.Empty));
        }

        /// <summary>Every text of a survey is on its paper.</summary>
        private static void CheckPaper(SurveyPanel panel)
        {
            var paper = (RectTransform)panel.transform;
            Rect area = paper.rect;
            foreach (TMPro.TMP_Text text in panel.GetComponentsInChildren<TMPro.TMP_Text>())
            {
                text.ForceMeshUpdate();
                Bounds b = text.textBounds;
                Vector3 low = paper.InverseTransformPoint(text.transform.TransformPoint(b.min)), high = paper.InverseTransformPoint(text.transform.TransformPoint(b.max));
                const float edge = 0.02f;
                if (low.x < area.xMin - edge || high.x > area.xMax + edge || low.y < area.yMin - edge || high.y > area.yMax + edge)
                    Fail($"{panel.PanelId}: '{text.text}' leaves the paper");
            }
            checks++;
        }

        private static bool IsAnswered(SurveyPanel panel, int item) => panel.GetComponentsInChildren<Slider>()[item].handleRect.gameObject.activeSelf;

        private static IEnumerator RayAnswer(SurveyPanel panel)
        {
            var origin = new GameObject("Test Aim").transform;
            DemoManualPress press = DemoPress.Manual();
            DemoPointerRay ray = DemoInput.AddRay(origin, press, DemoHand.Right);
            Transform box = DemoUi.Find("survey-self/q2.4").transform;
            origin.position = box.position - box.forward * 1.2f + Vector3.up * 0.1f;
            origin.rotation = Quaternion.LookRotation(box.position - origin.position);
            yield return Seconds(0.4f);
            press.IsPressed = true;
            yield return Seconds(0.1f);
            press.IsPressed = false;
            yield return Seconds(0.2f);
            Check(IsAnswered(panel, 1), "a ray can answer");
            Object.Destroy(ray.gameObject);
            Object.Destroy(origin.gameObject);
        }

        private static IEnumerator PokeAnswer(SurveyPanel panel)
        {
            var tip = new GameObject("Test Fingertip").transform;
            DemoPointerPoke poke = DemoInput.AddPoke(tip, DemoHand.Right);
            Transform box = DemoUi.Find("survey-self/q3.5").transform;
            for (float distance = 0.06f; distance > -0.012f; distance -= 0.004f)
            {
                tip.position = box.position - box.forward * distance;
                yield return null;
            }
            yield return null;
            Check(IsAnswered(panel, 2), "a fingertip can answer");
            Object.Destroy(poke.gameObject);
            Object.Destroy(tip.gameObject);
        }
    }
}
