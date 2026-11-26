using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using DemoKit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SocialLeading.AllInOne
{
    public enum SurveyKind { Personality, Relations }

    /// <summary>
    /// One survey panel of the local user. Answers come from fingertips, rays, or the mouse and are kept on the device.
    /// Nothing is written before the user presses Confirm.
    /// </summary>
    public sealed class SurveyPanel : MonoBehaviour
    {
        private const int ItemsPerGroup = 7;
        private const float ScaleSum = 6f;
        private const float CloseDelay = 0.6f;

        [SerializeField] private string panelId;
        [SerializeField] private SurveyKind kind;
        [SerializeField] private Slider[] sliders = Array.Empty<Slider>();
        [SerializeField] private Graphic[] rows = Array.Empty<Graphic>();
        [SerializeField] private DemoTarget confirm;
        [SerializeField] private TMP_Text notice;

        private bool[] answered = Array.Empty<bool>();
        private TriadRole role;
        private Coroutine blink;
        private Graphic blinking;
        private Color rowColor;

        /// <summary>Raised after the answers were saved.</summary>
        public event Action<SurveyPanel> Submitted;

        public string PanelId => panelId;

        public int ItemCount => sliders.Length;

        public bool IsSubmitted { get; private set; }

        public string Notice => notice.text;

        private void Awake()
        {
            answered = new bool[sliders.Length];
            foreach (Slider s in sliders) s.handleRect.gameObject.SetActive(false);
            if (rows.Length > 0) rowColor = rows[0].color;
            confirm.Clicked += _ => Submit();
        }

        public void Begin(TriadRole localRole, bool quick)
        {
            role = localRole;
            if (quick) notice.text = "Quick preview: you do not have to finish. Answers stay on this device.";
        }

        /// <summary>Answers one item. Returns false for values outside its scale.</summary>
        public bool Answer(int item, int value)
        {
            if (IsSubmitted || item < 0 || item >= sliders.Length) return false;
            Slider slider = sliders[item];
            if (value < slider.minValue || value > slider.maxValue) return false;
            slider.handleRect.gameObject.SetActive(true);
            slider.value = value;
            answered[item] = true;
            return true;
        }

        /// <summary>Saves the answers and closes the panel. Returns false when an item is missing or saving failed.</summary>
        public bool Submit()
        {
            if (IsSubmitted) return false;
            int missing = Array.IndexOf(answered, false);
            if (missing >= 0)
            {
                notice.text = "Please answer every line.";
                if (blink != null) StopCoroutine(blink);
                if (blinking != null) blinking.color = rowColor;
                blinking = rows[missing];
                blink = StartCoroutine(Blink(blinking));
                return false;
            }

            var header = new List<string>();
            var values = new List<string>();
            Fill(header, values);
            if (!LocalAnswerStore.Save(role, panelId, header, values))
            {
                notice.text = "The answers could not be saved. Press Confirm to try again.";
                return false;
            }
            IsSubmitted = true;
            notice.text = "Saved on this device.";
            StartCoroutine(Close());
            Submitted?.Invoke(this);
            return true;
        }

        /// <summary>The same columns as the original files: raw values, and for personality the two means and the composite.</summary>
        private void Fill(List<string> header, List<string> values)
        {
            double submissive = 0.0, dominant = 0.0;
            for (int i = 0; i < sliders.Length; i++)
            {
                header.Add(sliders[i].name);
                float value = sliders[i].value;
                values.Add(value.ToString(kind == SurveyKind.Personality ? "0" : "F9", CultureInfo.InvariantCulture));
                if (i < ItemsPerGroup) submissive += value;
                else dominant += value;
            }
            if (kind != SurveyKind.Personality) return;
            submissive /= ItemsPerGroup;
            dominant /= ItemsPerGroup;
            header.Add("Submissiveness");
            header.Add("Dominance");
            header.Add("Personality");
            values.Add(submissive.ToString("F9", CultureInfo.InvariantCulture));
            values.Add(dominant.ToString("F9", CultureInfo.InvariantCulture));
            values.Add(((dominant + (ScaleSum - submissive)) * 0.5).ToString("F9", CultureInfo.InvariantCulture));
        }

        private IEnumerator Blink(Graphic row)
        {
            for (int i = 0; i < 6; i++)
            {
                row.color = i % 2 == 0 ? DemoUi.Theme.accent : rowColor;
                yield return new WaitForSecondsRealtime(0.18f);
            }
            row.color = rowColor;
        }

        private IEnumerator Close()
        {
            yield return new WaitForSecondsRealtime(CloseDelay);
            var panel = GetComponent<DemoPanel>();
            if (panel != null) panel.Hide();
        }
    }
}
