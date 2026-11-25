using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Confirm button for a panel with two groups of sliders. Saves every raw value, the mean of each group (A and B),
/// and a composite: (B + (scaleMax - A)) / 2.
/// </summary>
public class SurveyConfirmButton : SurveyPanelSubmit
{
    [Header("Scoring")]
    [Tooltip("Column name for the mean of the first group of sliders.")]
    public string subscaleAName = "SubscaleA";

    [Tooltip("Column name for the mean of the second group of sliders.")]
    public string subscaleBName = "SubscaleB";

    [Tooltip("Column name for the composite, (B + (scaleMax - A)) / 2.")]
    public string compositeName = "Composite";

    [Tooltip("Sliders per group. The first group comes first in the hierarchy, the second group follows.")]
    [Min(1)]
    public int itemsPerSubscale = 7;

    [Tooltip("Constant that reverses group A in the composite. Use minimum plus maximum, so 6 for a scale from 1 to 5.")]
    public float scaleMax = 6f;

    protected override void AddColumns(Slider[] sliders, List<string> header, List<string> values)
    {
        double sumA = 0d;
        double sumB = 0d;
        int countA = 0;
        int countB = 0;

        for (int i = 0; i < sliders.Length; i++)
        {
            float value = sliders[i].value;
            header.Add(sliders[i].name);
            values.Add(value.ToString(CultureInfo.InvariantCulture));

            if (i < itemsPerSubscale)
            {
                sumA += value;
                countA++;
            }
            else if (i < 2 * itemsPerSubscale)
            {
                sumB += value;
                countB++;
            }
        }

        double meanA = countA > 0 ? sumA / countA : 0d;
        double meanB = countB > 0 ? sumB / countB : 0d;
        double composite = (meanB + (scaleMax - meanA)) / 2.0;

        header.Add(subscaleAName);
        header.Add(subscaleBName);
        header.Add(compositeName);
        values.Add(meanA.ToString("F9", CultureInfo.InvariantCulture));
        values.Add(meanB.ToString("F9", CultureInfo.InvariantCulture));
        values.Add(composite.ToString("F9", CultureInfo.InvariantCulture));
    }
}
